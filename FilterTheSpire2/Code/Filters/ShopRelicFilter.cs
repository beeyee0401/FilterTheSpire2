using FilterTheSpire2.Code.Helpers;
using FilterTheSpire2.Code.Relics;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace FilterTheSpire2.Code.Filters;

public class ShopRelicFilter(RelicOptions relicOption, int index = 0) : BaseRelicFilter(relicOption, index)
{
    public override RelicRarity RelicRarity => RelicRarity.Shop;
    public override int RelicCounter => RngHelper.RngCounters.ShopRelicPoolCounter;
    public override int? SharedRelicCounter => null;
}