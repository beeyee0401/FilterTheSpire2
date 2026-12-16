using System.Collections.Immutable;
using FilterTheSpire2.Code.Cards;
using FilterTheSpire2.Code.Config;
using MegaCrit.Sts2.Core.Entities.Rngs;

namespace FilterTheSpire2.Code.Filters.RelicOutcomeFilters;

public class LeafyPoulticeFilter(List<CardOptions> cardOptions, PriorRngConsumption? slot1Consumption = null)
    : BaseCardTransformFilter(cardOptions, 2, slot1Consumption)
{
    public override PlayerRngType StreamType => PlayerRngType.Transformations;

    public override ImmutableArray<CardOptions> GetCardPool() =>
        CardRules.AvailableCardPools[FilterTheSpire2Config.Character];

    protected override int GetPriorSteps(PriorRngConsumption consumption) =>
        consumption.TransformationsRngSteps;
}