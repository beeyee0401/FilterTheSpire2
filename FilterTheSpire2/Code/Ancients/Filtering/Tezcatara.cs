using System.Collections.Immutable;
using FilterTheSpire2.Code.Ancients.Config;
using FilterTheSpire2.Code.Helpers;

namespace FilterTheSpire2.Code.Ancients.Filtering;

public class Tezcatara : AbstractAncient
{
    public const string AncientId = "TEZCATARA";

    /// <summary>One relic is picked from each list, in order, with every condition met. Shared with the GPU search.</summary>
    public static readonly ImmutableArray<ImmutableArray<TezcataraOptions>> OptionLists =
        BuildOptionLists(ConditionScenario.None.WithMet(AncientCondition.NutritiousSoup));

    public Tezcatara()
    {
        Id = AncientId;
    }

    /// <summary>Tezcatara's pools; Nutritious Soup joins pool 1 only while the deck has a basic Strike.</summary>
    public static ImmutableArray<ImmutableArray<TezcataraOptions>> BuildOptionLists(ConditionScenario scenario)
    {
        var pool1 = new List<TezcataraOptions> { TezcataraOptions.VeryHotCocoa, TezcataraOptions.YummyCookie };
        if (scenario.IsMet(AncientCondition.NutritiousSoup)) pool1.Add(TezcataraOptions.NutritiousSoup);

        return
        [
            [..pool1],
            [TezcataraOptions.BiiigHug, TezcataraOptions.Storybook, TezcataraOptions.ToastyMittens],
            [TezcataraOptions.GoldenCompass, TezcataraOptions.PumpkinCandle, TezcataraOptions.ToyBox, TezcataraOptions.SealOfGold]
        ];
    }

    /// <summary>The pool sets to check for <paramref name="wanted"/>; it must be offered from every one. Shared with the GPU search.</summary>
    public static IReadOnlyList<ImmutableArray<ImmutableArray<TezcataraOptions>>> GetOptionVariants(
        AncientConditionSettings conditions, TezcataraOptions wanted) =>
        OptionVariants.ForPools(
            conditions,
            [AncientCondition.NutritiousSoup],
            wanted == TezcataraOptions.NutritiousSoup ? AncientCondition.NutritiousSoup : null,
            BuildOptionLists,
            wanted);

    public override bool CheckOptions(ulong seed, Enum? relicOption)
    {
        if (relicOption is not TezcataraOptions relic)
        {
            return true;
        }

        foreach (var optionLists in GetOptionVariants(Conditions, relic))
        {
            var rng = RngHelper.GetEventRng(seed, Id!);
            var offered = false;

            foreach (var optionList in optionLists)
            {
                if (rng.NextItem(optionList.ToList()) == relic)
                {
                    offered = true;
                    break;
                }
            }

            if (!offered)
            {
                return false;
            }
        }

        return true;
    }
}
