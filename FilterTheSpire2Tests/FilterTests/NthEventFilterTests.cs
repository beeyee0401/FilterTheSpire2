using FilterTheSpire2.Code.Acts;
using FilterTheSpire2.Code.Config;
using FilterTheSpire2.Code.Events;
using FilterTheSpire2.Code.Filters;
using FilterTheSpire2.Code.Helpers;
using MegaCrit.Sts2.Core.Entities.Ascension;

namespace FilterTheSpire2Tests.FilterTests;

/// <summary>The second and third event of an act.</summary>
[TestClass]
[DoNotParallelize]
public class NthEventFilterTests
{
    [TestCleanup]
    public void Cleanup() => FilterTestHelpers.ResetConfig();

    [TestMethod]
    public void GetNthEvent_SkipsTheAncientsEntryAndEventsTheActCannotHave()
    {
        EventOptions[] shuffled =
        [
            EventOptions.ByrdonisNest, // used up by the act's Ancient
            EventOptions.WarHistorianRepy, // never allowed
            EventOptions.SelfHelpBook,
            EventOptions.DollRoom, // act 2 only
            EventOptions.TeaMaster, // acts 1 and 2
            EventOptions.ThisOrThat,
        ];

        AssertOrder(1, EventOptions.SelfHelpBook, EventOptions.TeaMaster, EventOptions.ThisOrThat, null);
        AssertOrder(2, EventOptions.SelfHelpBook, EventOptions.DollRoom, EventOptions.TeaMaster, EventOptions.ThisOrThat);
        AssertOrder(3, EventOptions.SelfHelpBook, EventOptions.ThisOrThat, null);
        return;

        void AssertOrder(int act, params EventOptions?[] expected)
        {
            for (var i = 0; i < expected.Length; i++)
            {
                Assert.AreEqual(expected[i], EventRules.GetNthEvent(shuffled, act, i), $"act {act} event {i + 1}");
            }
        }
    }

    [TestMethod]
    public void EachActHasOneMatchingEventPerPlace()
    {
        var request = FilterTestHelpers.Request();

        foreach (var seed in Enumerable.Range(1, 100).Select(i => RngHelper.GetRandomSeed((ulong)i)))
        {
            for (var act = 1; act <= 3; act++)
            {
                var events = ActGenerator.GetRolledActs(seed, AscensionLevel.None)[act - 1].RolledEvents;

                foreach (var index in new[] { 1, 2 })
                {
                    var matching = Enum.GetValues<EventOptions>()
                        .Where(option => new FirstEventFilter(option, act, index).IsSeedValid(request, seed))
                        .ToList();

                    CollectionAssert.AreEqual(new[] { EventRules.GetNthEvent(events, act, index)!.Value }, matching, seed);
                }
            }
        }
    }

    [TestMethod]
    public void FilterManager_AddsAFilterPerConfiguredEvent()
    {
        FilterTestHelpers.ResetConfig();
        FilterTheSpire2Config.Act1SecondEvent = EventOptions.TeaMaster;
        FilterTheSpire2Config.Act2ThirdEvent = EventOptions.DollRoom;
        FilterTheSpire2Config.Act3FirstEvent = EventOptions.ThisOrThat;

        var filters = FilterManager.CreateFiltersFromSettings()
            .Cast<FirstEventFilter>()
            .Select(f => (f.ActNum, f.Index, f.EventOption))
            .ToList();

        CollectionAssert.AreEquivalent(
            new List<(int, int, EventOptions)>
            {
                (1, 1, EventOptions.TeaMaster),
                (2, 2, EventOptions.DollRoom),
                (3, 0, EventOptions.ThisOrThat),
            },
            filters);
    }
}
