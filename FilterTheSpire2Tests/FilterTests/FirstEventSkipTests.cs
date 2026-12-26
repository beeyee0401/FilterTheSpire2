using FilterTheSpire2.Code.Acts;
using FilterTheSpire2.Code.Events;
using FilterTheSpire2.Code.Filters;
using FilterTheSpire2.Code.Helpers;
using MegaCrit.Sts2.Core.Entities.Ascension;

namespace FilterTheSpire2Tests.FilterTests;

/// <summary>
/// The game skips events in an act's shuffled list that aren't allowed there. The rules come from each
/// event's IsAllowed in the game's code (v0.115.0). The seeds were found with a port of the mod's own act
/// generation and have not been checked in the game.
/// </summary>
[TestClass]
public class FirstEventSkipTests
{
    [TestMethod]
    [DataRow("DLLWECXTQCR6", 1, EventOptions.DollRoom, EventOptions.DrowningBeacon)] // Doll Room is act 2 only
    [DataRow("ZAK7P9WJMJYR", 2, EventOptions.TheLegendsWereTrue, EventOptions.LostWisp)] // The Legends Were True is act 1 only
    [DataRow("MBZ2255GNSJV", 3, EventOptions.MuseumOfTorture, EventOptions.Reflections)] // Museum of Torture is act 2 only
    [DataRow("DK9P6SNSLN6N", 2, EventOptions.WarHistorianRepy, EventOptions.Bugslayer)] // Never comes from the list
    [DataRow("BSVHCLXWZ1FQ", 3, EventOptions.ShrineOfTheWarlord, EventOptions.HungryForMushrooms)] // Act 3's Ancient is Tanx
    [DataRow("AFPKVZCMH1SH", 3, EventOptions.ThermaeNonupeipe, EventOptions.Trial)] // Act 3's Ancient is Nonupeipe
    public void WhenListedEventCannotAppear_MatchesTheNextOneInstead(
        string seed,
        int actNum,
        EventOptions skippedEvent,
        EventOptions firstEvent)
    {
        var request = FilterTestHelpers.Request();

        Assert.IsFalse(new FirstEventFilter(skippedEvent, actNum).IsSeedValid(request, seed), $"{skippedEvent} is skipped");
        Assert.IsTrue(new FirstEventFilter(firstEvent, actNum).IsSeedValid(request, seed), $"{firstEvent} comes next");
    }

    [TestMethod]
    public void FirstEventIsAlwaysOneTheSettingsOffer()
    {
        for (var candidate = 0UL; candidate < 2000; candidate++)
        {
            var seed = RngHelper.GetRandomSeed(candidate);
            var locations = RngHelper.GetRandomActs(seed);
            var acts = ActGenerator.GetRolledActs(seed, AscensionLevel.None);

            for (var actNum = 1; actNum <= 3; actNum++)
            {
                var firstEvent = acts[actNum - 1].RolledFirstEvent!.Value;

                Assert.IsTrue(
                    EventRules.GetValidEvents(actNum, locations[actNum - 1]).Contains(firstEvent),
                    $"{firstEvent} in act {actNum}, seed {seed}");
            }
        }
    }
}
