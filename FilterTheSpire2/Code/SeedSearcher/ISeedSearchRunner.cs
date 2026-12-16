namespace FilterTheSpire2.Code.SeedSearcher;

/// <summary>What the search overlay needs from a search, whichever way it runs.</summary>
public interface ISeedSearchRunner
{
    /// <summary>Blocks until a seed is found or the search is cancelled.</summary>
    void Run();

    void Cancel();

    SeedSearchResult? Result { get; }

    long TotalSeedsExamined { get; }

    /// <summary>A short line for the overlay describing how the search is running, or null.</summary>
    string? StatusText { get; }
}

public static class SeedSearchRunnerFactory
{
    /// <summary>
    /// The CPU search unless the GPU option is on. The GPU runner decides for itself, once it
    /// starts, whether it can actually use the GPU, and otherwise runs the CPU search.
    /// </summary>
    public static ISeedSearchRunner Create(SeedSearchRequest request) =>
        request.UseGpu
            ? new GpuSearch.GpuSeedSearchRunner(request)
            : new SeedSearchRunner(request);
}
