using System.Collections.Immutable;
using FilterTheSpire2.Code.Ancients.Config;
using FilterTheSpire2.Code.Ancients.Filtering;
using FilterTheSpire2.Code.Helpers;
using MegaCrit.Sts2.Core.Extensions;

namespace FilterTheSpire2Tests.AncientTests;

/// <summary>
/// The ancients' conditional relics. Whether a condition will hold is up to the run, so every
/// filter checks every combination of its pool's conditions and only accepts a seed that offers
/// the wanted relic in all of them. These need no known seeds: they compare the filters with a
/// direct simulation of each combination over many random seeds.
/// </summary>
[TestClass]
public class AncientConditionTests
{
    private static readonly ulong[] Seeds = MakeSeeds(4000);

    private static ulong[] MakeSeeds(int count)
    {
        var random = new Random(11);
        return Enumerable.Range(0, count).Select(_ => (ulong)random.NextInt64()).ToArray();
    }

    private static ConditionScenario Met(params AncientCondition[] conditions) =>
        conditions.Aggregate(ConditionScenario.None, (s, c) => s.WithMet(c));

    // ---- scenarios -----------------------------------------------------------------------

    [TestMethod]
    public void Scenarios_EveryCombinationWithEverythingMetFirst()
    {
        var scenarios = ConditionScenarios.All([AncientCondition.PaelsClaw, AncientCondition.PaelsTooth]);

        Assert.HasCount(4, scenarios);
        Assert.AreEqual(Met(AncientCondition.PaelsClaw, AncientCondition.PaelsTooth), scenarios[0]);
        Assert.HasCount(4, scenarios.Distinct().ToList());
    }

    [TestMethod]
    public void Scenarios_OwnConditionIsAlwaysMet()
    {
        var scenarios = ConditionScenarios.All(
            [AncientCondition.TouchOfOrobas, AncientCondition.ArchaicTooth], AncientCondition.ArchaicTooth);

        Assert.HasCount(2, scenarios);
        Assert.IsTrue(scenarios.All(s => s.IsMet(AncientCondition.ArchaicTooth)));
    }

    // ---- pool versions -------------------------------------------------------------------

    [TestMethod]
    public void Nonupeipe_PoolVersions()
    {
        CollectionAssert.AreEqual(
            new[] { 10, 9 }, Nonupeipe.GetOptionVariants(NonupeipeOptions.Glitter).Select(v => v.Length).ToArray());

        // Wanting the bracelet itself means meeting its condition.
        Assert.HasCount(1, Nonupeipe.GetOptionVariants(NonupeipeOptions.BeautifulBracelet));
    }

    [TestMethod]
    public void Pael_PoolTwoBuildsLikeTheGame()
    {
        var none = Pael.BuildOptionLists(ConditionScenario.None);
        CollectionAssert.AreEqual(
            new[] { PaelOptions.PaelsWing, PaelOptions.PaelsWing, PaelOptions.PaelsGrowth }, none[1].ToArray());
        CollectionAssert.AreEqual(new[] { PaelOptions.PaelsEye, PaelOptions.PaelsBlood }, none[2].ToArray());

        var claw = Pael.BuildOptionLists(Met(AncientCondition.PaelsClaw));
        CollectionAssert.AreEqual(
            new[] { PaelOptions.PaelsWing, PaelOptions.PaelsClaw, PaelOptions.PaelsWing, PaelOptions.PaelsClaw, PaelOptions.PaelsGrowth },
            claw[1].ToArray());

        CollectionAssert.AreEqual(
            new[]
            {
                PaelOptions.PaelsWing, PaelOptions.PaelsClaw, PaelOptions.PaelsTooth,
                PaelOptions.PaelsWing, PaelOptions.PaelsClaw, PaelOptions.PaelsTooth, PaelOptions.PaelsGrowth
            },
            Pael.OptionLists[1].ToArray());
    }

    [TestMethod]
    public void Pael_VersionsOnlyMultiplyForTheWantedPool()
    {
        Assert.HasCount(4, Pael.GetOptionVariants(PaelOptions.PaelsWing), "Claw and Tooth, each in or out");
        Assert.HasCount(2, Pael.GetOptionVariants(PaelOptions.PaelsClaw), "Claw is in; Tooth in or out");
        Assert.HasCount(2, Pael.GetOptionVariants(PaelOptions.PaelsEye), "Legion in or out");
        Assert.HasCount(1, Pael.GetOptionVariants(PaelOptions.PaelsFlesh), "pool 1 has no conditions");
    }

    [TestMethod]
    public void Orobas_ListThreeVersions()
    {
        var tooth = Orobas.GetList3Variants(OrobasOptions.ArchaicTooth);
        Assert.HasCount(2, tooth);
        CollectionAssert.AreEqual(new[] { OrobasOptions.TouchOfOrobas, OrobasOptions.ArchaicTooth }, tooth[0].ToArray());
        CollectionAssert.AreEqual(new[] { OrobasOptions.ArchaicTooth }, tooth[1].ToArray());

        Assert.HasCount(1, Orobas.GetList3Variants(OrobasOptions.GlassEye), "list 3 comes after list 1");
        CollectionAssert.AreEqual(
            new[] { Orobas.LockedList3Option }, Orobas.BuildList3(ConditionScenario.None).ToArray());
    }

    // ---- results -------------------------------------------------------------------------

    /// <summary>One pick per list, in order, as the game's Pael and Tezcatara do.</summary>
    private static bool PicksOffer<T>(ulong seed, string id, ImmutableArray<ImmutableArray<T>> lists, T wanted)
        where T : Enum
    {
        var rng = RngHelper.GetEventRng(seed, id);
        return lists.Any(list => rng.NextItem(list.ToList())!.Equals(wanted));
    }

    /// <summary>Shuffle the pool and offer the first three, as the game's Nonupeipe and Tanx do.</summary>
    private static bool ShuffleOffers<T>(ulong seed, string id, IEnumerable<T> pool, T wanted) where T : Enum
    {
        var list = pool.ToList();
        list.UnstableShuffle(RngHelper.GetEventRng(seed, id));
        return list.Take(3).Contains(wanted);
    }

    private static void AssertEveryScenario<TOption>(
        AbstractAncient ancient, TOption wanted, Func<ulong, bool> offeredInEveryScenario, int minimumHits)
        where TOption : Enum
    {
        var hits = 0;
        foreach (var seed in Seeds)
        {
            var expected = offeredInEveryScenario(seed);
            Assert.AreEqual(expected, ancient.CheckOptions(seed, wanted), $"{wanted} seed {seed}");
            if (expected) hits++;
        }

        Assert.IsGreaterThanOrEqualTo(minimumHits, hits, $"{wanted}: too few accepted seeds to prove much");
    }

    [TestMethod]
    public void Nonupeipe_RelicMustBeOfferedWithAndWithoutTheBracelet()
    {
        foreach (var relic in Nonupeipe.BaseOptions)
        {
            AssertEveryScenario(new Nonupeipe(), relic, seed =>
                ShuffleOffers(seed, Nonupeipe.AncientId, Nonupeipe.Options, relic) &&
                ShuffleOffers(seed, Nonupeipe.AncientId, Nonupeipe.BaseOptions, relic), 100);
        }
    }

    [TestMethod]
    public void Tanx_RelicMustBeOfferedWithAndWithoutTheBoomerang()
    {
        foreach (var relic in Tanx.BaseOptions)
        {
            AssertEveryScenario(new Tanx(), relic, seed =>
                ShuffleOffers(seed, Tanx.AncientId, Tanx.Options, relic) &&
                ShuffleOffers(seed, Tanx.AncientId, Tanx.BaseOptions, relic), 100);
        }
    }

    [TestMethod]
    public void ConditionalRelicItselfOnlyNeedsItsConditionMet()
    {
        AssertEveryScenario(new Tanx(), TanxOptions.TriBoomerang,
            seed => ShuffleOffers(seed, Tanx.AncientId, Tanx.Options, TanxOptions.TriBoomerang), 100);
        AssertEveryScenario(new Nonupeipe(), NonupeipeOptions.BeautifulBracelet,
            seed => ShuffleOffers(seed, Nonupeipe.AncientId, Nonupeipe.Options, NonupeipeOptions.BeautifulBracelet), 100);
    }

    [TestMethod]
    public void Pael_RelicMustBeOfferedInAllFourPoolTwoVersions()
    {
        var conditions = Pael.PoolConditions;
        var everyCombination = Enumerable.Range(0, 1 << conditions.Length)
            .Select(mask => Met(conditions.Where((_, i) => (mask & (1 << i)) != 0).ToArray()))
            .Select(Pael.BuildOptionLists)
            .ToList();

        foreach (var relic in new[] { PaelOptions.PaelsWing, PaelOptions.PaelsGrowth, PaelOptions.PaelsEye, PaelOptions.PaelsBlood, PaelOptions.PaelsHorn })
        {
            AssertEveryScenario(new Pael(), relic,
                seed => everyCombination.All(lists => PicksOffer(seed, Pael.AncientId, lists, relic)), 100);
        }
    }

    [TestMethod]
    public void Tezcatara_RelicMustBeOfferedWithAndWithoutTheSoup()
    {
        var withSoup = Tezcatara.BuildOptionLists(Met(AncientCondition.NutritiousSoup));
        var withoutSoup = Tezcatara.BuildOptionLists(ConditionScenario.None);

        foreach (var relic in new[] { TezcataraOptions.VeryHotCocoa, TezcataraOptions.YummyCookie, TezcataraOptions.Storybook })
        {
            AssertEveryScenario(new Tezcatara(), relic, seed =>
                PicksOffer(seed, Tezcatara.AncientId, withSoup, relic) &&
                PicksOffer(seed, Tezcatara.AncientId, withoutSoup, relic), 100);
        }
    }

    /// <summary>
    /// One pick from a list scales a single draw by the list's length, so a relic early in the list
    /// is offered for the same draws whether or not a relic is appended after it: checking every
    /// combination costs nothing for these.
    /// </summary>
    [TestMethod]
    public void PickedFirstEntries_LoseNoSeeds()
    {
        var allMet = Pael.BuildOptionLists(Met(Pael.PoolConditions.ToArray()));
        var soup = Tezcatara.BuildOptionLists(Met(AncientCondition.NutritiousSoup));

        foreach (var seed in Seeds)
        {
            foreach (var relic in new[] { PaelOptions.PaelsWing, PaelOptions.PaelsGrowth, PaelOptions.PaelsEye })
            {
                Assert.AreEqual(PicksOffer(seed, Pael.AncientId, allMet, relic), new Pael().CheckOptions(seed, relic));
            }

            Assert.AreEqual(
                PicksOffer(seed, Tezcatara.AncientId, soup, TezcataraOptions.VeryHotCocoa),
                new Tezcatara().CheckOptions(seed, TezcataraOptions.VeryHotCocoa));
        }
    }

    [TestMethod]
    public void Orobas_ArchaicToothNeedsOfferingAlongsideTouch()
    {
        // Without Touch of Orobas, Archaic Tooth is list 3's only entry and always offered, so only
        // the version with both relics can reject a seed.
        var orobas = new Orobas();
        var rejected = 0;
        foreach (var seed in Seeds)
        {
            if (!orobas.CheckOptions(seed, OrobasOptions.ArchaicTooth)) rejected++;
        }

        Assert.IsTrue(rejected > Seeds.Length / 4 && rejected < Seeds.Length * 3 / 4,
            $"about half the seeds pick Touch of Orobas from list 3; rejected {rejected} of {Seeds.Length}");
    }
}
