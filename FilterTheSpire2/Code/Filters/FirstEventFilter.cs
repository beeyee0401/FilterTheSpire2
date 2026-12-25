using FilterTheSpire2.Code.Acts;
using FilterTheSpire2.Code.Events;
using FilterTheSpire2.Code.Helpers;
using FilterTheSpire2.Code.SeedSearcher;
using MegaCrit.Sts2.Core.Entities.Rngs;

namespace FilterTheSpire2.Code.Filters;

/// <param name="eventOption">The event to match.</param>
/// <param name="actNum">The act to check (1-3).</param>
/// <param name="index">Which of the act's events it has to be, counting from 0 (0 is the first one met).</param>
public class FirstEventFilter(EventOptions eventOption, int actNum, int index = 0) : IFilter
{
    public EventOptions EventOption => eventOption;

    public int ActNum => actNum;

    /// <summary>Which of the act's events it has to be, counting from 0.</summary>
    public int Index => index;

    public bool IsSeedValid(SeedSearchRequest request, string seed)
    {
        // We can only deterministically check if the first event in Act 1 is an actual event
        // (vs combat, shop, or treasure room). Acts 2 and 3 use the same RNG counter so we can't determine it.
        // Later events don't need the check: they are the act's next events, whichever room they turn up in.
        if (actNum == 1 && index == 0)
        {
            var rng = RngHelper.GetRunRngType(seed, RunRngType.UnknownMapPoint);
            if (!EventRollSimulator.RollIsEvent(rng))
            {
                return false;
            }
        }

        var rolledActs = ActGenerator.GetRolledActs(seed, request.AscensionLevel);
        return EventRules.GetNthEvent(rolledActs[actNum - 1].RolledEvents, actNum, index) == eventOption;
    }
}