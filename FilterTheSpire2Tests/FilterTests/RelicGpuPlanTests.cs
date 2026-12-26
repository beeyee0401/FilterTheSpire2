using FilterTheSpire2.Code.Characters;
using FilterTheSpire2.Code.Config;
using FilterTheSpire2.Code.Filters;
using FilterTheSpire2.Code.Helpers;
using FilterTheSpire2.Code.Relics;
using FilterTheSpire2.Code.SeedSearcher.GpuSearch;
using FilterTheSpire2.Gpu;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace FilterTheSpire2Tests.FilterTests;

/// <summary>
/// The GPU relic stages the plan builder makes, run on the host, against the mod's real CPU relic
/// filters (which use the game's own RNG and shuffle). This is the comparison the in-game check
/// makes before it trusts a stage.
/// </summary>
[TestClass]
[DoNotParallelize]
public class RelicGpuPlanTests
{
    private const int SeedCount = 20000;

    /// <summary>The game's shuffle draws once and runs the swaps on a stream seeded by that draw.</summary>
    private const int GameShuffleOneDraw = 1;

    private static readonly string[] Seeds = MakeSeeds();

    private static string[] MakeSeeds()
    {
        var random = new Random(29);
        return Enumerable.Range(0, SeedCount)
            .Select(_ => GpuSeedString.FromIndex((ulong)random.NextInt64(long.MaxValue) % GpuSeedString.SpaceSize))
            .ToArray();
    }

    [TestCleanup]
    public void Cleanup() => FilterTestHelpers.ResetConfig();

    private static BaseRelicFilter FilterFor(RelicRarity rarity, RelicOptions relic) => rarity switch
    {
        RelicRarity.Common => new CommonRelicFilter(relic),
        RelicRarity.Uncommon => new UncommonRelicFilter(relic),
        RelicRarity.Rare => new RareRelicFilter(relic),
        RelicRarity.Shop => new ShopRelicFilter(relic),
        _ => throw new ArgumentOutOfRangeException(nameof(rarity))
    };

    /// <returns>How many seeds the CPU filter accepted.</returns>
    private static int AssertStageMatchesCpu(BaseRelicFilter filter)
    {
        var request = FilterTestHelpers.Request(filters: [filter]);
        var build = GpuPlanBuilder.Build(request);
        var check = build.Checks.Single(c => c.Stage == GpuStageId.Relic1);
        var label = check.Name;

        Assert.AreNotEqual(0, build.Plan.Relic1.Kind, $"{label}: no stage built");

        var accepted = 0;
        foreach (var seed in Seeds)
        {
            var expected = filter.IsSeedValid(request, seed);
            var gpu = GpuRelicStages.Accepts(
                RngHelper.GetSeedHash(seed), build.Plan.Relic1, build.Plan.RelicStream, GameShuffleOneDraw);
            Assert.AreEqual(expected, gpu, $"{label}: seed {seed}");
            if (expected) accepted++;
        }

        return accepted;
    }

    [TestMethod]
    public void StagesMatchCpuFiltersForEveryRarity()
    {
        foreach (var character in new[] { CharacterOptions.Any, CharacterOptions.Fool, CharacterOptions.Defect })
        {
            FilterTheSpire2Config.Character = character;

            foreach (var rarity in new[] { RelicRarity.Common, RelicRarity.Uncommon, RelicRarity.Rare, RelicRarity.Shop })
            {
                // A few relics from the front, middle and back of the pool, so the start position varies.
                var pool = RelicRules.GetRelicDisplayPool(rarity).ToList();
                var relics = new[] { pool[0], pool[pool.Count / 2], pool[^1] }.Distinct();
                var accepted = 0;

                foreach (var relic in relics)
                {
                    accepted += AssertStageMatchesCpu(FilterFor(rarity, relic));
                }

                Assert.IsGreaterThan(0, accepted, $"{character} {rarity}: no seed accepted, so the test proves little");
            }
        }
    }

    [TestMethod]
    public void CharacterRelicOnlyChecksThePlayersListLikeTheCpu()
    {
        // Treasure chests never hold character relics, so only the list for elites and events matters.
        FilterTheSpire2Config.Character = CharacterOptions.Defect;
        var characterRelic = RelicRules.CharacterSpecificRelics[CharacterOptions.Defect]
            .First(kv => kv.Key == RelicRarity.Rare && kv.Value.Count > 0).Value.First();

        var filter = new RareRelicFilter(characterRelic);
        var build = GpuPlanBuilder.Build(FilterTestHelpers.Request(filters: [filter]));

        Assert.AreEqual((int)GpuRelicKind.Positions, build.Plan.Relic1.Kind);
        Assert.AreEqual(0, build.Plan.Relic1.Length1);
        Assert.IsGreaterThan(0, AssertStageMatchesCpu(filter));
    }

    [TestMethod]
    public void EveryRelicFilterGetsItsOwnStage()
    {
        var filters = new IFilter[]
        {
            new CommonRelicFilter(RelicOptions.Anchor),
            new UncommonRelicFilter(RelicOptions.HornCleat),
            new RareRelicFilter(RelicOptions.CaptainsWheel),
            new ShopRelicFilter(RelicOptions.MiniatureTent),
        };

        var build = GpuPlanBuilder.Build(FilterTestHelpers.Request(filters: filters));

        CollectionAssert.AreEqual(
            new[] { GpuStageId.Relic1, GpuStageId.Relic2, GpuStageId.Relic3, GpuStageId.Relic4 },
            build.Checks.Select(c => c.Stage).ToArray());
        Assert.AreNotEqual(0, build.Plan.Relic4.Length0, "shop stage checks the player's list");
        Assert.AreEqual(0, build.Plan.Relic4.Length1, "shop relics only use the player's list");
    }
}
