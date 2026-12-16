using FilterTheSpire2.Code.Cards;
using FilterTheSpire2.Code.Config;
using FilterTheSpire2.Code.Filters.PotionFilters;
using FilterTheSpire2.Code.Helpers;
using FilterTheSpire2.Code.Potions;
using FilterTheSpire2.Code.SeedSearcher;
using MegaCrit.Sts2.Core.Entities.Rngs;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Runs;

namespace FilterTheSpire2.Code.Filters.RelicOutcomeFilters;

public class LostCofferFilter(
    List<CardOptions> cardOptions,
    PotionOptions potionOption,
    PriorRngConsumption? slot1Consumption = null)
    : BaseCardRewardFilter(CardRarityOddsType.RegularEncounter, cardOptions, 1,
        slot1Consumption: slot1Consumption)
{
    private readonly PriorRngConsumption? _slot1Consumption = slot1Consumption;
    public override bool IsCharacterRequired => true;
    public PotionOptions PotionOption => potionOption;

    /// <summary>The potion's source, fast-forwarded past slot 1's outcome and the cards.</summary>
    public LostCofferPotionSource PotionSource =>
        new((_slot1Consumption ?? PriorRngConsumption.None).RewardsRngSteps);

    public override IReadOnlyList<RewardPool> GetCandidatePools() => [CharacterPool()];

    private static RewardPool CharacterPool()
    {
        var character = FilterTheSpire2Config.Character;
        return new RewardPool(CardRules.EntireCardPools[character], CardRules.EntireCardPoolRarities[character]);
    }
    protected override Rng GetRewardRng(ulong seed) => RngHelper.GetPlayerRngType(seed, PlayerRngType.Rewards);
    protected override Rng? GetCardPoolRng(ulong seed) => null;
    
    protected override List<RewardPool> GetRewardPools(Rng rng)
    {
        var pool = CharacterPool();

        var pools = new List<RewardPool>(CardsPerReward);
        for (var i = 0; i < CardsPerReward; i++)
        {
            pools.Add(pool);
        }
        return pools;
    }
    
    public override bool IsSeedValid(SeedSearchRequest request, string seed) =>
        CardsMatch(request, seed) && PotionMatches(seed);

    /// <summary>The card half of the filter on its own.</summary>
    public bool CardsMatch(SeedSearchRequest request, string seed) => base.IsSeedValid(request, seed);

    /// <summary>The potion half of the filter on its own.</summary>
    public bool PotionMatches(string seed)
    {
        if (potionOption == PotionOptions.Any)
        {
            return true;
        }

        var generated = PotionRewardSimulator.Generate(seed, PotionSource);

        return generated[0] == potionOption;
    }
}