using FilterTheSpire2.Code.Helpers;
using FilterTheSpire2.Code.Relics;
using FilterTheSpire2.Code.SeedSearcher;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Entities.Rngs;
using MegaCrit.Sts2.Core.Extensions;

namespace FilterTheSpire2.Code.Filters;

/// <summary>
/// The game keeps two separately shuffled relic bags (RunManager.InitializeNewRun):
/// elites, events and most other rewards pull from the front of the player's bag (shared + character relics),
/// while treasure chests pull from the front of the shared bag (TreasureRoomRelicSynchronizer), which has no
/// character relics. For the first relic of a rarity to be the same whichever source the player finds first,
/// it has to be at the front of both bags.
/// </summary>
public abstract class BaseRelicFilter(RelicOptions relicOption) : IFilter
{
    /// <summary>The relic that has to come first (or, for shop relics, last).</summary>
    public RelicOptions RelicOption => relicOption;

    public abstract RelicRarity RelicRarity { get; }

    /// <summary>Up-front RNG counter the player's grab bag shuffles this rarity at.</summary>
    public abstract int RelicCounter { get; }

    /// <summary>
    /// Up-front RNG counter the shared grab bag (treasure chests) shuffles this rarity at,
    /// or null if chests never offer this rarity.
    /// </summary>
    public abstract int? SharedRelicCounter { get; }

    public bool IsSeedValid(SeedSearchRequest request, string seed)
    {
        // Shop relics pull from the end of the player's list, and chests never roll shop rarity.
        if (SharedRelicCounter is not { } sharedCounter)
        {
            return ShuffledPool(seed, RelicCounter, RelicRules.GetRelicPool(RelicRarity)).Last() == relicOption;
        }

        // The shared bag is cheaper (no character relics) and doesn't depend on the character, so check it first.
        return ShuffledPool(seed, sharedCounter, RelicRules.GetSharedRelicPool(RelicRarity)).First() == relicOption &&
               ShuffledPool(seed, RelicCounter, RelicRules.GetRelicPool(RelicRarity)).First() == relicOption;
    }

    private static List<RelicOptions> ShuffledPool(string seed, int counter, IEnumerable<RelicOptions> pool)
    {
        var upfrontRng = RngHelper.GetRunRngType(seed, RunRngType.UpFront);
        upfrontRng.FastForwardCounter(counter);

        var list = pool.ToList();
        list.UnstableShuffle(upfrontRng);
        return list;
    }
}
