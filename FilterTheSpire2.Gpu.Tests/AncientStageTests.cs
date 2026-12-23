namespace FilterTheSpire2.Gpu.Tests;

/// <summary>
/// Every ancient stage, run on the device, against a plain list simulation that really builds and
/// shuffles the lists the way the mod's CPU code does. This checks the "follow one position"
/// arithmetic and the draw counts; whether the simulation matches the GAME is checked in-game by
/// the mod's self-test, against the mod's real CheckOptions code.
/// </summary>
[TestClass]
public sealed class AncientStageTests
{
    private const ulong NameHash = 0x0F1E_2D3C_4B5A_6978UL;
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

        var random = new Random(7);
        _runSeeds = Enumerable.Range(0, Seeds).Select(_ => (ulong)random.NextInt64()).ToArray();
    }

    [ClassCleanup]
    public static void Cleanup()
    {
        _scan?.Dispose();
        _engine?.Dispose();
    }

    // ---- reference simulation helpers ------------------------------------------------------

    private static void Shuffle(List<int> list, ref GpuRandom rng, int oneDraw)
    {
        if (oneDraw != 0)
        {
            var swaps = new GpuRandom(rng.NextULong());
            Swaps(list, ref swaps);
        }
        else
        {
            Swaps(list, ref rng);
        }
    }

    private static void Swaps(List<int> list, ref GpuRandom rng)
    {
        for (var n = list.Count - 1; n >= 1; n--)
        {
            var k = rng.NextInt(n + 1);
            (list[n], list[k]) = (list[k], list[n]);
        }
    }

    private static void AssertMatches(
        string label, GpuFilterPlan plan, int[] table, Func<ulong, bool> reference)
    {
        var device = _scan!.ProbeAccepts(_runSeeds, plan, table);
        var accepted = 0;
        for (var i = 0; i < _runSeeds.Length; i++)
        {
            var expected = reference(_runSeeds[i]);
            Assert.AreEqual(expected, device[i], $"{label}: run seed {_runSeeds[i]:X16}");
            if (expected) accepted++;
        }

        // Every target in these tests is offerable, so it should show up on some seeds.
        Assert.IsGreaterThan(0, accepted, $"{label}: never accepted, so the test proves little");
    }

    private static readonly int[] OneDrawModes = [1, 0];

    // ---- Neow -----------------------------------------------------------------------------

    private static readonly int[] NeowCursed = [100, 101, 102, 103, 104, 105, 106, 107, 108, 109];
    private static readonly int[] NeowPositive = [0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12];
    private const int LargeCapsule = 103;

    private static readonly Dictionary<int, int[]> NeowRemovals = new()
    {
        [100] = [5],
        [102] = [0],
        [104] = [11],
        [106] = [9, 6],
        [108] = [12],
    };

    private static readonly (int WhenTrue, int WhenFalse)[] NeowFlips = [(20, 21), (22, 23), (24, 25)];

    private static bool NeowReference(ulong runSeed, int target, int oneDraw)
    {
        var rng = GpuRandom.Named(runSeed, NameHash);
        var cursed = NeowCursed[rng.NextInt(NeowCursed.Length)];
        var positive = NeowPositive.ToList();
        if (NeowRemovals.TryGetValue(cursed, out var removed))
            positive.RemoveAll(removed.Contains);

        if (cursed != LargeCapsule) positive.Add(rng.NextBool() ? NeowFlips[0].WhenTrue : NeowFlips[0].WhenFalse);
        positive.Add(rng.NextBool() ? NeowFlips[1].WhenTrue : NeowFlips[1].WhenFalse);
        positive.Add(rng.NextBool() ? NeowFlips[2].WhenTrue : NeowFlips[2].WhenFalse);

        Shuffle(positive, ref rng, oneDraw);
        var offered = positive.Take(2).Append(cursed);
        return offered.Contains(target);
    }

    [TestMethod]
    public void NeowMatchesListSimulation()
    {
        var targets = NeowCursed.Concat(NeowPositive)
            .Concat(NeowFlips.SelectMany(f => new[] { f.WhenTrue, f.WhenFalse }));

        foreach (var oneDraw in OneDrawModes)
        foreach (var target in targets)
        {
            var table = new List<int> { -999 }; // non-zero offset, to prove the offset is honoured
            var plan = new GpuFilterPlan
            {
                ShuffleOneDraw = oneDraw,
                Neow = GpuStageBuilder.Neow(NameHash, NeowCursed, NeowPositive, NeowRemovals,
                    LargeCapsule, NeowFlips, 2, target, table),
            };

            AssertMatches($"Neow target {target} oneDraw {oneDraw}", plan, table.ToArray(),
                s => NeowReference(s, target, oneDraw));
        }
    }

    // ---- pick lists (Pael, Tezcatara) -------------------------------------------------------

    [TestMethod]
    public void PickListsMatchesListSimulation()
    {
        // Duplicates on purpose: Pael's second list holds three relics twice.
        int[][] lists = [[1, 2, 3], [4, 5, 6, 4, 5, 6, 7], [8, 9, 10]];

        foreach (var target in lists.SelectMany(l => l).Distinct())
        {
            var plan = new GpuFilterPlan { Ancient1 = GpuStageBuilder.PickLists(NameHash, lists, target) };
            AssertMatches($"PickLists target {target}", plan, [], s =>
            {
                var rng = GpuRandom.Named(s, NameHash);
                return lists.Any(l => l[rng.NextInt(l.Length)] == target);
            });
        }
    }

    // ---- Orobas ------------------------------------------------------------------------------

    [TestMethod]
    public void OrobasMatchesListSimulation()
    {
        int[] list1 = [1, 2];
        const int prismatic = 3, seaGlass = 4;
        int[] list2 = [5, 6, 7, 8];
        int[] list3 = [9, 10];

        bool Reference(ulong s, int target, int drawSize, int wantedCharacter)
        {
            var rng = GpuRandom.Named(s, NameHash);
            var character = rng.NextInt(drawSize);
            var third = rng.NextFloat() < GpuFilterStages.OrobasPrismaticThreshold ? prismatic : seaGlass;
            int[][] lists = [[.. list1, third], list2, list3];
            foreach (var list in lists)
            {
                var option = list[rng.NextInt(list.Length)];
                if (option == target && (wantedCharacter < 0 || character == wantedCharacter)) return true;
            }

            return false;
        }

        foreach (var target in new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 })
        {
            var plan = new GpuFilterPlan
            {
                Ancient2 = GpuStageBuilder.Orobas(NameHash, 1, -1, list1, prismatic, seaGlass, list2, list3, target),
            };
            AssertMatches($"Orobas target {target}", plan, [], s => Reference(s, target, 1, -1));
        }

        // Sea Glass for a specific character: a five-way character draw must land on it.
        var seaGlassPlan = new GpuFilterPlan
        {
            Ancient2 = GpuStageBuilder.Orobas(NameHash, 5, 3, list1, prismatic, seaGlass, list2, list3, seaGlass),
        };
        AssertMatches("Orobas Sea Glass for character 3", seaGlassPlan, [], s => Reference(s, seaGlass, 5, 3));
    }

    // ---- shuffle and take (Nonupeipe, Tanx) --------------------------------------------------

    [TestMethod]
    public void ShuffleTakeMatchesListSimulation()
    {
        int[] list = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10];

        foreach (var oneDraw in OneDrawModes)
        foreach (var burn in new[] { 0, 2 })
        foreach (var target in list)
        {
            var plan = new GpuFilterPlan
            {
                ShuffleOneDraw = oneDraw,
                Ancient1 = GpuStageBuilder.ShuffleTake(NameHash, burn, list, 3, target),
            };
            AssertMatches($"ShuffleTake target {target} burn {burn} oneDraw {oneDraw}", plan, [], s =>
            {
                var rng = GpuRandom.Named(s, NameHash);
                rng.Burn(burn);
                var l = list.ToList();
                Shuffle(l, ref rng, oneDraw);
                return l.Take(3).Contains(target);
            });
        }
    }

    // ---- Darv ----------------------------------------------------------------------------

    [TestMethod]
    public void DarvMatchesListSimulation()
    {
        const int dustyTome = 99;

        foreach (var length in new[] { 9, 11 }) // Darv's list differs between acts
        {
            var list = Enumerable.Range(1, length).ToArray();
            foreach (var oneDraw in OneDrawModes)
            foreach (var target in list.Append(dustyTome))
            {
                var plan = new GpuFilterPlan
                {
                    ShuffleOneDraw = oneDraw,
                    Ancient1 = GpuStageBuilder.Darv(NameHash, list, dustyTome, target),
                };
                AssertMatches($"Darv len {length} target {target} oneDraw {oneDraw}", plan, [], s =>
                {
                    var rng = GpuRandom.Named(s, NameHash);
                    foreach (var _ in list) rng.NextInt(1);
                    var l = list.ToList();
                    Shuffle(l, ref rng, oneDraw);
                    var offered = rng.NextBool() ? l.Take(2).Append(dustyTome) : l.Take(3);
                    return offered.Contains(target);
                });
            }
        }
    }

    // ---- Vakuu (pick lists of 3, 3 and 4) ----------------------------------------------------

    [TestMethod]
    public void VakuuPickListsMatchesListSimulation()
    {
        // Vakuu's shape: the game makes one NextItem per pool (GetOptionsFromThreePools), no shuffle,
        // so the shuffle mode must not change anything.
        int[][] lists = [[1, 2, 3], [4, 5, 6], [7, 8, 9, 10]];

        foreach (var oneDraw in OneDrawModes)
        foreach (var target in lists.SelectMany(l => l))
        {
            var plan = new GpuFilterPlan
            {
                ShuffleOneDraw = oneDraw,
                Ancient1 = GpuStageBuilder.PickLists(NameHash, lists, target),
            };
            AssertMatches($"Vakuu target {target} oneDraw {oneDraw}", plan, [], s =>
            {
                var rng = GpuRandom.Named(s, NameHash);
                foreach (var list in lists)
                {
                    if (list[rng.NextInt(list.Length)] == target) return true;
                }

                return false;
            });
        }
    }

    // ---- combinations and plan helpers -------------------------------------------------------

    [TestMethod]
    public void UnofferableTargetRejectsEverything()
    {
        var plan = new GpuFilterPlan { Ancient1 = GpuStageBuilder.ShuffleTake(NameHash, 0, [1, 2, 3], 2, 42) };
        Assert.AreEqual((int)GpuAncientKind.Never, plan.Ancient1.Kind);
        Assert.IsTrue(_scan!.ProbeAccepts(_runSeeds, plan, []).All(a => !a));
    }

    [TestMethod]
    public void StagesCombineAsLogicalAnd()
    {
        var table = new List<int>();
        var plan = new GpuFilterPlan
        {
            ShuffleOneDraw = 1,
            Neow = GpuStageBuilder.Neow(NameHash, NeowCursed, NeowPositive, NeowRemovals,
                LargeCapsule, NeowFlips, 2, 7, table),
            Ancient1 = GpuStageBuilder.ShuffleTake(NameHash + 1, 0, [1, 2, 3, 4, 5, 6, 7, 8, 9, 10], 3, 4),
            Ancient2 = GpuStageBuilder.PickLists(NameHash + 2, [[1, 2, 3], [4, 5, 6]], 5),
        };
        var t = table.ToArray();

        var all = _scan!.ProbeAccepts(_runSeeds, plan, t);
        var neow = _scan.ProbeAccepts(_runSeeds, plan.Only(GpuStageId.Neow), t);
        var a1 = _scan.ProbeAccepts(_runSeeds, plan.Only(GpuStageId.Ancient1), t);
        var a2 = _scan.ProbeAccepts(_runSeeds, plan.Only(GpuStageId.Ancient2), t);

        for (var i = 0; i < all.Length; i++)
            Assert.AreEqual(neow[i] && a1[i] && a2[i], all[i]);

        Assert.IsFalse(plan.Without(GpuStageId.Neow).IsActive(GpuStageId.Neow));
        Assert.IsTrue(plan.Without(GpuStageId.Neow).IsActive(GpuStageId.Ancient1));
    }
}
