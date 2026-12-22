using FilterTheSpire2.Code.Acts;
using FilterTheSpire2.Code.Ancients.Config;
using FilterTheSpire2.Code.Ancients.Filtering;
using FilterTheSpire2.Code.Helpers;
using FilterTheSpire2.Code.SeedSearcher;

namespace FilterTheSpire2.Code.Filters;

public class AncientRelicFilter(
    Ancient selectedAncient,
    Enum? relicOption,
    int actNum,
    AncientConditionSettings? conditions = null) : IFilter
{
    public Ancient SelectedAncient => selectedAncient;

    /// <summary>The relic wanted from the ancient, or null when only the ancient's appearance matters.</summary>
    public Enum? RelicOption => relicOption;

    public int ActNum => actNum;

    /// <summary>What to assume about the conditions that add relics to the ancient's pools.</summary>
    public AncientConditionSettings Conditions { get; } = conditions ?? AncientConditionSettings.Default;

    public bool IsSeedValid(SeedSearchRequest request, string seed)
    {
        var seedLong = RngHelper.GetSeedHash(seed);

        if (actNum == 1)
        {
            var neow = AncientFactory.GetAncient(Ancient.Neow, actNum);
            return relicOption != null && neow.CheckOptions(seedLong, relicOption);
        }

        if (actNum > 1)
        {
            var rolledActs = ActGenerator.GetRolledActs(seed, request.AscensionLevel);

            if (rolledActs[actNum - 1].RolledAncient != selectedAncient)
            {
                return false;
            }

            if (relicOption == null)
            {
                return true;
            }

            var ancient = AncientFactory.GetAncient(selectedAncient, actNum, Conditions);
            return ancient.CheckOptions(seedLong, relicOption);
        }

        return true;
    }
}