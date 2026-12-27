using MegaCrit.Sts2.Core.Timeline;
using MegaCrit.Sts2.Core.Unlocks;

namespace FilterTheSpire2.Code.Helpers;

public static class UnlockHelper
{
    /// <summary>
    /// The mod's results are only right with everything unlocked, i.e. with every epoch revealed on the timeline.
    /// The settings and the seed search both have to use this, or players could set filters that are never applied.
    /// </summary>
    public static bool HasEverythingUnlocked(SerializableUnlockState unlocks) =>
        EpochModel.AllEpochIds.All(unlocks.UnlockedEpochs.Contains);
}
