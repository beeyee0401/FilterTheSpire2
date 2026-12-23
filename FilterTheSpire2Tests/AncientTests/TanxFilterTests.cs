// FilterTheSpire2Tests/FilterTests/Ancients/TanxFilteringTests.cs

using FilterTheSpire2.Code.Ancients.Config;
using FilterTheSpire2.Code.Ancients.Filtering;

namespace FilterTheSpire2Tests.AncientTests;

[TestClass]
public class TanxFilterTests
{
    // Tanx offers War Hammer and not Sai, with or without Tri-Boomerang in the pool. Found by searching random seeds with the mod's own code, so it pins the current behaviour; not yet checked in the game.
    private const string SeedKnownOutcome = "UME6PPRUKJMH";
    private const TanxOptions MatchingRelic = TanxOptions.WarHammer;
    private const TanxOptions NonMatchingRelic = TanxOptions.Sai;

    [TestMethod]
    public void CheckOptions_WhenRelicOptionIsNull_ReturnsTrue()
    {
        var tanx = new Tanx();

        Assert.IsTrue(tanx.CheckOptions(AncientTestHelpers.ToNumericSeed(SeedKnownOutcome), null));
    }

    [TestMethod]
    public void CheckOptions_WhenRelicOptionIsWrongEnumType_ReturnsTrue()
    {
        var tanx = new Tanx();

        Assert.IsTrue(tanx.CheckOptions(AncientTestHelpers.ToNumericSeed(SeedKnownOutcome), VakuuOptions.Fiddle));
    }

    [TestMethod]
    public void CheckOptions_WhenRelicIsInTopThree_ReturnsTrue()
    {
        var tanx = new Tanx();

        Assert.IsTrue(tanx.CheckOptions(AncientTestHelpers.ToNumericSeed(SeedKnownOutcome), MatchingRelic));
    }

    [TestMethod]
    public void CheckOptions_WhenRelicIsNotInTopThree_ReturnsFalse()
    {
        var tanx = new Tanx();

        Assert.IsFalse(tanx.CheckOptions(AncientTestHelpers.ToNumericSeed(SeedKnownOutcome), NonMatchingRelic));
    }
}