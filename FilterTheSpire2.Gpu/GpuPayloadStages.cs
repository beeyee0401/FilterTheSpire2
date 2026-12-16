using System.Runtime.InteropServices;
using ILGPU;

namespace FilterTheSpire2.Gpu;

/// <summary>The shapes of Neow follow-up filters. Parameters per kind are documented on each builder in <see cref="GpuPayloadBuilder"/>.</summary>
public enum GpuPayloadKind
{
    None = 0,

    /// <summary>New Leaf, Leafy Poultice, Arcane Scroll: N picks from one card pool.</summary>
    CardPicks = 1,

    /// <summary>Neow's Bones: which two relics (a shuffle) and which curse.</summary>
    NeowsBones = 2,

    /// <summary>Small / Large Capsule: relics pulled from the front of shuffled rarity pools.</summary>
    CapsuleRelics = 3,

    /// <summary>Phial Holster, Lost Coffer's potion: rolled potions.</summary>
    Potions = 4,

    /// <summary>Lost Coffer, Lead Paperweight, Kaleidoscope: card rewards.</summary>
    CardRewards = 5,

    /// <summary>The wanted thing can never come up: reject every seed.</summary>
    Never = 6,
}

/// <summary>
/// One Neow follow-up stage. Generic slots so that one struct covers every kind; what each slot
/// means is documented on the matching <see cref="GpuPayloadBuilder"/> method.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
public struct GpuPayloadStage
{
    /// <summary>A <see cref="GpuPayloadKind"/>; 0 when the stage is off.</summary>
    public int Kind;

    public ulong Stream;
    public ulong Stream2;
    public int Burn;
    public int Burn2;
    public int A, B, C, D, E, F, G;
    public int TableOffset;
    public double T0, T1;
}

/// <summary>The kernels for <see cref="GpuPayloadStage"/>. Every one mirrors a CPU filter in the mod.</summary>
public static class GpuPayloadStages
{
    public static bool Accepts(ulong runSeed, in GpuPayloadStage s, int oneDraw, ArrayView<int> t)
    {
        switch (s.Kind)
        {
            case (int)GpuPayloadKind.CardPicks: return CardPicks(runSeed, s, t);
            case (int)GpuPayloadKind.NeowsBones: return NeowsBones(runSeed, s, oneDraw);
            case (int)GpuPayloadKind.CapsuleRelics: return CapsuleRelics(runSeed, s, oneDraw, t);
            case (int)GpuPayloadKind.Potions: return Potions(runSeed, s, t);
            case (int)GpuPayloadKind.CardRewards: return CardRewards(runSeed, s, oneDraw, t);
            case (int)GpuPayloadKind.Never: return false;
            default: return true; // unknown: never reject on a guess
        }
    }

    /// <summary>Mirrors <c>BaseCardTransformFilter</c> (and Arcane Scroll, which has the same shape).</summary>
    private static bool CardPicks(ulong runSeed, in GpuPayloadStage s, ArrayView<int> t)
    {
        var rng = GpuRandom.Named(runSeed, s.Stream);
        rng.Burn(s.Burn);

        bool gotA = false, gotB = s.C < 0;
        for (int i = 0; i < s.A; i++)
        {
            int card = t[s.TableOffset + rng.NextInt(s.D)];
            if (card == s.B && !gotA) gotA = true;
            else if (card == s.C && !gotB) gotB = true;
        }

        return gotA && gotB;
    }

    /// <summary>Mirrors <c>NeowsBonesFilter</c>.</summary>
    private static bool NeowsBones(ulong runSeed, in GpuPayloadStage s, int oneDraw)
    {
        var rng = GpuRandom.Named(runSeed, s.Stream);
        int a = s.B, b = s.C, kaleidoscope = s.E;
        rng.FollowShuffle3(s.A, ref a, ref b, ref kaleidoscope, oneDraw);

        bool optionsMatch =
            s.B < 0 ? true :
            s.C < 0 ? a < 2 :
            s.D != 0 ? a == 0 && b == 1 :
            a < 2 && b < 2;
        if (!optionsMatch) return false;

        if (s.F < 0) return true;

        // Kaleidoscope's own rolls come off this stream before the curse.
        if (kaleidoscope >= 0 && kaleidoscope < 2) rng.Burn(s.Burn);

        return rng.NextInt(s.G) == s.F;
    }

    /// <summary>Mirrors <c>CapsuleRelicFilter</c> / <c>RelicRewardSimulator</c>.</summary>
    private static bool CapsuleRelics(ulong runSeed, in GpuPayloadStage s, int oneDraw, ArrayView<int> t)
    {
        // Where each wanted relic sits in its own rarity pool, after that pool's shuffle. Each
        // pool is shuffled on a fresh up-front stream fast-forwarded by a per-rarity count.
        int pos0 = WantedPoolPosition(runSeed, s, oneDraw, t, s.B, s.E);
        int pos1 = s.C >= 0 ? WantedPoolPosition(runSeed, s, oneDraw, t, s.C, s.F) : -1;
        int pos2 = s.D >= 0 ? WantedPoolPosition(runSeed, s, oneDraw, t, s.D, s.G) : -1;

        var rng = GpuRandom.Named(runSeed, s.Stream);
        rng.Burn(s.Burn);

        bool got0 = false, got1 = s.C < 0, got2 = s.D < 0;
        int pulled0 = 0, pulled1 = 0, pulled2 = 0;

        for (int i = 0; i < s.A; i++)
        {
            double roll = rng.NextFloat();
            int rarity = roll < s.T0 ? 0 : roll < s.T1 ? 1 : 2;
            int pulled = rarity == 0 ? pulled0 : rarity == 1 ? pulled1 : pulled2;

            if (rarity == s.B && pulled == pos0) got0 = true;
            if (rarity == s.C && pulled == pos1) got1 = true;
            if (rarity == s.D && pulled == pos2) got2 = true;

            if (rarity == 0) pulled0++;
            else if (rarity == 1) pulled1++;
            else pulled2++;
        }

        return got0 && got1 && got2;
    }

    private static int WantedPoolPosition(ulong runSeed, in GpuPayloadStage s, int oneDraw, ArrayView<int> t, int rarity, int start)
    {
        var pool = GpuRandom.Named(runSeed, s.Stream2);
        pool.Burn(t[s.TableOffset + 2 * rarity]);
        return pool.FollowShuffle(t[s.TableOffset + 2 * rarity + 1], start, oneDraw);
    }

    /// <summary>Mirrors <c>PotionRewardSimulator.Generate</c> as Phial Holster and Lost Coffer use it.</summary>
    private static bool Potions(ulong runSeed, in GpuPayloadStage s, ArrayView<int> t)
    {
        var rng = GpuRandom.Named(runSeed, s.Stream);
        rng.Burn(s.Burn);

        // Table: three rarity counts (rare, uncommon, common), then each rarity's potions in pool order.
        int first = -1, firstRarity = -1;
        bool gotA = false, gotB = s.C < 0;

        for (int g = 0; g < s.A; g++)
        {
            double roll = rng.NextFloat();
            int rarity = roll <= s.T0 ? 0 : roll <= s.T1 ? 1 : 2;

            int start = s.TableOffset + 3;
            for (int r = 0; r < rarity; r++) start += t[s.TableOffset + r];
            int n = t[s.TableOffset + rarity];

            int count = n - (firstRarity == rarity ? 1 : 0); // the first potion left the pool
            if (count <= 0) return true;                       // CPU would fail here; don't guess

            int k = rng.NextInt(count);
            int potion = -1;
            for (int e = 0; e < n; e++)
            {
                int candidate = t[start + e];
                if (candidate == first) continue;
                if (k == 0) { potion = candidate; break; }
                k--;
            }

            if (g == 0) { first = potion; firstRarity = rarity; }
            if (potion == s.B) gotA = true;
            if (potion == s.C) gotB = true;
        }

        // D: 1 when only the first potion counts (Lost Coffer), 0 when any of them may (Phial Holster).
        if (s.D != 0) return first == s.B;
        return gotA && gotB;
    }

    /// <summary>Mirrors <c>BaseCardRewardFilter</c> and its Kaleidoscope / Lost Coffer / Lead Paperweight pools.</summary>
    private static bool CardRewards(ulong runSeed, in GpuPayloadStage s, int oneDraw, ArrayView<int> t)
    {
        var rng = GpuRandom.Named(runSeed, s.Stream);
        rng.Burn(s.Burn);

        var poolRng = GpuRandom.Named(runSeed, s.Stream2);
        poolRng.Burn(s.Burn2);

        bool gotA = false, gotB = s.D < 0;
        int rewardA = -1, rewardB = -2;

        for (int reward = 0; reward < s.A; reward++)
        {
            // E: 1 when each card of a reward comes from a shuffled list of F character pools
            // (Kaleidoscope); 0 when every card comes from pool 0.
            ulong order = s.E != 0 ? poolRng.ShufflePacked(s.F, oneDraw) : 0UL;
            int picked0 = int.MinValue, picked1 = int.MinValue;

            for (int j = 0; j < s.B; j++)
            {
                int poolIndex = s.E != 0 ? (int)((order >> (4 * j)) & 0xF) : 0;
                int block = t[s.TableOffset + poolIndex];

                // Rarity roll; the pool maps it to the rarity it actually offers.
                double roll = rng.NextFloat();
                int rolled = roll < s.T0 ? 0 : roll < s.T1 ? 1 : 2; // rare, uncommon, common
                int rarity = t[block + rolled];

                int n = t[block + 3];
                int count = 0;
                for (int e = 0; e < n; e++)
                {
                    int at = block + 4 + 2 * e;
                    if (t[at + 1] == rarity && at != picked0 && at != picked1) count++;
                }

                if (count == 0) return true; // CPU would fail here; don't guess

                int k = rng.NextInt(count);
                // The reward's earlier cards are left out; they are remembered by table position,
                // as the CPU compares whole card entries, not ids.
                int chosenAt = -1;
                for (int e = 0; e < n; e++)
                {
                    int at = block + 4 + 2 * e;
                    if (t[at + 1] != rarity || at == picked0 || at == picked1) continue;
                    if (k == 0) { chosenAt = at; break; }
                    k--;
                }

                int chosen = t[chosenAt];

                if (chosen == s.C && !gotA) { gotA = true; rewardA = reward; }
                else if (chosen == s.D && !gotB) { gotB = true; rewardB = reward; }

                if (j == 0) picked0 = chosenAt;
                else if (j == 1) picked1 = chosenAt;

                rng.NextULong(); // the upgrade roll
            }
        }

        return gotA && gotB && (s.D < 0 || rewardA != rewardB);
    }
}

/// <summary>
/// Host-side builders for <see cref="GpuPayloadStage"/>, from plain ints (enum values). They lay
/// out each stage's table data and are what this library's tests exercise.
/// </summary>
public static class GpuPayloadBuilder
{
    /// <summary>
    /// <paramref name="count"/> picks from <paramref name="pool"/> on a stream fast-forwarded by
    /// <paramref name="burn"/>; one or two wanted cards (two equal ones mean "picked twice").
    /// Layout: A count, B/C wanted (C -1 if one), D pool size, table = the pool.
    /// </summary>
    public static GpuPayloadStage CardPicks(ulong stream, int burn, IReadOnlyList<int> pool, int count, IReadOnlyList<int> wanted, List<int> table)
    {
        if (wanted.Count is < 1 or > 2) throw new ArgumentException("one or two wanted cards", nameof(wanted));
        if (wanted.Any(w => !pool.Contains(w))) return Never();

        var stage = new GpuPayloadStage
        {
            Kind = (int)GpuPayloadKind.CardPicks,
            Stream = stream,
            Burn = burn,
            A = count,
            B = wanted[0],
            C = wanted.Count > 1 ? wanted[1] : -1,
            D = pool.Count,
            TableOffset = table.Count,
        };
        table.AddRange(pool);
        return stage;
    }

    /// <summary>
    /// Neow's Bones: <paramref name="options"/> shuffled, first two given; then a curse from
    /// <paramref name="curses"/>, after <paramref name="kaleidoscopeDraws"/> more draws when the pair
    /// holds <paramref name="kaleidoscope"/>. Layout: A list length, B/C wanted start positions (-1
    /// none), D 1 when B must be first and C second, E Kaleidoscope's start position, F wanted curse
    /// index (-1 none), G curse count, Burn the Kaleidoscope draws.
    /// </summary>
    public static GpuPayloadStage NeowsBones(
        ulong stream, IReadOnlyList<int> options, IReadOnlyList<int> wanted, bool inOrder,
        int kaleidoscope, int kaleidoscopeDraws, IReadOnlyList<int> curses, int? wantedCurse)
    {
        if (wanted.Count > 2) throw new ArgumentException("at most two wanted options", nameof(wanted));
        var positions = wanted.Select(w => options.ToList().IndexOf(w)).ToList();
        var curseIndex = wantedCurse is { } c ? curses.ToList().IndexOf(c) : -1;
        if (positions.Any(p => p < 0) || (wantedCurse != null && curseIndex < 0)) return Never();

        return new GpuPayloadStage
        {
            Kind = (int)GpuPayloadKind.NeowsBones,
            Stream = stream,
            A = options.Count,
            B = positions.Count > 0 ? positions[0] : -1,
            C = positions.Count > 1 ? positions[1] : -1,
            D = inOrder ? 1 : 0,
            E = options.ToList().IndexOf(kaleidoscope),
            F = curseIndex,
            G = curses.Count,
            Burn = kaleidoscopeDraws,
        };
    }

    /// <summary>
    /// Capsules: <paramref name="pulls"/> relics, each a rarity roll (below <paramref name="commonBelow"/>
    /// common, below <paramref name="uncommonBelow"/> uncommon, else rare) then the front of that
    /// rarity's pool. Pools (common, uncommon, rare) are each shuffled on <paramref name="poolStream"/>
    /// after <c>poolBurns[r]</c> draws. Every wanted relic must come up within the pulls.
    /// Layout: A pulls, B/C/D wanted rarities (-1 none), E/F/G their start positions, table = (burn, length) per rarity.
    /// </summary>
    public static GpuPayloadStage CapsuleRelics(
        ulong rewardStream, int rewardBurn, ulong poolStream,
        IReadOnlyList<IReadOnlyList<int>> pools, IReadOnlyList<int> poolBurns,
        float commonBelow, float uncommonBelow, int pulls, IReadOnlyList<int> wanted, List<int> table)
    {
        if (pools.Count != 3 || poolBurns.Count != 3) throw new ArgumentException("three rarity pools");
        if (wanted.Count is < 1 or > 3) throw new ArgumentException("one to three wanted relics", nameof(wanted));

        var found = new List<(int Rarity, int Position)>();
        foreach (var w in wanted)
        {
            var hit = Enumerable.Range(0, 3)
                .Select(r => (Rarity: r, Position: pools[r].ToList().IndexOf(w)))
                .FirstOrDefault(x => x.Position >= 0, (Rarity: -1, Position: -1));
            if (hit.Rarity < 0) return Never();
            found.Add(hit);
        }

        var stage = new GpuPayloadStage
        {
            Kind = (int)GpuPayloadKind.CapsuleRelics,
            Stream = rewardStream,
            Burn = rewardBurn,
            Stream2 = poolStream,
            A = pulls,
            B = found[0].Rarity,
            C = found.Count > 1 ? found[1].Rarity : -1,
            D = found.Count > 2 ? found[2].Rarity : -1,
            E = found[0].Position,
            F = found.Count > 1 ? found[1].Position : -1,
            G = found.Count > 2 ? found[2].Position : -1,
            TableOffset = table.Count,
            T0 = commonBelow,
            T1 = uncommonBelow,
        };
        for (var r = 0; r < 3; r++)
        {
            table.Add(poolBurns[r]);
            table.Add(pools[r].Count);
        }

        return stage;
    }

    /// <summary>
    /// Potions: <paramref name="count"/> rolls (at or below <paramref name="rareAtMost"/> rare, at or
    /// below <paramref name="uncommonAtMost"/> uncommon, else common), each a pick from that rarity
    /// with earlier picks removed. <paramref name="firstOnly"/>: only the first potion counts.
    /// Layout: A count, B/C wanted (-1 none), D firstOnly, table = counts (rare, uncommon, common) then ids.
    /// </summary>
    public static GpuPayloadStage Potions(
        ulong stream, int burn, int count,
        IReadOnlyList<int> rare, IReadOnlyList<int> uncommon, IReadOnlyList<int> common,
        double rareAtMost, double uncommonAtMost, IReadOnlyList<int> wanted, bool firstOnly, List<int> table)
    {
        if (wanted.Count is < 1 or > 2) throw new ArgumentException("one or two wanted potions", nameof(wanted));
        if (wanted.Any(w => !rare.Contains(w) && !uncommon.Contains(w) && !common.Contains(w))) return Never();

        var stage = new GpuPayloadStage
        {
            Kind = (int)GpuPayloadKind.Potions,
            Stream = stream,
            Burn = burn,
            A = count,
            B = wanted[0],
            C = wanted.Count > 1 ? wanted[1] : -1,
            D = firstOnly ? 1 : 0,
            TableOffset = table.Count,
            T0 = rareAtMost,
            T1 = uncommonAtMost,
        };
        table.Add(rare.Count);
        table.Add(uncommon.Count);
        table.Add(common.Count);
        table.AddRange(rare);
        table.AddRange(uncommon);
        table.AddRange(common);
        return stage;
    }

    /// <summary>One card in a pool: its id and its rarity (any int code, e.g. the game's enum value).</summary>
    public readonly record struct PoolCard(int Card, int Rarity);

    /// <summary>
    /// A card pool for <see cref="CardRewards"/>: its cards in order, and which rarity it actually
    /// offers when the roll says rare / uncommon / common (a pool lacking a rarity offers the next one).
    /// </summary>
    public sealed record CardPool(IReadOnlyList<PoolCard> Cards, int RareBecomes, int UncommonBecomes, int CommonBecomes);

    /// <summary>
    /// Card rewards: <paramref name="rewards"/> rewards of <paramref name="cardsPerReward"/> cards.
    /// Per card: a rarity roll (below <paramref name="rareBelow"/> rare, below
    /// <paramref name="uncommonBelow"/> uncommon), a pick among that rarity minus the reward's
    /// earlier cards, an upgrade roll. With <paramref name="shuffledPools"/>, each reward first
    /// shuffles the pool list on <paramref name="poolStream"/> and card <c>j</c> comes from pool <c>j</c>;
    /// otherwise every card comes from pool 0. One or two wanted cards, which must come from
    /// different rewards. Layout: A rewards, B cards per reward, C/D wanted (-1 none), E shuffled,
    /// F pool count, table = pool block offsets, then per pool (rare, uncommon, common mapping, n, n x (card, rarity)).
    /// </summary>
    public static GpuPayloadStage CardRewards(
        ulong rewardStream, int rewardBurn, ulong poolStream, int poolBurn,
        int rewards, int cardsPerReward, IReadOnlyList<CardPool> pools, bool shuffledPools,
        float rareBelow, float uncommonBelow, IReadOnlyList<int> wanted, List<int> table)
    {
        if (wanted.Count is < 1 or > 2) throw new ArgumentException("one or two wanted cards", nameof(wanted));
        if (pools.Count is < 1 or > 16) throw new ArgumentException("one to sixteen pools", nameof(pools));
        if (cardsPerReward > 3) throw new ArgumentException("at most three cards per reward", nameof(cardsPerReward));
        if (wanted.Any(w => pools.All(p => p.Cards.All(c => c.Card != w)))) return Never();

        var stage = new GpuPayloadStage
        {
            Kind = (int)GpuPayloadKind.CardRewards,
            Stream = rewardStream,
            Burn = rewardBurn,
            Stream2 = poolStream,
            Burn2 = poolBurn,
            A = rewards,
            B = cardsPerReward,
            C = wanted[0],
            D = wanted.Count > 1 ? wanted[1] : -1,
            E = shuffledPools ? 1 : 0,
            F = pools.Count,
            TableOffset = table.Count,
            // The game adds the rare and uncommon odds in float; so must we.
            T0 = rareBelow,
            T1 = uncommonBelow,
        };

        var offsets = table.Count;
        table.AddRange(new int[pools.Count]);
        for (var p = 0; p < pools.Count; p++)
        {
            table[offsets + p] = table.Count;
            var pool = pools[p];
            table.Add(pool.RareBecomes);
            table.Add(pool.UncommonBecomes);
            table.Add(pool.CommonBecomes);
            table.Add(pool.Cards.Count);
            foreach (var card in pool.Cards)
            {
                table.Add(card.Card);
                table.Add(card.Rarity);
            }
        }

        return stage;
    }

    /// <summary>A stage that rejects every seed, for a filter that can never pass.</summary>
    public static GpuPayloadStage Never() => new() { Kind = (int)GpuPayloadKind.Never };
}
