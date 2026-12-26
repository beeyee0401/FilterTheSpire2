using FilterTheSpire2.Code.Acts;
using FilterTheSpire2.Code.Events;
using FilterTheSpire2.Code.Filters;
using MegaCrit.Sts2.Core.Entities.Ascension;

namespace FilterTheSpire2Tests.FilterTests;

/// <summary>
/// UNCONFIRMED EXPECTED VALUES, except where noted: the seeds were found by searching random seeds with
/// a port of the mod's own act generation, so they pin today's behaviour and have not been checked in
/// the game.
///
/// The filter matches the first event in the act's shuffled list. The game skips events whose
/// conditions aren't met (health, gold, floor, ...) and the filter doesn't model that, so the act 1
/// seeds here use events that are always allowed in a single-player run.
/// </summary>
[TestClass]
public class FirstEventFilterTests
{
    // First "?" room of act 1 is an event. Overgrowth: Dense Vegetation, Hive: Spirit Grafter, Glory: Battleworn Dummy.
    private const string SeedOvergrowth = "G5DG78DLJSSV";

    // First "?" room of act 1 is an event. Underdocks: Drowning Beacon, Hive: Colossal Flower, Glory: Grave of the Forgotten.
    private const string SeedUnderdocks = "JPK0J8Q0DC1Y";

    // CONFIRMED IN THE GAME for acts 2 and 3 (v0.115.0). Hive: Spirit Grafter, Glory: Reflections.
    // Act 1 lists Unrest Site first, but that needs 70% health or less, so the game skipped to Sunken Statue.
    private const string SeedConfirmedLaterActs = "RSL40TVGCY6Y";

    // First "?" room of act 1 is not an event, but a fight, a treasure room or a shop.
    private const string SeedFirstRoomIsMonster = "382CNSP17T22";
    private const string SeedFirstRoomIsTreasure = "GD2S1TKHJ0L6";
    private const string SeedFirstRoomIsShop = "BE9US7MFLB0Q";

    [TestMethod]
    [DataRow(SeedOvergrowth, 1, EventOptions.DenseVegetation)]
    [DataRow(SeedOvergrowth, 2, EventOptions.SpiritGrafter)]
    [DataRow(SeedOvergrowth, 3, EventOptions.BattlewornDummy)]
    [DataRow(SeedUnderdocks, 1, EventOptions.DrowningBeacon)]
    [DataRow(SeedUnderdocks, 2, EventOptions.ColossalFlower)]
    [DataRow(SeedUnderdocks, 3, EventOptions.GraveOfTheForgotten)]
    [DataRow(SeedConfirmedLaterActs, 2, EventOptions.SpiritGrafter)]
    [DataRow(SeedConfirmedLaterActs, 3, EventOptions.Reflections)]
    public void WhenEventMatchesRoll_ReturnsTrue(string seed, int actNum, EventOptions eventOption)
    {
        var filter = new FirstEventFilter(eventOption, actNum);

        Assert.IsTrue(filter.IsSeedValid(FilterTestHelpers.Request(), seed));
    }

    [TestMethod]
    [DataRow(SeedOvergrowth, 1, EventOptions.DenseVegetation)]
    [DataRow(SeedOvergrowth, 2, EventOptions.SpiritGrafter)]
    [DataRow(SeedOvergrowth, 3, EventOptions.BattlewornDummy)]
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
        Assert.IsFalse(new FirstEventFilter(EventOptions.BattlewornDummy, 2).IsSeedValid(request, SeedOvergrowth));
        Assert.IsFalse(new FirstEventFilter(EventOptions.DenseVegetation, 3).IsSeedValid(request, SeedOvergrowth));
    }

    [TestMethod]
    [DataRow(SeedFirstRoomIsMonster, EventOptions.JungleMazeAdventure)]
    [DataRow(SeedFirstRoomIsTreasure, EventOptions.DenseVegetation)]
    [DataRow(SeedFirstRoomIsShop, EventOptions.JungleMazeAdventure)]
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
    [DataRow(3, EventOptions.Trial)]
    public void LaterActs_IgnoreWhetherTheFirstUnknownRoomIsAnEvent(int actNum, EventOptions eventOption)
    {
        var filter = new FirstEventFilter(eventOption, actNum);

        Assert.IsTrue(filter.IsSeedValid(FilterTestHelpers.Request(), SeedFirstRoomIsMonster));
    }

    [TestMethod]
    public void Act3_AtDoubleBossAscension_StillMatchesTheSameEvent()
    {
        // The second boss is rolled after every act's events, so it must not change them.
        var filter = new FirstEventFilter(EventOptions.BattlewornDummy, 3);

        Assert.IsTrue(filter.IsSeedValid(FilterTestHelpers.Request(AscensionLevel.DoubleBoss), SeedOvergrowth));
    }
}
