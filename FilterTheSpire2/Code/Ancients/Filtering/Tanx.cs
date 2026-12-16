using System.Collections.Immutable;
using FilterTheSpire2.Code.Ancients.Config;
using FilterTheSpire2.Code.Helpers;
using MegaCrit.Sts2.Core.Extensions;

namespace FilterTheSpire2.Code.Ancients.Filtering;

public class Tanx : AbstractAncient
{
    public const string AncientId = "TANX";

    /// <summary>Shuffled, first <see cref="OptionsOffered"/> offered. Shared with the GPU search.</summary>
    public static readonly ImmutableArray<TanxOptions> Options =
    [
        TanxOptions.Claws,
        TanxOptions.Crossbow,
        TanxOptions.IronClub,
        TanxOptions.MeatCleaver,
        TanxOptions.Sai,
        TanxOptions.SpikedGauntlets,
        TanxOptions.TanxsWhistle,
        TanxOptions.ThrowingAxe,
        TanxOptions.WarHammer,
        TanxOptions.TriBoomerang
    ];

    public const int OptionsOffered = 3;

    public Tanx()
    {
        Id = AncientId;
    }

    public override bool CheckOptions(ulong seed, Enum? relicOption)
    {
        if (relicOption is not TanxOptions relic)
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
