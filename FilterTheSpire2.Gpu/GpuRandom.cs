using System.Runtime.CompilerServices;

namespace FilterTheSpire2.Gpu;

/// <summary>
/// Kernel-side equivalent of the game's <c>Rng</c> / <c>MegaRandom</c> (xoshiro256**), as a
/// mutable struct so it can live in GPU registers. Kernels cannot allocate, so the game's
/// classes cannot be used there.
///
/// It is also an ordinary struct on the host, which is how <see cref="GpuEngine"/> checks that a
/// device reproduces the host's double-precision arithmetic bit for bit, and how the mod's
/// self-test compares it against the real game code before trusting a device.
///
/// PROVENANCE / LICENSING
/// ----------------------
/// Adapted from StS2-Multiplayer-Seed-Finder (src/Sts2.SeedFinder.Gpu/GpuRandom.cs),
/// Copyright (c) 2026 Alejandro Gonzalez-Anleo Alonso, MIT License:
/// https://github.com/AlejandroGA-GHUB/StS2-Multiplayer-Seed-Finder
///
/// The xoshiro256** algorithm was written in 2018 by David Blackman and Sebastiano Vigna
/// (vigna@acm.org) and dedicated to the public domain under CC0:
/// http://creativecommons.org/publicdomain/zero/1.0/
///
/// The C# shape (state layout, bounding, splitmix64 seeding) follows the Redzen library, which
/// StS2 also derives from: https://github.com/colgreen/Redzen
///     Copyright 2015-2023 Colin D. Green. MIT License.
/// </summary>
public struct GpuRandom
{
    /// <summary>2^-53, the step that makes <see cref="NextDouble"/> exact.</summary>
    private const double IncrDouble = 1.1102230246251565E-16;

    private ulong _s0, _s1, _s2, _s3;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ulong Splitmix64(ref ulong x)
    {
        ulong n = (x += 11400714819323198485uL);
        n = (n ^ (n >> 30)) * 13787848793156543929uL;
        n = (n ^ (n >> 27)) * 10723151780598845931uL;
        return n ^ (n >> 31);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public GpuRandom(ulong seed)
    {
        _s0 = Splitmix64(ref seed);
        _s1 = Splitmix64(ref seed);
        _s2 = Splitmix64(ref seed);
        _s3 = Splitmix64(ref seed);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ulong Rotl(ulong x, int r) => (x << r) | (x >> (64 - r));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ulong NextULong()
    {
        ulong s = _s0, s2 = _s1, s3 = _s2, s4 = _s3;
        ulong result = Rotl(s2 * 5, 7) * 9;
        ulong num = s2 << 17;
        s3 ^= s;
        s4 ^= s2;
        s2 ^= s3;
        s ^= s4;
        s3 ^= num;
        s4 = Rotl(s4, 45);
        _s0 = s; _s1 = s2; _s2 = s3; _s3 = s4;
        return result;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double NextDouble() => (NextULong() >> 11) * IncrDouble;

    /// <summary>
    /// <c>Rng.NextInt(max)</c>. The game bounds through the double (multiply and truncate), not
    /// by rejection sampling, so this must be reproduced exactly or seeds silently desync.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int NextInt(int maxExclusive) => (int)(NextDouble() * maxExclusive);

    /// <summary><c>Rng.NextBool()</c>, which is <c>NextInt(2) == 0</c>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool NextBool() => NextInt(2) == 0;

    /// <summary>
    /// <c>Rng.NextFloat()</c>: one draw, the double rounded to float. Returned widened back to
    /// double so comparisons against the game's double constants round exactly as in C#.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double NextFloat() => (float)NextDouble();

    /// <summary>
    /// Where the entry at <paramref name="pos"/> of a <paramref name="length"/>-long list ends up
    /// after the game's <c>UnstableShuffle</c> on this stream, without shuffling anything: the
    /// shuffle is a descending Fisher-Yates, so one index can be followed through its swaps.
    ///
    /// <paramref name="oneDraw"/> selects between the two shuffle implementations the game has
    /// shipped: non-zero runs the swaps on a fresh stream seeded by ONE draw of this stream (newer
    /// builds); zero draws every swap from this stream (length - 1 draws). The mod's self-test
    /// works out which one the installed game uses.
    /// </summary>
    public int FollowShuffle(int length, int pos, int oneDraw)
    {
        if (oneDraw != 0)
        {
            var swaps = new GpuRandom(NextULong());
            return swaps.FollowSwaps(length, pos);
        }

        return FollowSwaps(length, pos);
    }

    private int FollowSwaps(int length, int pos)
    {
        for (int n = length - 1; n >= 1; n--)
        {
            int k = NextInt(n + 1);
            if (pos == k) pos = n;
            else if (pos == n) pos = k;
        }

        return pos;
    }

    /// <summary>
    /// <see cref="FollowShuffle"/> for up to three entries of the same list at once (pass -1 for an
    /// unused one; -1 never moves).
    /// </summary>
    public void FollowShuffle3(int length, ref int a, ref int b, ref int c, int oneDraw)
    {
        if (oneDraw != 0)
        {
            var swaps = new GpuRandom(NextULong());
            swaps.FollowSwaps3(length, ref a, ref b, ref c);
            return;
        }

        FollowSwaps3(length, ref a, ref b, ref c);
    }

    private void FollowSwaps3(int length, ref int a, ref int b, ref int c)
    {
        for (int n = length - 1; n >= 1; n--)
        {
            int k = NextInt(n + 1);
            if (a == k) a = n; else if (a == n) a = k;
            if (b == k) b = n; else if (b == n) b = k;
            if (c == k) c = n; else if (c == n) c = k;
        }
    }

    /// <summary>
    /// Really shuffles a short list of indices 0..<paramref name="length"/>-1 (at most 16), packed
    /// four bits per entry, for when the question is "what lands at the front" rather than "where
    /// does this entry go". Entry <c>i</c> of the result is <c>(packed &gt;&gt; 4i) &amp; 0xF</c>.
    /// </summary>
    public ulong ShufflePacked(int length, int oneDraw)
    {
        ulong packed = 0;
        for (int i = 0; i < length; i++) packed |= (ulong)i << (4 * i);

        if (oneDraw != 0)
        {
            var swaps = new GpuRandom(NextULong());
            return swaps.SwapPacked(packed, length);
        }

        return SwapPacked(packed, length);
    }

    private ulong SwapPacked(ulong packed, int length)
    {
        for (int n = length - 1; n >= 1; n--)
        {
            int k = NextInt(n + 1);
            ulong vn = (packed >> (4 * n)) & 0xF;
            ulong vk = (packed >> (4 * k)) & 0xF;
            packed &= ~((0xFUL << (4 * n)) | (0xFUL << (4 * k)));
            packed |= (vk << (4 * n)) | (vn << (4 * k));
        }

        return packed;
    }

    /// <summary>Advances this stream exactly as a shuffle of <paramref name="length"/> would.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void BurnShuffle(int length, int oneDraw)
    {
        if (oneDraw != 0) NextULong();
        else if (length > 1) Burn(length - 1);
    }

    /// <summary>Advance without using the values.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Burn(int draws)
    {
        for (int i = 0; i < draws; i++) NextULong();
    }

    /// <summary>
    /// The game's named-stream constructor, <c>new Rng(seed, name)</c>, which is
    /// <c>seed + hash(name)</c>. Kernels have no strings, so the name is hashed on the host (by the
    /// game's own hash function) and passed in as a constant.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static GpuRandom Named(ulong seed, ulong nameHash) => new(unchecked(seed + nameHash));
}
