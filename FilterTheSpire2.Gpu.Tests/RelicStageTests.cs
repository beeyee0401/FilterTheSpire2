namespace FilterTheSpire2.Gpu.Tests;

/// <summary>
/// The first-relic stages, run on the device, against real list shuffles done the way the mod's
/// <c>BaseRelicFilter</c> does them: a fresh up-front stream per list, fast-forwarded, then shuffled.
/// </summary>
[TestClass]
public sealed class RelicStageTests
{
    private const ulong UpFront = 0x0F1E_2D3C_4B5A_6978UL;
    private const int Seeds = 6000;

    private static GpuEngine? _engine;
    private static GpuSeedScan? _scan;
    private static ulong[] _runSeeds = [];
    private static readonly int[] OneDrawModes = [1, 0];

    // Pool sizes like the game's (shared common is the player's minus character relics).
    private static readonly int[] SharedPool = Enumerable.Range(100, 30).ToArray();
    private static readonly int[] PlayerPool = [..SharedPool, 900, 901, 902];
    private static readonly int[] ShopPool = Enumerable.Range(300, 25).ToArray();

    [ClassInitialize]
    public static void Init(TestContext _)
    {
        _engine = GpuEngine.TryCreate(out var status, Environment.GetEnvironmentVariable("FTS2_TEST_GPU") ?? "cpu");
        Assert.IsNotNull(_engine, status.ToString());
        _scan = new GpuSeedScan(_engine);

        var random = new Random(23);
        _runSeeds = Enumerable.Range(0, Seeds).Select(_ => (ulong)random.NextInt64()).ToArray();
    }

    [ClassCleanup]
    public static void Cleanup()
    {
        _scan?.Dispose();
        _engine?.Dispose();
    }

    private static List<int> Shuffled(ulong runSeed, int burn, IReadOnlyList<int> pool, int oneDraw)
    {
        var rng = GpuRandom.Named(runSeed, UpFront);
        rng.Burn(burn);
        var list = pool.ToList();
        var swaps = oneDraw != 0 ? new GpuRandom(rng.NextULong()) : rng;
        for (var n = list.Count - 1; n >= 1; n--)
        {
            var k = swaps.NextInt(n + 1);
            (list[n], list[k]) = (list[k], list[n]);
        }

        return list;
    }

    private static void AssertMatches(string label, GpuRelicStage stage, int oneDraw, Func<ulong, bool> reference, bool? expectSome = true)
    {
        // Slot 3 rather than 1, so a stage that only works in the first slot shows up.
        var plan = new GpuFilterPlan { ShuffleOneDraw = oneDraw, RelicStream = UpFront }.WithRelic(GpuStageId.Relic3, stage);
        var device = _scan!.ProbeAccepts(_runSeeds, plan, []);
        var accepted = 0;
        for (var i = 0; i < _runSeeds.Length; i++)
        {
            var expected = reference(_runSeeds[i]);
            Assert.AreEqual(expected, device[i], $"{label}: run seed {_runSeeds[i]:X16}");
            if (expected) accepted++;
        }

        if (expectSome == true) Assert.IsGreaterThan(0, accepted, $"{label}: never accepted, so the test proves little");
        else if (expectSome == false) Assert.AreEqual(0, accepted, $"{label}: expected no seed to pass");
    }

    [TestMethod]
    public void FirstInBothListsMatchesShuffles()
    {
        foreach (var oneDraw in OneDrawModes)
        foreach (var wanted in new[] { 100, 117, 129 })
        {
            var stage = GpuRelicStages.Build(wanted, [(1, SharedPool, false), (7, PlayerPool, false)]);
            AssertMatches($"first {wanted} mode {oneDraw}", stage, oneDraw, seed =>
                Shuffled(seed, 1, SharedPool, oneDraw)[0] == wanted &&
                Shuffled(seed, 7, PlayerPool, oneDraw)[0] == wanted,
                expectSome: null); // about 1 in 1,000, so some runs see none; equality is still checked
        }
    }

    /// <summary>
    /// Both lists at once are about 1 in 1,000 seeds, so check each list alone too, where plenty pass.
    /// </summary>
    [TestMethod]
    public void EachListAloneMatchesShuffles()
    {
        foreach (var oneDraw in OneDrawModes)
        foreach (var wanted in new[] { 100, 117, 129 })
        {
            AssertMatches($"shared {wanted} mode {oneDraw}",
                GpuRelicStages.Build(wanted, [(1, SharedPool, false)]), oneDraw,
                seed => Shuffled(seed, 1, SharedPool, oneDraw)[0] == wanted);

            AssertMatches($"player {wanted} mode {oneDraw}",
                GpuRelicStages.Build(wanted, [(7, PlayerPool, false)]), oneDraw,
                seed => Shuffled(seed, 7, PlayerPool, oneDraw)[0] == wanted);
        }
    }

    [TestMethod]
    public void LastInListMatchesShuffles()
    {
        foreach (var oneDraw in OneDrawModes)
        foreach (var wanted in new[] { 300, 312, 324 })
        {
            AssertMatches($"shop {wanted} mode {oneDraw}",
                GpuRelicStages.Build(wanted, [(9, ShopPool, true)]), oneDraw,
                seed => Shuffled(seed, 9, ShopPool, oneDraw)[^1] == wanted);
        }
    }

    [TestMethod]
    public void LaterPlacesMatchShuffles()
    {
        foreach (var oneDraw in OneDrawModes)
        foreach (var index in new[] { 1, 2 })
        {
            AssertMatches($"front #{index} mode {oneDraw}",
                GpuRelicStages.Build(117, [(7, PlayerPool, false)], index), oneDraw,
                seed => Shuffled(seed, 7, PlayerPool, oneDraw)[index] == 117);

            AssertMatches($"back #{index} mode {oneDraw}",
                GpuRelicStages.Build(312, [(9, ShopPool, true)], index), oneDraw,
                seed => Shuffled(seed, 9, ShopPool, oneDraw)[^(index + 1)] == 312);

            AssertMatches($"both lists #{index} mode {oneDraw}",
                GpuRelicStages.Build(117, [(1, SharedPool, false), (7, PlayerPool, false)], index), oneDraw,
                seed => Shuffled(seed, 1, SharedPool, oneDraw)[index] == 117 &&
                        Shuffled(seed, 7, PlayerPool, oneDraw)[index] == 117,
                expectSome: null);
        }
    }

    [TestMethod]
    public void RelicMissingFromAListRejectsEverything()
    {
        // A character relic: in the player's list but never in the chests' list.
        var stage = GpuRelicStages.Build(900, [(1, SharedPool, false), (7, PlayerPool, false)]);
        Assert.AreEqual((int)GpuRelicKind.Never, stage.Kind);
        AssertMatches("character relic", stage, 1, _ => false, expectSome: false);
    }
}
