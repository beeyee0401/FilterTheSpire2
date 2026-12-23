namespace FilterTheSpire2.Gpu.Tests;

/// <summary>
/// The Neow follow-up stages, run on the device, against list simulations written the way the
/// mod's CPU filters are (real lists, real removals, a dictionary of what is still wanted). As with
/// <see cref="AncientStageTests"/>, this checks the GPU arithmetic; whether the CPU filters match
/// the game is the mod's business.
/// </summary>
[TestClass]
public sealed class PayloadStageTests
{
    private const ulong StreamA = 0x1357_9BDF_0246_8ACEUL;
    private const ulong StreamB = 0x2468_ACE0_1357_9BDFUL;
    private const int Seeds = 4000;

    private static GpuEngine? _engine;
    private static GpuSeedScan? _scan;
    private static ulong[] _runSeeds = [];
    private static readonly int[] OneDrawModes = [1, 0];

    [ClassInitialize]
    public static void Init(TestContext _)
    {
        _engine = GpuEngine.TryCreate(out var status, Environment.GetEnvironmentVariable("FTS2_TEST_GPU") ?? "cpu");
        Assert.IsNotNull(_engine, status.ToString());
        _scan = new GpuSeedScan(_engine);

        var random = new Random(11);
        _runSeeds = Enumerable.Range(0, Seeds).Select(_ => (ulong)random.NextInt64()).ToArray();
    }

    [ClassCleanup]
    public static void Cleanup()
    {
        _scan?.Dispose();
        _engine?.Dispose();
    }

    private static void Shuffle<T>(List<T> list, ref GpuRandom rng, int oneDraw)
    {
        var swaps = oneDraw != 0 ? new GpuRandom(rng.NextULong()) : rng;
        for (var n = list.Count - 1; n >= 1; n--)
        {
            var k = swaps.NextInt(n + 1);
            (list[n], list[k]) = (list[k], list[n]);
        }

        if (oneDraw == 0) rng = swaps;
    }

    private static T NextItem<T>(ref GpuRandom rng, IReadOnlyList<T> list) => list[rng.NextInt(list.Count)];

    private static void AssertMatches(
        string label, GpuPayloadStage stage, List<int> table, int oneDraw, Func<ulong, bool> reference,
        bool? expectSome = true)
    {
        var plan = new GpuFilterPlan { ShuffleOneDraw = oneDraw }.WithPayload(GpuStageId.Payload3, stage);
        var device = _scan!.ProbeAccepts(_runSeeds, plan, table.ToArray());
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

    /// <summary>The CPU's "remaining wanted" multiset bookkeeping.</summary>
    private static bool AllFound(IEnumerable<int> rolled, IReadOnlyList<int> wanted)
    {
        var remaining = wanted.GroupBy(w => w).ToDictionary(g => g.Key, g => g.Count());
        foreach (var r in rolled)
        {
            if (!remaining.TryGetValue(r, out var c)) continue;
            if (c == 1) remaining.Remove(r);
            else remaining[r] = c - 1;
        }

        return remaining.Count == 0;
    }

    // ---- card picks (New Leaf, Leafy Poultice, Arcane Scroll) ------------------------------

    [TestMethod]
    public void CardPicksMatchListSimulation()
    {
        var pool = Enumerable.Range(500, 9).ToList();
        int[][] wantedSets = [[503], [500, 507], [504, 504]];

        foreach (var burn in new[] { 0, 3 })
        foreach (var count in new[] { 1, 2, 3 })
        foreach (var wanted in wantedSets)
        {
            if (wanted.Length > count) continue;
            var table = new List<int> { 9, 9 }; // something already in the table
            var stage = GpuPayloadBuilder.CardPicks(StreamA, burn, pool, count, wanted, table);

            AssertMatches($"picks burn {burn} count {count} [{string.Join(",", wanted)}]", stage, table, 1, seed =>
            {
                var rng = GpuRandom.Named(seed, StreamA);
                rng.Burn(burn);
                var rolled = Enumerable.Range(0, count).Select(_ => NextItem(ref rng, pool)).ToList();
                return AllFound(rolled, wanted);
            });
        }
    }

    [TestMethod]
    public void CardPicksOfAnUnofferedCardRejectEverything()
    {
        var table = new List<int>();
        var stage = GpuPayloadBuilder.CardPicks(StreamA, 0, [1, 2, 3], 2, [4], table);
        AssertMatches("unoffered", stage, table, 1, _ => false, expectSome: false);
    }

    // ---- Neow's Bones -----------------------------------------------------------------------

    private static readonly List<int> BonesOptions = Enumerable.Range(0, 10).ToList();
    private const int Kaleidoscope = 6;
    private static readonly List<int> Curses = [900, 901, 902, 903];

    [TestMethod]
    public void NeowsBonesMatchesListSimulation()
    {
        var cases = new (int[] Wanted, bool InOrder, int? Curse)[]
        {
            ([2], false, null),
            ([2, 5], false, null),
            ([2, 5], true, null),
            ([], false, 902),
            ([3], false, 900),
            ([Kaleidoscope], false, null),
            ([1, 8], false, 903),
            ([Kaleidoscope], false, 901),
        };

        foreach (var oneDraw in OneDrawModes)
        foreach (var (wanted, inOrder, curse) in cases)
        {
            var stage = GpuPayloadBuilder.NeowsBones(StreamA, BonesOptions, wanted, inOrder, Kaleidoscope, 2, Curses, curse);
            var label = $"bones [{string.Join(",", wanted)}] order {inOrder} curse {curse} mode {oneDraw}";

            AssertMatches(label, stage, [], oneDraw, seed =>
            {
                var rng = GpuRandom.Named(seed, StreamA);
                var options = BonesOptions.ToList();
                Shuffle(options, ref rng, oneDraw);
                var chosen = options.Take(2).ToList();

                if (chosen.Contains(Kaleidoscope)) rng.Burn(2);
                var curseOk = curse == null || NextItem(ref rng, Curses) == curse;

                var optionsOk = wanted.Length switch
                {
                    0 => true,
                    1 => chosen.Contains(wanted[0]),
                    _ when inOrder => wanted.SequenceEqual(chosen),
                    _ => wanted.All(chosen.Contains),
                };

                return optionsOk && curseOk;
            });
        }
    }

    // ---- capsules ---------------------------------------------------------------------------

    private static readonly int[][] RelicPools =
    [
        [10, 11, 12, 13, 14, 15],
        [20, 21, 22, 23, 24],
        [30, 31, 32, 33],
    ];

    private static readonly int[] RelicPoolBurns = [7, 6, 8];

    [TestMethod]
    public void CapsuleRelicsMatchListSimulation()
    {
        int[][] wantedSets = [[12], [21, 11], [30, 22, 14], [33, 33]];

        foreach (var oneDraw in OneDrawModes)
        foreach (var pulls in new[] { 1, 2, 3 })
        foreach (var wanted in wantedSets)
        {
            var table = new List<int> { 4 };
            var stage = GpuPayloadBuilder.CapsuleRelics(
                StreamA, 2, StreamB, RelicPools, RelicPoolBurns, 0.5f, 0.83f,
                Math.Min(pulls, wanted.Length), wanted, table);
            var label = $"capsule pulls {pulls} [{string.Join(",", wanted)}] mode {oneDraw}";

            AssertMatches(label, stage, table, oneDraw, seed =>
            {
                var pools = new List<List<int>>();
                for (var r = 0; r < 3; r++)
                {
                    var up = GpuRandom.Named(seed, StreamB);
                    up.Burn(RelicPoolBurns[r]);
                    var pool = RelicPools[r].ToList();
                    Shuffle(pool, ref up, oneDraw);
                    pools.Add(pool);
                }

                var rewards = GpuRandom.Named(seed, StreamA);
                rewards.Burn(2);
                var generated = new List<int>();
                for (var i = 0; i < pulls; i++)
                {
                    var roll = rewards.NextFloat();
                    var rarity = roll < 0.5f ? 0 : roll < 0.83f ? 1 : 2;
                    var relic = pools[rarity][0];
                    foreach (var p in pools) p.Remove(relic);
                    generated.Add(relic);
                }

                var check = generated.Take(wanted.Length).ToHashSet();
                return wanted.All(check.Contains);
            }, expectSome: null); // three exact relics in three pulls is rare; equality still checked
        }
    }

    // ---- potions ----------------------------------------------------------------------------

    private static readonly (int Id, int Rarity)[] PotionPool =
    [
        (1, 2), (2, 0), (3, 2), (4, 1), (5, 2), (6, 1), (7, 0), (8, 2), (9, 1), (10, 2), (11, 2),
    ];

    [TestMethod]
    public void PotionsMatchListSimulation()
    {
        const double rareAtMost = 0.10000000149011612;
        const double uncommonAtMost = 0.3499999940395355;
        int[] ByRarity(int r) => PotionPool.Where(p => p.Rarity == r).Select(p => p.Id).ToArray();

        var cases = new (int Count, int[] Wanted, bool FirstOnly)[]
        {
            (2, [3], false), (2, [4, 8], false), (2, [2], false), (2, [5, 5], false), (1, [6], true), (1, [10], true),
        };

        foreach (var burn in new[] { 0, 9 })
        foreach (var (count, wanted, firstOnly) in cases)
        {
            var table = new List<int> { 1, 2, 3 };
            var stage = GpuPayloadBuilder.Potions(
                StreamA, burn, count, ByRarity(0), ByRarity(1), ByRarity(2),
                rareAtMost, uncommonAtMost, wanted, firstOnly, table);

            AssertMatches($"potions {count} [{string.Join(",", wanted)}] first {firstOnly} burn {burn}", stage, table, 1, seed =>
            {
                var rng = GpuRandom.Named(seed, StreamA);
                rng.Burn(burn);
                var pool = PotionPool.ToList();
                var generated = new List<int>();
                for (var i = 0; i < count; i++)
                {
                    var roll = rng.NextFloat();
                    var rarity = roll <= rareAtMost ? 0 : roll <= uncommonAtMost ? 1 : 2;
                    var candidates = pool.Where(p => p.Rarity == rarity).ToList();
                    var picked = NextItem(ref rng, candidates);
                    generated.Add(picked.Id);
                    pool.Remove(picked);
                }

                return firstOnly ? generated[0] == wanted[0] : wanted.All(generated.Contains);
            });
        }
    }

    // ---- card rewards -----------------------------------------------------------------------

    private const int Common = 1, Uncommon = 2, Rare = 3;

    /// <summary>Character pools: a few cards each, one of them missing commons to exercise the rarity mapping.</summary>
    private static readonly GpuPayloadBuilder.CardPool[] CharacterPools =
    [
        Pool(100, true),
        Pool(200, true),
        Pool(300, false),
        Pool(400, true),
        Pool(500, true),
    ];

    private static GpuPayloadBuilder.CardPool Pool(int baseId, bool hasCommons)
    {
        var cards = new List<GpuPayloadBuilder.PoolCard>();
        if (hasCommons) cards.AddRange(Enumerable.Range(0, 4).Select(i => new GpuPayloadBuilder.PoolCard(baseId + i, Common)));
        cards.AddRange(Enumerable.Range(10, 3).Select(i => new GpuPayloadBuilder.PoolCard(baseId + i, Uncommon)));
        cards.AddRange(Enumerable.Range(20, 2).Select(i => new GpuPayloadBuilder.PoolCard(baseId + i, Rare)));
        return new GpuPayloadBuilder.CardPool(cards, Rare, Uncommon, hasCommons ? Common : Uncommon);
    }

    private static int RarityOf(GpuPayloadBuilder.CardPool pool, int rolled) =>
        rolled == 0 ? pool.RareBecomes : rolled == 1 ? pool.UncommonBecomes : pool.CommonBecomes;

    private static bool CardRewardReference(
        ulong seed, int rewards, int cardsPerReward, IReadOnlyList<GpuPayloadBuilder.CardPool> pools, bool shuffled,
        float rareBelow, float uncommonBelow, int[] wanted, int burn, int burn2, int oneDraw)
    {
        var rng = GpuRandom.Named(seed, StreamA);
        rng.Burn(burn);
        var poolRng = GpuRandom.Named(seed, StreamB);
        poolRng.Burn(burn2);

        var remaining = wanted.GroupBy(w => w).ToDictionary(g => g.Key, g => g.Count());
        var matched = new List<int>();
        for (var i = 0; i < rewards; i++)
        {
            var blacklist = new HashSet<(int Pool, GpuPayloadBuilder.PoolCard Card)>();
            var order = Enumerable.Range(0, pools.Count).ToList();
            if (shuffled) Shuffle(order, ref poolRng, oneDraw);

            for (var j = 0; j < cardsPerReward; j++)
            {
                var poolIndex = shuffled ? order[j] : 0;
                var pool = pools[poolIndex];
                var roll = rng.NextFloat();
                var rarity = RarityOf(pool, roll < rareBelow ? 0 : roll < uncommonBelow ? 1 : 2);
                var candidates = pool.Cards.Where(c => c.Rarity == rarity && !blacklist.Contains((poolIndex, c))).ToList();
                var card = NextItem(ref rng, candidates);
                if (remaining.TryGetValue(card.Card, out var count) && count > 0)
                {
                    remaining[card.Card]--;
                    matched.Add(i);
                }

                blacklist.Add((poolIndex, card));
                rng.NextFloat();
            }
        }

        return remaining.Values.All(v => v == 0) && matched.Distinct().Count() == matched.Count;
    }

    [TestMethod]
    public void ShuffledCardRewardsMatchListSimulation()
    {
        // Kaleidoscope: two rewards of three, each card from its own shuffled character pool.
        const float rare = 0.03f, uncommon = rare + 0.37f;
        int[][] wantedSets = [[110], [312], [101, 420], [111, 111], [520]];

        foreach (var oneDraw in OneDrawModes)
        foreach (var wanted in wantedSets)
        {
            var table = new List<int> { 0 };
            var stage = GpuPayloadBuilder.CardRewards(
                StreamA, 4, StreamB, 2, 2, 3, CharacterPools, true, rare, uncommon, wanted, table);
            AssertMatches($"kaleidoscope [{string.Join(",", wanted)}] mode {oneDraw}", stage, table, oneDraw, seed =>
                CardRewardReference(seed, 2, 3, CharacterPools, true, rare, uncommon, wanted, 4, 2, oneDraw));
        }
    }

    [TestMethod]
    public void SinglePoolCardRewardsMatchListSimulation()
    {
        // Lost Coffer (3 cards, character pool) and Lead Paperweight (2 cards, a pool with no commons).
        const float rare = 0.0149f, uncommon = rare + 0.37f;
        var cases = new (int Cards, GpuPayloadBuilder.CardPool Pool, int[] Wanted)[]
        {
            (3, CharacterPools[0], [102]),
            (3, CharacterPools[0], [121]),
            (2, CharacterPools[2], [311]),
            (2, CharacterPools[2], [320]),
        };

        foreach (var (cards, pool, wanted) in cases)
        {
            var table = new List<int>();
            var stage = GpuPayloadBuilder.CardRewards(
                StreamA, 0, StreamB, 0, 1, cards, [pool], false, rare, uncommon, wanted, table);
            AssertMatches($"single pool {cards} [{string.Join(",", wanted)}]", stage, table, 1, seed =>
                CardRewardReference(seed, 1, cards, [pool], false, rare, uncommon, wanted, 0, 0, 1));
        }
    }
}
