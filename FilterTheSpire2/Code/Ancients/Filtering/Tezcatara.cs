using System.Collections.Immutable;
using FilterTheSpire2.Code.Ancients.Config;
using FilterTheSpire2.Code.Helpers;

namespace FilterTheSpire2.Code.Ancients.Filtering;

public class Tezcatara : AbstractAncient
{
    public const string AncientId = "TEZCATARA";

    /// <summary>One relic is picked from each list, in order. Shared with the GPU search.</summary>
    public static readonly ImmutableArray<ImmutableArray<TezcataraOptions>> OptionLists =
    [
        [
            TezcataraOptions.VeryHotCocoa,
            TezcataraOptions.YummyCookie,
            TezcataraOptions.NutritiousSoup
        ],
        [
            TezcataraOptions.BiiigHug,
            TezcataraOptions.Storybook,
            TezcataraOptions.ToastyMittens
        ],
        [
            TezcataraOptions.GoldenCompass,
            TezcataraOptions.PumpkinCandle,
            TezcataraOptions.ToyBox,
            TezcataraOptions.SealOfGold,
        ],
    ];

    public Tezcatara()
    {
        Id = AncientId;
    }

    public override bool CheckOptions(ulong seed, Enum? relicOption)
    {
        if (relicOption is not TezcataraOptions relic)
        {
            return true;
        }

        var rng = RngHelper.GetEventRng(seed, Id!);

        foreach (var optionList in OptionLists)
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
