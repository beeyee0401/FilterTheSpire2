// FilterTheSpire2Tests/FilterTests/Ancients/VakuuFilteringTests.cs

using FilterTheSpire2.Code.Ancients.Config;
using FilterTheSpire2.Code.Ancients.Filtering;

namespace FilterTheSpire2Tests.AncientTests;

/// <summary>
/// The expected offers were worked out with the game's own classes (sts2.dll build of 2026-12-11)
/// following its code path: <c>EventModel.BeginEvent</c> seeds the event Rng with
/// <c>RunRngSet(seed).Seed + 0 + StringHelper.GetDeterministicHashCode("VAKUU")</c>, then
/// <c>Vakuu.GenerateInitialOptions</c> -> <c>AncientEventModel.GetOptionsFromThreePools</c> makes one
/// <c>Rng.NextItem</c> per pool. The old shuffle-and-take-first model gives different relics on
/// both seeds, so these tests catch it.
/// </summary>
[TestClass]
public class VakuuFilterTests
{
    // Offers Fiddle, Sere Talon, Choices Paradox.
    private const string SeedA = "4Q4UUPB8J7";

    // Offers Blood-Soaked Rose, Sere Talon, Jeweled Mask.
    private const string SeedB = "QWERTYUIOP";

    [TestMethod]
    public void CheckOptions_WhenRelicOptionIsNull_ReturnsTrue()
    {
        var vakuu = new Vakuu();

        Assert.IsTrue(vakuu.CheckOptions(AncientTestHelpers.ToNumericSeed(SeedA), null));
    }

    [TestMethod]
    public void CheckOptions_WhenRelicOptionIsWrongEnumType_ReturnsTrue()
    {
        var vakuu = new Vakuu();

        Assert.IsTrue(vakuu.CheckOptions(AncientTestHelpers.ToNumericSeed(SeedA), TanxOptions.Claws));
    }

    [TestMethod]
    [DataRow(SeedA, VakuuOptions.Fiddle)]
    [DataRow(SeedA, VakuuOptions.SereTalon)]
    [DataRow(SeedA, VakuuOptions.ChoicesParadox)]
    [DataRow(SeedB, VakuuOptions.BloodSoakedRose)]
    [DataRow(SeedB, VakuuOptions.SereTalon)]
    [DataRow(SeedB, VakuuOptions.JeweledMask)]
    public void CheckOptions_WhenRelicIsPickedFromItsPool_ReturnsTrue(string seed, VakuuOptions relic)
    {
        var vakuu = new Vakuu();

        Assert.IsTrue(vakuu.CheckOptions(AncientTestHelpers.ToNumericSeed(seed), relic));
    }

    [TestMethod]
    [DataRow(SeedA, VakuuOptions.BloodSoakedRose)]
    [DataRow(SeedA, VakuuOptions.WhisperingEarring)]
    [DataRow(SeedA, VakuuOptions.PreservedFog)]
    [DataRow(SeedA, VakuuOptions.DistinguishedCape)]
    [DataRow(SeedA, VakuuOptions.MusicBox)]
    [DataRow(SeedA, VakuuOptions.LordsParasol)]
    [DataRow(SeedA, VakuuOptions.JeweledMask)]
    [DataRow(SeedB, VakuuOptions.Fiddle)]
    [DataRow(SeedB, VakuuOptions.PreservedFog)]
    [DataRow(SeedB, VakuuOptions.ChoicesParadox)]
    public void CheckOptions_WhenRelicIsNotPicked_ReturnsFalse(string seed, VakuuOptions relic)
    {
        var vakuu = new Vakuu();

        Assert.IsFalse(vakuu.CheckOptions(AncientTestHelpers.ToNumericSeed(seed), relic));
    }
}
