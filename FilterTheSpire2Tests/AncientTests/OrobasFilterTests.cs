// FilterTheSpire2Tests/FilterTests/Ancients/OrobasFilteringTests.cs

using FilterTheSpire2.Code.Ancients.Config;
using FilterTheSpire2.Code.Ancients.Filtering;
using FilterTheSpire2.Code.Characters;
using FilterTheSpire2.Code.Config;
using FilterTheSpire2Tests.FilterTests;

namespace FilterTheSpire2Tests.AncientTests;

[TestClass]
[DoNotParallelize] // reads FilterTheSpire2Config.Character / SeaGlassCharacter / OrobasOptions
public class OrobasFilterTests
{
    // With Character = Any, Orobas offers Touch of Orobas and not Sand Castle. Found by searching random seeds with the mod's own code, so it pins the current behaviour; not yet checked in the game.
    private const string SeedKnownOutcome = "6K3E2MGREQ1V";
    private const OrobasOptions MatchingRelic = OrobasOptions.TouchOfOrobas;
    private const OrobasOptions NonMatchingRelic = OrobasOptions.SandCastle;

    // With an Ironclad player, Orobas offers Sea Glass for the Regent (list 1 rolled Sea Glass, and
    // the character draw picked the Regent).
    private const string SeedRollsSeaGlass = "VHKJ92PNMYWL";

    [TestInitialize]
    public void Setup()
    {
        FilterTestHelpers.ResetConfig();
    }

    [TestMethod]
    public void CheckOptions_WhenRelicOptionIsNull_ReturnsTrue()
    {
        var orobas = new Orobas();

        Assert.IsTrue(orobas.CheckOptions(AncientTestHelpers.ToNumericSeed(SeedKnownOutcome), null));
    }

    [TestMethod]
    public void CheckOptions_WhenRelicOptionIsWrongEnumType_ReturnsTrue()
    {
        var orobas = new Orobas();

        Assert.IsTrue(orobas.CheckOptions(AncientTestHelpers.ToNumericSeed(SeedKnownOutcome), NeowOptions.LostCoffer));
    }

    [TestMethod]
    public void CheckOptions_WhenRelicMatchesRolledOutcome_ReturnsTrue()
    {
        var orobas = new Orobas();

        Assert.IsTrue(orobas.CheckOptions(AncientTestHelpers.ToNumericSeed(SeedKnownOutcome), MatchingRelic));
    }

    [TestMethod]
    public void CheckOptions_WhenRelicDoesNotMatchRolledOutcome_ReturnsFalse()
    {
        var orobas = new Orobas();

        Assert.IsFalse(orobas.CheckOptions(AncientTestHelpers.ToNumericSeed(SeedKnownOutcome), NonMatchingRelic));
    }

    [TestMethod]
    public void CheckOptions_WhenSeaGlassRolledButCharacterMismatchRequired_ReturnsFalse()
    {
        // SeaGlass is character-gated: even if the item itself rolls, CheckOptions should only
        // return true if the rolled seaGlassChar equals the configured SeaGlassCharacter.
        FilterTheSpire2Config.Character = CharacterOptions.Ironclad;
        FilterTheSpire2Config.SeaGlassCharacter = CharacterOptions.Silent;
        FilterTheSpire2Config.OrobasOptions = OrobasOptions.SeaGlass;

        var orobas = new Orobas();

        // The seed offers Sea Glass for the Regent, not the Silent.
        Assert.IsFalse(orobas.CheckOptions(AncientTestHelpers.ToNumericSeed(SeedRollsSeaGlass), OrobasOptions.SeaGlass));
    }

    [TestMethod]
    public void CheckOptions_WhenSeaGlassRolledForTheWantedCharacter_ReturnsTrue()
    {
        FilterTheSpire2Config.Character = CharacterOptions.Ironclad;
        FilterTheSpire2Config.SeaGlassCharacter = CharacterOptions.Regent;
        FilterTheSpire2Config.OrobasOptions = OrobasOptions.SeaGlass;

        Assert.IsTrue(new Orobas().CheckOptions(AncientTestHelpers.ToNumericSeed(SeedRollsSeaGlass), OrobasOptions.SeaGlass));
    }

    [TestMethod]
    public void CheckOptions_WhenNoSeaGlassCharacterIsWanted_AnyCharacterMatches()
    {
        FilterTheSpire2Config.Character = CharacterOptions.Ironclad;
        FilterTheSpire2Config.OrobasOptions = OrobasOptions.SeaGlass;

        Assert.IsTrue(new Orobas().CheckOptions(AncientTestHelpers.ToNumericSeed(SeedRollsSeaGlass), OrobasOptions.SeaGlass));
    }
}