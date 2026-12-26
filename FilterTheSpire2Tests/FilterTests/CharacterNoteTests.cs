using FilterTheSpire2.Code.Ancients.Config;
using FilterTheSpire2.Code.Characters;
using FilterTheSpire2.Code.Config;
using FilterTheSpire2.Code.Config.Logic;

namespace FilterTheSpire2Tests.FilterTests;

/// <summary>Which picked Neow relics the settings say need a character before their cards can be chosen.</summary>
[TestClass]
[DoNotParallelize]
public class CharacterNoteTests
{
    [TestInitialize]
    public void Setup() => FilterTestHelpers.ResetConfig();

    [TestCleanup]
    public void Cleanup() => FilterTestHelpers.ResetConfig();

    [TestMethod]
    public void NeowsBones_ListsBothRelicsUntilACharacterIsPicked()
    {
        FilterTheSpire2Config.NeowOptions = NeowOptions.NeowsBones;
        FilterTheSpire2Config.NeowsBonesRelicOption1 = NeowOptions.Kaleidoscope;
        FilterTheSpire2Config.NeowsBonesRelicOption2 = NeowOptions.LeafyPoultice;

        CollectionAssert.AreEquivalent(
            new[] { NeowOptions.Kaleidoscope, NeowOptions.LeafyPoultice },
            CharacterConfigController.GetRelicsNeedingCharacter());

        FilterTheSpire2Config.Character = CharacterOptions.Silent;

        Assert.IsEmpty(CharacterConfigController.GetRelicsNeedingCharacter());
        Assert.IsTrue(FilterTheSpire2Config.IsCharacterDependentNeowOutcomeActive(NeowOptions.Kaleidoscope));
        Assert.IsTrue(FilterTheSpire2Config.IsCharacterDependentNeowOutcomeActive(NeowOptions.LeafyPoultice));
    }

    [TestMethod]
    public void MainOption_IgnoresBonesPicksThatNoLongerApply()
    {
        FilterTheSpire2Config.NeowOptions = NeowOptions.LeafyPoultice;
        FilterTheSpire2Config.NeowsBonesRelicOption1 = NeowOptions.Kaleidoscope;

        CollectionAssert.AreEqual(
            new[] { NeowOptions.LeafyPoultice },
            CharacterConfigController.GetRelicsNeedingCharacter());
    }

    [TestMethod]
    public void RelicsWithoutCharacterCards_NeedNoCharacter()
    {
        FilterTheSpire2Config.NeowOptions = NeowOptions.LeadPaperweight;

        Assert.IsEmpty(CharacterConfigController.GetRelicsNeedingCharacter());
    }
}
