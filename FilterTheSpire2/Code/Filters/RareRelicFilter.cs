using FilterTheSpire2.Code.Helpers;
using FilterTheSpire2.Code.Relics;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace FilterTheSpire2.Code.Filters;

public class RareRelicFilter(RelicOptions relicOption) : BaseRelicFilter(relicOption)
{
    public override RelicRarity RelicRarity => RelicRarity.Rare;
    public override int RelicCounter => RngHelper.RngCounters.RareRelicPoolCounter;
    public override int? SharedRelicCounter => RngHelper.RngCounters.SharedRareRelicPoolCounter;
}