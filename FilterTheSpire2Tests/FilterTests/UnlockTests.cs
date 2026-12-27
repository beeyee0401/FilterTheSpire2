using FilterTheSpire2.Code.Helpers;
using MegaCrit.Sts2.Core.Timeline;
using MegaCrit.Sts2.Core.Unlocks;

namespace FilterTheSpire2Tests.FilterTests;

[TestClass]
public class UnlockTests
{
    [TestMethod]
    public void EveryEpochRevealed_CountsAsEverythingUnlocked()
    {
        Assert.IsTrue(UnlockHelper.HasEverythingUnlocked(Revealed(EpochModel.AllEpochIds)));
    }

    [TestMethod]
    public void OneEpochMissing_IsNotEverythingUnlocked()
    {
        Assert.IsFalse(UnlockHelper.HasEverythingUnlocked(Revealed(EpochModel.AllEpochIds.Skip(1))));
    }

    /// <summary>The end-of-run score bar doesn't give e.g. the characters' epochs.</summary>
    [TestMethod]
    public void OnlyTheScoreBarFinished_IsNotEverythingUnlocked()
    {
        Assert.IsFalse(UnlockHelper.HasEverythingUnlocked(Revealed(EpochModel.AgnosticUnlockOrder)));
    }

    private static SerializableUnlockState Revealed(IEnumerable<string> epochs) => new() { UnlockedEpochs = epochs.ToList() };
}
