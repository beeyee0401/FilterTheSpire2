using System.Collections.Immutable;
using FilterTheSpire2.Code.Ancients.Config;
using FilterTheSpire2.Code.Helpers;

namespace FilterTheSpire2.Code.Ancients.Filtering;

public class Pael : AbstractAncient
{
    public const string AncientId = "PAEL";

    /// <summary>The conditions that change Pael's pools: Claw and Tooth in pool 2, Legion in pool 3.</summary>
    public static readonly ImmutableArray<AncientCondition> PoolConditions =
    [
        AncientCondition.PaelsClaw,
        AncientCondition.PaelsTooth,
        AncientCondition.PaelsLegion
    ];

    /// <summary>One relic is picked from each list, in order, with every condition met. Shared with the GPU search.</summary>
    public static readonly ImmutableArray<ImmutableArray<PaelOptions>> OptionLists =
        BuildOptionLists(new ConditionScenario(PoolConditions.Aggregate(0, (m, c) => m | (1 << (int)c))));

    public Pael()
    {
        Id = AncientId;
    }

    /// <summary>
    /// Pael's pools when the conditions in <paramref name="scenario"/> hold, as the game builds them:
    /// pool 2 is Wing, plus Claw and/or Tooth, all doubled, then Growth; pool 3 is Eye, Blood, plus Legion.
    /// </summary>
    public static ImmutableArray<ImmutableArray<PaelOptions>> BuildOptionLists(ConditionScenario scenario)
    {
        var pool2 = new List<PaelOptions> { PaelOptions.PaelsWing };
        if (scenario.IsMet(AncientCondition.PaelsClaw)) pool2.Add(PaelOptions.PaelsClaw);
        if (scenario.IsMet(AncientCondition.PaelsTooth)) pool2.Add(PaelOptions.PaelsTooth);
        pool2.AddRange(pool2.ToList());
        pool2.Add(PaelOptions.PaelsGrowth);

        var pool3 = new List<PaelOptions> { PaelOptions.PaelsEye, PaelOptions.PaelsBlood };
        if (scenario.IsMet(AncientCondition.PaelsLegion)) pool3.Add(PaelOptions.PaelsLegion);

        return
        [
            [PaelOptions.PaelsFlesh, PaelOptions.PaelsHorn, PaelOptions.PaelsTears],
            [..pool2],
            [..pool3]
        ];
    }

    /// <summary>The pool sets to check for <paramref name="wanted"/>; it must be offered from every one. Shared with the GPU search.</summary>
    public static IReadOnlyList<ImmutableArray<ImmutableArray<PaelOptions>>> GetOptionVariants(
        AncientConditionSettings conditions, PaelOptions wanted)
    {
        AncientCondition? own = wanted switch
        {
            PaelOptions.PaelsClaw => AncientCondition.PaelsClaw,
            PaelOptions.PaelsTooth => AncientCondition.PaelsTooth,
            PaelOptions.PaelsLegion => AncientCondition.PaelsLegion,
            _ => null
        };

        return OptionVariants.ForPools(conditions, PoolConditions, own, BuildOptionLists, wanted);
    }

    public override bool CheckOptions(ulong seed, Enum? relicOption)
    {
        if (relicOption is not PaelOptions relic)
        {
            return true;
        }

        foreach (var optionLists in GetOptionVariants(Conditions, relic))
        {
            if (!Offers(seed, optionLists, relic))
            {
                return false;
            }
        }

        return true;
    }

    private bool Offers(ulong seed, ImmutableArray<ImmutableArray<PaelOptions>> optionLists, PaelOptions relic)
    {
        var rng = RngHelper.GetEventRng(seed, Id!);

        foreach (var optionList in optionLists)
        {
            var option = rng.NextItem(optionList.ToList());
            if (option == relic)
            {
                return true;
            }
        }

        return false;
    }
}
