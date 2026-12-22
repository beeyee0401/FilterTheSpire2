using FilterTheSpire2.Code.Ancients.Config;
using FilterTheSpire2.Code.Filters;
using FilterTheSpire2.Code.SeedSearcher.GpuSearch;
using FilterTheSpire2.Gpu;
using FilterTheSpire2Tests.FilterTests;

namespace FilterTheSpire2Tests.AncientTests;

/// <summary>
/// The GPU ancient stages the plan builder makes for each condition setting, run on the host,
/// against the mod's real CPU ancient code (which uses the game's own RNG and shuffle). This is
/// the same comparison the in-game self-test makes before it trusts a stage.
/// </summary>
[TestClass]
public class AncientConditionGpuPlanTests
{
    private static readonly ulong[] RunSeeds = MakeSeeds(3000);

    private static ulong[] MakeSeeds(int count)
    {
        var random = new Random(17);
        return Enumerable.Range(0, count).Select(_ => (ulong)random.NextInt64()).ToArray();
    }

    private static IEnumerable<(Ancient Ancient, Enum Relic, int Act)> Targets()
    {
        foreach (var r in new[] { NonupeipeOptions.SignetRing, NonupeipeOptions.BlessedAntler, NonupeipeOptions.BeautifulBracelet })
            yield return (Ancient.Nonupeipe, r, 3);
        foreach (var r in new[] { TanxOptions.WarHammer, TanxOptions.TriBoomerang })
            yield return (Ancient.Tanx, r, 3);
        foreach (var r in new[] { PaelOptions.PaelsWing, PaelOptions.PaelsClaw, PaelOptions.PaelsTooth, PaelOptions.PaelsGrowth, PaelOptions.PaelsBlood, PaelOptions.PaelsLegion })
            yield return (Ancient.Pael, r, 2);
        foreach (var r in new[] { TezcataraOptions.YummyCookie, TezcataraOptions.NutritiousSoup })
            yield return (Ancient.Tezcatara, r, 2);
        foreach (var r in new[] { OrobasOptions.TouchOfOrobas, OrobasOptions.ArchaicTooth, OrobasOptions.GlassEye })
            yield return (Ancient.Orobas, r, 2);
    }

    [TestMethod]
    public void GpuStagesMatchCpuForEveryConditionSetting()
    {
        foreach (var assumption in Enum.GetValues<ConditionAssumption>())
        {
            var settings = new AncientConditionSettings(
                Enum.GetValues<AncientCondition>().ToDictionary(c => c, _ => assumption));

            foreach (var (ancient, relic, act) in Targets())
            {
                var filter = new AncientRelicFilter(ancient, relic, act, settings);
                var build = GpuPlanBuilder.Build(FilterTestHelpers.Request(filters: [filter]));
                var check = build.Checks.Single();
                var stage = check.Stage == GpuStageId.Ancient1 ? build.Plan.Ancient1 : build.Plan.Ancient2;
                var label = $"{relic} ({assumption})";

                Assert.AreNotEqual(0, stage.Kind, $"{label}: no stage built");

                foreach (var runSeed in RunSeeds)
                {
                    Assert.AreEqual(
                        check.Cpu("", runSeed),
                        GpuFilterStages.AncientOffers(runSeed, stage, build.Plan.ShuffleOneDraw),
                        $"{label}: run seed {runSeed:X16}");
                }
            }
        }
    }
}
