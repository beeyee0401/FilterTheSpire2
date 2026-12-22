using System.Collections.Immutable;
using FilterTheSpire2.Code.Ancients.Config;
using FilterTheSpire2.Code.Helpers;
using MegaCrit.Sts2.Core.Extensions;

namespace FilterTheSpire2.Code.Ancients.Filtering;

public class Tanx : AbstractAncient
{
    public const string AncientId = "TANX";

    /// <summary>The pool before the conditional relic, in the game's order.</summary>
    public static readonly ImmutableArray<TanxOptions> BaseOptions =
    [
        TanxOptions.Claws,
        TanxOptions.Crossbow,
        TanxOptions.IronClub,
        TanxOptions.MeatCleaver,
        TanxOptions.Sai,
        TanxOptions.SpikedGauntlets,
        TanxOptions.TanxsWhistle,
        TanxOptions.ThrowingAxe,
        TanxOptions.WarHammer
    ];

    /// <summary>Appended to the pool only when <see cref="AncientCondition.TriBoomerang"/> holds (at least 3 attacks can take Instinct).</summary>
    public const TanxOptions ConditionalOption = TanxOptions.TriBoomerang;

    /// <summary>The full pool, condition met. Shuffled, first <see cref="OptionsOffered"/> offered. Shared with the GPU search.</summary>
    public static readonly ImmutableArray<TanxOptions> Options = BaseOptions.Add(ConditionalOption);

    public const int OptionsOffered = 3;

    public Tanx()
    {
        Id = AncientId;
    }

    /// <summary>The pools to check for <paramref name="wanted"/>; it must be offered from every one. Shared with the GPU search.</summary>
    public static IReadOnlyList<ImmutableArray<TanxOptions>> GetOptionVariants(AncientConditionSettings conditions, TanxOptions wanted) =>
        OptionVariants.ForSinglePool(conditions, AncientCondition.TriBoomerang, ConditionalOption, BaseOptions, wanted);

    public override bool CheckOptions(ulong seed, Enum? relicOption)
    {
        if (relicOption is not TanxOptions relic)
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
