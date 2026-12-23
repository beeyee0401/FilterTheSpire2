// FilterTheSpire2Tests/FilterTests/Ancients/DarvFilteringTests.cs

using FilterTheSpire2.Code.Ancients.Config;
using FilterTheSpire2.Code.Ancients.Filtering;

namespace FilterTheSpire2Tests.AncientTests;

[TestClass]
public class DarvFilterTests
{
    // Act 2: offers Snecko Eye, not Ectoplasm. Act 3: offers Philosopher's Stone, not Velvet Choker.
    // Found by searching random seeds with the mod's own code, so it pins the current behaviour; not yet checked in the game.
    // Note Darv's relic pool differs by act: Ectoplasm and Sozu only in act 2 (Philosopher's Stone and
    // Velvet Choker are in both), so act2 and act3 seeds/relics are intentionally separate.
    private const string SeedAct2KnownOutcome = "Q7T2LXDJ61PA";
    private const DarvOptions Act2MatchingRelic = DarvOptions.SneckoEye;
    private const DarvOptions Act2NonMatchingRelic = DarvOptions.EctoplasmAct2;

    private const string SeedAct3KnownOutcome = "LKL6F80SWRVB";
    private const DarvOptions Act3MatchingRelic = DarvOptions.PhilosophersStone;
    private const DarvOptions Act3NonMatchingRelic = DarvOptions.VelvetChoker;

    [TestMethod]
    public void CheckOptions_WhenRelicOptionIsNull_ReturnsTrue()
    {
        var darv = new Darv(2);

        Assert.IsTrue(darv.CheckOptions(AncientTestHelpers.ToNumericSeed(SeedAct2KnownOutcome), null));
    }

    [TestMethod]
    public void CheckOptions_WhenRelicOptionIsWrongEnumType_ReturnsTrue()
    {
        var darv = new Darv(2);

        Assert.IsTrue(darv.CheckOptions(AncientTestHelpers.ToNumericSeed(SeedAct2KnownOutcome), OrobasOptions.SandCastle));
    }

    [TestMethod]
    public void CheckOptions_Act2_WhenRelicMatchesRolledOutcome_ReturnsTrue()
    {
        var darv = new Darv(2);

        Assert.IsTrue(darv.CheckOptions(AncientTestHelpers.ToNumericSeed(SeedAct2KnownOutcome), Act2MatchingRelic));
    }

    [TestMethod]
    public void CheckOptions_Act2_WhenRelicDoesNotMatchRolledOutcome_ReturnsFalse()
    {
        var darv = new Darv(2);

        Assert.IsFalse(darv.CheckOptions(AncientTestHelpers.ToNumericSeed(SeedAct2KnownOutcome), Act2NonMatchingRelic));
    }

    [TestMethod]
    public void CheckOptions_Act3_WhenRelicMatchesRolledOutcome_ReturnsTrue()
    {
        var darv = new Darv(3);

        Assert.IsTrue(darv.CheckOptions(AncientTestHelpers.ToNumericSeed(SeedAct3KnownOutcome), Act3MatchingRelic));
    }

    [TestMethod]
    public void CheckOptions_Act3_WhenRelicDoesNotMatchRolledOutcome_ReturnsFalse()
    {
        var darv = new Darv(3);

        Assert.IsFalse(darv.CheckOptions(AncientTestHelpers.ToNumericSeed(SeedAct3KnownOutcome), Act3NonMatchingRelic));
    }

    [TestMethod]
    public void CheckOptions_Act3_UsingAct2OnlyRelic_NeverMatches()
    {
        // Sanity check that actNum actually gates the relic pool: Ectoplasm and Sozu are act 2 only,
        // so Darv constructed for act 3 must never offer them, whatever the seed.
        var darv = new Darv(3);
        var random = new Random(5);

        for (var i = 0; i < 2000; i++)
        {
            var seed = (ulong)random.NextInt64();
            Assert.IsFalse(darv.CheckOptions(seed, DarvOptions.EctoplasmAct2), $"Ectoplasm, seed {seed}");
            Assert.IsFalse(darv.CheckOptions(seed, DarvOptions.SozuAct2), $"Sozu, seed {seed}");
        }
    }

    [TestMethod]
    public void CheckOptions_Act2_CanOfferAct2OnlyRelics()
    {
        // The other half of the check: the same relics do come up in act 2.
        var darv = new Darv(2);
        var random = new Random(5);
        var seeds = Enumerable.Range(0, 2000).Select(_ => (ulong)random.NextInt64()).ToList();

        Assert.IsTrue(seeds.Any(s => darv.CheckOptions(s, DarvOptions.EctoplasmAct2)), "Ectoplasm never offered in act 2");
        Assert.IsTrue(seeds.Any(s => darv.CheckOptions(s, DarvOptions.SozuAct2)), "Sozu never offered in act 2");
    }
}