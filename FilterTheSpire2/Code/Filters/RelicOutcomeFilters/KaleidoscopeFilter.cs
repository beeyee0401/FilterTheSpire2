using FilterTheSpire2.Code.Cards;
using FilterTheSpire2.Code.Characters;
using FilterTheSpire2.Code.Config;
using FilterTheSpire2.Code.Helpers;
using MegaCrit.Sts2.Core.Entities.Rngs;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Runs;

namespace FilterTheSpire2.Code.Filters.RelicOutcomeFilters;

public class KaleidoscopeFilter : BaseCardRewardFilter
{
    private readonly List<CharacterOptions> _charListFiltered;

    public KaleidoscopeFilter(List<CardOptions> cardOptions, PriorRngConsumption? slot1Consumption = null)
        : base(CardRarityOddsType.RegularEncounter, cardOptions, 2,
            slot1Consumption: slot1Consumption)
    {
        // Sorted because Kaleidoscope does Stable shuffle, which sorts then calls UnstableShuffle
        var charListSorted = new List<CharacterOptions>
        {
            CharacterOptions.Defect,
            CharacterOptions.Fool,
            CharacterOptions.Ironclad,
            CharacterOptions.Necrobinder,
            CharacterOptions.Regent,
            CharacterOptions.Silent,
        };
        _charListFiltered = charListSorted.Except([FilterTheSpire2Config.Character]).ToList();
    }

    public override bool IsCharacterRequired => true;
    protected override Rng GetRewardRng(ulong seed) => RngHelper.GetPlayerRngType(seed, PlayerRngType.Rewards);
    protected override Rng GetCardPoolRng(ulong seed) => RngHelper.GetPlayerRngType(seed, PlayerRngType.NonCombatGeneration);
    
    public override bool ShufflesPools => true;

    public override IReadOnlyList<RewardPool> GetCandidatePools() =>
        _charListFiltered.Select(PoolOf).ToList();

    private static RewardPool PoolOf(CharacterOptions character) =>
        new(CardRules.EntireCardPools[character], CardRules.EntireCardPoolRarities[character]);

    protected override List<RewardPool> GetRewardPools(Rng rng)
    {
        var charList = _charListFiltered.ToList(); // small (5 chars) shuffle-target copy
        charList.UnstableShuffle(rng);

        var pools = new List<RewardPool>(CardsPerReward);
        for (var i = 0; i < CardsPerReward; i++)
        {
            var character = charList[i];
            pools.Add(PoolOf(character));
        }
        return pools;
    }
}