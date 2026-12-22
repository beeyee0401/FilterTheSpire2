using FilterTheSpire2.Code.Ancients.Config;
using FilterTheSpire2.Code.Cards;
using FilterTheSpire2.Code.Characters;
using FilterTheSpire2.Code.Config;
using FilterTheSpire2.Code.Filters;
using FilterTheSpire2.Code.Filters.PotionFilters;
using FilterTheSpire2.Code.Filters.RelicOutcomeFilters;
using FilterTheSpire2.Code.Helpers;
using FilterTheSpire2.Code.Potions;
using FilterTheSpire2.Code.Relics;
using FilterTheSpire2.Gpu;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Entities.Rngs;
using MegaCrit.Sts2.Core.Helpers;

namespace FilterTheSpire2.Code.SeedSearcher.GpuSearch;

/// <summary>
/// The Neow follow-up filters (what the chosen Neow relic then gives you) as GPU payload stages.
///
/// Each stage mirrors one CPU filter's early returns exactly: wherever the CPU filter accepts every
/// seed (nothing requested, no character picked, ...) no stage is built, because a stage may only
/// reject what the CPU rejects. Every stage is still compared with its CPU filter before a search
/// (GpuSearchBackend.ValidatePlan) and dropped if they ever disagree that way.
/// </summary>
internal static class GpuPayloadPlanBuilder
{

    public static void AddPayloadStages(
        SeedSearchRequest request,
        ref GpuFilterPlan plan,
        List<int> table,
        List<GpuStageCheck> checks)
    {
        var next = GpuStageId.Payload1;

        foreach (var filter in request.Filters)
        {
            var payloads = new List<(string Name, GpuPayloadStage Stage, Func<string, bool> Cpu, bool UsesShuffle)>();
            Build(filter, request, table, payloads);

            foreach (var payload in payloads)
            {
                if (next > GpuStageId.Payload5)
                {
                    return; // out of slots; the CPU still applies the rest
                }

                plan = plan.WithPayload(next, payload.Stage);
                var cpu = payload.Cpu;
                checks.Add(new GpuStageCheck
                {
                    Stage = next,
                    Name = payload.Name,
                    Cpu = (seed, _) => cpu(seed),
                    UsesShuffle = payload.UsesShuffle,
                });
                next++;
            }
        }
    }

    /// <summary>
    /// Fills <paramref name="payloads"/> rather than yielding them: an iterator would keep its
    /// GpuPayloadStage locals in fields (see the note in GpuPlanBuilder.cs).
    /// </summary>
    private static void Build(
        IFilter filter,
        SeedSearchRequest request,
        List<int> table,
        List<(string Name, GpuPayloadStage Stage, Func<string, bool> Cpu, bool UsesShuffle)> payloads)
    {
        switch (filter)
        {
            case BaseCardTransformFilter f:
            {
                var stage = CardPicks(f, table);
                if (stage != null)
                    payloads.Add((f.GetType().Name, stage.Value, s => f.IsSeedValid(request, s), false));
                break;
            }

            case LostCofferFilter f:
            {
                var cards = CardRewards(f, request, table);
                if (cards != null)
                    payloads.Add(("LostCoffer cards", cards.Value, s => f.CardsMatch(request, s), false));

                if (f.PotionOption != PotionOptions.Any)
                {
                    var potion = Potions(f.PotionSource, 1, [f.PotionOption], firstOnly: true, table);
                    payloads.Add(("LostCoffer potion", potion, f.PotionMatches, false));
                }

                break;
            }

            case BaseCardRewardFilter f:
            {
                var stage = CardRewards(f, request, table);
                if (stage != null)
                    payloads.Add((f.GetType().Name, stage.Value, s => f.IsSeedValid(request, s), f.ShufflesPools));
                break;
            }

            case PhialHolsterFilter f when f.PotionsToMatch.Count > 0:
            {
                var stage = f.PotionsToMatch.Distinct().Count() > 2
                    ? GpuPayloadBuilder.Never() // two potions can't hold three different ones
                    : Potions(f.PotionSource, 2, f.PotionsToMatch.Distinct().ToList(), firstOnly: false, table);
                payloads.Add(("PhialHolster", stage, s => f.IsSeedValid(request, s), false));
                break;
            }

            case CapsuleRelicFilter f when f.RelicsToMatch.Count > 0:
                payloads.Add(("CapsuleRelics", CapsuleRelics(f, table), s => f.IsSeedValid(request, s), true));
                break;

            case NeowsBonesFilter f:
            {
                var stage = NeowsBones(f);
                if (stage != null)
                    payloads.Add(("NeowsBones", stage.Value, s => f.IsSeedValid(request, s), true));
                break;
            }
        }
    }

    // ---- per filter -------------------------------------------------------------------------

    private static GpuPayloadStage? CardPicks(BaseCardTransformFilter f, List<int> table)
    {
        var wanted = f.RequestedCards;
        if (wanted.Count == 0 || wanted.Count > f.TransformCount || wanted.Count > 2 ||
            FilterTheSpire2Config.Character == CharacterOptions.Any)
        {
            return null; // the CPU filter accepts everything (or more than the GPU can say)
        }

        return GpuPayloadBuilder.CardPicks(
            PlayerStream(f.StreamType), f.PriorSteps, Ints(f.GetCardPool()), f.TransformCount, Ints(wanted), table);
    }

    private static GpuPayloadStage? CardRewards(BaseCardRewardFilter f, SeedSearchRequest request, List<int> table)
    {
        var wanted = f.RequestedCards;
        if (wanted.Count == 0 || wanted.Count > f.CardRewardCount || wanted.Count > 2 ||
            (f.IsCharacterRequired && FilterTheSpire2Config.Character == CharacterOptions.Any))
        {
            return null;
        }

        var pools = f.GetCandidatePools();
        if (pools.Count > 16 || f.CardsPerReward > 3 || (f.ShufflesPools && pools.Count < f.CardsPerReward))
        {
            return null; // beyond what the kernel models
        }

        var (rareBelow, uncommonBelow) = CardRarityOdds.BaseThresholds(request.AscensionLevel, f.OddsType);

        return GpuPayloadBuilder.CardRewards(
            PlayerStream(PlayerRngType.Rewards), f.PriorRewardsSteps,
            PlayerStream(PlayerRngType.NonCombatGeneration), f.PriorPoolSteps,
            f.CardRewardCount, f.CardsPerReward,
            pools.Select(ToGpuPool).ToList(), f.ShufflesPools,
            rareBelow, uncommonBelow, Ints(wanted), table);
    }

    /// <summary>A reward pool with the rarity each roll turns into, worked out by the CPU filter's own rule.</summary>
    private static GpuPayloadBuilder.CardPool ToGpuPool(RewardPool pool)
    {
        int Becomes(CardRarity rolled) =>
            (int)BaseCardRewardFilter.GetNextAllowedRarity(rolled, pool.Rarities.Contains);

        return new GpuPayloadBuilder.CardPool(
            pool.Cards.Select(c => new GpuPayloadBuilder.PoolCard((int)c.Card, (int)c.Rarity)).ToList(),
            Becomes(CardRarity.Rare),
            Becomes(CardRarity.Uncommon),
            Becomes(CardRarity.Common));
    }

    private static GpuPayloadStage Potions(
        PotionSource source, int count, IReadOnlyList<PotionOptions> wanted, bool firstOnly, List<int> table)
    {
        var pool = PotionRules.GetPotionPool();
        int[] Of(PotionRarity rarity) => pool.Where(p => p.Rarity == rarity).Select(p => (int)p.Potion).ToArray();

        return GpuPayloadBuilder.Potions(
            PlayerStream(source.StreamType), source.PriorSteps, count,
            Of(PotionRarity.Rare), Of(PotionRarity.Uncommon), Of(PotionRarity.Common),
            PotionRewardSimulator.RareAtMost, PotionRewardSimulator.UncommonAtMost,
            Ints(wanted), firstOnly, table);
    }

    private static GpuPayloadStage CapsuleRelics(CapsuleRelicFilter f, List<int> table)
    {
        RelicRarity[] rarities = [RelicRarity.Common, RelicRarity.Uncommon, RelicRarity.Rare];

        // Only the first RelicsToMatch.Count relics are compared; with more than three wanted the
        // GPU checks the first three (fewer conditions, so it can only let more through).
        var wanted = f.RelicsToMatch.Take(3).ToList();

        return GpuPayloadBuilder.CapsuleRelics(
            PlayerStream(PlayerRngType.Rewards), f.PriorRewardsSteps,
            RunStream(RunRngType.UpFront),
            rarities.Select(r => (IReadOnlyList<int>)Ints(RelicRules.GetRelicPool(r))).ToList(),
            rarities.Select(RelicRewardSimulator.PoolCounter).ToList(),
            RelicRewardSimulator.CommonBelow, RelicRewardSimulator.UncommonBelow,
            Math.Min(f.RelicsToMatch.Count, f.GeneratedRelicCount),
            Ints(wanted), table);
    }

    private static GpuPayloadStage? NeowsBones(NeowsBonesFilter f)
    {
        var requested = f.RequestedOptions.Distinct().ToList();
        if (requested.Count > 2)
        {
            requested.Clear(); // the CPU filter ignores the options then
        }

        if (requested.Count == 0 && f.Curse == null)
        {
            return null;
        }

        return GpuPayloadBuilder.NeowsBones(
            PlayerStream(PlayerRngType.NonCombatGeneration),
            Ints(AncientRules.NeowsBonesOptions),
            Ints(requested),
            f.RequireSequenceForTwoOptions,
            (int)NeowOptions.Kaleidoscope,
            RngHelper.RngCounters.KaleidoscopeNonCombatGenerationCounter,
            Ints(CardRules.CursePool),
            f.Curse is { } curse ? (int)curse : null);
    }

    // ---- helpers ----------------------------------------------------------------------------

    /// <summary>What <c>RngHelper.GetPlayerRngType</c> adds to the seed.</summary>
    private static ulong PlayerStream(PlayerRngType type) =>
        GpuPlanBuilder.Hash(StringHelper.SnakeCase(type.ToString()));

    /// <summary>What <c>RngHelper.GetRunRngType</c> adds to the seed.</summary>
    private static ulong RunStream(RunRngType type) =>
        GpuPlanBuilder.Hash(StringHelper.SnakeCase(type.ToString()));

    private static int[] Ints<T>(IEnumerable<T> values) where T : Enum =>
        values.Select(v => Convert.ToInt32(v)).ToArray();
}
