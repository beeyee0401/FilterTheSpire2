using System.Reflection;
using FilterTheSpire2.Code.Characters;
using FilterTheSpire2.Code.Config;
using FilterTheSpire2.Code.Potions;
using FilterTheSpire2.Code.Relics;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace FilterTheSpire2Tests.FilterTests;

/// <summary>
/// The relic and potion pools are cached on first use, and the search's worker threads all reach
/// that first use together. These tests empty the caches and hit them from many threads at once.
/// </summary>
[TestClass]
[DoNotParallelize]
public class PoolCacheConcurrencyTests
{
    private const int Rounds = 200;
    private const int Threads = 16;

    private static readonly RelicRarity[] Rarities =
        [RelicRarity.Common, RelicRarity.Uncommon, RelicRarity.Rare, RelicRarity.Shop];

    private static readonly CharacterOptions[] Characters =
        Enum.GetValues<CharacterOptions>().Where(c => c != CharacterOptions.Any).ToArray();

    [TestCleanup]
    public void Cleanup()
    {
        FilterTestHelpers.ResetConfig();
        ClearCache(typeof(RelicRules));
        ClearCache(typeof(PotionRules));
    }

    [TestMethod]
    public void RelicPoolsSurviveConcurrentFirstUse()
    {
        for (var round = 0; round < Rounds; round++)
        {
            FilterTheSpire2Config.Character = Characters[round % Characters.Length];
            var expected = Rarities.ToDictionary(r => r, r => RelicRules.GetRelicDisplayPool(r).ToList());
            ClearCache(typeof(RelicRules));

            RunTogether(() =>
            {
                foreach (var rarity in Rarities)
                {
                    CollectionAssert.AreEqual(expected[rarity], RelicRules.GetRelicPool(rarity).ToList());
                }
            });
        }
    }

    [TestMethod]
    public void PotionPoolSurvivesConcurrentFirstUse()
    {
        for (var round = 0; round < Rounds; round++)
        {
            FilterTheSpire2Config.Character = Characters[round % Characters.Length];
            var expected = PotionRules.GetPotionDisplayPool().ToList();
            ClearCache(typeof(PotionRules));

            RunTogether(() => CollectionAssert.AreEqual(expected, PotionRules.GetPotionPool().ToList()));
        }
    }

    /// <summary>Starts every thread at the same moment and rethrows the first failure.</summary>
    private static void RunTogether(Action action)
    {
        using var barrier = new Barrier(Threads);
        var tasks = Enumerable.Range(0, Threads)
            .Select(_ => Task.Factory.StartNew(() =>
            {
                barrier.SignalAndWait();
                action();
            }, TaskCreationOptions.LongRunning))
            .ToArray();

        try
        {
            Task.WaitAll(tasks);
        }
        catch (AggregateException ex)
        {
            throw ex.InnerExceptions[0];
        }
    }

    private static void ClearCache(Type owner)
    {
        var field = owner.GetField("CachedPools", BindingFlags.NonPublic | BindingFlags.Static)!;
        field.FieldType.GetMethod("Clear", Type.EmptyTypes)!.Invoke(field.GetValue(null), null);
    }
}
