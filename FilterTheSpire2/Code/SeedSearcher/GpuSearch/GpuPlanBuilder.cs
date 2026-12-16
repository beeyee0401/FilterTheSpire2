using FilterTheSpire2.Code.Acts;
using FilterTheSpire2.Code.Config;
using FilterTheSpire2.Code.Events;
using FilterTheSpire2.Gpu;
using MegaCrit.Sts2.Core.Helpers;

namespace FilterTheSpire2.Code.SeedSearcher.GpuSearch;

/// <summary>
/// Turns the user's config into a <see cref="GpuFilterPlan"/>. This is the only place that knows
/// both the game's rules and the GPU's plain-number representation of them.
///
/// Every stage here may only narrow: when in doubt it must accept a seed, because the CPU filter
/// chain re-checks everything the GPU lets through, but nothing re-checks what the GPU rejects.
/// </summary>
internal static class GpuPlanBuilder
{
    /// <summary>
    /// The game's hash of the act-selection stream name, i.e. what <c>new Rng(seed, "act_selection")</c>
    /// adds to the seed. Computed with the game's own hash function so it follows game patches; the
    /// self-test catches it if the formula itself ever changes.
    /// </summary>
    public static ulong ActSelectionNameHash { get; } = StringHelper.GetDeterministicHashCode("act_selection");

    public static GpuFilterPlan Build()
    {
        var plan = new GpuFilterPlan
        {
            ActSelectionNameHash = ActSelectionNameHash,
        };

        AddAct1Stage(ref plan);

        return plan;
    }

    /// <summary>
    /// Act 1 is the only act with a choice (Overgrowth or Underdocks), rolled by the first draw of
    /// the act-selection stream. Three filters constrain it: the Act 1 location itself, and an Act 1
    /// boss or first event that only one of the two locations can produce.
    /// </summary>
    private static void AddAct1Stage(ref GpuFilterPlan plan)
    {
        var candidates = ActLocationRules.ActsByIndex[0];
        var mask = 0;

        for (var i = 0; i < candidates.Length; i++)
        {
            if (Act1CandidateCanMatch(candidates[i]))
            {
                mask |= 1 << i;
            }
        }

        var allAccepted = (1 << candidates.Length) - 1;
        if (mask == allAccepted)
        {
            return; // nothing to narrow
        }

        plan.Act1Active = 1;
        plan.Act1CandidateCount = candidates.Length;
        plan.Act1AcceptMask = mask;
    }

    private static bool Act1CandidateCanMatch(ActLocations location)
    {
        if (FilterTheSpire2Config.Act1Location != ActLocations.Any &&
            FilterTheSpire2Config.Act1Location != location)
        {
            return false;
        }

        var definition = GetDefinition(location);
        if (definition == null)
        {
            return true; // unknown location: don't guess, let the CPU decide
        }

        if (FilterTheSpire2Config.Act1Boss != BossOptions.Any &&
            !definition.Bosses.Contains(FilterTheSpire2Config.Act1Boss))
        {
            return false;
        }

        var wantedEvent = FilterTheSpire2Config.Act1FirstEvent;
        if (wantedEvent != EventOptions.Any &&
            !definition.ActEvents.Contains(wantedEvent) &&
            !EventRules.SharedEvents.Contains(wantedEvent))
        {
            return false;
        }

        return true;
    }

    private static ActDefinition? GetDefinition(ActLocations location) => location switch
    {
        ActLocations.Overgrowth => ActDefinition.Overgrowth,
        ActLocations.Underdocks => ActDefinition.Underdocks,
        ActLocations.Hive => ActDefinition.Hive,
        ActLocations.Glory => ActDefinition.Glory,
        _ => null
    };
}
