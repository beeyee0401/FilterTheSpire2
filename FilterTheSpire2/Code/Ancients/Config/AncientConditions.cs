using System.Collections.Immutable;

namespace FilterTheSpire2.Code.Ancients.Config;

/// <summary>
/// What the player expects about one of the mid-run conditions that decide whether an ancient
/// adds a relic to its pool. Adding (or not adding) the relic changes which OTHER relics the same
/// pool offers, so this matters even when the wanted relic is not the conditional one.
/// </summary>
public enum ConditionAssumption
{
    /// <summary>The condition will hold (the mod's long-standing assumption).</summary>
    AssumeMet,

    /// <summary>The condition will not hold.</summary>
    NotMet,

    /// <summary>Unknown: only accept seeds that offer the wanted relic either way.</summary>
    Either
}

/// <summary>
/// The conditions, as the game checks them in each ancient's <c>GenerateInitialOptions</c>.
/// </summary>
public enum AncientCondition
{
    /// <summary>Nonupeipe adds Beautiful Bracelet: at least 4 cards in the deck can take Swift.</summary>
    BeautifulBracelet,

    /// <summary>Tanx adds Tri-Boomerang: at least 3 cards in the deck can take Instinct (attacks).</summary>
    TriBoomerang,

    /// <summary>Pael adds Pael's Claw to pool 2: at least 3 cards can take Goopy (Defends).</summary>
    PaelsClaw,

    /// <summary>Pael adds Pael's Tooth to pool 2: at least 5 removable cards in the deck.</summary>
    PaelsTooth,

    /// <summary>Pael adds Pael's Legion to pool 3: the player has no event pet.</summary>
    PaelsLegion,

    /// <summary>Tezcatara adds Nutritious Soup to pool 1: a basic Strike is in the deck.</summary>
    NutritiousSoup,

    /// <summary>Orobas offers Touch of Orobas in pool 3: the player still has their starter relic.</summary>
    TouchOfOrobas,

    /// <summary>Orobas offers Archaic Tooth in pool 3: the character's "transcendence" starter card is in the deck.</summary>
    ArchaicTooth
}

/// <summary>
/// The assumption for every <see cref="AncientCondition"/>. Turns them into the concrete
/// scenarios (which conditions hold) an ancient filter has to check: a seed passes only if the
/// wanted relic is offered in every scenario.
/// </summary>
public sealed class AncientConditionSettings
{
    private readonly ImmutableDictionary<AncientCondition, ConditionAssumption> _assumptions;

    /// <summary>Every condition assumed met: the behaviour before these settings existed.</summary>
    public static AncientConditionSettings Default { get; } = new(ImmutableDictionary<AncientCondition, ConditionAssumption>.Empty);

    public AncientConditionSettings(IReadOnlyDictionary<AncientCondition, ConditionAssumption> assumptions)
    {
        _assumptions = assumptions.ToImmutableDictionary();
    }

    public ConditionAssumption Get(AncientCondition condition) =>
        _assumptions.TryGetValue(condition, out var a) ? a : ConditionAssumption.AssumeMet;

    public AncientConditionSettings With(AncientCondition condition, ConditionAssumption assumption) =>
        new(_assumptions.SetItem(condition, assumption));

    /// <summary>
    /// Every combination of the given conditions the search must hold up under: one value for a
    /// condition assumed met or not met, both for "either". The first scenario is always the one
    /// closest to "everything met".
    ///
    /// <paramref name="ownCondition"/> is the condition that adds the wanted relic itself, if any:
    /// wanting that relic means planning to meet it, so it is always treated as met.
    /// </summary>
    public IReadOnlyList<ConditionScenario> Scenarios(
        IReadOnlyList<AncientCondition> conditions,
        AncientCondition? ownCondition = null)
    {
        var scenarios = new List<ConditionScenario> { ConditionScenario.None };

        foreach (var condition in conditions)
        {
            var assumption = condition == ownCondition ? ConditionAssumption.AssumeMet : Get(condition);
            var next = new List<ConditionScenario>();

            foreach (var s in scenarios)
            {
                if (assumption != ConditionAssumption.NotMet) next.Add(s.WithMet(condition));
                if (assumption != ConditionAssumption.AssumeMet) next.Add(s);
            }

            scenarios = next;
        }

        return scenarios;
    }
}

/// <summary>Which conditions hold in one scenario.</summary>
public readonly record struct ConditionScenario(int MetMask)
{
    public static ConditionScenario None => new(0);

    public bool IsMet(AncientCondition condition) => (MetMask & (1 << (int)condition)) != 0;

    public ConditionScenario WithMet(AncientCondition condition) => new(MetMask | (1 << (int)condition));
}
