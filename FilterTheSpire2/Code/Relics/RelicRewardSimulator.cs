using FilterTheSpire2.Code.Helpers;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Entities.Rngs;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.Random;

namespace FilterTheSpire2.Code.Relics;

public static class RelicRewardSimulator
{
    /// <summary>A roll below this is a common relic.</summary>
    public const float CommonBelow = 0.5f;

    /// <summary>Otherwise, a roll below this is an uncommon relic; else rare.</summary>
    public const float UncommonBelow = 0.83f;

    /// <summary>The up-front stream counter each rarity's pool is shuffled at.</summary>
    public static int PoolCounter(RelicRarity rarity) => rarity switch
    {
        RelicRarity.Common => RngHelper.RngCounters.CommonRelicPoolCounter,
        RelicRarity.Uncommon => RngHelper.RngCounters.UncommonRelicPoolCounter,
        RelicRarity.Rare => RngHelper.RngCounters.RareRelicPoolCounter,
        _ => throw new ArgumentOutOfRangeException(nameof(rarity)),
    };

    // Logic in RelicGrabBag.Populate
    public static Dictionary<RelicRarity, List<RelicOptions>> BuildFrontPullPools(ulong seed)
    {
        return new Dictionary<RelicRarity, List<RelicOptions>>
        {
            [RelicRarity.Common] = BuildFrontPullPool(seed, RelicRarity.Common),
            [RelicRarity.Uncommon] = BuildFrontPullPool(seed, RelicRarity.Uncommon),
            [RelicRarity.Rare] = BuildFrontPullPool(seed, RelicRarity.Rare),
        };
    }

    public static List<RelicOptions> BuildFrontPullPool(ulong seed, RelicRarity rarity) =>
        BuildShuffledPool(seed, RelicRules.GetRelicPool(rarity), PoolCounter(rarity));

    /// <summary>The pool treasure chests pull from the front of.</summary>
    public static List<RelicOptions> BuildChestPool(ulong seed, RelicRarity rarity) =>
        BuildShuffledPool(seed, RelicRules.GetSharedRelicPool(rarity), rarity switch
        {
            RelicRarity.Common => RngHelper.RngCounters.SharedCommonRelicPoolCounter,
            RelicRarity.Uncommon => RngHelper.RngCounters.SharedUncommonRelicPoolCounter,
            RelicRarity.Rare => RngHelper.RngCounters.SharedRareRelicPoolCounter,
            _ => throw new ArgumentOutOfRangeException(nameof(rarity)),
        });

    public static RelicOptions PullNextRolledRelic(
        Rng rewardsRng,
        Dictionary<RelicRarity, List<RelicOptions>> relicPools)
    {
        var rarity = RollRarity(rewardsRng);
        var pool = relicPools[rarity];

        var relic = pool[0];

        foreach (var relicPool in relicPools.Values)
        {
            relicPool.Remove(relic);
        }

        return relic;
    }

    public static RelicRarity RollRarity(Rng rng)
    {
        var roll = rng.NextFloat();

        return roll < CommonBelow
            ? RelicRarity.Common
            : roll < UncommonBelow
                ? RelicRarity.Uncommon
                : RelicRarity.Rare;
    }

    private static List<RelicOptions> BuildShuffledPool(
        ulong seed,
        IEnumerable<RelicOptions> relics,
        int counter)
    {
        var upfrontRng = RngHelper.GetRunRngType(seed, RunRngType.UpFront);
        upfrontRng.FastForwardCounter(counter);
        var pool = relics.ToList();
        pool.UnstableShuffle(upfrontRng);
        return pool;
    }
}