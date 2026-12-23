using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using ILGPU;

namespace FilterTheSpire2.Gpu;

/// <summary>
/// Everything a kernel needs to pre-filter seeds, as plain values (kernel parameters cannot be
/// classes, strings or arrays). Built by the mod from the active filters; variable-length data
/// goes in a separate int table (see <see cref="GpuNeowStage.TableOffset"/>).
///
/// THE ONE RULE: a GPU stage may only NARROW. Every seed the GPU lets through is still run through
/// the mod's full CPU filter chain (the same code the CPU-only search uses), so the GPU can never
/// make the search return a seed that does not match. A stage that cannot decide something
/// exactly must accept rather than reject.
///
/// Adding a stage: add its fields here, implement it in <see cref="GpuFilterStages"/>, add it to
/// <see cref="GpuStageId"/>, and have the mod build and self-test it.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
public struct GpuFilterPlan
{
    /// <summary>
    /// Which of the game's two <c>UnstableShuffle</c> implementations to mirror (see
    /// <see cref="GpuRandom.FollowShuffle"/>). Detected by the mod's self-test.
    /// </summary>
    public int ShuffleOneDraw;

    // ---- Act selection ----------------------------------------------------------------------

    /// <summary>The game's hash of <c>"act_selection"</c>, the stream acts are rolled on.</summary>
    public ulong ActSelectionNameHash;

    /// <summary>1 when the Act 1 stage runs.</summary>
    public int Act1Active;

    /// <summary>How many Act 1 candidates the game picks between (currently 2).</summary>
    public int Act1CandidateCount;

    /// <summary>Bit <c>i</c> set when Act 1 candidate <c>i</c> could still satisfy the filters.</summary>
    public int Act1AcceptMask;

    // ---- Ancients ---------------------------------------------------------------------------

    /// <summary>Which relics Neow offers.</summary>
    public GpuNeowStage Neow;

    /// <summary>What an Act 2 or Act 3 ancient offers. Two slots: one per act.</summary>
    public GpuAncientStage Ancient1;

    public GpuAncientStage Ancient2;

    // ---- Neow follow-ups (what a Neow relic gives you) --------------------------------------

    /// <summary>Up to five: Neow's Bones can bring two relics plus its curse, a capsule and a potion check.</summary>
    public GpuPayloadStage Payload1;

    public GpuPayloadStage Payload2;
    public GpuPayloadStage Payload3;
    public GpuPayloadStage Payload4;
    public GpuPayloadStage Payload5;

    // ---- First relics of each rarity ---------------------------------------------------------

    /// <summary>The game's hash of the up-front stream the relic lists are shuffled on.</summary>
    public ulong RelicStream;

    /// <summary>One per first-relic filter: common, uncommon, rare and shop.</summary>
    public GpuRelicStage Relic1;

    public GpuRelicStage Relic2;
    public GpuRelicStage Relic3;
    public GpuRelicStage Relic4;

    /// <summary>Whether any stage is active, i.e. whether the GPU can reject anything at all.</summary>
    public readonly bool HasActiveStage => Enum.GetValues<GpuStageId>().Any(IsActive);

    public readonly bool IsActive(GpuStageId stage) => stage switch
    {
        GpuStageId.Act1 => Act1Active != 0,
        GpuStageId.Neow => Neow.Active != 0,
        GpuStageId.Ancient1 => Ancient1.Kind != 0,
        GpuStageId.Ancient2 => Ancient2.Kind != 0,
        GpuStageId.Payload1 => Payload1.Kind != 0,
        GpuStageId.Payload2 => Payload2.Kind != 0,
        GpuStageId.Payload3 => Payload3.Kind != 0,
        GpuStageId.Payload4 => Payload4.Kind != 0,
        GpuStageId.Payload5 => Payload5.Kind != 0,
        GpuStageId.Relic1 => Relic1.Kind != 0,
        GpuStageId.Relic2 => Relic2.Kind != 0,
        GpuStageId.Relic3 => Relic3.Kind != 0,
        GpuStageId.Relic4 => Relic4.Kind != 0,
        _ => false
    };

    /// <summary>A copy with <paramref name="stage"/> set to <paramref name="payload"/>.</summary>
    public readonly GpuFilterPlan WithPayload(GpuStageId stage, GpuPayloadStage payload)
    {
        var p = this;
        switch (stage)
        {
            case GpuStageId.Payload1: p.Payload1 = payload; break;
            case GpuStageId.Payload2: p.Payload2 = payload; break;
            case GpuStageId.Payload3: p.Payload3 = payload; break;
            case GpuStageId.Payload4: p.Payload4 = payload; break;
            case GpuStageId.Payload5: p.Payload5 = payload; break;
            default: throw new ArgumentOutOfRangeException(nameof(stage));
        }

        return p;
    }

    /// <summary>A copy with <paramref name="stage"/> set to <paramref name="relic"/>.</summary>
    public readonly GpuFilterPlan WithRelic(GpuStageId stage, GpuRelicStage relic)
    {
        var p = this;
        switch (stage)
        {
            case GpuStageId.Relic1: p.Relic1 = relic; break;
            case GpuStageId.Relic2: p.Relic2 = relic; break;
            case GpuStageId.Relic3: p.Relic3 = relic; break;
            case GpuStageId.Relic4: p.Relic4 = relic; break;
            default: throw new ArgumentOutOfRangeException(nameof(stage));
        }

        return p;
    }

    /// <summary>A copy with <paramref name="stage"/> switched off.</summary>
    public readonly GpuFilterPlan Without(GpuStageId stage)
    {
        var p = this;
        switch (stage)
        {
            case GpuStageId.Act1: p.Act1Active = 0; break;
            case GpuStageId.Neow: p.Neow.Active = 0; break;
            case GpuStageId.Ancient1: p.Ancient1.Kind = 0; break;
            case GpuStageId.Ancient2: p.Ancient2.Kind = 0; break;
            case GpuStageId.Payload1: p.Payload1.Kind = 0; break;
            case GpuStageId.Payload2: p.Payload2.Kind = 0; break;
            case GpuStageId.Payload3: p.Payload3.Kind = 0; break;
            case GpuStageId.Payload4: p.Payload4.Kind = 0; break;
            case GpuStageId.Payload5: p.Payload5.Kind = 0; break;
            case GpuStageId.Relic1: p.Relic1.Kind = 0; break;
            case GpuStageId.Relic2: p.Relic2.Kind = 0; break;
            case GpuStageId.Relic3: p.Relic3.Kind = 0; break;
            case GpuStageId.Relic4: p.Relic4.Kind = 0; break;
        }

        return p;
    }

    /// <summary>A copy with every stage but <paramref name="stage"/> switched off.</summary>
    public readonly GpuFilterPlan Only(GpuStageId stage)
    {
        var p = this;
        foreach (var other in Enum.GetValues<GpuStageId>())
        {
            if (other != stage) p = p.Without(other);
        }

        return p;
    }
}

public enum GpuStageId
{
    Act1,
    Neow,
    Ancient1,
    Ancient2,
    Payload1,
    Payload2,
    Payload3,
    Payload4,
    Payload5,
    Relic1,
    Relic2,
    Relic3,
    Relic4,
}

/// <summary>
/// Neow's offer: one cursed option, then two positive options from a list that depends on which
/// cursed option came up, three coin flips appended, shuffled, first two taken.
///
/// The list is never built. The host works out, for each cursed option, where the wanted relic
/// STARTS in the positive list (removals shift it) and how long that list is; the kernel then
/// follows that one position through the coin flips and the shuffle.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
public struct GpuNeowStage
{
    public int Active;

    /// <summary>The game's hash of <c>"NEOW"</c>; Neow's stream is <c>seed + hash</c>.</summary>
    public ulong NameHash;

    /// <summary>Length of the cursed list (one draw picks from it).</summary>
    public int CursedCount;

    /// <summary>Index of the wanted relic in the cursed list, or -1 when it is a positive option.</summary>
    public int TargetCursed;

    /// <summary>
    /// Offset in the table of <c>2 * CursedCount</c> ints: for each cursed pick <c>c</c>, the wanted
    /// relic's start position in the base positive list (-1 when it isn't there, e.g. removed or
    /// it's a coin-flip relic), then the base list's length.
    /// </summary>
    public int TableOffset;

    /// <summary>
    /// The cursed pick that skips the FIRST coin flip (Large Capsule: no Lava Rock / Small Capsule
    /// flip, which also means no draw), or -1.
    /// </summary>
    public int SkipsFirstFlipCursed;

    /// <summary>Which coin flip (0-2) can produce the wanted relic, or -1.</summary>
    public int TargetFlip;

    /// <summary>1 when the wanted relic is what that flip gives on <c>NextBool() == true</c>.</summary>
    public int TargetFlipSide;

    /// <summary>How many positive options are offered (2).</summary>
    public int Take;
}

/// <summary>The shapes of Act 2 / Act 3 ancient offers. Parameters per kind are on <see cref="GpuAncientStage"/>.</summary>
public enum GpuAncientKind
{
    None = 0,

    /// <summary>
    /// Pael, Tezcatara, Vakuu: one <c>NextItem</c> per list, in order.
    /// P0..P2 list sizes, P3 wanted list, P4 bitmask of wanted slots in that list.
    /// </summary>
    PickLists = 1,

    /// <summary>
    /// Orobas: one character draw (Sea Glass), one float (Prismatic Gem vs Sea Glass in list 1),
    /// then picks from lists of 3, 4 and P5.
    /// P0 size of the character draw, P1 wanted character index or -1, P2 wanted list, P3 slot mask,
    /// P4 float requirement (0 none, 1 below the threshold, 2 at or above it), P5 list 3's size.
    /// </summary>
    Orobas = 2,

    /// <summary>
    /// Nonupeipe, Tanx: shuffle one list, offer the first few.
    /// P0 draws burned first, P1 list length, P2 wanted start position, P3 how many are offered.
    /// </summary>
    ShuffleTake = 3,

    /// <summary>
    /// Darv: burn one draw per entry, shuffle, then a coin flip: two from the list plus Dusty Tome,
    /// or three from the list.
    /// P0 list length, P1 wanted start position (-1 when Dusty Tome is wanted).
    /// </summary>
    Darv = 4,

    // 5 was ShuffleFirstOfEach (an old model of Vakuu); Vakuu now uses PickLists.

    /// <summary>The wanted relic can never be offered: reject every seed.</summary>
    Never = 6,
}

[StructLayout(LayoutKind.Sequential)]
public struct GpuAncientStage
{
    /// <summary>A <see cref="GpuAncientKind"/>; 0 when the stage is off.</summary>
    public int Kind;

    /// <summary>The game's hash of the ancient's id (e.g. <c>"VAKUU"</c>).</summary>
    public ulong NameHash;

    public int P0, P1, P2, P3, P4, P5;

    /// <summary>
    /// How many other versions of the wanted list (0-3) must ALSO offer the wanted relic: the same
    /// pool with a conditional relic in or out, for when the player can't tell which. Each version
    /// replaces only the wanted list's size and slot: for PickLists / Orobas the list's size and
    /// slot mask, for ShuffleTake the list length and wanted position. Other kinds ignore them.
    /// Every pool costs one draw whatever its size, so nothing else changes between versions.
    /// </summary>
    public int AltCount;

    public int AltSize0, AltSlot0, AltSize1, AltSlot1, AltSize2, AltSlot2;

    /// <summary>The most alternate versions a stage holds.</summary>
    public const int MaxAlts = 3;
}

/// <summary>The GPU stages themselves. Pure functions of the run seed, the plan and the table.</summary>
public static class GpuFilterStages
{
    /// <summary>
    /// Orobas compares <c>Rng.NextFloat()</c> against this (the float nearest 1/3, as a double).
    /// </summary>
    public const double OrobasPrismaticThreshold = 0.3333333134651184;

    /// <summary>True when the seed could still pass every active stage.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool Accepts(ulong runSeed, in GpuFilterPlan p, ArrayView<int> table)
    {
        // Cheapest first; each returns as soon as a seed is ruled out.
        if (p.Act1Active != 0)
        {
            int pick = Act1Pick(runSeed, p.ActSelectionNameHash, p.Act1CandidateCount);
            if (((p.Act1AcceptMask >> pick) & 1) == 0) return false;
        }

        if (p.Ancient1.Kind != 0 && !AncientOffers(runSeed, p.Ancient1, p.ShuffleOneDraw)) return false;
        if (p.Ancient2.Kind != 0 && !AncientOffers(runSeed, p.Ancient2, p.ShuffleOneDraw)) return false;
        if (p.Neow.Active != 0 && !NeowOffers(runSeed, p.Neow, p.ShuffleOneDraw, table)) return false;

        if (p.Relic1.Kind != 0 && !GpuRelicStages.Accepts(runSeed, p.Relic1, p.RelicStream, p.ShuffleOneDraw)) return false;
        if (p.Relic2.Kind != 0 && !GpuRelicStages.Accepts(runSeed, p.Relic2, p.RelicStream, p.ShuffleOneDraw)) return false;
        if (p.Relic3.Kind != 0 && !GpuRelicStages.Accepts(runSeed, p.Relic3, p.RelicStream, p.ShuffleOneDraw)) return false;
        if (p.Relic4.Kind != 0 && !GpuRelicStages.Accepts(runSeed, p.Relic4, p.RelicStream, p.ShuffleOneDraw)) return false;

        // Payloads last: they cost the most draws.
        if (p.Payload1.Kind != 0 && !GpuPayloadStages.Accepts(runSeed, p.Payload1, p.ShuffleOneDraw, table)) return false;
        if (p.Payload2.Kind != 0 && !GpuPayloadStages.Accepts(runSeed, p.Payload2, p.ShuffleOneDraw, table)) return false;
        if (p.Payload3.Kind != 0 && !GpuPayloadStages.Accepts(runSeed, p.Payload3, p.ShuffleOneDraw, table)) return false;
        if (p.Payload4.Kind != 0 && !GpuPayloadStages.Accepts(runSeed, p.Payload4, p.ShuffleOneDraw, table)) return false;
        if (p.Payload5.Kind != 0 && !GpuPayloadStages.Accepts(runSeed, p.Payload5, p.ShuffleOneDraw, table)) return false;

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

    /// <summary>Mirrors the mod's <c>Neow.CheckOptions</c>.</summary>
    public static bool NeowOffers(ulong runSeed, in GpuNeowStage s, int oneDraw, ArrayView<int> table)
    {
        var rng = GpuRandom.Named(runSeed, s.NameHash);
        int cursed = rng.NextInt(s.CursedCount);

        // The cursed option is always offered.
        if (s.TargetCursed >= 0) return cursed == s.TargetCursed;

        int pos = table[s.TableOffset + 2 * cursed];
        int length = table[s.TableOffset + 2 * cursed + 1];

        for (int flip = 0; flip < 3; flip++)
        {
            if (flip == 0 && cursed == s.SkipsFirstFlipCursed) continue; // no flip, no draw

            bool side = rng.NextBool();
            if (flip == s.TargetFlip && (side ? 1 : 0) == s.TargetFlipSide) pos = length;
            length++;
        }

        if (pos < 0) return false;
        return rng.FollowShuffle(length, pos, oneDraw) < s.Take;
    }

    /// <summary>
    /// Mirrors the <c>CheckOptions</c> of the Act 2 / Act 3 ancients: the wanted relic must be
    /// offered by the stage's lists and by every alternate version of the wanted list.
    /// </summary>
    public static bool AncientOffers(ulong runSeed, in GpuAncientStage s, int oneDraw)
    {
        if (!AncientOffersOnce(runSeed, s, oneDraw, -1, 0)) return false;
        if (s.AltCount > 0 && !AncientOffersOnce(runSeed, s, oneDraw, s.AltSize0, s.AltSlot0)) return false;
        if (s.AltCount > 1 && !AncientOffersOnce(runSeed, s, oneDraw, s.AltSize1, s.AltSlot1)) return false;
        if (s.AltCount > 2 && !AncientOffersOnce(runSeed, s, oneDraw, s.AltSize2, s.AltSlot2)) return false;
        return true;
    }

    /// <summary>
    /// One version of the offer. <paramref name="altSize"/> -1 uses the stage's own lists; otherwise
    /// the wanted list is <paramref name="altSize"/> long with <paramref name="altSlot"/> as its slot
    /// mask (pick kinds) or wanted position (ShuffleTake).
    /// </summary>
    private static bool AncientOffersOnce(ulong runSeed, in GpuAncientStage s, int oneDraw, int altSize, int altSlot)
    {
        var rng = GpuRandom.Named(runSeed, s.NameHash);
        bool alt = altSize >= 0;

        switch (s.Kind)
        {
            case (int)GpuAncientKind.PickLists:
            {
                int size0 = alt && s.P3 == 0 ? altSize : s.P0;
                int size1 = alt && s.P3 == 1 ? altSize : s.P1;
                int size2 = alt && s.P3 == 2 ? altSize : s.P2;
                return PickListsOffer(ref rng, size0, size1, size2, s.P3, alt ? altSlot : s.P4);
            }

            case (int)GpuAncientKind.Orobas:
            {
                int character = rng.NextInt(s.P0);
                if (s.P1 >= 0 && character != s.P1) return false;

                bool below = rng.NextFloat() < OrobasPrismaticThreshold;
                if (s.P4 == 1 && !below) return false;
                if (s.P4 == 2 && below) return false;

                int size0 = alt && s.P2 == 0 ? altSize : 3;
                int size1 = alt && s.P2 == 1 ? altSize : 4;
                int size2 = alt && s.P2 == 2 ? altSize : s.P5;
                return PickListsOffer(ref rng, size0, size1, size2, s.P2, alt ? altSlot : s.P3);
            }

            case (int)GpuAncientKind.ShuffleTake:
            {
                int length = alt ? altSize : s.P1;
                int pos = alt ? altSlot : s.P2;
                rng.Burn(s.P0);
                return pos >= 0 && rng.FollowShuffle(length, pos, oneDraw) < s.P3;
            }

            case (int)GpuAncientKind.Darv:
            {
                rng.Burn(s.P0);
                int pos = s.P1 >= 0 ? rng.FollowShuffle(s.P0, s.P1, oneDraw) : 0;
                if (s.P1 < 0) rng.BurnShuffle(s.P0, oneDraw);
                bool withTome = rng.NextBool();
                if (s.P1 < 0) return withTome;
                return pos < (withTome ? 2 : 3);
            }

            case (int)GpuAncientKind.Never:
                return false;

            default:
                return true; // unknown kind: never reject on a guess
        }
    }

    /// <summary>One pick per list, in order, until the wanted list.</summary>
    private static bool PickListsOffer(ref GpuRandom rng, int size0, int size1, int size2, int wantedList, int slotMask)
    {
        int pick = rng.NextInt(size0);
        if (wantedList == 0) return ((slotMask >> pick) & 1) != 0;

        pick = rng.NextInt(size1);
        if (wantedList == 1) return ((slotMask >> pick) & 1) != 0;

        pick = rng.NextInt(size2);
        return ((slotMask >> pick) & 1) != 0;
    }
}
