using FilterTheSpire2.Code.Ancients.Config;
using FilterTheSpire2.Code.Filters;
using FilterTheSpire2Tests.FilterTests;

namespace FilterTheSpire2Tests.AncientTests;

[TestClass]
[DoNotParallelize]
public class AncientRelicFilterTests
{
    // --- Act 1 (Neow) ---
    // Neow offers Lost Coffer and not Winged Boots. Found by searching random seeds with the mod's own code, so it pins the current behaviour; not yet checked in the game.
    private const string SeedAct1NeowKnown = "D8LFJN051YFV";
    private const NeowOptions Act1NeowMatchingRelic = NeowOptions.LostCoffer; // whichever the seed above rolls
    private const NeowOptions Act1NeowNonMatchingRelic = NeowOptions.WingedBoots; // any relic NOT rolled by the seed above

    // --- Act 2 ---
    // Act 2 rolls Orobas, who offers Touch of Orobas and not Sand Castle.
    private const string SeedAct2RollsOrobas = "2XV4SWVKVAUK";
    private const OrobasOptions Act2OrobasMatchingRelic = OrobasOptions.TouchOfOrobas; // whichever relic that seed rolls
    private const OrobasOptions Act2OrobasNonMatchingRelic = OrobasOptions.SandCastle;

    // --- Act 3 ---
    // Act 3 rolls Vakuu, who offers Fiddle and not Music Box.
    private const string SeedAct3RollsVakuu = "UME6PPRUKJMH";
    private const VakuuOptions Act3VakuuMatchingRelic = VakuuOptions.Fiddle;
    private const VakuuOptions Act3VakuuNonMatchingRelic = VakuuOptions.MusicBox;

    // --- Darv (multi-act) ---
    // Darv is the shared ancient for act 2 (offering Snecko Eye) on the first seed, and act 3
    // (offering Philosopher's Stone) on the second. Darv only ever appears in one act.
    private const string SeedAct2RollsDarv = "V1KXMBXQ5DFQ";
    private const DarvOptions Act2DarvMatchingRelic = DarvOptions.SneckoEye;

    private const string SeedAct3RollsDarv = "5SCRCG75VG3Z";
    private const DarvOptions Act3DarvMatchingRelic = DarvOptions.PhilosophersStone;

    [TestInitialize]
    public void Setup()
    {
        FilterTestHelpers.ResetConfig();
    }

    #region Act 1 (Neow)

    [TestMethod]
    public void Act1_WhenRelicOptionIsNull_ReturnsFalse()
    {
        // AncientRelicFilter's act-1 branch is `relicOption != null && ...`, so a null
        // relic option always fails, regardless of seed.
        var filter = new AncientRelicFilter(Ancient.Neow, null, 1);

        Assert.IsFalse(filter.IsSeedValid(FilterTestHelpers.Request(), SeedAct1NeowKnown));
    }

    [TestMethod]
    public void Act1_WhenRelicOptionMatchesNeowRoll_ReturnsTrue()
    {
        var filter = new AncientRelicFilter(Ancient.Neow, Act1NeowMatchingRelic, 1);

        Assert.IsTrue(filter.IsSeedValid(FilterTestHelpers.Request(), SeedAct1NeowKnown));
    }

    [TestMethod]
    public void Act1_WhenRelicOptionDoesNotMatchNeowRoll_ReturnsFalse()
    {
        var filter = new AncientRelicFilter(Ancient.Neow, Act1NeowNonMatchingRelic, 1);

        Assert.IsFalse(filter.IsSeedValid(FilterTestHelpers.Request(), SeedAct1NeowKnown));
    }

    #endregion

    #region Act 2

    [TestMethod]
    public void Act2_WhenSelectedAncientDoesNotMatchRolledAncient_ReturnsFalse()
    {
        // The seed rolls Orobas for act 2; asking for Pael should fail before relic checks even run.
        var filter = new AncientRelicFilter(Ancient.Pael, null, 2);

        Assert.IsFalse(filter.IsSeedValid(FilterTestHelpers.Request(), SeedAct2RollsOrobas));
    }

    [TestMethod]
    public void Act2_WhenSelectedAncientMatchesAndRelicOptionIsNull_ReturnsTrue()
    {
        // No relic constraint: only the act-ancient match matters.
        var filter = new AncientRelicFilter(Ancient.Orobas, null, 2);

        Assert.IsTrue(filter.IsSeedValid(FilterTestHelpers.Request(), SeedAct2RollsOrobas));
    }

    [TestMethod]
    public void Act2_WhenSelectedAncientMatchesAndRelicMatches_ReturnsTrue()
    {
        var filter = new AncientRelicFilter(Ancient.Orobas, Act2OrobasMatchingRelic, 2);

        Assert.IsTrue(filter.IsSeedValid(FilterTestHelpers.Request(), SeedAct2RollsOrobas));
    }

    [TestMethod]
    public void Act2_WhenSelectedAncientMatchesButRelicDoesNotMatch_ReturnsFalse()
    {
        var filter = new AncientRelicFilter(Ancient.Orobas, Act2OrobasNonMatchingRelic, 2);

        Assert.IsFalse(filter.IsSeedValid(FilterTestHelpers.Request(), SeedAct2RollsOrobas));
    }

    #endregion

    #region Act 3

    [TestMethod]
    public void Act3_WhenSelectedAncientDoesNotMatchRolledAncient_ReturnsFalse()
    {
        var filter = new AncientRelicFilter(Ancient.Tanx, null, 3);

        Assert.IsFalse(filter.IsSeedValid(FilterTestHelpers.Request(), SeedAct3RollsVakuu));
    }

    [TestMethod]
    public void Act3_WhenSelectedAncientMatchesAndRelicMatches_ReturnsTrue()
    {
        var filter = new AncientRelicFilter(Ancient.Vakuu, Act3VakuuMatchingRelic, 3);

        Assert.IsTrue(filter.IsSeedValid(FilterTestHelpers.Request(), SeedAct3RollsVakuu));
    }

    [TestMethod]
    public void Act3_WhenSelectedAncientMatchesButRelicDoesNotMatch_ReturnsFalse()
    {
        var filter = new AncientRelicFilter(Ancient.Vakuu, Act3VakuuNonMatchingRelic, 3);

        Assert.IsFalse(filter.IsSeedValid(FilterTestHelpers.Request(), SeedAct3RollsVakuu));
    }

    #endregion

    #region Darv (multi-act)

    [TestMethod]
    public void Darv_WhenRolledForAct2AndRelicMatches_ReturnsTrue()
    {
        var filter = new AncientRelicFilter(Ancient.Darv, Act2DarvMatchingRelic, 2);

        Assert.IsTrue(filter.IsSeedValid(FilterTestHelpers.Request(), SeedAct2RollsDarv));
    }

    [TestMethod]
    public void Darv_WhenRolledForAct3AndRelicMatches_ReturnsTrue()
    {
        // Confirms actNum is threaded through to Darv correctly (act-specific relic pool:
        // Ectoplasm/Sozu for act2 vs Philosopher's Stone/Velvet Choker for act3).
        var filter = new AncientRelicFilter(Ancient.Darv, Act3DarvMatchingRelic, 3);

        Assert.IsTrue(filter.IsSeedValid(FilterTestHelpers.Request(), SeedAct3RollsDarv));
    }

    [TestMethod]
    public void Darv_WhenRolledForAct2ButQueriedAsAct3_ReturnsFalse()
    {
        // Same seed/relic, but Darv isn't the act-3 ancient for this seed, so it should fail
        // even though it *is* the act-2 ancient.
        var filter = new AncientRelicFilter(Ancient.Darv, Act2DarvMatchingRelic, 3);

        Assert.IsFalse(filter.IsSeedValid(FilterTestHelpers.Request(), SeedAct2RollsDarv));
    }

    [TestMethod]
    public void Darv_WhenRolledForAct3ButQueriedAsAct2_ReturnsFalse()
    {
        var filter = new AncientRelicFilter(Ancient.Darv, null, 2);

        Assert.IsFalse(filter.IsSeedValid(FilterTestHelpers.Request(), SeedAct3RollsDarv));
    }

    #endregion

    #region Every other act 2 / act 3 ancient

    /// <summary>
    /// For each remaining ancient: a seed where it is the act's ancient, a relic it offers there, a
    /// relic it doesn't, and another ancient of the same act that therefore can't be there.
    /// Found by searching random seeds with the mod's own code; not yet checked in the game.
    /// </summary>
    private static readonly (string Seed, Ancient Ancient, int Act, Enum Offered, Enum NotOffered, Ancient Absent)[] AncientsInTheirActs =
    [
        ("H2MSTJYSKNE9", Ancient.Pael, 2, PaelOptions.PaelsHorn, PaelOptions.PaelsWing, Ancient.Orobas),
        ("E0Y70TYFK2UQ", Ancient.Tezcatara, 2, TezcataraOptions.ToastyMittens, TezcataraOptions.YummyCookie, Ancient.Pael),
        ("ZVE4Q85VR2CJ", Ancient.Nonupeipe, 3, NonupeipeOptions.DiamondDiadem, NonupeipeOptions.Glitter, Ancient.Vakuu),
        ("LKL6F80SWRVB", Ancient.Tanx, 3, TanxOptions.WarHammer, TanxOptions.Sai, Ancient.Nonupeipe),
    ];

    [TestMethod]
    public void EveryAncient_WhenRolledForItsAct_MatchesOnlyItsOffers()
    {
        var request = FilterTestHelpers.Request();

        foreach (var (seed, ancient, act, offered, notOffered, absent) in AncientsInTheirActs)
        {
            Assert.IsTrue(new AncientRelicFilter(ancient, null, act).IsSeedValid(request, seed), $"{ancient} appears on {seed}");
            Assert.IsTrue(new AncientRelicFilter(ancient, offered, act).IsSeedValid(request, seed), $"{ancient} offers {offered} on {seed}");
            Assert.IsFalse(new AncientRelicFilter(ancient, notOffered, act).IsSeedValid(request, seed), $"{ancient} doesn't offer {notOffered} on {seed}");
            Assert.IsFalse(new AncientRelicFilter(absent, null, act).IsSeedValid(request, seed), $"{absent} isn't act {act}'s ancient on {seed}");
            Assert.IsFalse(new AncientRelicFilter(ancient, null, 5 - act).IsSeedValid(request, seed), $"{ancient} isn't in act {5 - act} on {seed}");
        }
    }

    #endregion
}