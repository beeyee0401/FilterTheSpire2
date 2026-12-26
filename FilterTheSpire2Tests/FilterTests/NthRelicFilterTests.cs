using System.Reflection;
using FilterTheSpire2.Code.Ancients.Config;
using FilterTheSpire2.Code.Characters;
using FilterTheSpire2.Code.Config;
using FilterTheSpire2.Code.Config.UI;
using FilterTheSpire2.Code.Filters;
using FilterTheSpire2.Code.Helpers;
using FilterTheSpire2.Code.Relics;
using FilterTheSpire2.Code.SeedSearcher.GpuSearch;
using FilterTheSpire2.Gpu;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Entities.Rngs;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.Models;

namespace FilterTheSpire2Tests.FilterTests;

/// <summary>The second and third relic of a rarity.</summary>
[TestClass]
[DoNotParallelize]
public class NthRelicFilterTests
{
    private const int SampleSeeds = 20000;

    [TestInitialize]
    public void Setup() => FilterTestHelpers.ResetConfig();

    [TestCleanup]
    public void Cleanup() => FilterTestHelpers.ResetConfig();

    private static IEnumerable<string> Seeds() =>
        Enumerable.Range(1, SampleSeeds).Select(i => RngHelper.GetRandomSeed((ulong)i));

    private static BaseRelicFilter Filter(RelicRarity rarity, RelicOptions relic, int index) => rarity switch
    {
        RelicRarity.Common => new CommonRelicFilter(relic, index),
        RelicRarity.Uncommon => new UncommonRelicFilter(relic, index),
        RelicRarity.Rare => new RareRelicFilter(relic, index),
        RelicRarity.Shop => new ShopRelicFilter(relic, index),
        _ => throw new ArgumentOutOfRangeException(nameof(rarity))
    };

    private static List<RelicOptions> Bag(string seed, int counter, IEnumerable<RelicOptions> pool)
    {
        var rng = RngHelper.GetRunRngType(seed, RunRngType.UpFront);
        rng.FastForwardCounter(counter);
        var list = pool.ToList();
        list.UnstableShuffle(rng);
        return list;
    }

    /// <summary>
    /// Plays out every order of finding relics in chests and elsewhere, the way the game does: take the front of
    /// one bag, and remove that relic from the other.
    /// </summary>
    private static HashSet<RelicOptions> EveryPossibleNthRelic(
        List<RelicOptions> chestBag, List<RelicOptions> playerBag, int index)
    {
        var found = new HashSet<RelicOptions>();

        for (var sources = 0; sources < 1 << (index + 1); sources++)
        {
            var chest = chestBag.ToList();
            var player = playerBag.ToList();
            var relic = RelicOptions.Any;

            for (var i = 0; i <= index; i++)
            {
                relic = ((sources >> i) & 1) == 0 ? chest[0] : player[0];
                chest.Remove(relic);
                player.Remove(relic);
            }

            found.Add(relic);
        }

        return found;
    }

    [TestMethod]
    [DataRow(RelicRarity.Common, 1)]
    [DataRow(RelicRarity.Uncommon, 1)]
    [DataRow(RelicRarity.Rare, 1)]
    [DataRow(RelicRarity.Common, 2)]
    public void Matches_ExactlyWhenEveryRouteGivesTheRelic(RelicRarity rarity, int index)
    {
        FilterTheSpire2Config.Character = CharacterOptions.Silent;
        var request = FilterTestHelpers.Request();
        var probe = Filter(rarity, RelicOptions.Any, index);
        var matches = 0;

        // A third relic matches about 1 seed in 8,000, so it needs a bigger sample to prove anything.
        foreach (var i in Enumerable.Range(1, index == 1 ? SampleSeeds : SampleSeeds * 4))
        {
            var seed = RngHelper.GetRandomSeed((ulong)i);
            var chestBag = Bag(seed, probe.SharedRelicCounter!.Value, RelicRules.GetSharedRelicPool(rarity));
            var playerBag = Bag(seed, probe.RelicCounter, RelicRules.GetRelicPool(rarity));
            var possible = EveryPossibleNthRelic(chestBag, playerBag, index);

            foreach (var relic in possible.Append(chestBag[index]).Append(playerBag[index]).Distinct()
                         .Where(relic => !RelicRules.IsCharacterRelic(relic))) // those follow their own rule, below
            {
                var expected = possible.Count == 1 && possible.Contains(relic);
                Assert.AreEqual(expected, Filter(rarity, relic, index).IsSeedValid(request, seed), $"{seed} {relic}");
                matches += expected ? 1 : 0;
            }
        }

        Assert.IsGreaterThan(0, matches, "No seed matched, so the test proves little");
    }

    [TestMethod]
    public void CharacterRelic_IsThatPlaceFromElites_AndChestsNeverPushItBack()
    {
        FilterTheSpire2Config.Character = CharacterOptions.Silent;
        const RelicOptions wanted = RelicOptions.SneckoSkull;
        var request = FilterTestHelpers.Request();
        var probe = Filter(RelicRarity.Common, RelicOptions.Any, 0);
        var matches = 0;

        foreach (var seed in Seeds())
        {
            var place = Bag(seed, probe.RelicCounter, RelicRules.GetRelicPool(RelicRarity.Common)).IndexOf(wanted);
            for (var index = 0; index < 3; index++)
            {
                Assert.AreEqual(place == index, Filter(RelicRarity.Common, wanted, index).IsSeedValid(request, seed), seed);
            }

            if (place > 2)
            {
                continue;
            }

            matches++;

            // Open up to three chests first, then count how many elite relics it takes.
            for (var chests = 0; chests <= 3; chests++)
            {
                var chest = Bag(seed, probe.SharedRelicCounter!.Value, RelicRules.GetSharedRelicPool(RelicRarity.Common));
                var player = Bag(seed, probe.RelicCounter, RelicRules.GetRelicPool(RelicRarity.Common));
                chest.Take(chests).ToList().ForEach(relic => player.Remove(relic));

                Assert.IsLessThanOrEqualTo(place, player.IndexOf(wanted), $"{seed} after {chests} chests");
            }
        }

        Assert.IsGreaterThan(0, matches, "No seed matched, so the test proves little");
    }

    [TestMethod]
    public void RelicBehindACharacterRelic_ComesNextFromBothElitesAndChests()
    {
        FilterTheSpire2Config.Character = CharacterOptions.Silent;
        FilterTheSpire2Config.CommonRelic = RelicOptions.SneckoSkull;
        var request = FilterTestHelpers.Request();
        var probe = Filter(RelicRarity.Common, RelicOptions.Any, 0);
        var matches = 0;

        foreach (var seed in Seeds())
        {
            var chest = Bag(seed, probe.SharedRelicCounter!.Value, RelicRules.GetSharedRelicPool(RelicRarity.Common));
            var player = Bag(seed, probe.RelicCounter, RelicRules.GetRelicPool(RelicRarity.Common));

            foreach (var second in new[] { chest[0], player[1] }.Where(r => r != RelicOptions.SneckoSkull).Distinct())
            {
                FilterTheSpire2Config.SecondCommonRelic = second;
                var filters = FilterManager.CreateFiltersFromSettings();

                // The first elite gives the character relic; after that, an elite and a chest both give the second.
                var expected = player[0] == RelicOptions.SneckoSkull && player[1] == second && chest[0] == second;
                Assert.AreEqual(expected, filters.All(filter => filter.IsSeedValid(request, seed)), $"{seed} {second}");

                if (expected)
                {
                    matches++;
                    var plan = GpuPlanBuilder.Build(FilterTestHelpers.Request(filters: filters)).Plan;
                    var hash = RngHelper.GetSeedHash(seed);
                    Assert.IsTrue(GpuRelicStages.Accepts(hash, plan.Relic1, plan.RelicStream, oneDraw: 1), seed);
                    Assert.IsTrue(GpuRelicStages.Accepts(hash, plan.Relic2, plan.RelicStream, oneDraw: 1), seed);
                }
            }
        }

        Assert.IsGreaterThan(0, matches, "No seed matched, so the test proves little");
    }

    [TestMethod]
    public void RelicBehindACharacterRelicAndAnother_NeedsTheSameOtherInBothBags()
    {
        FilterTheSpire2Config.Character = CharacterOptions.Silent;
        var request = FilterTestHelpers.Request();
        var probe = Filter(RelicRarity.Common, RelicOptions.Any, 0);
        var matches = 0;

        foreach (var i in Enumerable.Range(1, SampleSeeds * 4))
        {
            var seed = RngHelper.GetRandomSeed((ulong)i);
            var player = Bag(seed, probe.RelicCounter, RelicRules.GetRelicPool(RelicRarity.Common));
            if (!player.Take(2).Contains(RelicOptions.SneckoSkull))
            {
                continue;
            }

            var chest = Bag(seed, probe.SharedRelicCounter!.Value, RelicRules.GetSharedRelicPool(RelicRarity.Common));
            var other = player.Take(2).First(relic => relic != RelicOptions.SneckoSkull);
            var expected = chest[0] == other && chest[1] == player[2];
            var filter = new CommonRelicFilter(player[2], 2, [RelicOptions.SneckoSkull]);

            Assert.AreEqual(expected, filter.IsSeedValid(request, seed), seed);
            matches += expected ? 1 : 0;
        }

        Assert.IsGreaterThan(0, matches, "No seed matched, so the test proves little");
    }

    [TestMethod]
    [DataRow(1)]
    [DataRow(2)]
    public void ShopRelic_CountsFromTheEndOfThePlayersBag(int index)
    {
        var request = FilterTestHelpers.Request();

        foreach (var seed in Seeds().Take(200))
        {
            var bag = Bag(seed, RngHelper.RngCounters.ShopRelicPoolCounter, RelicRules.GetRelicPool(RelicRarity.Shop));
            bag.Reverse();

            foreach (var relic in bag)
            {
                Assert.AreEqual(relic == bag[index], Filter(RelicRarity.Shop, relic, index).IsSeedValid(request, seed), seed);
            }
        }
    }

    [TestMethod]
    [DataRow(RelicRarity.Common)]
    [DataRow(RelicRarity.Shop)]
    public void GpuStage_NeverRejectsASeedTheCpuAccepts(RelicRarity rarity)
    {
        var request = FilterTestHelpers.Request();
        var accepted = 0;
        var gpuRejected = 0;

        foreach (var seed in Seeds())
        {
            var probe = Filter(rarity, RelicOptions.Any, 1);
            var bag = Bag(seed, probe.RelicCounter, RelicRules.GetRelicPool(rarity));
            var filter = Filter(rarity, rarity == RelicRarity.Shop ? bag[^2] : bag[1], 1);
            var plan = GpuPlanBuilder.Build(FilterTestHelpers.Request(filters: [filter])).Plan;
            var gpu = GpuRelicStages.Accepts(RngHelper.GetSeedHash(seed), plan.Relic1, plan.RelicStream, oneDraw: 1);

            if (filter.IsSeedValid(request, seed))
            {
                accepted++;
                Assert.IsTrue(gpu, seed);
            }

            gpuRejected += gpu ? 0 : 1;
        }

        Assert.IsGreaterThan(0, accepted, "No seed matched, so the test proves little");
        if (rarity != RelicRarity.Shop)
        {
            Assert.IsGreaterThan(SampleSeeds / 2, gpuRejected, "The stage should narrow the search");
        }
    }

    [TestMethod]
    public void FilterManager_AddsAFilterPerConfiguredSlot()
    {
        FilterTheSpire2Config.SecondCommonRelic = RelicOptions.Anchor;
        FilterTheSpire2Config.UncommonRelic = RelicOptions.HornCleat;
        FilterTheSpire2Config.ThirdUncommonRelic = RelicOptions.Akabeko;
        FilterTheSpire2Config.ThirdRareRelic = RelicOptions.Kunai;
        FilterTheSpire2Config.SecondShopRelic = RelicOptions.Toolbox;

        var filters = FilterManager.CreateFiltersFromSettings()
            .Cast<BaseRelicFilter>()
            .Select(f => (f.RelicRarity, f.RelicOption, f.Index))
            .ToList();

        CollectionAssert.AreEquivalent(
            new List<(RelicRarity, RelicOptions, int)>
            {
                (RelicRarity.Common, RelicOptions.Anchor, 1),
                (RelicRarity.Uncommon, RelicOptions.HornCleat, 0),
                (RelicRarity.Uncommon, RelicOptions.Akabeko, 2),
                (RelicRarity.Rare, RelicOptions.Kunai, 2),
                (RelicRarity.Shop, RelicOptions.Toolbox, 1),
            },
            filters);
    }

    [TestMethod]
    public void RelicSlots_ResetOnlyClearsMatchingPicks()
    {
        FilterTheSpire2Config.ShopRelic = RelicOptions.Toolbox;
        FilterTheSpire2Config.ThirdShopRelic = RelicOptions.NinjaScroll;

        Assert.IsTrue(RelicSlots.Reset(RelicRarity.Shop, relic => relic == RelicOptions.NinjaScroll));
        Assert.IsFalse(RelicSlots.Reset(RelicRarity.Shop, relic => relic == RelicOptions.NinjaScroll));
        Assert.AreEqual(RelicOptions.Toolbox, FilterTheSpire2Config.ShopRelic);
        Assert.AreEqual(RelicOptions.Any, FilterTheSpire2Config.ThirdShopRelic);
    }

    /// <summary>The picker finds a relic's image by matching the option's name to the game's relic class.</summary>
    [TestMethod]
    public void EveryRelicOption_IsNamedAfterAGameRelic()
    {
        var gameRelics = typeof(RelicModel).Assembly.GetTypes()
            .Where(type => type.IsSubclassOf(typeof(RelicModel)) && !type.IsAbstract)
            .Select(type => type.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var missing = typeof(FilterTheSpire2Config)
            .GetProperties(BindingFlags.Public | BindingFlags.Static)
            .Where(RelicPicker.IsRelicSetting)
            .Select(property => property.PropertyType)
            .Distinct()
            .SelectMany(type => Enum.GetNames(type).Select(name => (Type: type.Name, Name: name)))
            .Where(option => option.Name != nameof(NeowOptions.Any) && !gameRelics.Contains(RelicImages.GetRelicClassName(option.Name)))
            .ToList();

        Assert.IsEmpty(missing, string.Join(", ", missing));
    }
}
