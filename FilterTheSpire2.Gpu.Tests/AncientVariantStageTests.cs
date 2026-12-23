namespace FilterTheSpire2.Gpu.Tests;

/// <summary>
/// Ancient stages with alternate versions of the wanted list (a conditional relic in or out of
/// the pool), on the device, against a list simulation that checks every version in full.
/// </summary>
[TestClass]
public sealed class AncientVariantStageTests
{
    private const ulong NameHash = 0x1357_9BDF_2468_ACE0UL;
    private const int Seeds = 3000;

    private static GpuEngine? _engine;
    private static GpuSeedScan? _scan;
    private static ulong[] _runSeeds = [];

    [ClassInitialize]
    public static void Init(TestContext _)
    {
        _engine = GpuEngine.TryCreate(out var status, Environment.GetEnvironmentVariable("FTS2_TEST_GPU") ?? "cpu");
        Assert.IsNotNull(_engine, status.ToString());
        _scan = new GpuSeedScan(_engine);

        var random = new Random(13);
        _runSeeds = Enumerable.Range(0, Seeds).Select(_ => (ulong)random.NextInt64()).ToArray();
    }

    [ClassCleanup]
    public static void Cleanup()
    {
        _scan?.Dispose();
        _engine?.Dispose();
    }

    private static List<int> Shuffled(IReadOnlyList<int> list, ref GpuRandom rng, int oneDraw)
    {
        var result = list.ToList();
        var swaps = oneDraw != 0 ? new GpuRandom(rng.NextULong()) : rng;
        for (var n = result.Count - 1; n >= 1; n--)
        {
            var k = swaps.NextInt(n + 1);
            (result[n], result[k]) = (result[k], result[n]);
        }

        if (oneDraw == 0) rng = swaps;
        return result;
    }

    private static int AssertMatches(string label, GpuFilterPlan plan, Func<ulong, bool> reference)
    {
        var device = _scan!.ProbeAccepts(_runSeeds, plan, []);
        var accepted = 0;
        for (var i = 0; i < _runSeeds.Length; i++)
        {
            var expected = reference(_runSeeds[i]);
            Assert.AreEqual(expected, device[i], $"{label}: run seed {_runSeeds[i]:X16}");
            if (expected) accepted++;
        }

        return accepted;
    }

    [TestMethod]
    public void ShuffleTakeVariantsMatchesEveryVersion()
    {
        int[] withConditional = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10];
        int[] without = [1, 2, 3, 4, 5, 6, 7, 8, 9];
        int[][] variants = [withConditional, without];

        foreach (var oneDraw in new[] { 1, 0 })
        foreach (var target in without)
        {
            var plan = new GpuFilterPlan
            {
                ShuffleOneDraw = oneDraw,
                Ancient1 = GpuStageBuilder.ShuffleTakeVariants(NameHash, 0, variants, 3, target),
            };

            var accepted = AssertMatches($"target {target} oneDraw {oneDraw}", plan, s => variants.All(v =>
            {
                var rng = GpuRandom.Named(s, NameHash);
                return Shuffled(v, ref rng, oneDraw).Take(3).Contains(target);
            }));
            Assert.IsGreaterThan(0, accepted, $"target {target}: never accepted");
        }
    }

    [TestMethod]
    public void PickListsVariantsMatchesEveryVersion()
    {
        // Pael's pool 2 with Claw (2) and Tooth (3) each in or out; 1 is Wing, 4 is Growth.
        int[][][] variants =
        [
            [[7, 8, 9], [1, 2, 3, 1, 2, 3, 4], [5, 6, 10]],
            [[7, 8, 9], [1, 2, 1, 2, 4], [5, 6]],
            [[7, 8, 9], [1, 3, 1, 3, 4], [5, 6, 10]],
            [[7, 8, 9], [1, 1, 4], [5, 6]],
        ];

        foreach (var target in new[] { 1, 4, 7 })
        {
            var stage = GpuStageBuilder.PickListsVariants(NameHash, variants, target);
            var plan = new GpuFilterPlan { Ancient1 = stage };

            var accepted = AssertMatches($"target {target}", plan, s => variants.All(lists =>
            {
                var rng = GpuRandom.Named(s, NameHash);
                return lists.Any(l => l[rng.NextInt(l.Length)] == target);
            }));
            Assert.IsGreaterThan(0, accepted, $"target {target}: never accepted");
        }

        // Claw (2) is missing from two versions, so it can never be guaranteed.
        Assert.AreEqual((int)GpuAncientKind.Never, GpuStageBuilder.PickListsVariants(NameHash, variants, 2).Kind);
    }

    [TestMethod]
    public void PickListsVariantsDropsVersionsThatChangeNothing()
    {
        // Only the last list differs, and the target is in the first.
        int[][][] variants = [[[1, 2], [3, 4], [5, 6]], [[1, 2], [3, 4], [5]]];

        Assert.AreEqual(0, GpuStageBuilder.PickListsVariants(NameHash, variants, 1).AltCount);
    }

    [TestMethod]
    public void OrobasListThreeVariantsMatchesEveryVersion()
    {
        int[] list1 = [1, 2];
        const int prismatic = 3, seaGlass = 4;
        int[] list2 = [5, 6, 7, 8];
        int[][] list3Variants = [[9, 10], [10]];

        foreach (var target in new[] { 10, 5 })
        {
            var plan = new GpuFilterPlan
            {
                Ancient2 = GpuStageBuilder.Orobas(NameHash, 1, -1, list1, prismatic, seaGlass, list2, list3Variants, target),
            };

            var accepted = AssertMatches($"target {target}", plan, s => list3Variants.All(list3 =>
            {
                var rng = GpuRandom.Named(s, NameHash);
                rng.NextInt(1);
                var third = rng.NextFloat() < GpuFilterStages.OrobasPrismaticThreshold ? prismatic : seaGlass;
                int[][] lists = [[.. list1, third], list2, list3];
                return lists.Any(l => l[rng.NextInt(l.Length)] == target);
            }));
            Assert.IsGreaterThan(0, accepted, $"target {target}: never accepted");
        }

        // Only one relic left in list 3: always offered.
        var only = new GpuFilterPlan
        {
            Ancient2 = GpuStageBuilder.Orobas(NameHash, 1, -1, list1, prismatic, seaGlass, list2, [[10]], 10),
        };
        Assert.AreEqual(Seeds, AssertMatches("only relic", only, _ => true));
    }
}
