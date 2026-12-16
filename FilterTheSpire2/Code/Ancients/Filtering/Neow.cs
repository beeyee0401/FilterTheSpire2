using System.Collections.Immutable;
using FilterTheSpire2.Code.Ancients.Config;
using FilterTheSpire2.Code.Helpers;
using MegaCrit.Sts2.Core.Extensions;

namespace FilterTheSpire2.Code.Ancients.Filtering;

public class Neow : AbstractAncient
{
    public const string AncientId = "NEOW";

    // The lists below are shared with the GPU search (GpuPlanBuilder), so the two can't drift apart.
    // Order matters: it is the order the game builds them in.

    public static readonly ImmutableArray<NeowOptions> CursedOptions =
    [
        NeowOptions.CursedPearl,
        NeowOptions.DowsingRod,
        NeowOptions.HeftyTablet,
        NeowOptions.LargeCapsule,
        NeowOptions.LeafyPoultice,
        NeowOptions.NeowsBones,
        NeowOptions.NeowsSacrifice,
        NeowOptions.PrecariousShears,
        NeowOptions.SilkenTress,
        NeowOptions.SilverCrucible,
    ];

    public static readonly ImmutableArray<NeowOptions> PositiveOptions =
    [
        NeowOptions.ArcaneScroll,
        NeowOptions.BoomingConch,
        NeowOptions.FishingRod,
        NeowOptions.GoldenPearl,
        NeowOptions.Kaleidoscope,
        NeowOptions.LeadPaperweight,
        NeowOptions.LostCoffer,
        // NeowOptions.MassiveScroll,
        NeowOptions.NeowsTorment,
        NeowOptions.NewLeaf,
        NeowOptions.PhialHolster,
        NeowOptions.PreciseScissors,
        NeowOptions.ScrollBoxes,
        NeowOptions.WingedBoots
    ];

    /// <summary>Positive options taken out of the list when a given cursed option is rolled.</summary>
    public static readonly IReadOnlyDictionary<NeowOptions, NeowOptions[]> RemovedByCursedOption =
        new Dictionary<NeowOptions, NeowOptions[]>
        {
            [NeowOptions.CursedPearl] = [NeowOptions.GoldenPearl],
            [NeowOptions.HeftyTablet] = [NeowOptions.ArcaneScroll],
            [NeowOptions.LeafyPoultice] = [NeowOptions.NewLeaf],
            [NeowOptions.PrecariousShears] = [NeowOptions.PreciseScissors],
            [NeowOptions.NeowsSacrifice] = [NeowOptions.PhialHolster, NeowOptions.LostCoffer],
        };

    /// <summary>
    /// The three coin flips appended to the positive list, in order (<c>NextBool() ? WhenTrue : WhenFalse</c>).
    /// </summary>
    public static readonly ImmutableArray<(NeowOptions WhenTrue, NeowOptions WhenFalse)> CoinFlips =
    [
        (NeowOptions.LavaRock, NeowOptions.SmallCapsule),
        (NeowOptions.NutritiousOyster, NeowOptions.StoneHumidifier),
        (NeowOptions.NeowsTalisman, NeowOptions.Pomander),
    ];

    /// <summary>The cursed option that skips the first coin flip (and its draw).</summary>
    public const NeowOptions SkipsFirstCoinFlip = NeowOptions.LargeCapsule;

    /// <summary>How many positive options Neow offers alongside the cursed one.</summary>
    public const int PositiveOptionsOffered = 2;

    public Neow()
    {
        Id = AncientId;
    }

    public override bool CheckOptions(ulong seed, Enum? relicOption)
    {
        if (relicOption is not NeowOptions relic)
        {
            return true;
        }

        var rng = RngHelper.GetEventRng(seed, Id!);

        var cursedOptions = CursedOptions.ToList();

        var cursedOption = rng.NextItem(cursedOptions);
        var positiveOptions = PositiveOptions.ToList();

        if (RemovedByCursedOption.TryGetValue(cursedOption, out var removed))
        {
            foreach (var option in removed)
            {
                positiveOptions.Remove(option);
            }
        }

        for (var flip = 0; flip < CoinFlips.Length; flip++)
        {
            if (flip == 0 && cursedOption == SkipsFirstCoinFlip)
            {
                continue;
            }

            positiveOptions.Add(rng.NextBool() ? CoinFlips[flip].WhenTrue : CoinFlips[flip].WhenFalse);
        }

        positiveOptions.UnstableShuffle(rng);
        var finalOptions = positiveOptions.Take(PositiveOptionsOffered).ToList();
        finalOptions.Add(cursedOption);
        return finalOptions.Contains(relic);
    }
}
