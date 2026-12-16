using FilterTheSpire2.Code.Helpers;
using MegaCrit.Sts2.Core.Entities.Rngs;
using MegaCrit.Sts2.Core.Random;

namespace FilterTheSpire2.Code.Filters.PotionFilters;

public class LostCofferPotionSource(int priorConsumptionSteps = 0) : PotionSource(priorConsumptionSteps + 9)
{
    public override int Count => 1;

    public override PlayerRngType StreamType => PlayerRngType.Rewards;

    protected override Rng GetBaseRng(ulong seed) =>
        RngHelper.GetPlayerRngType(seed, StreamType);
}