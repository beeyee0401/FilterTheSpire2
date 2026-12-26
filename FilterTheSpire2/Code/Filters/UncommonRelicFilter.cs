using FilterTheSpire2.Code.Helpers;
using FilterTheSpire2.Code.Relics;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace FilterTheSpire2.Code.Filters;

public class UncommonRelicFilter(
    RelicOptions relicOption,
    int index = 0,
    IReadOnlyCollection<RelicOptions>? earlierCharacterRelics = null)
    : BaseRelicFilter(relicOption, index, earlierCharacterRelics)
{
    public override RelicRarity RelicRarity => RelicRarity.Uncommon;
    public override int RelicCounter => RngHelper.RngCounters.UncommonRelicPoolCounter;
    public override int? SharedRelicCounter => RngHelper.RngCounters.SharedUncommonRelicPoolCounter;
}