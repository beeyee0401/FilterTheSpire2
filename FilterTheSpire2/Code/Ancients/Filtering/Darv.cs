using FilterTheSpire2.Code.Ancients.Config;
using FilterTheSpire2.Code.Helpers;
using MegaCrit.Sts2.Core.Extensions;

namespace FilterTheSpire2.Code.Ancients.Filtering;

public class Darv : AbstractAncient
{
    public const string AncientId = "DARV";

    /// <summary>Offered on a coin flip, in place of the third shuffled relic.</summary>
    public const DarvOptions CoinFlipOption = DarvOptions.DustyTome;

    private readonly int _actNum;

    public Darv(int actNum)
    {
        Id = AncientId;
        _actNum = actNum;
    }

    /// <summary>The relics Darv shuffles in a given act, in the game's order. Shared with the GPU search.</summary>
    public static List<DarvOptions> GetOptions(int actNum)
    {
        var source = new List<DarvOptions>
        {
            DarvOptions.Astrolabe,
            DarvOptions.BlackStar,
            DarvOptions.CallingBell,
            DarvOptions.EmptyCage,
            DarvOptions.PandorasBox,
            DarvOptions.RunicPyramid,
            DarvOptions.SneckoEye
        };

        if (actNum == 2)
        {
            source.Add(DarvOptions.EctoplasmAct2);
            source.Add(DarvOptions.SozuAct2);
        }

        if (actNum >= 2)
        {
            source.Add(DarvOptions.PhilosophersStone);
            source.Add(DarvOptions.VelvetChoker);
        }

        return source;
    }

    public override bool CheckOptions(ulong seed, Enum? relicOption)
    {
        if (relicOption is not DarvOptions relic)
        {
            return true;
        }

        var rng = RngHelper.GetEventRng(seed, Id!);

        var source = GetOptions(_actNum);

        foreach (var _ in source)
        {
            rng.NextInt(1);
        }

        source.UnstableShuffle(rng);

        List<DarvOptions> finalList;
        if (rng.NextBool())
        {
            finalList = source.Take(2).ToList();
            finalList.Add(CoinFlipOption);
        }
        else
        {
            finalList = source.Take(3).ToList();
        }
        return finalList.Contains(relic);
    }
}
