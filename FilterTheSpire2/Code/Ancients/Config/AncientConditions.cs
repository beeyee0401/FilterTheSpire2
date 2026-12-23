namespace FilterTheSpire2.Code.Ancients.Config;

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
/// The scenarios (which conditions hold) an ancient filter checks. Whether a condition will hold
/// is up to how the run goes, so every combination is checked and a seed passes only if the wanted
/// relic is offered in all of them.
/// </summary>
public static class ConditionScenarios
{
    /// <summary>
    /// Every combination of <paramref name="conditions"/> being met or not. The first scenario is
    /// always "everything met".
    ///
    /// <paramref name="ownCondition"/> is the condition that adds the wanted relic itself, if any:
    /// wanting that relic means planning to meet it, so it is always treated as met.
    /// </summary>
    public static IReadOnlyList<ConditionScenario> All(
        IReadOnlyList<AncientCondition> conditions,
        AncientCondition? ownCondition = null)
    {
        var scenarios = new List<ConditionScenario> { ConditionScenario.None };

        foreach (var condition in conditions)
        {
            var next = new List<ConditionScenario>();

            foreach (var s in scenarios)
            {
                next.Add(s.WithMet(condition));
                if (condition != ownCondition) next.Add(s);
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
