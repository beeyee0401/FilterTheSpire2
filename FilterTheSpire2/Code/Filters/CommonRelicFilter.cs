using FilterTheSpire2.Code.Helpers;
using FilterTheSpire2.Code.Relics;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace FilterTheSpire2.Code.Filters;

public class CommonRelicFilter(
    RelicOptions relicOption,
    int index = 0,
    IReadOnlyCollection<RelicOptions>? earlierCharacterRelics = null)
    : BaseRelicFilter(relicOption, index, earlierCharacterRelics)
{
    public override RelicRarity RelicRarity => RelicRarity.Common;
    public override int RelicCounter => RngHelper.RngCounters.CommonRelicPoolCounter;
    public override int? SharedRelicCounter => RngHelper.RngCounters.SharedCommonRelicPoolCounter;
}