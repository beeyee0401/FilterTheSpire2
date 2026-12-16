using Godot;
using System.Collections.Concurrent;
using FilterTheSpire2.Code.Acts;
using FilterTheSpire2.Code.Filters;
using FilterTheSpire2.Code.Helpers;
using FilterTheSpire2.Gpu;

namespace FilterTheSpire2.Code.SeedSearcher.GpuSearch;

/// <summary>
/// Everything that touches ILGPU / FilterTheSpire2.Gpu. Only reached through
/// <see cref="GpuSeedSearchRunner"/>, inside a try/catch.
///
/// The device is created once per game session and kept, because creating an ILGPU context and
/// compiling kernels takes noticeably longer than a typical search.
/// </summary>
internal static class GpuSearchBackend
{
    /// <summary>
    /// Optional override for which backend to use: auto (default), cuda, opencl, cpu (ILGPU's CPU
    /// emulator, for testing only; slower than the normal CPU search) or off.
    /// </summary>
    private const string BackendEnvVar = "FTS2_GPU";

    /// <summary>How many random seeds the self-test compares between the device and the game.</summary>
    private const int SelfTestSamples = 4096;

    /// <summary>How many GPU survivors may wait for the CPU workers before the GPU pauses.</summary>
    private const int QueueCapacity = 1 << 16;

    private static readonly Lock Gate = new();
    private static bool _initialised;
    private static GpuEngine? _engine;
    private static GpuSeedScan? _scan;
    private static string? _unavailableReason;

    public static bool TryRun(
        GpuSeedSearchRunner runner,
        SeedSearchRequest request,
        CancellationToken token,
        out string reason)
    {
        var plan = GpuPlanBuilder.Build();
        if (!plan.HasActiveStage)
        {
            reason = "no GPU-supported filters set";
            return false;
        }

        // One search at a time on the device; searches don't overlap in practice anyway.
        lock (Gate)
        {
            if (!EnsureReady(runner, out reason))
            {
                return false;
            }

            runner.SetStatus($"GPU: {_engine!.Status.DeviceName}");
            GD.Print($"[FilterTheSpire2] Running GPU-accelerated seed search on {_engine.Status}");
            Search(runner, request, plan, _scan!, token);
            reason = "";
            return true;
        }
    }

    private static bool EnsureReady(GpuSeedSearchRunner runner, out string reason)
    {
        if (!_initialised)
        {
            _initialised = true;
            runner.SetStatus("Starting GPU (first search only)...");

            var preference = System.Environment.GetEnvironmentVariable(BackendEnvVar) ?? "auto";
            _engine = GpuEngine.TryCreate(out var status, preference);
            GD.Print($"[FilterTheSpire2] GPU probe: {status}");

            if (_engine == null)
            {
                _unavailableReason = status.Detail;
            }
            else
            {
                _scan = new GpuSeedScan(_engine);
                var failure = SelfTest(_scan);
                if (failure != null)
                {
                    GD.PushWarning($"[FilterTheSpire2] GPU self-test failed, GPU disabled for this session: {failure}");
                    _unavailableReason = "GPU self-test failed, see log";
                    _scan.Dispose();
                    _engine.Dispose();
                    _scan = null;
                    _engine = null;
                }
            }
        }

        if (_engine == null || _scan == null)
        {
            reason = _unavailableReason ?? "GPU unavailable";
            return false;
        }

        reason = "";
        return true;
    }

    /// <summary>
    /// Compares what the DEVICE computes against the real game code for a sample of seeds. This is
    /// what makes the GPU path safe across game patches: if the game ever changes how it hashes
    /// seeds or rolls acts, the kernels disagree here and the mod quietly uses the CPU instead of
    /// skipping seeds that should have matched.
    /// </summary>
    /// <returns>Null when everything matches, otherwise a description of the first mismatch.</returns>
    private static string? SelfTest(GpuSeedScan scan)
    {
        var random = new Random();
        var indices = new ulong[SelfTestSamples];
        for (var i = 0; i < indices.Length; i++)
        {
            indices[i] = (ulong)random.NextInt64(long.MaxValue) % GpuSeedString.SpaceSize;
        }

        var act1Candidates = ActLocationRules.ActsByIndex[0];
        var (runSeeds, act1Picks) = scan.Probe(
            indices,
            GpuPlanBuilder.ActSelectionNameHash,
            act1Candidates.Length);

        for (var i = 0; i < indices.Length; i++)
        {
            var seed = GpuSeedString.FromIndex(indices[i]);

            var expectedRunSeed = RngHelper.GetSeedHash(seed);
            if (runSeeds[i] != expectedRunSeed)
            {
                return $"seed {seed}: run seed {runSeeds[i]:X16}, game says {expectedRunSeed:X16}";
            }

            var expectedPick = act1Candidates.IndexOf(RngHelper.GetRandomActs(seed)[0]);
            if (act1Picks[i] != expectedPick)
            {
                return $"seed {seed}: act 1 pick {act1Picks[i]}, game says {expectedPick}";
            }
        }

        return null;
    }

    /// <summary>
    /// GPU on this thread, CPU verification on <see cref="SeedSearchRequest.ThreadCount"/> workers.
    /// The bounded queue between them makes the GPU wait when the CPU falls behind, rather than
    /// running ahead and buffering millions of seeds.
    /// </summary>
    private static void Search(
        GpuSeedSearchRunner runner,
        SeedSearchRequest request,
        GpuFilterPlan plan,
        GpuSeedScan scan,
        CancellationToken token)
    {
        using var queue = new BlockingCollection<ulong>(QueueCapacity);

        var workers = Enumerable.Range(0, Math.Max(1, request.ThreadCount))
            .Select(_ => Task.Run(() => Verify(runner, request, queue, token)))
            .ToArray();

        try
        {
            // A random place in the seed space, so repeated searches don't return the same seed.
            var start = (ulong)Random.Shared.NextInt64(long.MaxValue) % GpuSeedString.SpaceSize;

            foreach (var index in scan.Scan(plan, start, GpuSeedString.SpaceSize, token, runner.AddSeedsExamined))
            {
                queue.Add(index, token);
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // found a seed or the user cancelled
        }
        finally
        {
            queue.CompleteAdding();
            try
            {
                Task.WaitAll(workers);
            }
            catch (AggregateException ex) when (ex.InnerExceptions.All(e => e is OperationCanceledException))
            {
            }
        }

        if (scan.DeviceLost)
        {
            GD.PushWarning($"[FilterTheSpire2] GPU stopped responding mid-search; the CPU checked the rest: {scan.DeviceLostReason}");
        }
    }

    private static void Verify(
        GpuSeedSearchRunner runner,
        SeedSearchRequest request,
        BlockingCollection<ulong> queue,
        CancellationToken token)
    {
        try
        {
            foreach (var index in queue.GetConsumingEnumerable(token))
            {
                var seed = GpuSeedString.FromIndex(index);
                if (!FilterManager.ValidateFilters(request, seed))
                {
                    continue;
                }

                runner.TrySetWinner(new SeedSearchResult { StringSeed = seed });
                return;
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
        }
    }
}
