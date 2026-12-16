using FilterTheSpire2.Code.Helpers;
using MegaCrit.Sts2.Core.Entities.Rngs;
using MegaCrit.Sts2.Core.Random;

namespace FilterTheSpire2.Code.Filters.PotionFilters;

public abstract class PotionSource(int priorConsumptionSteps)
{
    public abstract int Count { get; }

    protected abstract Rng GetBaseRng(ulong seed);

    /// <summary>The player stream <see cref="GetBaseRng"/> opens.</summary>
    public abstract PlayerRngType StreamType { get; }

    /// <summary>Draws on <see cref="StreamType"/> before the first potion.</summary>
    public int PriorSteps => priorConsumptionSteps;

    public Rng GetRng(ulong seed)
    {
        var rng = GetBaseRng(seed);
        if (priorConsumptionSteps > 0)
        {
            rng.FastForwardCounter(priorConsumptionSteps);
        }
        return rng;
    }
}