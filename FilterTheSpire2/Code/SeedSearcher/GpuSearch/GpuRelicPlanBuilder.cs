using FilterTheSpire2.Code.Filters;
using FilterTheSpire2.Code.Relics;
using FilterTheSpire2.Gpu;
using MegaCrit.Sts2.Core.Entities.Rngs;
using MegaCrit.Sts2.Core.Helpers;

namespace FilterTheSpire2.Code.SeedSearcher.GpuSearch;

/// <summary>
/// The relic filters (common, uncommon, rare, shop) as GPU relic stages. Each one mirrors
/// <see cref="BaseRelicFilter.IsSeedValid"/>: the same lists, in the same order, shuffled on the
/// same up-front stream after the same counters. For the second relic onwards it only checks the wanted
/// relic's place in each list, and leaves the relics ahead of it to the CPU. Like every stage, each is compared with its CPU
/// filter before a search (GpuSearchBackend.ValidatePlan) and dropped if they ever disagree that way.
/// </summary>
/// <remarks>No field may hold a GpuRelicStage: see the note at the top of GpuPlanBuilder.cs.</remarks>
internal static class GpuRelicPlanBuilder
{
    public static void AddRelicStages(SeedSearchRequest request, ref GpuFilterPlan plan, List<GpuStageCheck> checks)
    {
        var next = GpuStageId.Relic1;
        plan.RelicStream = GpuPlanBuilder.Hash(StringHelper.SnakeCase(nameof(RunRngType.UpFront)));

        foreach (var filter in request.Filters.OfType<BaseRelicFilter>())
        {
            if (next > GpuStageId.Relic4)
            {
                return; // only four slots; the CPU still applies any further filter
            }

            plan = plan.WithRelic(next, Build(filter));
            var cpu = filter;
            checks.Add(new GpuStageCheck
            {
                Stage = next,
                Name = $"{filter.RelicRarity} relic #{filter.Index + 1} is {filter.RelicOption}",
                Cpu = (seed, _) => cpu.IsSeedValid(request, seed),
                UsesShuffle = true,
            });
            next++;
        }
    }

    private static GpuRelicStage Build(BaseRelicFilter f)
    {
        var wanted = (int)f.RelicOption;
        var playerPool = Ints(RelicRules.GetRelicPool(f.RelicRarity));

        // Shop relics come from the end of the player's list; chests never offer them.
        if (f.SharedRelicCounter is not { } sharedCounter)
        {
            return GpuRelicStages.Build(wanted, [(f.RelicCounter, playerPool, true)], f.Index);
        }

        // Chests don't matter for a character relic. A relic behind one is in a different place in each list, which a
        // stage can't express, so that only checks the player's list and leaves the chests' to the CPU.
        if (f.SharedIndex != f.Index)
        {
            return GpuRelicStages.Build(wanted, [(f.RelicCounter, playerPool, false)], f.Index);
        }

        return GpuRelicStages.Build(wanted,
        [
            (sharedCounter, Ints(RelicRules.GetSharedRelicPool(f.RelicRarity)), false),
            (f.RelicCounter, playerPool, false),
        ], f.Index);
    }

    private static int[] Ints(IEnumerable<RelicOptions> relics) => relics.Select(r => (int)r).ToArray();
}
