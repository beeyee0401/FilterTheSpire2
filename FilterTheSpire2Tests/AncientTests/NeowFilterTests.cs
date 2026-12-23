// FilterTheSpire2Tests/FilterTests/Ancients/NeowFilteringTests.cs

using FilterTheSpire2.Code.Ancients.Config;
using FilterTheSpire2.Code.Ancients.Filtering;

namespace FilterTheSpire2Tests.AncientTests;

[TestClass]
public class NeowFilterTests
{
    // Neow offers Lost Coffer and not Winged Boots. Found by searching random seeds with the mod's own code, so it pins the current behaviour; not yet checked in the game.
    private const string SeedKnownOutcome = "D8LFJN051YFV";
    private const NeowOptions MatchingRelic = NeowOptions.LostCoffer;
    private const NeowOptions NonMatchingRelic = NeowOptions.WingedBoots;

    [TestMethod]
    public void CheckOptions_WhenRelicOptionIsNull_ReturnsTrue()
    {
        var neow = new Neow();

        Assert.IsTrue(neow.CheckOptions(AncientTestHelpers.ToNumericSeed(SeedKnownOutcome), null));
    }

    [TestMethod]
    public void CheckOptions_WhenRelicOptionIsWrongEnumType_ReturnsTrue()
    {
        // relicOption is only meaningful when it's a NeowOptions; any other enum is a no-op pass-through.
        var neow = new Neow();

        Assert.IsTrue(neow.CheckOptions(AncientTestHelpers.ToNumericSeed(SeedKnownOutcome), OrobasOptions.SandCastle));
    }

    [TestMethod]
    public void CheckOptions_WhenRelicMatchesRolledOutcome_ReturnsTrue()
    {
        var neow = new Neow();

        Assert.IsTrue(neow.CheckOptions(AncientTestHelpers.ToNumericSeed(SeedKnownOutcome), MatchingRelic));
    }

    [TestMethod]
    public void CheckOptions_WhenRelicDoesNotMatchRolledOutcome_ReturnsFalse()
    {
        var neow = new Neow();

        Assert.IsFalse(neow.CheckOptions(AncientTestHelpers.ToNumericSeed(SeedKnownOutcome), NonMatchingRelic));
    }
}