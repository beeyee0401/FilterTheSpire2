using System.Collections.Immutable;
using FilterTheSpire2.Code.Ancients.Config;
using FilterTheSpire2.Code.Helpers;
using MegaCrit.Sts2.Core.Extensions;

namespace FilterTheSpire2.Code.Ancients.Filtering;

public class Nonupeipe : AbstractAncient
{
    public const string AncientId = "NONUPEIPE";

    /// <summary>The pool before the conditional relic, in the game's order.</summary>
    public static readonly ImmutableArray<NonupeipeOptions> BaseOptions =
    [
        NonupeipeOptions.BlessedAntler,
        NonupeipeOptions.BrilliantScarf,
        NonupeipeOptions.DelicateFrond,
        NonupeipeOptions.DiamondDiadem,
        NonupeipeOptions.FurCoat,
        NonupeipeOptions.Glitter,
        NonupeipeOptions.JewelryBox,
        NonupeipeOptions.LoomingFruit,
        NonupeipeOptions.SignetRing
    ];

    /// <summary>Appended to the pool only when <see cref="AncientCondition.BeautifulBracelet"/> holds (at least 4 cards can take Swift).</summary>
    public const NonupeipeOptions ConditionalOption = NonupeipeOptions.BeautifulBracelet;

    /// <summary>The full pool, condition met. Shuffled, first <see cref="OptionsOffered"/> offered. Shared with the GPU search.</summary>
    public static readonly ImmutableArray<NonupeipeOptions> Options = BaseOptions.Add(ConditionalOption);

    public const int OptionsOffered = 3;

    public Nonupeipe()
    {
        Id = AncientId;
    }

    /// <summary>The pools to check for <paramref name="wanted"/>; it must be offered from every one. Shared with the GPU search.</summary>
    public static IReadOnlyList<ImmutableArray<NonupeipeOptions>> GetOptionVariants(AncientConditionSettings conditions, NonupeipeOptions wanted) =>
        OptionVariants.ForSinglePool(conditions, AncientCondition.BeautifulBracelet, ConditionalOption, BaseOptions, wanted);

    public override bool CheckOptions(ulong seed, Enum? relicOption)
    {
        if (relicOption is not NonupeipeOptions relic)
        {
            return true;
        }

        foreach (var variant in GetOptionVariants(Conditions, relic))
        {
            var rng = RngHelper.GetEventRng(seed, Id!);
            var list = variant.ToList();

            list.UnstableShuffle(rng);
            if (!list.Take(OptionsOffered).Contains(relic))
            {
                return false;
            }
        }

        return true;
    }
}
