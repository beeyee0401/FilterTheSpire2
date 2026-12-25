using FilterTheSpire2.Code.Acts;
using FilterTheSpire2.Code.Events;
using FilterTheSpire2.Code.Filters;
using MegaCrit.Sts2.Core.Entities.Ascension;

namespace FilterTheSpire2Tests.FilterTests;

/// <summary>
/// UNCONFIRMED EXPECTED VALUES: every seed below was found by searching random seeds with a port of
/// the mod's own act generation, so the expected events pin today's behaviour. They have not been
/// checked in the game, and would not reveal a mistake in the event list, its order, or which entry
/// counts as the first event.
/// </summary>
[TestClass]
public class FirstEventFilterTests
{
    // First "?" room of act 1 is an event. Overgrowth: Unrest Site, Hive: Spirit Grafter, Glory: Reflections.
    private const string SeedOvergrowth = "RSL40TVGCY6Y";

    // First "?" room of act 1 is an event. Underdocks: Drowning Beacon, Hive: Colossal Flower, Glory: Grave of the Forgotten.
    private const string SeedUnderdocks = "JPK0J8Q0DC1Y";

    // First "?" room of act 1 is not an event, but a fight, a treasure room or a shop.
    private const string SeedFirstRoomIsMonster = "1T25ZD5V919R";
    private const string SeedFirstRoomIsTreasure = "GD2S1TKHJ0L6";
    private const string SeedFirstRoomIsShop = "QDN2HXTFUYXP";

    [TestMethod]
    [DataRow(SeedOvergrowth, 1, EventOptions.UnrestSite)]
    [DataRow(SeedOvergrowth, 2, EventOptions.SpiritGrafter)]
    [DataRow(SeedOvergrowth, 3, EventOptions.Reflections)]
    [DataRow(SeedUnderdocks, 1, EventOptions.DrowningBeacon)]
    [DataRow(SeedUnderdocks, 2, EventOptions.ColossalFlower)]
    [DataRow(SeedUnderdocks, 3, EventOptions.GraveOfTheForgotten)]
    public void WhenEventMatchesRoll_ReturnsTrue(string seed, int actNum, EventOptions eventOption)
    {
        var filter = new FirstEventFilter(eventOption, actNum);

        Assert.IsTrue(filter.IsSeedValid(FilterTestHelpers.Request(), seed));
    }

    [TestMethod]
    [DataRow(SeedOvergrowth, 1, EventOptions.UnrestSite)]
    [DataRow(SeedOvergrowth, 2, EventOptions.SpiritGrafter)]
    [DataRow(SeedOvergrowth, 3, EventOptions.Reflections)]
    public void WhenEventIsAnyOtherEvent_ReturnsFalse(string seed, int actNum, EventOptions rolledEvent)
    {
        var request = FilterTestHelpers.Request();

        foreach (var eventOption in Enum.GetValues<EventOptions>().Where(e => e != rolledEvent))
        {
            var filter = new FirstEventFilter(eventOption, actNum);

            Assert.IsFalse(filter.IsSeedValid(request, seed), $"{eventOption} in act {actNum}");
        }
    }

    [TestMethod]
    public void WhenEventIsFirstInAnotherAct_ReturnsFalse()
    {
        var request = FilterTestHelpers.Request();

        Assert.IsFalse(new FirstEventFilter(EventOptions.SpiritGrafter, 1).IsSeedValid(request, SeedOvergrowth));
        Assert.IsFalse(new FirstEventFilter(EventOptions.Reflections, 2).IsSeedValid(request, SeedOvergrowth));
        Assert.IsFalse(new FirstEventFilter(EventOptions.UnrestSite, 3).IsSeedValid(request, SeedOvergrowth));
    }

    [TestMethod]
    [DataRow(SeedFirstRoomIsMonster, EventOptions.PunchOff)]
    [DataRow(SeedFirstRoomIsTreasure, EventOptions.DenseVegetation)]
    [DataRow(SeedFirstRoomIsShop, EventOptions.LuminousChoir)]
    public void Act1_WhenFirstUnknownRoomIsNotAnEvent_ReturnsFalseEvenIfEventMatches(
        string seed,
        EventOptions rolledEvent)
    {
        // The event itself matches, so only the room roll can reject the seed.
        Assert.AreEqual(rolledEvent, ActGenerator.GetRolledActs(seed, AscensionLevel.None)[0].RolledFirstEvent);

        var filter = new FirstEventFilter(rolledEvent, 1);

        Assert.IsFalse(filter.IsSeedValid(FilterTestHelpers.Request(), seed));
    }

    [TestMethod]
    [DataRow(2, EventOptions.Bugslayer)]
    [DataRow(3, EventOptions.Reflections)]
    public void LaterActs_IgnoreWhetherTheFirstUnknownRoomIsAnEvent(int actNum, EventOptions eventOption)
    {
        var filter = new FirstEventFilter(eventOption, actNum);

        Assert.IsTrue(filter.IsSeedValid(FilterTestHelpers.Request(), SeedFirstRoomIsMonster));
    }

    [TestMethod]
    public void Act3_AtDoubleBossAscension_StillMatchesTheSameEvent()
    {
        // The second boss is rolled after every act's events, so it must not change them.
        var filter = new FirstEventFilter(EventOptions.Reflections, 3);

        Assert.IsTrue(filter.IsSeedValid(FilterTestHelpers.Request(AscensionLevel.DoubleBoss), SeedOvergrowth));
    }
}
