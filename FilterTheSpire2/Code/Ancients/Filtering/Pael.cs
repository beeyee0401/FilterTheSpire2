using System.Collections.Immutable;
using FilterTheSpire2.Code.Ancients.Config;
using FilterTheSpire2.Code.Helpers;

namespace FilterTheSpire2.Code.Ancients.Filtering;

public class Pael : AbstractAncient
{
    public const string AncientId = "PAEL";

    /// <summary>One relic is picked from each list, in order. Shared with the GPU search.</summary>
    public static readonly ImmutableArray<ImmutableArray<PaelOptions>> OptionLists =
    [
        [
            PaelOptions.PaelsFlesh,
            PaelOptions.PaelsHorn,
            PaelOptions.PaelsTears
        ],
        [
            PaelOptions.PaelsWing,
            PaelOptions.PaelsClaw,
            PaelOptions.PaelsTooth,
            PaelOptions.PaelsWing,
            PaelOptions.PaelsClaw,
            PaelOptions.PaelsTooth,
            PaelOptions.PaelsGrowth,
        ],
        [
            PaelOptions.PaelsEye,
            PaelOptions.PaelsBlood,
            PaelOptions.PaelsLegion
        ],
    ];

    public Pael()
    {
        Id = AncientId;
    }

    public override bool CheckOptions(ulong seed, Enum? relicOption)
    {
        if (relicOption is not PaelOptions relic)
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
