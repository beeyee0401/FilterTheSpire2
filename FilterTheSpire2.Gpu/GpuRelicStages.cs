using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace FilterTheSpire2.Gpu;

/// <summary>
/// The relic filters (first, second, third... common, uncommon, rare or shop relic): the wanted relic
/// must land a fixed number of places from one end of a shuffled relic list. Each list is shuffled on the run's up-front stream after skipping a
/// fixed number of draws, so this is the same "skip, shuffle, check one position" as the
/// ancients' <see cref="GpuAncientKind.ShuffleTake"/>.
///
/// Up to two lists per stage, because common, uncommon and rare need the relic in that place in BOTH
/// the treasure chests' list and the player's list; shop needs it in the player's list only.
///
/// After the first relic, the CPU filter also needs the same relics ahead of it in both lists. The stage
/// doesn't check that, so it lets some extra seeds through for the CPU to reject.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
public struct GpuRelicStage
{
    /// <summary>A <see cref="GpuRelicKind"/>; 0 when the stage is off.</summary>
    public int Kind;

    /// <summary>First list: draws skipped, length, the wanted relic's position before the shuffle, and where it must end up.</summary>
    public int Burn0, Length0, Start0, Target0;

    /// <summary>Second list, the same way; <see cref="Length1"/> is 0 when there is none.</summary>
    public int Burn1, Length1, Start1, Target1;
}

public enum GpuRelicKind
{
    None = 0,

    /// <summary>The wanted relic must reach its target position in every list.</summary>
    Positions = 1,

    /// <summary>The wanted relic is missing from a list it has to be in: reject every seed.</summary>
    Never = 2,
}

public static class GpuRelicStages
{
    /// <summary>True when the seed puts the wanted relic where the stage needs it.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool Accepts(ulong runSeed, in GpuRelicStage s, ulong stream, int oneDraw)
    {
        if (s.Kind != (int)GpuRelicKind.Positions) return false;
        if (!Lands(runSeed, stream, s.Burn0, s.Length0, s.Start0, s.Target0, oneDraw)) return false;
        return s.Length1 == 0 || Lands(runSeed, stream, s.Burn1, s.Length1, s.Start1, s.Target1, oneDraw);
    }

    /// <summary>Each list is shuffled on a fresh copy of the stream, as the mod's <c>BaseRelicFilter</c> does.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool Lands(ulong runSeed, ulong stream, int burn, int length, int start, int target, int oneDraw)
    {
        var rng = GpuRandom.Named(runSeed, stream);
        rng.Burn(burn);
        return rng.FollowShuffle(length, start, oneDraw) == target;
    }

    /// <summary>
    /// Host-side: a stage needing <paramref name="wanted"/> near one end of each list. A list is
    /// (draws skipped first, its relics in pool order, whether to count from the END rather than the front).
    /// <paramref name="index"/> is how many places from that end it must be: 0 for the very first or last.
    /// </summary>
    public static GpuRelicStage Build(
        int wanted, IReadOnlyList<(int Burn, IReadOnlyList<int> Pool, bool Last)> lists, int index = 0)
    {
        if (lists.Count is < 1 or > 2) throw new ArgumentException("one or two lists", nameof(lists));

        var stage = new GpuRelicStage { Kind = (int)GpuRelicKind.Positions };
        for (var i = 0; i < lists.Count; i++)
        {
            var (burn, pool, last) = lists[i];
            var start = pool.ToList().IndexOf(wanted);
            if (start < 0) return new GpuRelicStage { Kind = (int)GpuRelicKind.Never };

            var target = last ? pool.Count - 1 - index : index;
            if (i == 0) (stage.Burn0, stage.Length0, stage.Start0, stage.Target0) = (burn, pool.Count, start, target);
            else (stage.Burn1, stage.Length1, stage.Start1, stage.Target1) = (burn, pool.Count, start, target);
        }

        return stage;
    }
}
