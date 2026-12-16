using System.Collections.Immutable;
using FilterTheSpire2.Code.Cards;
using FilterTheSpire2.Code.Characters;
using FilterTheSpire2.Code.Config;
using FilterTheSpire2.Code.Filters.RelicOutcomeFilters;
using FilterTheSpire2.Code.Helpers;
using FilterTheSpire2.Code.SeedSearcher;
using MegaCrit.Sts2.Core.Entities.Rngs;
using MegaCrit.Sts2.Core.Random;

namespace FilterTheSpire2.Code.Filters;

public abstract class BaseCardTransformFilter(
    List<CardOptions> cardOptions,
    int transformCount,
    PriorRngConsumption? slot1Consumption = null) : IFilter
{
    /// <summary>The player stream the picks are rolled on.</summary>
    public abstract PlayerRngType StreamType { get; }

    /// <summary>The pool the picks come from (depends on the configured character).</summary>
    public abstract ImmutableArray<CardOptions> GetCardPool();

    /// <summary>How far slot 1's outcome has advanced this filter's stream.</summary>
    protected abstract int GetPriorSteps(PriorRngConsumption consumption);

    public IReadOnlyList<CardOptions> RequestedCards { get; } = cardOptions.Where(c => c != CardOptions.Any).ToList();

    public int TransformCount => transformCount;

    /// <summary>Draws on <see cref="StreamType"/> before the first pick.</summary>
    public int PriorSteps => slot1Consumption == null ? 0 : GetPriorSteps(slot1Consumption);

    private Rng GetTransformRng(ulong seed) => RngHelper.GetPlayerRngType(seed, StreamType);

    public bool IsSeedValid(SeedSearchRequest request, string seed)
    {
        var requestedCards = cardOptions
            .Where(c => c != CardOptions.Any)
            .ToList();
        if (requestedCards.Count == 0 || requestedCards.Count > transformCount)
        {
            return true;
        }

        if (FilterTheSpire2Config.Character == CharacterOptions.Any)
        {
            return true;
        }

        var rng = GetTransformRng(RngHelper.GetSeedHash(seed));

        // Fast-forward past slot 1's consumption if we are slot 2
        if (slot1Consumption != null)
        {
            FastForward(rng, slot1Consumption);
        }

        var cardPool = GetCardPool();
        var remaining = requestedCards
            .GroupBy(c => c)
            .ToDictionary(g => g.Key, g => g.Count());

        for (var i = 0; i < transformCount; i++)
        {
            var rolled = rng.NextItem(cardPool);
            if (!remaining.TryGetValue(rolled, out var count)) continue;
            if (count == 1)
            {
                remaining.Remove(rolled); 
                if (remaining.Count == 0) return true;
            }
            else
            {
                remaining[rolled] = count - 1;
            }
        }

        return remaining.Count == 0;
    }

    private void FastForward(Rng rng, PriorRngConsumption consumption) =>
        rng.FastForwardCounter(GetPriorSteps(consumption));
}