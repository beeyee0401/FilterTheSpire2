using System.Collections.Immutable;
using FilterTheSpire2.Code.Cards;
using FilterTheSpire2.Code.Config;
using MegaCrit.Sts2.Core.Entities.Rngs;

namespace FilterTheSpire2.Code.Filters.RelicOutcomeFilters;

public class ArcaneScrollFilter(List<CardOptions> cardOptions, PriorRngConsumption? slot1Consumption = null)
    : BaseCardTransformFilter(cardOptions, 1, slot1Consumption)
{
    public override PlayerRngType StreamType => PlayerRngType.Rewards;

    public override ImmutableArray<CardOptions> GetCardPool() =>
        CardRules.RareCardPools[FilterTheSpire2Config.Character];

    protected override int GetPriorSteps(PriorRngConsumption consumption) =>
        consumption.RewardsRngSteps;
}