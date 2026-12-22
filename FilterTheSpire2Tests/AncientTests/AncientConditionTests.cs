using FilterTheSpire2.Code.Ancients.Config;
using FilterTheSpire2.Code.Ancients.Filtering;

namespace FilterTheSpire2Tests.AncientTests;

/// <summary>
/// The "assume met / not met / either" settings for the ancients' conditional relics. These need
/// no known seeds: they check the settings against each other over many random seeds.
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

    private static AncientConditionSettings All(ConditionAssumption assumption) =>
        new(Enum.GetValues<AncientCondition>().ToDictionary(c => c, _ => assumption));

    private static T Make<T>(AncientConditionSettings conditions) where T : AbstractAncient, new() =>
        new() { Conditions = conditions };

    // ---- scenarios -----------------------------------------------------------------------

    [TestMethod]
    public void Scenarios_DefaultIsOneScenarioWithEverythingMet()
    {
        var scenarios = AncientConditionSettings.Default.Scenarios(
            [AncientCondition.PaelsClaw, AncientCondition.PaelsTooth]);

        Assert.HasCount(1, scenarios);
        Assert.IsTrue(scenarios[0].IsMet(AncientCondition.PaelsClaw));
        Assert.IsTrue(scenarios[0].IsMet(AncientCondition.PaelsTooth));
    }

    [TestMethod]
    public void Scenarios_EitherDoublesAndNotMetClears()
    {
        var settings = AncientConditionSettings.Default
            .With(AncientCondition.PaelsClaw, ConditionAssumption.Either)
            .With(AncientCondition.PaelsTooth, ConditionAssumption.NotMet);

        var scenarios = settings.Scenarios([AncientCondition.PaelsClaw, AncientCondition.PaelsTooth]);

        Assert.HasCount(2, scenarios);
        Assert.IsTrue(scenarios[0].IsMet(AncientCondition.PaelsClaw), "first scenario is the most-met one");
        Assert.IsFalse(scenarios[1].IsMet(AncientCondition.PaelsClaw));
        Assert.IsTrue(scenarios.All(s => !s.IsMet(AncientCondition.PaelsTooth)));
    }

    [TestMethod]
    public void Scenarios_OwnConditionIsAlwaysMet()
    {
        var scenarios = All(ConditionAssumption.NotMet)
            .Scenarios([AncientCondition.BeautifulBracelet], AncientCondition.BeautifulBracelet);

        Assert.HasCount(1, scenarios);
        Assert.IsTrue(scenarios[0].IsMet(AncientCondition.BeautifulBracelet));
    }

    // ---- pool versions -------------------------------------------------------------------

    [TestMethod]
    public void Nonupeipe_PoolVersions()
    {
        Assert.HasCount(10, Nonupeipe.GetOptionVariants(AncientConditionSettings.Default, NonupeipeOptions.Glitter)[0]);
        Assert.HasCount(9, Nonupeipe.GetOptionVariants(All(ConditionAssumption.NotMet), NonupeipeOptions.Glitter)[0]);

        var either = Nonupeipe.GetOptionVariants(All(ConditionAssumption.Either), NonupeipeOptions.Glitter);
        CollectionAssert.AreEqual(new[] { 10, 9 }, either.Select(v => v.Length).ToArray());

        // Wanting the bracelet itself means meeting its condition.
        Assert.HasCount(1, Nonupeipe.GetOptionVariants(All(ConditionAssumption.Either), NonupeipeOptions.BeautifulBracelet));
    }

    [TestMethod]
    public void Pael_PoolTwoBuildsLikeTheGame()
    {
        var none = Pael.BuildOptionLists(ConditionScenario.None);
        CollectionAssert.AreEqual(
            new[] { PaelOptions.PaelsWing, PaelOptions.PaelsWing, PaelOptions.PaelsGrowth }, none[1].ToArray());
        CollectionAssert.AreEqual(new[] { PaelOptions.PaelsEye, PaelOptions.PaelsBlood }, none[2].ToArray());

        var claw = Pael.BuildOptionLists(ConditionScenario.None.WithMet(AncientCondition.PaelsClaw));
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
        var either = All(ConditionAssumption.Either);

        Assert.HasCount(4, Pael.GetOptionVariants(either, PaelOptions.PaelsWing), "Claw and Tooth, each in or out");
        Assert.HasCount(2, Pael.GetOptionVariants(either, PaelOptions.PaelsClaw), "Claw is in; Tooth in or out");
        Assert.HasCount(2, Pael.GetOptionVariants(either, PaelOptions.PaelsEye), "Legion in or out");
        Assert.HasCount(1, Pael.GetOptionVariants(either, PaelOptions.PaelsFlesh), "pool 1 has no conditions");
    }

    [TestMethod]
    public void Orobas_ListThreeVersions()
    {
        var touchGone = AncientConditionSettings.Default.With(AncientCondition.TouchOfOrobas, ConditionAssumption.NotMet);
        var touchEither = AncientConditionSettings.Default.With(AncientCondition.TouchOfOrobas, ConditionAssumption.Either);

        CollectionAssert.AreEqual(
            new[] { OrobasOptions.ArchaicTooth },
            Orobas.GetList3Variants(touchGone, OrobasOptions.ArchaicTooth).Single().ToArray());
        Assert.HasCount(2, Orobas.GetList3Variants(touchEither, OrobasOptions.ArchaicTooth));
        Assert.HasCount(1, Orobas.GetList3Variants(touchEither, OrobasOptions.GlassEye), "list 3 comes after list 1");
        CollectionAssert.AreEqual(
            new[] { Orobas.LockedList3Option }, Orobas.BuildList3(ConditionScenario.None).ToArray());
    }

    // ---- results -------------------------------------------------------------------------

    /// <summary>"Assume met" is the old behaviour; "either" accepts exactly the seeds both other settings accept.</summary>
    private static void AssertSettingsAgree<TAncient, TOption>(TOption wanted, int minimumEitherHits)
        where TAncient : AbstractAncient, new()
        where TOption : Enum
    {
        var legacy = new TAncient();
        var met = Make<TAncient>(All(ConditionAssumption.AssumeMet));
        var notMet = Make<TAncient>(All(ConditionAssumption.NotMet));
        var either = Make<TAncient>(All(ConditionAssumption.Either));
        var eitherHits = 0;

        foreach (var seed in Seeds)
        {
            var m = met.CheckOptions(seed, wanted);
            var n = notMet.CheckOptions(seed, wanted);
            var e = either.CheckOptions(seed, wanted);

            Assert.AreEqual(legacy.CheckOptions(seed, wanted), m, $"{wanted} seed {seed}: assume met vs default");
            Assert.AreEqual(m && n, e, $"{wanted} seed {seed}: either should be met AND not met");
            if (e) eitherHits++;
        }

        Assert.IsGreaterThanOrEqualTo(minimumEitherHits, eitherHits, $"{wanted}: either accepted too few seeds to prove much");
    }

    [TestMethod]
    public void Nonupeipe_EitherIsBothSettings()
    {
        foreach (var relic in Nonupeipe.BaseOptions) AssertSettingsAgree<Nonupeipe, NonupeipeOptions>(relic, 100);
    }

    [TestMethod]
    public void Tanx_EitherIsBothSettings()
    {
        foreach (var relic in Tanx.BaseOptions) AssertSettingsAgree<Tanx, TanxOptions>(relic, 100);
    }

    [TestMethod]
    public void Pael_EitherIsBothSettings()
    {
        foreach (var relic in new[] { PaelOptions.PaelsWing, PaelOptions.PaelsGrowth, PaelOptions.PaelsEye, PaelOptions.PaelsBlood, PaelOptions.PaelsHorn })
            AssertSettingsAgree<Pael, PaelOptions>(relic, 100);
    }

    [TestMethod]
    public void Tezcatara_EitherIsBothSettings()
    {
        foreach (var relic in new[] { TezcataraOptions.VeryHotCocoa, TezcataraOptions.YummyCookie, TezcataraOptions.Storybook })
            AssertSettingsAgree<Tezcatara, TezcataraOptions>(relic, 100);
    }

    /// <summary>
    /// One pick from a list scales a single draw by the list's length, so a relic early in the list
    /// is offered for the same draws whether or not a relic is appended after it: "either" costs
    /// nothing for these.
    /// </summary>
    [TestMethod]
    public void PickedFirstEntries_EitherLosesNoSeeds()
    {
        var either = All(ConditionAssumption.Either);
        var pael = new Pael { Conditions = either };
        var tezcatara = new Tezcatara { Conditions = either };
        var legacyPael = new Pael();
        var legacyTezcatara = new Tezcatara();

        foreach (var seed in Seeds)
        {
            Assert.AreEqual(legacyPael.CheckOptions(seed, PaelOptions.PaelsWing), pael.CheckOptions(seed, PaelOptions.PaelsWing));
            Assert.AreEqual(legacyPael.CheckOptions(seed, PaelOptions.PaelsGrowth), pael.CheckOptions(seed, PaelOptions.PaelsGrowth));
            Assert.AreEqual(legacyPael.CheckOptions(seed, PaelOptions.PaelsEye), pael.CheckOptions(seed, PaelOptions.PaelsEye));
            Assert.AreEqual(legacyTezcatara.CheckOptions(seed, TezcataraOptions.VeryHotCocoa), tezcatara.CheckOptions(seed, TezcataraOptions.VeryHotCocoa));
        }
    }

    [TestMethod]
    public void Orobas_OnlyRelicLeftInListThreeIsAlwaysOffered()
    {
        var orobas = new Orobas
        {
            Conditions = AncientConditionSettings.Default.With(AncientCondition.TouchOfOrobas, ConditionAssumption.NotMet)
        };

        foreach (var seed in Seeds.Take(500))
        {
            Assert.IsTrue(orobas.CheckOptions(seed, OrobasOptions.ArchaicTooth), $"seed {seed}");
            Assert.IsFalse(orobas.CheckOptions(seed, OrobasOptions.TouchOfOrobas) &&
                           !new Orobas().CheckOptions(seed, OrobasOptions.TouchOfOrobas),
                "wanting Touch of Orobas treats its own condition as met");
        }
    }
}
