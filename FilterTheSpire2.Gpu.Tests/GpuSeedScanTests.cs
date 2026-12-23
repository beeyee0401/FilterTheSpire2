using System.IO.Hashing;
using System.Text;

namespace FilterTheSpire2.Gpu.Tests;

[TestClass]
public sealed class GpuSeedScanTests
{
    // Any constant works for these tests; in game the mod passes the game's hash of "act_selection".
    private const ulong ActNameHash = 0x1234_5678_9ABC_DEF0UL;

    private static GpuEngine? _engine;

    [ClassInitialize]
    public static void Init(TestContext _)
    {
        _engine = GpuEngine.TryCreate(out var status, Environment.GetEnvironmentVariable("FTS2_TEST_GPU") ?? "cpu");
        Assert.IsNotNull(_engine, status.ToString());
    }

    [ClassCleanup]
    public static void Cleanup() => _engine?.Dispose();

    [TestMethod]
    public void SpaceSizeIs34ToThe12th()
    {
        ulong expected = 1;
        for (int i = 0; i < GpuSeedString.Length; i++) expected *= GpuSeedString.Radix;
        Assert.AreEqual(GpuSeedString.SpaceSize, expected, "34^12");
    }

    [TestMethod]
    public void DigitToAsciiMatchesAlphabet()
    {
        for (int d = 0; d < GpuSeedString.Radix; d++)
            Assert.AreEqual((byte)GpuSeedString.Alphabet[d], GpuSeedString.DigitToAscii(d), $"digit {d}");
    }

    [TestMethod]
    public void RunSeedIsXxh64OfSeedString()
    {
        var rng = new Random(1);
        for (int n = 0; n < 2000; n++)
        {
            ulong index = (ulong)rng.NextInt64() % GpuSeedString.SpaceSize;
            string s = GpuSeedString.FromIndex(index);
            ulong expected = XxHash64.HashToUInt64(Encoding.UTF8.GetBytes(s));
            Assert.AreEqual(expected, GpuSeedString.RunSeed(index), s);
        }
    }

    [TestMethod]
    public void DeviceProbeMatchesHost()
    {
        var rng = new Random(2);
        var indices = Enumerable.Range(0, 512)
            .Select(_ => (ulong)rng.NextInt64() % GpuSeedString.SpaceSize).ToArray();

        using var scan = new GpuSeedScan(_engine!);
        var (seeds, picks) = scan.Probe(indices, ActNameHash, 2);

        for (int i = 0; i < indices.Length; i++)
        {
            ulong runSeed = GpuSeedString.RunSeed(indices[i]);
            Assert.AreEqual(runSeed, seeds[i]);
            Assert.AreEqual(GpuFilterStages.Act1Pick(runSeed, ActNameHash, 2), picks[i]);
        }
    }

    [TestMethod]
    public void ScanReturnsExactlyTheAcceptedIndices()
    {
        var plan = new GpuFilterPlan
        {
            ActSelectionNameHash = ActNameHash,
            Act1Active = 1,
            Act1CandidateCount = 2,
            Act1AcceptMask = 0b10,
        };

        const ulong start = 123_456_789UL;
        const ulong count = 300_000UL;

        var expected = new List<ulong>();
        for (ulong i = 0; i < count; i++)
            if (GpuFilterStages.Act1Pick(GpuSeedString.RunSeed(start + i), ActNameHash, 2) == 1)
                expected.Add(start + i);

        using var scan = new GpuSeedScan(_engine!);
        long scanned = 0;
        var actual = scan.Scan(plan, [], start, count, onScanned: n => scanned += n).ToList();

        CollectionAssert.AreEqual(expected, actual);
        Assert.AreEqual((long)count, scanned);
        // Roughly half the seeds pick each act; a sanity check that the stage is doing something.
        Assert.IsTrue(actual.Count > count * 0.45 && actual.Count < count * 0.55, $"{actual.Count}");
    }

    [TestMethod]
    public void OverflowingHitBufferLosesNothing()
    {
        var plan = new GpuFilterPlan
        {
            ActSelectionNameHash = ActNameHash,
            Act1Active = 1,
            Act1CandidateCount = 2,
            Act1AcceptMask = 0b01,
        };

        const ulong count = 50_000UL;
        var expected = new List<ulong>();
        for (ulong i = 0; i < count; i++)
            if (GpuFilterStages.Act1Pick(GpuSeedString.RunSeed(i), ActNameHash, 2) == 0)
                expected.Add(i);

        // A tiny buffer forces repeated halving.
        using var scan = new GpuSeedScan(_engine!, hitCapacity: 1000);
        var actual = scan.Scan(plan, [], 0, count).ToList();

        CollectionAssert.AreEqual(expected, actual);
    }

    [TestMethod]
    public void ScanWrapsAtEndOfSeedSpace()
    {
        var plan = new GpuFilterPlan(); // no stages: every seed passes

        ulong start = GpuSeedString.SpaceSize - 100;
        using var scan = new GpuSeedScan(_engine!);
        var actual = scan.Scan(plan, [], start, 200).ToList();

        var expected = Enumerable.Range(0, 100).Select(i => start + (ulong)i)
            .Concat(Enumerable.Range(0, 100).Select(i => (ulong)i)).ToList();
        CollectionAssert.AreEqual(expected, actual);
    }
}
