// RelicFilterTests.cs
using FilterTheSpire2.Code.Filters;
using FilterTheSpire2.Code.Characters;
using FilterTheSpire2.Code.Config;
using FilterTheSpire2.Code.Helpers;
using FilterTheSpire2.Code.Relics;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Entities.Rngs;
using MegaCrit.Sts2.Core.Extensions;

namespace FilterTheSpire2Tests.FilterTests;

[TestClass]
[DoNotParallelize]
public class RelicFilterTests
{
    // Shop target is the last shop relic; the common/uncommon/rare targets are only first for elites on this seed
    // (treasure chests would give something else first), so the filters must reject it.
    private const string SeedAllRelicsTarget = "K4PVEJLR524H";
    private const string SeedCommonTargetFromAnySource = "BD5JKYSHEY15";
    private const string SeedUncommonTargetFromAnySource = "7LR5PWV633GK";
    private const string SeedRareTargetFromAnySource = "5CJE8PYMB5D9";
   
    private const RelicOptions CommonTarget = RelicOptions.Anchor;
    private const RelicOptions UncommonTarget = RelicOptions.HornCleat;
    private const RelicOptions RareTarget = RelicOptions.CaptainsWheel;
    private const RelicOptions ShopTarget = RelicOptions.MiniatureTent;

    [TestInitialize]
    public void Setup()
    {
        FilterTestHelpers.ResetConfig();
    }

    [TestMethod]
    public void CommonRelic_WhenFirstFromChestsAndElites_ReturnsTrue()
    {
        var filter = new CommonRelicFilter(CommonTarget);

        Assert.IsTrue(filter.IsSeedValid(FilterTestHelpers.Request(), SeedCommonTargetFromAnySource));
    }

    [TestMethod]
    public void CommonRelic_WhenFirstOnlyFromElites_ReturnsFalse()
    {
        var filter = new CommonRelicFilter(CommonTarget);

        Assert.IsFalse(filter.IsSeedValid(FilterTestHelpers.Request(), SeedAllRelicsTarget));
    }

    [TestMethod]
    public void UncommonRelic_WhenFirstFromChestsAndElites_ReturnsTrue()
    {
        var filter = new UncommonRelicFilter(UncommonTarget);

        Assert.IsTrue(filter.IsSeedValid(FilterTestHelpers.Request(), SeedUncommonTargetFromAnySource));
    }

    [TestMethod]
    public void UncommonRelic_WhenFirstOnlyFromElites_ReturnsFalse()
    {
        var filter = new UncommonRelicFilter(UncommonTarget);

        Assert.IsFalse(filter.IsSeedValid(FilterTestHelpers.Request(), SeedAllRelicsTarget));
    }

    [TestMethod]
    public void RareRelic_WhenFirstFromChestsAndElites_ReturnsTrue()
    {
        var filter = new RareRelicFilter(RareTarget);

        Assert.IsTrue(filter.IsSeedValid(FilterTestHelpers.Request(), SeedRareTargetFromAnySource));
    }

    [TestMethod]
    public void RareRelic_WhenFirstOnlyFromElites_ReturnsFalse()
    {
        var filter = new RareRelicFilter(RareTarget);

        Assert.IsFalse(filter.IsSeedValid(FilterTestHelpers.Request(), SeedAllRelicsTarget));
    }

    [TestMethod]
    public void ShopRelic_WhenLastShuffledShopRelicMatches_ReturnsTrue()
    {
        var filter = new ShopRelicFilter(ShopTarget);

        Assert.IsTrue(filter.IsSeedValid(FilterTestHelpers.Request(), SeedAllRelicsTarget));
    }
}
[TestClass]
[DoNotParallelize]
public class RelicFirstFromAnySourceTests
{
    private const int SampleSeeds = 20000;

    [TestInitialize]
    public void Setup()
    {
        FilterTestHelpers.ResetConfig();
    }

    private static IEnumerable<string> Seeds() =>
        Enumerable.Range(1, SampleSeeds).Select(i => RngHelper.GetRandomSeed((ulong)i));

    // Independent model of RunManager.InitializeNewRun: shared bag (chests) shuffled first, then the player's bag.
    private static RelicOptions Front(string seed, int counter, IEnumerable<RelicOptions> pool)
    {
        var rng = RngHelper.GetRunRngType(seed, RunRngType.UpFront);
        rng.FastForwardCounter(counter);
        var list = pool.ToList();
        list.UnstableShuffle(rng);
        return list[0];
    }

    private static RelicOptions ChestFront(string seed) =>
        Front(seed, RngHelper.RngCounters.SharedCommonRelicPoolCounter, RelicRules.GetSharedRelicPool(RelicRarity.Common));

    private static RelicOptions EliteFront(string seed) =>
        Front(seed, RngHelper.RngCounters.CommonRelicPoolCounter, RelicRules.GetRelicPool(RelicRarity.Common));

    [TestMethod]
    public void CommonRelic_MatchesOnlyWhenFirstFromBothChestsAndElites()
    {
        FilterTheSpire2Config.Character = CharacterOptions.Silent;
        var filter = new CommonRelicFilter(RelicOptions.WhetStone);
        var matches = 0;

        foreach (var seed in Seeds())
        {
            var expected = ChestFront(seed) == RelicOptions.WhetStone && EliteFront(seed) == RelicOptions.WhetStone;
            Assert.AreEqual(expected, filter.IsSeedValid(FilterTestHelpers.Request(), seed), seed);
            matches += expected ? 1 : 0;
        }

        Assert.IsGreaterThan(0, matches, "Expected at least one matching seed in the sample");
    }

    [TestMethod]
    public void CommonRelic_RejectsSeedsWhereOnlyElitesWouldGiveIt()
    {
        var eliteOnly = Seeds().First(seed =>
            EliteFront(seed) == RelicOptions.WhetStone && ChestFront(seed) != RelicOptions.WhetStone);

        Assert.IsFalse(new CommonRelicFilter(RelicOptions.WhetStone).IsSeedValid(FilterTestHelpers.Request(), eliteOnly));
    }

    [TestMethod]
    public void CommonRelic_RejectsSeedsWhereOnlyChestsWouldGiveIt()
    {
        var chestOnly = Seeds().First(seed =>
            ChestFront(seed) == RelicOptions.WhetStone && EliteFront(seed) != RelicOptions.WhetStone);

        Assert.IsFalse(new CommonRelicFilter(RelicOptions.WhetStone).IsSeedValid(FilterTestHelpers.Request(), chestOnly));
    }

    [TestMethod]
    public void CharacterRelics_MatchWheneverFirstFromElites_BecauseChestsNeverOfferThem()
    {
        FilterTheSpire2Config.Character = CharacterOptions.Ironclad;
        var filter = new CommonRelicFilter(RelicOptions.RedSkull);
        var matches = 0;

        foreach (var seed in Seeds())
        {
            var expected = EliteFront(seed) == RelicOptions.RedSkull;
            Assert.AreEqual(expected, filter.IsSeedValid(FilterTestHelpers.Request(), seed), seed);
            matches += expected ? 1 : 0;
        }

        Assert.IsGreaterThan(0, matches, "Expected at least one matching seed in the sample");
    }

    [TestMethod]
    public void UncommonAndRare_FindMatches()
    {
        var uncommon = new UncommonRelicFilter(RelicOptions.HornCleat);
        var rare = new RareRelicFilter(RelicOptions.Kunai);

        Assert.IsTrue(Seeds().Any(seed => uncommon.IsSeedValid(FilterTestHelpers.Request(), seed)));
        Assert.IsTrue(Seeds().Any(seed => rare.IsSeedValid(FilterTestHelpers.Request(), seed)));
    }

    [TestMethod]
    public void SharedPool_HasNoCharacterRelics()
    {
        var characterRelics = RelicRules.CharacterSpecificRelics.Values.SelectMany(c => c.Values).SelectMany(r => r).ToHashSet();

        foreach (var rarity in new[] { RelicRarity.Common, RelicRarity.Uncommon, RelicRarity.Rare })
        {
            Assert.IsFalse(RelicRules.GetSharedRelicPool(rarity).Any(characterRelics.Contains), rarity.ToString());
        }
    }
}
