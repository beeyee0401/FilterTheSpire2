using FilterTheSpire2.Code.Potions;
using FilterTheSpire2.Code.SeedSearcher;

namespace FilterTheSpire2.Code.Filters.PotionFilters;

public class PhialHolsterFilter(
    List<PotionOptions> potionsToMatch,
    int priorConsumptionSteps = 0) : IFilter
{
    public IReadOnlyList<PotionOptions> PotionsToMatch => potionsToMatch;

    public PotionSource PotionSource => new PhialHolsterPotionSource(priorConsumptionSteps);

    public bool IsSeedValid(SeedSearchRequest request, string seed)
    {
        if (potionsToMatch.Count == 0)
        {
            return true;
        }

        var generatedPotions = PotionRewardSimulator.Generate(
            seed,
            PotionSource);

        return potionsToMatch.All(generatedPotions.Contains);
    }
}