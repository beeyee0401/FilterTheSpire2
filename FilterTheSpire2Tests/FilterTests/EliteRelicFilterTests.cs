using FilterTheSpire2.Code.Ancients.Config;
using FilterTheSpire2.Code.Characters;
using FilterTheSpire2.Code.Config;
using FilterTheSpire2.Code.Filters;
using FilterTheSpire2.Code.Helpers;
using FilterTheSpire2.Code.Relics;

namespace FilterTheSpire2Tests.FilterTests;

/// <summary>
/// The expected relics come from the game's own reward code, not from the simulator: its RewardsSet was run
/// for one fight after another (sts2.dll build of 2026-12-11).
/// </summary>
[TestClass]
[DoNotParallelize]
public class EliteRelicFilterTests
{
    private const string Seed = "LR3EQZEJVX32";

    [TestInitialize]
    public void Setup()
    {
        FilterTestHelpers.ResetConfig();
        FilterTheSpire2Config.Character = CharacterOptions.Ironclad;
    }

    // Each entry is "fights before the elite:the elite's relic", with "fights before the chest/" first if there's a chest
    [TestMethod]
    [DataRow(Seed, "0:MercuryHourglass 3:StoneCalendar 6:GamblingChip 2:IceCream 5:HornCleat")]
    [DataRow("PHKDP42CVJXY", "1:AmethystAubergine 4:WarPaint 0:Pantograph 3:HappyFlower 6:Shovel")]
    [DataRow("8WFZ7LGQ1B0Y", "4:GremlinHorn 0:Pendulum 3:ArtOfWar 6:Pantograph 2:MealTicket")]
    // These relics change how much later fights draw
    [DataRow("084QXRPH5FRZ", "2:PrayerWheel 5:WhiteStar 1:CentennialPuzzle 4:WhetStone 0:Shuriken")]
    [DataRow("1Q6QNHZEFYTT", "4:Strawberry 0:GamblingChip 3:LastingCandy 6:FrozenEgg 2:SelfFormingClay")]
    [DataRow("F0TQ48S6GUJ2", "3:WhiteBeastStatue 6:Gorget 2:TuningFork 5:TheCourier 1:VenerableTeaSet")]
    public void NextEliteRelic_MatchesTheGame(string seed, string elites) =>
        AssertElites(seed, [], elites);

    [TestMethod]
    [DataRow(Seed, "0/0:MercuryHourglass 3:StrikeDummy 0/6:BagOfPreparation 2:StoneCalendar 0/5:OddlySmoothStone")]
    [DataRow("PHKDP42CVJXY", "1:AmethystAubergine 0/4:WarPaint 0:Pantograph 0/3:HappyFlower 6:Shovel")]
    [DataRow("8WFZ7LGQ1B0Y", "2/4:Pendulum 0:GremlinHorn 2/3:Pantograph 6:Permafrost 2/2:MealTicket")]
    // White Star and White Beast Statue from chests
    [DataRow("YE42E8U5SNQ4", "1/3:WhetStone 6:Mango 2/2:RazorTooth 5:RedMask 1/1:Kusarigama")]
    [DataRow("PDA4L6YWHVMG", "1:PotionBelt 2/4:AmethystAubergine 0:Pear 3/3:FestivePopper 6:Anchor")]
    public void NextEliteRelic_WhenChestsAreOpened_MatchesTheGame(string seed, string elites) =>
        AssertElites(seed, [], elites);

    [TestMethod]
    [DataRow("1NS5MC1KWGRZ", NeowOptions.SmallCapsule, NeowOptions.Any,
        "1:Anchor 4:Akabeko 0:HappyFlower 3:CentennialPuzzle 6:Permafrost")]
    [DataRow("R3DCVK0M78JS", NeowOptions.LargeCapsule, NeowOptions.Any,
        "1:Vambrace 4:JuzuBracelet 0:LuckyFysh 3:BronzeScales 6:TinyMailbox")]
    [DataRow("RQZ9S00V3NMD", NeowOptions.ArcaneScroll, NeowOptions.Any,
        "1:MealTicket 4:Pendulum 0:Planisphere 3:BloodVial 6:Strawberry")]
    [DataRow("YXNXYM3V1PT6", NeowOptions.HeftyTablet, NeowOptions.Any,
        "1:WarPaint 4:BronzeScales 0:StoneCracker 3:CharonsAshes 6:Candelabra")]
    [DataRow("NWF0Z0ZV5FPV", NeowOptions.LeadPaperweight, NeowOptions.Any,
        "1:MercuryHourglass 4:WarPaint 0:Anchor 3:Lantern 6:Pendulum")]
    [DataRow("GRJ1ZAR26ZAK", NeowOptions.LostCoffer, NeowOptions.Any,
        "1:BookOfFiveRings 4:Strawberry 0:ToxicEgg 3:TinyMailbox 6:RedMask")]
    [DataRow("AVEMG1KTYM5W", NeowOptions.ScrollBoxes, NeowOptions.Any,
        "1:MercuryHourglass 4:SelfFormingClay 0:CentennialPuzzle 3:LetterOpener 6:Lantern")]
    [DataRow("952QMAV7MXR8", NeowOptions.LeadPaperweight, NeowOptions.LargeCapsule,
        "1:FestivePopper 4:PetrifiedToad 0:StoneCracker 3:BookOfFiveRings 6:FrozenEgg")]
    public void NextEliteRelic_AfterNeowRelics_MatchesTheGame(
        string seed, NeowOptions neow1, NeowOptions neow2, string elites) =>
        AssertElites(seed, [neow1, neow2], elites);

    [TestMethod]
    public void NextEliteRelic_WhenDefectTookScrollBoxes_MatchesTheGame()
    {
        FilterTheSpire2Config.Character = CharacterOptions.Defect;

        AssertElites("AVEMG1KTYM5W", [NeowOptions.ScrollBoxes],
            "1:MercuryHourglass 4:CentennialPuzzle 0:Lantern 3:Pocketwatch 6:WhetStone");
    }

    [TestMethod]
    [DataRow(RelicOptions.MercuryHourglass, RelicOptions.StoneCalendar, true)]
    [DataRow(RelicOptions.Any, RelicOptions.StoneCalendar, true)]
    [DataRow(RelicOptions.StoneCalendar, RelicOptions.MercuryHourglass, false)]
    [DataRow(RelicOptions.MercuryHourglass, RelicOptions.Anchor, false)]
    public void IsSeedValid_ChecksEveryEliteInOrder(RelicOptions first, RelicOptions second, bool expected)
    {
        var filter = new EliteRelicFilter([new(first, 0), new(second, 3)], []);

        Assert.AreEqual(expected, filter.IsSeedValid(FilterTestHelpers.Request(), Seed));
    }

    [TestMethod]
    public void IsSeedValid_WhenAChestIsOpened_NeedsTheRelicWhereverTheChestComes()
    {
        const int fights = 3;
        var matches = 0;

        for (var i = 0ul; i < 300; i++)
        {
            var seed = RngHelper.GetRandomSeed(i);
            var relics = Enumerable.Range(0, fights + 1)
                .Select(chestAfter => new EliteRelicSimulator(RngHelper.GetSeedHash(seed), [])
                    .NextEliteRelic(fights, chestAfter))
                .ToHashSet();
            var filter = new EliteRelicFilter([new(relics.First(), fights, ChestBefore: true)], []);

            Assert.AreEqual(relics.Count == 1, filter.IsSeedValid(FilterTestHelpers.Request(), seed), seed);
            matches += relics.Count == 1 ? 1 : 0;
        }

        Assert.IsGreaterThan(0, matches);
    }

    [TestMethod]
    public void CreateFiltersFromSettings_KeepsAnyElitesBeforeTheLastChosenRelic()
    {
        FilterTheSpire2Config.EliteRelic2 = RelicOptions.StoneCalendar;
        FilterTheSpire2Config.FightsBeforeElite1 = 0;
        FilterTheSpire2Config.FightsBeforeElite2 = 3;

        var filter = FilterManager.CreateFiltersFromSettings().OfType<EliteRelicFilter>().Single();

        Assert.HasCount(2, filter.Elites);
        Assert.IsTrue(filter.IsSeedValid(FilterTestHelpers.Request(), Seed));
    }

    [TestMethod]
    public void CreateFiltersFromSettings_PassesNeowsBonesRelicsInPickupOrder()
    {
        FilterTheSpire2Config.NeowOptions = NeowOptions.NeowsBones;
        FilterTheSpire2Config.NeowsBonesRelicOption1 = NeowOptions.ScrollBoxes;
        FilterTheSpire2Config.NeowsBonesRelicOption2 = NeowOptions.LargeCapsule;
        FilterTheSpire2Config.EliteRelic1 = RelicOptions.Anchor;

        var filter = FilterManager.CreateFiltersFromSettings().OfType<EliteRelicFilter>().Single();

        // Same order as the capsule filter: Scroll Boxes last
        CollectionAssert.AreEqual(
            new[] { NeowOptions.LargeCapsule, NeowOptions.ScrollBoxes }, filter.NeowRelics.ToArray());
    }

    private static void AssertElites(string seed, NeowOptions[] neowRelics, string elites)
    {
        var simulator = new EliteRelicSimulator(RngHelper.GetSeedHash(seed), neowRelics);

        foreach (var elite in elites.Split(' '))
        {
            var parts = elite.Split(':', '/');
            int? chestAfter = parts.Length == 3 ? int.Parse(parts[0]) : null;

            Assert.AreEqual(
                Enum.Parse<RelicOptions>(parts[^1]),
                simulator.NextEliteRelic(int.Parse(parts[^2]), chestAfter),
                $"{seed}, {elite}");
        }
    }
}
