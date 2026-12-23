// FilterTheSpire2Tests/FilterTests/Ancients/PaelFilteringTests.cs

using FilterTheSpire2.Code.Ancients.Config;
using FilterTheSpire2.Code.Ancients.Filtering;

namespace FilterTheSpire2Tests.AncientTests;

[TestClass]
public class PaelFilterTests
{
    // Pael offers Pael's Horn and not Pael's Wing. Found by searching random seeds with the mod's own code, so it pins the current behaviour; not yet checked in the game.
    private const string SeedKnownOutcome = "H2MSTJYSKNE9";
    private const PaelOptions MatchingRelic = PaelOptions.PaelsHorn; // any relic rolled from list1/2/3
    private const PaelOptions NonMatchingRelic = PaelOptions.PaelsWing;

    [TestMethod]
    public void CheckOptions_WhenRelicOptionIsNull_ReturnsTrue()
    {
        var pael = new Pael();

        Assert.IsTrue(pael.CheckOptions(AncientTestHelpers.ToNumericSeed(SeedKnownOutcome), null));
    }

    [TestMethod]
    public void CheckOptions_WhenRelicOptionIsWrongEnumType_ReturnsTrue()
    {
        var pael = new Pael();

        Assert.IsTrue(pael.CheckOptions(AncientTestHelpers.ToNumericSeed(SeedKnownOutcome), TezcataraOptions.ToyBox));
    }

    [TestMethod]
    public void CheckOptions_WhenRelicMatchesRolledOutcome_ReturnsTrue()
    {
        var pael = new Pael();

        Assert.IsTrue(pael.CheckOptions(AncientTestHelpers.ToNumericSeed(SeedKnownOutcome), MatchingRelic));
    }

    [TestMethod]
    public void CheckOptions_WhenRelicDoesNotMatchRolledOutcome_ReturnsFalse()
    {
        var pael = new Pael();

        Assert.IsFalse(pael.CheckOptions(AncientTestHelpers.ToNumericSeed(SeedKnownOutcome), NonMatchingRelic));
    }
}