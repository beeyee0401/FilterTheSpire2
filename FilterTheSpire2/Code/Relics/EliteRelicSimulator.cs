using FilterTheSpire2.Code.Ancients.Config;
using FilterTheSpire2.Code.Characters;
using FilterTheSpire2.Code.Config;
using FilterTheSpire2.Code.Helpers;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Entities.Rngs;
using MegaCrit.Sts2.Core.Random;

namespace FilterTheSpire2.Code.Relics;

/// <summary>
/// Predicts the relics elites drop. An elite's relic rarity is rolled on the player's Rewards stream, which
/// every fight's gold, potion and cards are rolled on too (RewardsSet.GenerateRewardsFor), so the relic
/// depends on how many fights were won before it. This replays those draws fight by fight.
///
/// Only the number of draws matters, not what they give. Treasure chests are replayed too, because their gold
/// is on the same stream. Anything else that draws from it on the way (a few events, card rerolls) isn't
/// known here and shifts the result.
/// </summary>
public class EliteRelicSimulator
{
    // PotionRewardOdds
    private const float StartingPotionOdds = 0.4f;
    private const float PotionOddsStep = 0.1f;
    private const float ElitePotionBonus = 0.25f * 0.5f;

    private const int GoldDraws = 1;
    /// <summary>Rarity, then which potion.</summary>
    private const int PotionDraws = 2;
    /// <summary>Rarity, which card, then the upgrade roll.</summary>
    private const int DrawsPerCard = 3;
    private const int CardRewardDraws = 3 * DrawsPerCard;

    private readonly ulong _seed;
    private readonly Rng _rewardsRng;
    private readonly Dictionary<RelicRarity, List<RelicOptions>> _pools = new();
    private readonly Dictionary<RelicRarity, List<RelicOptions>> _chestPools = new();
    private Rng? _chestRng;
    private readonly HashSet<RelicOptions> _obtained = [];
    private float _potionOdds = StartingPotionOdds;
    private int _fightsWithLastingCandy;
    private bool _nextChestIsEmpty;

    /// <param name="seed">The hashed run seed.</param>
    /// <param name="neowRelics">
    /// What the player picked up at Neow, in order. Some of these draw from the Rewards stream or take
    /// relics out of the pools before the first fight.
    /// </param>
    public EliteRelicSimulator(ulong seed, IEnumerable<NeowOptions> neowRelics)
    {
        _seed = seed;
        _rewardsRng = RngHelper.GetPlayerRngType(seed, PlayerRngType.Rewards);

        foreach (var relic in neowRelics)
        {
            PickUpNeowRelic(relic);
        }
    }

    /// <summary>Wins this many normal (or boss) fights, then an elite, and returns the elite's relic.</summary>
    /// <param name="fightsBefore">Fights since the previous elite.</param>
    /// <param name="chestAfter">How many of those fights come before a treasure chest, or null for no chest.</param>
    public RelicOptions NextEliteRelic(int fightsBefore, int? chestAfter = null)
    {
        for (var i = 0; i < fightsBefore; i++)
        {
            if (chestAfter == i)
            {
                OpenChest();
            }

            RollCombatRewards(isElite: false);
            if (_obtained.Contains(RelicOptions.PrayerWheel))
            {
                _rewardsRng.FastForwardCounter(CardRewardDraws);
            }
        }

        if (chestAfter == fightsBefore)
        {
            OpenChest();
        }

        RollCombatRewards(isElite: true);
        // The relic is rolled after the cards, and White Star's extra cards after the relic.
        var hadWhiteStar = _obtained.Contains(RelicOptions.WhiteStar);
        var relic = PullRelic();
        if (hadWhiteStar)
        {
            _rewardsRng.FastForwardCounter(CardRewardDraws);
        }

        return relic;
    }

    /// <summary>
    /// Opens a treasure chest and takes its relic. The relic is rolled on its own stream and pulled from the
    /// shared pools (TreasureRoomRelicSynchronizer), but taking it removes it from the elites' pools too.
    /// </summary>
    public RelicOptions? OpenChest()
    {
        if (_nextChestIsEmpty)
        {
            _nextChestIsEmpty = false;
            return null;
        }

        _chestRng ??= RngHelper.GetRunRngType(_seed, RunRngType.TreasureRoomRelics);
        var relic = PullFront(_chestPools, RelicRewardSimulator.RollRarity(_chestRng), RelicRewardSimulator.BuildChestPool);
        _rewardsRng.FastForwardCounter(GoldDraws);
        return relic;
    }

    private void RollCombatRewards(bool isElite)
    {
        var draws = GoldDraws + CardRewardDraws;

        if (RollForPotion(isElite))
        {
            draws += PotionDraws;
        }

        // Lasting Candy adds a card to every second fight's card reward.
        if (_obtained.Contains(RelicOptions.LastingCandy) && _fightsWithLastingCandy++ % 2 == 1)
        {
            draws += DrawsPerCard;
        }

        _rewardsRng.FastForwardCounter(draws);
    }

    // Logic in PotionRewardOdds.Roll
    private bool RollForPotion(bool isElite)
    {
        if (_obtained.Contains(RelicOptions.WhiteBeastStatue))
        {
            return true; // forced, without rolling
        }

        var odds = _potionOdds + (isElite ? ElitePotionBonus : 0f);
        if (_rewardsRng.NextFloat() < odds)
        {
            _potionOdds -= PotionOddsStep;
            return true;
        }

        _potionOdds += PotionOddsStep;
        return false;
    }

    private RelicOptions PullRelic() =>
        PullFront(_pools, RelicRewardSimulator.RollRarity(_rewardsRng), RelicRewardSimulator.BuildFrontPullPool);

    /// <summary>Takes the first relic the player doesn't have yet. An obtained relic leaves both sets of pools.</summary>
    private RelicOptions PullFront(
        Dictionary<RelicRarity, List<RelicOptions>> pools,
        RelicRarity rarity,
        Func<ulong, RelicRarity, List<RelicOptions>> build)
    {
        if (!pools.TryGetValue(rarity, out var pool))
        {
            pool = build(_seed, rarity);
            pools[rarity] = pool;
        }

        var relic = pool.First(relic => !_obtained.Contains(relic));
        _obtained.Add(relic);
        return relic;
    }

    private void PickUpNeowRelic(NeowOptions relic)
    {
        switch (relic)
        {
            case NeowOptions.SmallCapsule:
                PullRelic();
                break;
            case NeowOptions.LargeCapsule:
                PullRelic();
                PullRelic();
                break;
            case NeowOptions.ArcaneScroll:
                _rewardsRng.FastForwardCounter(1);
                break;
            case NeowOptions.HeftyTablet:
                _rewardsRng.FastForwardCounter(3); // uniform rarity and no upgrade roll: one draw a card
                break;
            case NeowOptions.LeadPaperweight:
                _rewardsRng.FastForwardCounter(2 * DrawsPerCard);
                break;
            case NeowOptions.LostCoffer:
                _rewardsRng.FastForwardCounter(CardRewardDraws + PotionDraws);
                break;
            case NeowOptions.Kaleidoscope:
                _rewardsRng.FastForwardCounter(2 * CardRewardDraws);
                break;
            case NeowOptions.SilverCrucible:
                _nextChestIsEmpty = true;
                break;
            case NeowOptions.ScrollBoxes:
                RollScrollBoxes();
                break;
        }
    }

    // Logic in ScrollBoxes.GenerateRandomBundles
    private void RollScrollBoxes()
    {
        for (var bundle = 0; bundle < 2; bundle++)
        {
            // Defect rolls a 1% chance of a bundle of three Claws first
            if (FilterTheSpire2Config.Character == CharacterOptions.Defect && _rewardsRng.NextInt(100) < 1)
            {
                continue;
            }

            _rewardsRng.FastForwardCounter(3);
        }
    }
}
