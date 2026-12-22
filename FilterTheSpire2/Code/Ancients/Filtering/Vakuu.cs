using System.Collections.Immutable;
using FilterTheSpire2.Code.Ancients.Config;
using FilterTheSpire2.Code.Helpers;

namespace FilterTheSpire2.Code.Ancients.Filtering;

public class Vakuu : AbstractAncient
{
    public const string AncientId = "VAKUU";

    /// <summary>
    /// One relic is picked from each list, in order (the game's <c>GetOptionsFromThreePools</c>:
    /// one <c>Rng.NextItem</c> per pool). Shared with the GPU search.
    /// </summary>
    public static readonly ImmutableArray<ImmutableArray<VakuuOptions>> OptionLists =
    [
        [
            VakuuOptions.BloodSoakedRose,
            VakuuOptions.WhisperingEarring,
            VakuuOptions.Fiddle
        ],
        [
            VakuuOptions.PreservedFog,
            VakuuOptions.SereTalon,
            VakuuOptions.DistinguishedCape
        ],
        [
            VakuuOptions.ChoicesParadox,
            VakuuOptions.MusicBox,
            VakuuOptions.LordsParasol,
            VakuuOptions.JeweledMask
        ],
    ];

    public Vakuu()
    {
        Id = AncientId;
    }

    public override bool CheckOptions(ulong seed, Enum? relicOption)
    {
        if (relicOption is not VakuuOptions relic)
        {
            return true;
        }

        var rng = RngHelper.GetEventRng(seed, Id!);

        foreach (var options in OptionLists)
        {
            var option = rng.NextItem(options.ToList());
            if (option == relic)
            {
                return true;
            }
        }

        return false;
    }
}
