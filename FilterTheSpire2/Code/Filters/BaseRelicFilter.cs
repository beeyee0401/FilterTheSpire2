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
///
/// A relic taken from one bag is removed from the other (RelicFactory, RelicCmd.Obtain). So the Nth relic is the
/// same whichever sources the earlier ones came from when both bags have it in the Nth place, behind the same
/// N-1 relics in any order: once those are taken, it is at the front of both.
///
/// Character relics are never in chests, so they're only checked against the player's bag. Chests can't push one
/// back; they can only bring it forward, by giving away a relic that was ahead of it.
/// </summary>
/// <param name="relicOption">The relic to look for.</param>
/// <param name="index">Which relic of this rarity it has to be, counting from 0 (0 is the first one found).</param>
/// <param name="earlierCharacterRelics">
/// The character relics wanted in earlier places of this rarity. Chests don't have them, so a relic behind them is
/// that much closer to the front of the shared bag.
/// </param>
public abstract class BaseRelicFilter(
    RelicOptions relicOption,
    int index = 0,
    IReadOnlyCollection<RelicOptions>? earlierCharacterRelics = null) : IFilter
{
    public RelicOptions RelicOption => relicOption;

    /// <summary>Which relic of this rarity it has to be, counting from 0.</summary>
    public int Index => index;

    /// <summary>Which relic it has to be in the shared bag, counting from 0, or null if chests don't matter for it.</summary>
    public int? SharedIndex => SharedRelicCounter == null || RelicRules.IsCharacterRelic(relicOption)
        ? null
        : index - _earlierCharacterRelics.Count;

    private readonly IReadOnlyCollection<RelicOptions> _earlierCharacterRelics = earlierCharacterRelics ?? [];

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
            return ShuffledPool(seed, RelicCounter, RelicRules.GetRelicPool(RelicRarity))[^(index + 1)] == relicOption;
        }

        if (SharedIndex is not { } sharedIndex)
        {
            return ShuffledPool(seed, RelicCounter, RelicRules.GetRelicPool(RelicRarity))[index] == relicOption;
        }

        // The shared bag is cheaper (no character relics) and doesn't depend on the character, so check it first.
        var sharedBag = ShuffledPool(seed, sharedCounter, RelicRules.GetSharedRelicPool(RelicRarity));
        if (sharedBag[sharedIndex] != relicOption)
        {
            return false;
        }

        var playerBag = ShuffledPool(seed, RelicCounter, RelicRules.GetRelicPool(RelicRarity));
        return playerBag[index] == relicOption &&
               playerBag.Take(index).All(relic =>
                   _earlierCharacterRelics.Contains(relic) || sharedBag.IndexOf(relic, 0, sharedIndex) >= 0);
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
