namespace FilterTheSpire2.Gpu;

/// <summary>
/// One GPU stage together with the CPU code it mirrors, so the search can check the two agree
/// before trusting the stage (see the mod's GpuSearchBackend.ValidatePlan).
/// </summary>
/// <remarks>
/// Game-free, so it lives with the kernels (and the tests can use it). The mod compiles these
/// sources into its own dll; see the note at the top of the mod's GpuPlanBuilder.cs.
/// </remarks>
public sealed class GpuStageCheck
{
    public required GpuStageId Stage { get; init; }

    public required string Name { get; init; }

    /// <summary>The CPU filter's verdict for a seed: its string, and its run seed (the hash the filters work from).</summary>
    public required Func<string, ulong, bool> Cpu { get; init; }

    /// <summary>Whether the stage depends on how the game shuffles lists.</summary>
    public required bool UsesShuffle { get; init; }
}

/// <summary>A plan, the table data its stages read, and the checks that validate each stage.</summary>
public sealed record GpuPlanBuild(GpuFilterPlan Plan, int[] Table, IReadOnlyList<GpuStageCheck> Checks);
