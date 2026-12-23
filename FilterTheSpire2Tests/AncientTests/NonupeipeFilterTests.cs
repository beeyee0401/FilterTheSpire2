// FilterTheSpire2Tests/FilterTests/Ancients/NonupeipeFilteringTests.cs

using FilterTheSpire2.Code.Ancients.Config;
using FilterTheSpire2.Code.Ancients.Filtering;

namespace FilterTheSpire2Tests.AncientTests;

[TestClass]
public class NonupeipeFilterTests
{
    // Nonupeipe offers Diamond Diadem and not Glitter, with or without Beautiful Bracelet in the pool. Found by searching random seeds with the mod's own code, so it pins the current behaviour; not yet checked in the game.
    private const string SeedKnownOutcome = "JC3X2AW6U354";
    private const NonupeipeOptions MatchingRelic = NonupeipeOptions.DiamondDiadem;
    private const NonupeipeOptions NonMatchingRelic = NonupeipeOptions.Glitter;

    [TestMethod]
    public void CheckOptions_WhenRelicOptionIsNull_ReturnsTrue()
    {
        var nonupeipe = new Nonupeipe();

        Assert.IsTrue(nonupeipe.CheckOptions(AncientTestHelpers.ToNumericSeed(SeedKnownOutcome), null));
    }

    [TestMethod]
    public void CheckOptions_WhenRelicOptionIsWrongEnumType_ReturnsTrue()
    {
        var nonupeipe = new Nonupeipe();

        Assert.IsTrue(nonupeipe.CheckOptions(AncientTestHelpers.ToNumericSeed(SeedKnownOutcome), TanxOptions.Claws));
    }

    [TestMethod]
    public void CheckOptions_WhenRelicIsInTopThree_ReturnsTrue()
    {
        var nonupeipe = new Nonupeipe();

        Assert.IsTrue(nonupeipe.CheckOptions(AncientTestHelpers.ToNumericSeed(SeedKnownOutcome), MatchingRelic));
    }

    [TestMethod]
    public void CheckOptions_WhenRelicIsNotInTopThree_ReturnsFalse()
    {
        var nonupeipe = new Nonupeipe();

        Assert.IsFalse(nonupeipe.CheckOptions(AncientTestHelpers.ToNumericSeed(SeedKnownOutcome), NonMatchingRelic));
    }
}