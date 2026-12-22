using System.Collections.Immutable;
using FilterTheSpire2.Code.Ancients.Config;

namespace FilterTheSpire2.Code.Ancients.Filtering;

/// <summary>
/// Builds the pool variants an ancient filter must check: one per condition scenario
/// (see <see cref="AncientConditionSettings.Scenarios"/>), with duplicates dropped.
///
/// Why only the wanted relic's pool matters: each pool costs the ancient's stream exactly one draw
/// however long it is (<c>NextItem</c> is one <c>NextInt</c>; <c>UnstableShuffle</c> seeds its own
/// stream from one <c>NextUnsignedLong</c>), so a conditional relic in one pool never moves the draws
/// for another. Two variants whose wanted pool is the same give the same answer.
/// </summary>
internal static class OptionVariants
{
    /// <summary>Variants of an ancient with several pools, each picked from separately.</summary>
    public static IReadOnlyList<ImmutableArray<ImmutableArray<T>>> ForPools<T>(
        AncientConditionSettings settings,
        IReadOnlyList<AncientCondition> conditions,
        AncientCondition? ownCondition,
        Func<ConditionScenario, ImmutableArray<ImmutableArray<T>>> build,
        T wanted) where T : Enum
    {
        var seen = new HashSet<string>();
        var variants = new List<ImmutableArray<ImmutableArray<T>>>();

        foreach (var scenario in settings.Scenarios(conditions, ownCondition))
        {
            var pools = build(scenario);
            var holding = pools.FirstOrDefault(p => p.Contains(wanted));
            var key = holding.IsDefault ? "-" : $"{pools.IndexOf(holding)}:{string.Join(",", holding)}";
            if (seen.Add(key))
            {
                variants.Add(pools);
            }
        }

        return variants;
    }

    /// <summary>Variants of an ancient with a single shuffled pool.</summary>
    public static IReadOnlyList<ImmutableArray<T>> ForSinglePool<T>(
        AncientConditionSettings settings,
        AncientCondition condition,
        T conditionalOption,
        ImmutableArray<T> withoutConditional,
        T wanted) where T : Enum
    {
        AncientCondition? own = wanted.Equals(conditionalOption) ? condition : null;

        return settings.Scenarios([condition], own)
            .Select(s => s.IsMet(condition) ? withoutConditional.Add(conditionalOption) : withoutConditional)
            .ToList();
    }
}
