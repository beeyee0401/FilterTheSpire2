// FilterTheSpire2Tests/FilterTests/Ancients/TezcataraFilteringTests.cs

using FilterTheSpire2.Code.Ancients.Config;
using FilterTheSpire2.Code.Ancients.Filtering;

namespace FilterTheSpire2Tests.AncientTests;

[TestClass]
public class TezcataraFilterTests
{
    // Tezcatara offers Toasty Mittens and not Yummy Cookie. Found by searching random seeds with the mod's own code, so it pins the current behaviour; not yet checked in the game.
    private const string SeedKnownOutcome = "E0Y70TYFK2UQ";
    private const TezcataraOptions MatchingRelic = TezcataraOptions.ToastyMittens;
    private const TezcataraOptions NonMatchingRelic = TezcataraOptions.YummyCookie;

    [TestMethod]
    public void CheckOptions_WhenRelicOptionIsNull_ReturnsTrue()
    {
        var tezcatara = new Tezcatara();

        Assert.IsTrue(tezcatara.CheckOptions(AncientTestHelpers.ToNumericSeed(SeedKnownOutcome), null));
    }

    [TestMethod]
    public void CheckOptions_WhenRelicOptionIsWrongEnumType_ReturnsTrue()
    {
        var tezcatara = new Tezcatara();

        Assert.IsTrue(tezcatara.CheckOptions(AncientTestHelpers.ToNumericSeed(SeedKnownOutcome), PaelOptions.PaelsHorn));
    }

    [TestMethod]
    public void CheckOptions_WhenRelicMatchesRolledOutcome_ReturnsTrue()
    {
        var tezcatara = new Tezcatara();

        Assert.IsTrue(tezcatara.CheckOptions(AncientTestHelpers.ToNumericSeed(SeedKnownOutcome), MatchingRelic));
    }

    [TestMethod]
    public void CheckOptions_WhenRelicDoesNotMatchRolledOutcome_ReturnsFalse()
    {
        var tezcatara = new Tezcatara();

        Assert.IsFalse(tezcatara.CheckOptions(AncientTestHelpers.ToNumericSeed(SeedKnownOutcome), NonMatchingRelic));
    }
}