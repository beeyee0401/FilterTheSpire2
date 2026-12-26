using FilterTheSpire2.Code.Ancients.Config;
using FilterTheSpire2.Code.Helpers;
using FilterTheSpire2.Code.Relics;
using FilterTheSpire2.Code.SeedSearcher;

namespace FilterTheSpire2.Code.Filters;

/// <param name="Relic">The relic this elite has to drop, or Any.</param>
/// <param name="FightsBefore">Normal fights won since the previous elite (or since the start of the run).</param>
/// <param name="ChestBefore">A treasure chest is opened somewhere among those fights.</param>
public readonly record struct EliteRelicSlot(RelicOptions Relic, int FightsBefore, bool ChestBefore = false);

/// <summary>
/// The first elites drop these relics, in this order. See <see cref="EliteRelicSimulator"/> for why the
/// number of fights before each elite has to be known.
///
/// Where a chest comes among the fights matters too, but is hard to plan for, so a seed has to give the
/// relics wherever it comes.
/// </summary>
public class EliteRelicFilter(
    IReadOnlyList<EliteRelicSlot> elites,
    IReadOnlyList<NeowOptions> neowRelics) : IFilter
{
    public IReadOnlyList<EliteRelicSlot> Elites => elites;

    /// <summary>What is picked up at Neow, in order.</summary>
    public IReadOnlyList<NeowOptions> NeowRelics => neowRelics;

    public bool IsSeedValid(SeedSearchRequest request, string seed)
    {
        return MatchesFromElite(RngHelper.GetSeedHash(seed), 0, new int?[elites.Count]);
    }

    /// <summary>Tries every place for the chests before this elite and later ones.</summary>
    private bool MatchesFromElite(ulong seed, int index, int?[] chestsAfter)
    {
        if (index == elites.Count)
        {
            return Matches(seed, chestsAfter);
        }

        if (!elites[index].ChestBefore)
        {
            chestsAfter[index] = null;
            return MatchesFromElite(seed, index + 1, chestsAfter);
        }

        for (var fights = 0; fights <= elites[index].FightsBefore; fights++)
        {
            chestsAfter[index] = fights;
            if (!MatchesFromElite(seed, index + 1, chestsAfter))
            {
                return false;
            }
        }

        return true;
    }

    private bool Matches(ulong seed, int?[] chestsAfter)
    {
        var simulator = new EliteRelicSimulator(seed, neowRelics);

        for (var i = 0; i < elites.Count; i++)
        {
            var relic = simulator.NextEliteRelic(elites[i].FightsBefore, chestsAfter[i]);
            if (elites[i].Relic != RelicOptions.Any && elites[i].Relic != relic)
            {
                return false;
            }
        }

        return true;
    }
}
