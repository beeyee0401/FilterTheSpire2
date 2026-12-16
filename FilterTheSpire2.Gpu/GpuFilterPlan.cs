using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace FilterTheSpire2.Gpu;

/// <summary>
/// Everything a kernel needs to pre-filter seeds, as plain values (kernel parameters cannot be
/// classes or strings). Built by the mod from the user's config.
///
/// THE ONE RULE: a GPU stage may only NARROW. Every seed the GPU lets through is still run through
/// the mod's full CPU filter chain (the same code the CPU-only search uses), so the GPU can never
/// make the search return a seed that does not match. A stage that cannot decide something
/// exactly must accept rather than reject.
///
/// Adding a stage: add its fields here with an <c>...Active</c> flag, implement it in
/// <see cref="GpuFilterStages"/>, have the mod fill it in, and extend the mod's self-test.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
public struct GpuFilterPlan
{
    // ---- Stage: act selection -------------------------------------------------------------

    /// <summary>The game's hash of <c>"act_selection"</c>, the stream acts are rolled on.</summary>
    public ulong ActSelectionNameHash;

    /// <summary>1 when the Act 1 stage runs.</summary>
    public int Act1Active;

    /// <summary>How many Act 1 candidates the game picks between (currently 2).</summary>
    public int Act1CandidateCount;

    /// <summary>Bit <c>i</c> set when Act 1 candidate <c>i</c> could still satisfy the filters.</summary>
    public int Act1AcceptMask;

    /// <summary>Whether any stage is active, i.e. whether the GPU can reject anything at all.</summary>
    public readonly bool HasActiveStage => Act1Active != 0;
}

/// <summary>The GPU stages themselves. Pure functions of the run seed and the plan.</summary>
public static class GpuFilterStages
{
    /// <summary>True when the seed could still pass every active stage.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool Accepts(ulong runSeed, in GpuFilterPlan p)
    {
        if (p.Act1Active != 0)
        {
            int pick = Act1Pick(runSeed, p.ActSelectionNameHash, p.Act1CandidateCount);
            if (((p.Act1AcceptMask >> pick) & 1) == 0) return false;
        }

        return true;
    }

    /// <summary>
    /// Which Act 1 candidate the seed rolls: the first draw of the <c>act_selection</c> stream
    /// (<c>Rng.NextItem</c> over the Act 1 list).
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int Act1Pick(ulong runSeed, ulong actSelectionNameHash, int candidateCount)
    {
        var rng = GpuRandom.Named(runSeed, actSelectionNameHash);
        return rng.NextInt(candidateCount);
    }
}
