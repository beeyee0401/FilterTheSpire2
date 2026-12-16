using System.Collections.Immutable;
using FilterTheSpire2.Code.Ancients.Config;
using FilterTheSpire2.Code.Helpers;
using MegaCrit.Sts2.Core.Extensions;

namespace FilterTheSpire2.Code.Ancients.Filtering;

public class Nonupeipe : AbstractAncient
{
    public const string AncientId = "NONUPEIPE";

    /// <summary>Shuffled, first <see cref="OptionsOffered"/> offered. Shared with the GPU search.</summary>
    public static readonly ImmutableArray<NonupeipeOptions> Options =
    [
        NonupeipeOptions.BlessedAntler,
        NonupeipeOptions.BrilliantScarf,
        NonupeipeOptions.DelicateFrond,
        NonupeipeOptions.DiamondDiadem,
        NonupeipeOptions.FurCoat,
        NonupeipeOptions.Glitter,
        NonupeipeOptions.JewelryBox,
        NonupeipeOptions.LoomingFruit,
        NonupeipeOptions.SignetRing,
        NonupeipeOptions.BeautifulBracelet
    ];

    public const int OptionsOffered = 3;

    public Nonupeipe()
    {
        Id = AncientId;
    }

    public override bool CheckOptions(ulong seed, Enum? relicOption)
    {
        if (relicOption is not NonupeipeOptions relic)
        {
            return true;
        }

        var rng = RngHelper.GetEventRng(seed, Id!);
        var list = Options.ToList();

        list.UnstableShuffle(rng);
        var options = list.Take(OptionsOffered);
        return options.Contains(relic);
    }
}
