using System.Diagnostics;
using ILGPU;
using ILGPU.Runtime;

namespace FilterTheSpire2.Gpu;

/// <summary>
/// Feeds a range of the seed space through <see cref="GpuFilterStages"/> on the device, in tiles,
/// and yields the seed indices that survived, in ascending order. The caller turns each index
/// into a seed string (<see cref="GpuSeedString.FromIndex"/>) and runs the full CPU filter chain
/// on it.
///
/// Safety properties, all of which err towards handing work back to the CPU rather than losing
/// seeds:
/// <list type="bullet">
/// <item>Each launch is timed and the tile adapts so a launch stays well under the OS GPU watchdog
/// (Windows resets the display driver after ~2s, which would also take the game down).</item>
/// <item>A tile whose hits overflow the buffer is retried at half the size, never truncated.</item>
/// <item>If the device fails mid-scan, every remaining index is yielded unfiltered, so the CPU
/// still sees all of them.</item>
/// </list>
///
/// Adapted from StS2-Multiplayer-Seed-Finder (GpuSeedScan.cs),
/// Copyright (c) 2026 Alejandro Gonzalez-Anleo Alonso, MIT License.
/// </summary>
public sealed class GpuSeedScan : IDisposable
{
    /// <summary>Largest tile. Big enough that launch overhead disappears.</summary>
    public const long DefaultMaxTileSize = 64L * 1024 * 1024;

    /// <summary>Target seconds per launch; well under any driver watchdog.</summary>
    private const double LaunchBudgetSeconds = 0.25;

    /// <summary>First launch size, before anything has been measured. Small on purpose.</summary>
    private const long ProbeTileSize = 1L << 18;

    private const long MinTileSize = 1L << 16;

    /// <summary>Seeds each GPU thread walks serially.</summary>
    private const int PerThread = 64;

    public const int DefaultHitCapacity = 1 << 20;

    private readonly GpuEngine _engine;
    private readonly Action<Index1D, ulong, int, long, GpuFilterPlan, ArrayView<int>, ArrayView<ulong>, ArrayView<int>> _scanKernel;
    private readonly Action<Index1D, ArrayView<ulong>, ulong, int, ArrayView<ulong>, ArrayView<int>> _probeKernel;
    private readonly Action<Index1D, ArrayView<ulong>, GpuFilterPlan, ArrayView<int>, ArrayView<byte>> _acceptKernel;
    private readonly MemoryBuffer1D<ulong, Stride1D.Dense> _hits;
    private readonly MemoryBuffer1D<int, Stride1D.Dense> _counter;
    private readonly int _hitCapacity;

    /// <param name="hitCapacity">Only tests should change this (to force the overflow path).</param>
    public GpuSeedScan(GpuEngine engine, int hitCapacity = DefaultHitCapacity)
    {
        _engine = engine;
        _hitCapacity = hitCapacity;
        _scanKernel = engine.Accelerator.LoadAutoGroupedStreamKernel<
            Index1D, ulong, int, long, GpuFilterPlan, ArrayView<int>, ArrayView<ulong>, ArrayView<int>>(ScanKernel);
        _probeKernel = engine.Accelerator.LoadAutoGroupedStreamKernel<
            Index1D, ArrayView<ulong>, ulong, int, ArrayView<ulong>, ArrayView<int>>(ProbeKernel);
        _acceptKernel = engine.Accelerator.LoadAutoGroupedStreamKernel<
            Index1D, ArrayView<ulong>, GpuFilterPlan, ArrayView<int>, ArrayView<byte>>(AcceptKernel);
        _hits = engine.Accelerator.Allocate1D<ulong>(hitCapacity);
        _counter = engine.Accelerator.Allocate1D<int>(1);
    }

    /// <summary>Whether a launch has failed and the device was given up on.</summary>
    public bool DeviceLost { get; private set; }

    /// <summary>Why, when it has.</summary>
    public string? DeviceLostReason { get; private set; }

    /// <summary>
    /// Scan <paramref name="count"/> seed indices starting at <paramref name="start"/> (wrapping
    /// at <see cref="GpuSeedString.SpaceSize"/>), yielding those that pass the plan.
    /// <paramref name="table"/> is the plan's variable-length data (may be empty).
    /// <paramref name="onScanned"/> is called with the number of seeds each tile covered.
    /// </summary>
    public IEnumerable<ulong> Scan(
        GpuFilterPlan plan,
        int[] table,
        ulong start,
        ulong count,
        CancellationToken cancellationToken = default,
        Action<long>? onScanned = null,
        long maxTileSize = DefaultMaxTileSize)
    {
        using var tableBuffer = UploadTable(table);
        long tile = Math.Min(ProbeTileSize, maxTileSize);
        long densityCap = long.MaxValue;
        ulong done = 0;
        start %= GpuSeedString.SpaceSize;

        while (done < count)
        {
            cancellationToken.ThrowIfCancellationRequested();

            ulong tileStart = (start + done) % GpuSeedString.SpaceSize;

            // Never let a tile cross the end of the seed space; the next one starts again at 0.
            ulong untilWrap = GpuSeedString.SpaceSize - tileStart;
            long span = (long)Math.Min((ulong)tile, Math.Min(count - done, untilWrap));

            if (!DeviceLost)
            {
                var result = Launch(tileStart, span, plan, tableBuffer.View, out int found, out double seconds);

                if (result == Launched.Overflowed)
                {
                    // Too dense for this tile: halve and redo the SAME span, so no hit is lost.
                    tile = Math.Max(PerThread, span / 2);
                    densityCap = tile;
                    continue;
                }

                if (result == Launched.Ok)
                {
                    tile = NextTile(span, seconds, maxTileSize, densityCap);
                    onScanned?.Invoke(span);

                    if (found > 0)
                    {
                        var batch = _hits.View.SubView(0, found).GetAsArray1D();
                        Array.Sort(batch);
                        foreach (var index in batch) yield return index;
                    }

                    done += (ulong)span;
                    continue;
                }

                DeviceLost = true;
            }

            // Device gone (driver reset, out of memory, ...): hand every remaining index to the
            // CPU unfiltered. Slower, but the search stays complete.
            onScanned?.Invoke(span);
            for (long i = 0; i < span; i++) yield return tileStart + (ulong)i;
            done += (ulong)span;
        }
    }

    /// <summary>
    /// For the self-test: the run seed and Act 1 pick the DEVICE computes for each index, so the mod
    /// can compare them against the real game code.
    /// </summary>
    public (ulong[] RunSeeds, int[] Act1Picks) Probe(ulong[] indices, ulong actSelectionNameHash, int act1CandidateCount)
    {
        var acc = _engine.Accelerator;
        using var idx = acc.Allocate1D(indices);
        using var seeds = acc.Allocate1D<ulong>(indices.Length);
        using var picks = acc.Allocate1D<int>(indices.Length);
        _probeKernel(indices.Length, idx.View, actSelectionNameHash, act1CandidateCount, seeds.View, picks.View);
        acc.Synchronize();
        return (seeds.GetAsArray1D(), picks.GetAsArray1D());
    }

    /// <summary>
    /// For the self-test: whether the DEVICE accepts each run seed under <paramref name="plan"/>, so
    /// the mod can compare a stage against the CPU filter it mirrors.
    /// </summary>
    public bool[] ProbeAccepts(ulong[] runSeeds, GpuFilterPlan plan, int[] table)
    {
        var acc = _engine.Accelerator;
        using var seeds = acc.Allocate1D(runSeeds);
        using var tableBuffer = UploadTable(table);
        using var accepted = acc.Allocate1D<byte>(runSeeds.Length);
        _acceptKernel(runSeeds.Length, seeds.View, plan, tableBuffer.View, accepted.View);
        acc.Synchronize();
        return accepted.GetAsArray1D().Select(b => b != 0).ToArray();
    }

    /// <summary>ILGPU won't bind an empty view, so an empty table still gets one element.</summary>
    private MemoryBuffer1D<int, Stride1D.Dense> UploadTable(int[] table) =>
        _engine.Accelerator.Allocate1D(table.Length == 0 ? [0] : table);

    private enum Launched { Ok, Overflowed, Failed }

    private Launched Launch(ulong tileStart, long span, GpuFilterPlan plan, ArrayView<int> table, out int found, out double seconds)
    {
        found = 0;
        var watch = Stopwatch.StartNew();
        try
        {
            _counter.MemSetToZero();
            int threads = (int)((span + PerThread - 1) / PerThread);
            _scanKernel(threads, tileStart, PerThread, span, plan, table, _hits.View, _counter.View);
            _engine.Accelerator.Synchronize();
            found = _counter.GetAsArray1D()[0];
        }
        catch (Exception ex)
        {
            // Broad on purpose: every failure here has the same right answer, which is to stop
            // using the device and let the CPU finish.
            DeviceLostReason = ex.Message;
            seconds = watch.Elapsed.TotalSeconds;
            return Launched.Failed;
        }

        seconds = watch.Elapsed.TotalSeconds;
        return found > _hitCapacity ? Launched.Overflowed : Launched.Ok;
    }

    /// <summary>Next tile size from the measured rate, held under the ceiling and the density cap.</summary>
    private static long NextTile(long span, double seconds, long maxTile, long densityCap)
    {
        double rate = seconds > 1e-6 ? span / seconds : double.MaxValue;
        long target = rate >= maxTile / LaunchBudgetSeconds ? maxTile : (long)(rate * LaunchBudgetSeconds);
        long upper = Math.Min(maxTile, densityCap);
        return Math.Clamp(target, Math.Min(MinTileSize, upper), upper);
    }

    private static void ScanKernel(
        Index1D thread,
        ulong tileStart,
        int perThread,
        long span,
        GpuFilterPlan plan,
        ArrayView<int> table,
        ArrayView<ulong> hits,
        ArrayView<int> counter)
    {
        long first = (long)thread.X * perThread;
        if (first >= span) return;
        long end = first + perThread;
        if (end > span) end = span;

        for (long i = first; i < end; i++)
        {
            ulong index = tileStart + (ulong)i;
            ulong runSeed = GpuSeedString.RunSeed(index);
            if (!GpuFilterStages.Accepts(runSeed, plan, table)) continue;

            int slot = Atomic.Add(ref counter[0], 1);
            if (slot < hits.Length) hits[slot] = index;
        }
    }

    private static void ProbeKernel(
        Index1D i,
        ArrayView<ulong> indices,
        ulong actSelectionNameHash,
        int act1CandidateCount,
        ArrayView<ulong> runSeeds,
        ArrayView<int> act1Picks)
    {
        ulong runSeed = GpuSeedString.RunSeed(indices[i]);
        runSeeds[i] = runSeed;
        act1Picks[i] = GpuFilterStages.Act1Pick(runSeed, actSelectionNameHash, act1CandidateCount);
    }

    private static void AcceptKernel(
        Index1D i,
        ArrayView<ulong> runSeeds,
        GpuFilterPlan plan,
        ArrayView<int> table,
        ArrayView<byte> accepted)
    {
        accepted[i] = GpuFilterStages.Accepts(runSeeds[i], plan, table) ? (byte)1 : (byte)0;
    }

    public void Dispose()
    {
        _hits.Dispose();
        _counter.Dispose();
    }
}
