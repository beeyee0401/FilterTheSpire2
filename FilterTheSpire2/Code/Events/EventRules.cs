using System.Collections.Immutable;
using FilterTheSpire2.Code.Acts;

namespace FilterTheSpire2.Code.Events;

public static class EventRules
{
    // Order matches ModelDb.AllSharedEvents. WarHistorianRepy is shuffled with the rest, but its IsAllowed
    // always returns false, so the game skips over it (see GetNthEvent). It only appears via the Lantern Key
    // quest card override.
    public static readonly ImmutableArray<EventOptions> SharedEvents =
    [
        EventOptions.BrainLeech,
        EventOptions.CrystalSphere,
        EventOptions.DollRoom,
        EventOptions.FakeMerchant,
        EventOptions.MuseumOfTorture,
        EventOptions.PotionCourier,
        EventOptions.RanwidTheElder,
        EventOptions.RelicTrader,
        EventOptions.RoomFullOfCheese,
        EventOptions.SelfHelpBook,
        EventOptions.SlipperyBridge,
        EventOptions.StoneOfAllTime,
        EventOptions.Symbiote,
        EventOptions.TeaMaster,
        EventOptions.TheFutureOfPotions,
        EventOptions.TheLegendsWereTrue,
        EventOptions.ThisOrThat,
        EventOptions.WarHistorianRepy,
        EventOptions.WelcomeToWongos,
    ];

    /// <summary>
    /// Act-index (0-based) restrictions per shared event, taken directly from each EventModel's
    /// IsAllowed override. Gold/HP/potion-count/deck-size conditions are intentionally not modeled —
    /// only act gating. Events absent from this dictionary have no act restriction.
    /// </summary>
    private static readonly Dictionary<EventOptions, HashSet<int>> ActIndexRestrictions = new()
    {
        // Events and their allowed acts (zero-indexed obviously)
        { EventOptions.BrainLeech, [0, 1] },       
        { EventOptions.CrystalSphere, [1, 2] },    
        { EventOptions.DollRoom, [1] },            
        { EventOptions.FakeMerchant, [1, 2] },     
        { EventOptions.MuseumOfTorture, [1] },
        { EventOptions.PotionCourier, [1, 2] },    
        { EventOptions.RanwidTheElder, [1, 2] },   
        { EventOptions.RelicTrader, [1, 2] },      
        { EventOptions.RoomFullOfCheese, [0, 1] }, 
        { EventOptions.StoneOfAllTime, [1] },      
        { EventOptions.Symbiote, [1, 2] },         
        { EventOptions.TeaMaster, [0, 1] },        
        { EventOptions.TheLegendsWereTrue, [0] },  
        { EventOptions.WelcomeToWongos, [1] },     
        // SelfHelpBook, ThisOrThat, TheFutureOfPotions: no act gate to model (only non-act conditions,
        // or IsAllowed not yet provided) — treated as unrestricted until confirmed otherwise.
    };

    public static bool IsAllowedForActIndex(EventOptions option, int actIndex)
    {
        return !ActIndexRestrictions.TryGetValue(option, out var allowed) || allowed.Contains(actIndex);
    }

    /// <summary>
    /// The act's Nth event, the way the game walks its shuffled list (RoomSet.EnsureNextEventIsValid): entry 0 is
    /// used up by the act's Ancient, and events that can't appear in this act are skipped.
    /// Requirements the player controls (gold, potions, HP...) are assumed to be met, and in acts 2 and 3 so is not
    /// having already met a shared event in an earlier act.
    /// </summary>
    /// <param name="shuffledEvents">The act's <see cref="ActDefinition.RolledEvents"/>.</param>
    /// <param name="actNum">The act (1-3).</param>
    /// <param name="index">Which event, counting from 0.</param>
    public static EventOptions? GetNthEvent(IReadOnlyList<EventOptions> shuffledEvents, int actNum, int index)
    {
        var remaining = index;

        for (var i = 1; i < shuffledEvents.Count; i++)
        {
            var option = shuffledEvents[i];
            if (option == EventOptions.WarHistorianRepy || !IsAllowedForActIndex(option, actNum - 1))
            {
                continue;
            }

            if (remaining-- == 0)
            {
                return option;
            }
        }

        return null;
    }

    private static ImmutableArray<EventOptions> GetOwnEventsForLocation(ActLocations location) => location switch
    {
        ActLocations.Overgrowth => ActDefinition.Overgrowth.ActEvents,
        ActLocations.Underdocks => ActDefinition.Underdocks.ActEvents,
        ActLocations.Hive => ActDefinition.Hive.ActEvents,
        ActLocations.Glory => ActDefinition.Glory.ActEvents,
        _ => ImmutableArray<EventOptions>.Empty
    };

    /// <summary>
    /// Events valid to filter on for an act given its currently configured location — mirrors
    /// BossRules.GetValidBosses. Includes the act-gated shared pool, and (Act 3 only) the
    /// WarHistorianRepy override option, which is never part of the natural shuffle but is always
    /// the first event of Act 3 if the player holds the Lantern Key quest card.
    /// </summary>
    public static IEnumerable<EventOptions> GetValidEvents(int actNum, ActLocations selectedLocation)
    {
        var actIndex = actNum - 1;

        var ownEvents = selectedLocation == ActLocations.Any
            ? ActLocationRules.ActsByIndex[actIndex].SelectMany(a => GetOwnEventsForLocation(a)).Distinct()
            : GetOwnEventsForLocation(selectedLocation);

        var sharedForAct = SharedEvents
            .Where(e => e != EventOptions.WarHistorianRepy && IsAllowedForActIndex(e, actIndex));

        var result = ownEvents.Concat(sharedForAct);

        return result;
    }
}