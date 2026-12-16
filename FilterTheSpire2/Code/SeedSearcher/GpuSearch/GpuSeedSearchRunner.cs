using Godot;
using System.Runtime.CompilerServices;

namespace FilterTheSpire2.Code.SeedSearcher.GpuSearch;

/// <summary>
/// The GPU-accelerated search, used when "Use GPU acceleration" is on.
///
/// The GPU pre-filters seeds with the checks that have been ported to it (see
/// <c>FilterTheSpire2.Gpu.GpuFilterPlan</c>); every seed it lets through then goes through the SAME
/// CPU filter chain the normal search uses, so results are identical, only found faster.
///
/// Whenever the GPU path can't run (no usable GPU, ILGPU missing, the self-test disagreeing with
/// the game, or no filter set that the GPU can help with) this falls back to the original
/// <see cref="SeedSearchRunner"/> and says why in <see cref="StatusText"/> and the log.
///
/// This class deliberately has no fields or signatures of ILGPU / FilterTheSpire2.Gpu types: all of
/// that lives in <see cref="GpuSearchBackend"/>, which is only touched inside a try/catch, so a
/// missing ILGPU.dll becomes a clean fallback rather than a crash.
/// </summary>
public sealed class GpuSeedSearchRunner(SeedSearchRequest request) : ISeedSearchRunner
{
    private readonly CancellationTokenSource _cts = new();
    private volatile SeedSearchRunner? _fallback;
    private volatile string? _status = "Starting GPU...";
    private long _gpuSeedsExamined;
    private int _winnerFound;
    private SeedSearchResult? _result;

    public SeedSearchResult? Result => _result ?? _fallback?.Result;

    public long TotalSeedsExamined =>
        Interlocked.Read(ref _gpuSeedsExamined) + (_fallback?.TotalSeedsExamined ?? 0);

    public string? StatusText => _status;

    public void Run()
    {
        string reason;
        try
        {
            if (RunOnGpu(out reason))
            {
                return;
            }
        }
        catch (OperationCanceledException) when (_cts.IsCancellationRequested)
        {
            return;
        }
        catch (Exception ex)
        {
            // Includes FileNotFoundException / TypeLoadException when ILGPU isn't installed.
            reason = $"GPU search failed: {ex.GetType().Name}: {ex.Message}";
        }

        GD.Print($"[FilterTheSpire2] GPU search not used, falling back to CPU: {reason}");
        // The overlay doesn't wrap; the full reason is in the log.
        _status = reason.Length <= 60 ? $"CPU ({reason})" : $"CPU ({reason[..57]}...)";

        if (_cts.IsCancellationRequested)
        {
            return;
        }

        var fallback = new SeedSearchRunner(request);
        _fallback = fallback;

        // Cancel() may have run between the check above and _fallback being published.
        if (_cts.IsCancellationRequested)
        {
            return;
        }

        fallback.Run();
    }

    /// <summary>True when the GPU search ran (found a seed, exhausted, or was cancelled).</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private bool RunOnGpu(out string reason) => GpuSearchBackend.TryRun(this, request, _cts.Token, out reason);

    internal void SetStatus(string status) => _status = status;

    internal void AddSeedsExamined(long count) => Interlocked.Add(ref _gpuSeedsExamined, count);

    internal bool TrySetWinner(SeedSearchResult result)
    {
        if (Interlocked.CompareExchange(ref _winnerFound, 1, 0) != 0)
        {
            return false;
        }

        _result = result;
        GD.Print($"[FilterTheSpire2] GPU search found seed {result.StringSeed} after {TotalSeedsExamined:N0} seeds");
        _cts.Cancel();
        return true;
    }

    public void Cancel()
    {
        _cts.Cancel();
        _fallback?.Cancel();
    }
}
