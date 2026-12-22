using System.Collections.Immutable;
using FilterTheSpire2.Code.Acts;
using FilterTheSpire2.Code.Ancients.Config;
using FilterTheSpire2.Code.Ancients.Filtering;
using FilterTheSpire2.Code.Config;
using FilterTheSpire2.Code.Events;
using FilterTheSpire2.Code.Filters;
using FilterTheSpire2.Gpu;
using MegaCrit.Sts2.Core.Helpers;

namespace FilterTheSpire2.Code.SeedSearcher.GpuSearch;

/// <summary>
/// One GPU stage together with the CPU code it mirrors, so the search can check the two agree
/// before trusting the stage (see GpuSearchBackend.ValidatePlan).
/// </summary>
public sealed class GpuStageCheck
{
    public required GpuStageId Stage { get; init; }

    public required string Name { get; init; }

    /// <summary>The CPU filter's verdict for a seed: its string, and its run seed (the hash the filters work from).</summary>
    public required Func<string, ulong, bool> Cpu { get; init; }

    /// <summary>Whether the stage depends on how the game shuffles lists.</summary>
    public required bool UsesShuffle { get; init; }
}

public sealed record GpuPlanBuild(GpuFilterPlan Plan, int[] Table, IReadOnlyList<GpuStageCheck> Checks);

/// <summary>
/// Turns the search's active filters into a <see cref="GpuFilterPlan"/>. This is the only place
/// that knows both the game's rules and the GPU's plain-number representation of them.
///
/// It reads the filter objects themselves (not the config), so the GPU can only ever pre-filter on
/// filters the CPU search is also applying. Every stage may only narrow: when in doubt it must
/// accept a seed, because the CPU re-checks everything the GPU lets through, but nothing re-checks
/// what the GPU rejects.
/// </summary>
public static class GpuPlanBuilder
{
    /// <summary>
    /// The game's hash of the act-selection stream name, i.e. what <c>new Rng(seed, "act_selection")</c>
    /// adds to the seed. Computed with the game's own hash function so it follows game patches; the
    /// self-test catches it if the formula itself ever changes.
    /// </summary>
    public static ulong ActSelectionNameHash { get; } = StringHelper.GetDeterministicHashCode("act_selection");

    public static GpuPlanBuild Build(SeedSearchRequest request)
    {
        var filters = request.Filters;
        var plan = new GpuFilterPlan
        {
            ShuffleOneDraw = 1,
            ActSelectionNameHash = ActSelectionNameHash,
        };
        var table = new List<int>();
        var checks = new List<GpuStageCheck>();

        AddAct1Stage(filters, ref plan);
        AddAncientStages(filters, ref plan, table, checks);
        GpuPayloadPlanBuilder.AddPayloadStages(request, ref plan, table, checks);

        return new GpuPlanBuild(plan, table.ToArray(), checks);
    }

    // ---- Act 1 ----------------------------------------------------------------------------

    /// <summary>
    /// Act 1 is the only act with a choice (Overgrowth or Underdocks), rolled by the first draw of
    /// the act-selection stream. Three filters constrain it: the Act 1 location itself, and an Act 1
    /// boss or first event that only one of the two locations can produce.
    ///
    /// Not in the per-search check list: the startup self-test compares act picks with the game directly.
    /// </summary>
    private static void AddAct1Stage(IReadOnlyList<IFilter> filters, ref GpuFilterPlan plan)
    {
        var candidates = ActLocationRules.ActsByIndex[0];
        var mask = 0;

        for (var i = 0; i < candidates.Length; i++)
        {
            if (Act1CandidateCanMatch(filters, candidates[i]))
            {
                mask |= 1 << i;
            }
        }

        if (mask == (1 << candidates.Length) - 1)
        {
            return; // nothing to narrow
        }

        plan.Act1Active = 1;
        plan.Act1CandidateCount = candidates.Length;
        plan.Act1AcceptMask = mask;
    }

    private static bool Act1CandidateCanMatch(IReadOnlyList<IFilter> filters, ActLocations location)
    {
        var definition = GetDefinition(location);

        foreach (var filter in filters)
        {
            switch (filter)
            {
                case ActLocationFilter { ActNum: 1 } f when ActLocationRules.IsValidForAct(1, f.ActLocation):
                    if (f.ActLocation != location) return false;
                    break;

                case BossFilter { ActNum: 1, IsSecondBoss: false } f when definition != null:
                    if (!definition.Bosses.Contains(f.BossOption)) return false;
                    break;

                case FirstEventFilter { ActNum: 1 } f when definition != null:
                    if (!definition.ActEvents.Contains(f.EventOption) &&
                        !EventRules.SharedEvents.Contains(f.EventOption))
                        return false;
                    break;
            }
        }

        return true;
    }

    private static ActDefinition? GetDefinition(ActLocations location) => location switch
    {
        ActLocations.Overgrowth => ActDefinition.Overgrowth,
        ActLocations.Underdocks => ActDefinition.Underdocks,
        ActLocations.Hive => ActDefinition.Hive,
        ActLocations.Glory => ActDefinition.Glory,
        _ => null
    };

    // ---- Ancients ---------------------------------------------------------------------------

    /// <summary>
    /// Neow's offer and the Act 2 / Act 3 ancients' offers. Each ancient rolls its offer on its own
    /// stream (<c>seed + hash(id)</c>), independent of everything else, which is what makes it cheap.
    ///
    /// For Act 2 / Act 3 this is only "IF this ancient shows up, does it offer the relic"; whether it
    /// shows up at all is left to the CPU filter (it depends on the whole act generation).
    /// </summary>
    private static void AddAncientStages(
        IReadOnlyList<IFilter> filters,
        ref GpuFilterPlan plan,
        List<int> table,
        List<GpuStageCheck> checks)
    {
        var nextAncientSlot = GpuStageId.Ancient1;

        foreach (var filter in filters.OfType<AncientRelicFilter>())
        {
            if (filter.RelicOption == null)
            {
                continue; // appearance only: not on the GPU yet
            }

            var ancient = filter.ActNum == 1 ? Ancient.Neow : filter.SelectedAncient;
            if (ancient == Ancient.Any)
            {
                continue;
            }

            var option = filter.RelicOption;
            var cpu = AncientFactory.GetAncient(ancient, filter.ActNum, filter.Conditions);
            var name = $"{ancient} offers {option}";

            if (ancient == Ancient.Neow)
            {
                if (option is not NeowOptions neowOption || plan.Neow.Active != 0)
                {
                    continue;
                }

                plan.Neow = BuildNeow(neowOption, table);
                checks.Add(new GpuStageCheck
                {
                    Stage = GpuStageId.Neow,
                    Name = name,
                    Cpu = (_, runSeed) => cpu.CheckOptions(runSeed, option),
                    UsesShuffle = true,
                });
                continue;
            }

            if (nextAncientSlot > GpuStageId.Ancient2)
            {
                continue; // only two slots; the CPU still applies any further filter
            }

            var stage = BuildAncient(ancient, option, filter.ActNum, filter.Conditions, out var usesShuffle);
            if (stage == null)
            {
                continue;
            }

            if (nextAncientSlot == GpuStageId.Ancient1) plan.Ancient1 = stage.Value;
            else plan.Ancient2 = stage.Value;

            checks.Add(new GpuStageCheck
            {
                Stage = nextAncientSlot,
                Name = name,
                Cpu = (_, runSeed) => cpu.CheckOptions(runSeed, option),
                UsesShuffle = usesShuffle,
            });
            nextAncientSlot++;
        }
    }

    private static GpuNeowStage BuildNeow(NeowOptions target, List<int> table) =>
        GpuStageBuilder.Neow(
            Hash(Neow.AncientId),
            Ints(Neow.CursedOptions),
            Ints(Neow.PositiveOptions),
            Neow.RemovedByCursedOption.ToDictionary(kv => (int)kv.Key, kv => Ints(kv.Value)),
            (int)Neow.SkipsFirstCoinFlip,
            Neow.CoinFlips.Select(f => ((int)f.WhenTrue, (int)f.WhenFalse)).ToList(),
            Neow.PositiveOptionsOffered,
            (int)target,
            table);

    /// <summary>
    /// The stage for an Act 2 / Act 3 ancient, or null when the option doesn't belong to that
    /// ancient (the CPU filter then accepts every seed, so the GPU must too).
    /// </summary>
    /// <remarks>
    /// The conditional relics' pool versions come from the CPU ancients themselves
    /// (<c>GetOptionVariants</c>), so both sides check the same versions.
    /// </remarks>
    private static GpuAncientStage? BuildAncient(
        Ancient ancient, Enum option, int actNum, AncientConditionSettings conditions, out bool usesShuffle)
    {
        usesShuffle = false;

        switch (ancient, option)
        {
            case (Ancient.Pael, PaelOptions o):
                return GpuStageBuilder.PickListsVariants(
                    Hash(Pael.AncientId), Pael.GetOptionVariants(conditions, o).Select(Lists).ToList(), (int)o);

            case (Ancient.Tezcatara, TezcataraOptions o):
                return GpuStageBuilder.PickListsVariants(
                    Hash(Tezcatara.AncientId), Tezcatara.GetOptionVariants(conditions, o).Select(Lists).ToList(), (int)o);

            case (Ancient.Orobas, OrobasOptions o):
            {
                var checksCharacter = Orobas.ChecksSeaGlassCharacter;
                var characters = Orobas.SeaGlassCharacters();
                return GpuStageBuilder.Orobas(
                    Hash(Orobas.AncientId),
                    checksCharacter ? characters.Count : 1,
                    checksCharacter ? characters.IndexOf(FilterTheSpire2Config.SeaGlassCharacter) : -1,
                    Ints(Orobas.List1Fixed),
                    (int)Orobas.List1ThirdIfBelow,
                    (int)Orobas.List1ThirdOtherwise,
                    Ints(Orobas.List2),
                    Orobas.GetList3Variants(conditions, o).Select(l => (IReadOnlyList<int>)Ints(l)).ToList(),
                    (int)o);
            }

            case (Ancient.Nonupeipe, NonupeipeOptions o):
                usesShuffle = true;
                return GpuStageBuilder.ShuffleTakeVariants(
                    Hash(Nonupeipe.AncientId), 0, Lists(Nonupeipe.GetOptionVariants(conditions, o)),
                    Nonupeipe.OptionsOffered, (int)o);

            case (Ancient.Tanx, TanxOptions o):
                usesShuffle = true;
                return GpuStageBuilder.ShuffleTakeVariants(
                    Hash(Tanx.AncientId), 0, Lists(Tanx.GetOptionVariants(conditions, o)),
                    Tanx.OptionsOffered, (int)o);

            case (Ancient.Vakuu, VakuuOptions o):
                usesShuffle = true;
                return GpuStageBuilder.ShuffleFirstOfEach(Hash(Vakuu.AncientId), Lists(Vakuu.OptionLists), (int)o);

            case (Ancient.Darv, DarvOptions o):
                usesShuffle = true;
                return GpuStageBuilder.Darv(
                    Hash(Darv.AncientId), Ints(Darv.GetOptions(actNum)), (int)Darv.CoinFlipOption, (int)o);

            default:
                return null;
        }
    }

    /// <summary>The game's hash of a stream name, as <c>RngHelper.GetEventRng</c> adds it to the seed.</summary>
    internal static ulong Hash(string id) => StringHelper.GetDeterministicHashCode(id);

    private static int[] Ints<T>(IEnumerable<T> values) where T : Enum =>
        values.Select(v => Convert.ToInt32(v)).ToArray();

    private static IReadOnlyList<IReadOnlyList<int>> Lists<T>(IEnumerable<ImmutableArray<T>> lists) where T : Enum =>
        lists.Select(l => (IReadOnlyList<int>)Ints(l)).ToList();

    private static IReadOnlyList<IReadOnlyList<int>> Lists<T>(ImmutableArray<ImmutableArray<T>> lists) where T : Enum =>
        Lists((IEnumerable<ImmutableArray<T>>)lists);
}
