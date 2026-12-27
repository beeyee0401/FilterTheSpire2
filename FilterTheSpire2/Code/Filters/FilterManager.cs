using FilterTheSpire2.Code.Acts;
using FilterTheSpire2.Code.Ancients.Config;
using FilterTheSpire2.Code.Cards;
using FilterTheSpire2.Code.Config;
using FilterTheSpire2.Code.Events;
using FilterTheSpire2.Code.Filters.PotionFilters;
using FilterTheSpire2.Code.Filters.RelicOutcomeFilters;
using FilterTheSpire2.Code.Helpers;
using FilterTheSpire2.Code.Potions;
using FilterTheSpire2.Code.Relics;
using FilterTheSpire2.Code.SeedSearcher;

namespace FilterTheSpire2.Code.Filters;

public static class FilterManager
{
    public static bool ValidateFilters(SeedSearchRequest request, string seed)
    {
        return request.Filters
            .All(f => f.IsSeedValid(request, seed));
    }

    public static List<IFilter> CreateFiltersFromSettings()
    {
        var filters = new List<IFilter>();

        HandleAncientFilters(filters);
        AddBossFilters(filters);
        AddFirstEventFilters(filters);
        AddNeowRelicOutcomeFilters(filters);
        AddCapsuleRelicOutcomeFilter(filters);
        AddPhialHolsterPotionFilter(filters);
        AddGenericRelicFilters(filters);
        AddEliteRelicFilter(filters);
        AddActLocationFilters(filters);

        return filters;
    }

    private static void HandleAncientFilters(List<IFilter> filters)
    {
        if (FilterTheSpire2Config.NeowOptions != NeowOptions.Any)
            AddAncientRelicFilterIfNeeded(
                filters,
                FilterTheSpire2Config.NeowOptions,
                NeowOptions.Any,
                1);

        switch (FilterTheSpire2Config.Act2Ancient)
        {
            case Ancient.Orobas:
                AddAncientRelicFilterIfNeeded(
                    filters,
                    FilterTheSpire2Config.OrobasOptions,
                    OrobasOptions.Any,
                    2);
                break;

            case Ancient.Pael:
                AddAncientRelicFilterIfNeeded(
                    filters,
                    FilterTheSpire2Config.PaelOptions,
                    PaelOptions.Any,
                    2);
                break;

            case Ancient.Tezcatara:
                AddAncientRelicFilterIfNeeded(
                    filters,
                    FilterTheSpire2Config.TezcataraOptions,
                    TezcataraOptions.Any,
                    2);
                break;
        }

        switch (FilterTheSpire2Config.Act3Ancient)
        {
            case Ancient.Nonupeipe:
                AddAncientRelicFilterIfNeeded(
                    filters,
                    FilterTheSpire2Config.NonupeipeOptions,
                    NonupeipeOptions.Any,
                    3);
                break;

            case Ancient.Tanx:
                AddAncientRelicFilterIfNeeded(
                    filters,
                    FilterTheSpire2Config.TanxOptions,
                    TanxOptions.Any,
                    3);
                break;

            case Ancient.Vakuu:
                AddAncientRelicFilterIfNeeded(
                    filters,
                    FilterTheSpire2Config.VakuuOptions,
                    VakuuOptions.Any,
                    3);
                break;
        }

        if (FilterTheSpire2Config.Act2Ancient == Ancient.Darv || FilterTheSpire2Config.Act3Ancient == Ancient.Darv)
        {
            AddAncientRelicFilterIfNeeded(
                filters,
                FilterTheSpire2Config.DarvOptions,
                DarvOptions.Any,
                FilterTheSpire2Config.Act2Ancient == Ancient.Darv ? 2 : 3);
        }
    }

    private static void AddAncientRelicFilterIfNeeded<TEnum>(
        List<IFilter> filters,
        TEnum configVal,
        TEnum anyValue,
        int actNum) where TEnum : Enum
    {
        var isAnyVal = configVal.Equals(anyValue);

        filters.Add(new AncientRelicFilter(
            actNum == 2
                ? FilterTheSpire2Config.Act2Ancient
                : FilterTheSpire2Config.Act3Ancient,
            isAnyVal ? null : configVal,
            actNum));
    }

    private static void AddGenericRelicFilters(List<IFilter> filters)
    {
        AddRelicFilters(
            filters,
            (relic, index, _) => new ShopRelicFilter(relic, index),
            FilterTheSpire2Config.ShopRelic,
            FilterTheSpire2Config.SecondShopRelic,
            FilterTheSpire2Config.ThirdShopRelic);

        if (ShouldSuppressGenericRelicFilters())
        {
            return;
        }

        AddRelicFilters(
            filters,
            (relic, index, earlier) => new CommonRelicFilter(relic, index, earlier),
            FilterTheSpire2Config.CommonRelic,
            FilterTheSpire2Config.SecondCommonRelic,
            FilterTheSpire2Config.ThirdCommonRelic);

        AddRelicFilters(
            filters,
            (relic, index, earlier) => new UncommonRelicFilter(relic, index, earlier),
            FilterTheSpire2Config.UncommonRelic,
            FilterTheSpire2Config.SecondUncommonRelic,
            FilterTheSpire2Config.ThirdUncommonRelic);

        AddRelicFilters(
            filters,
            (relic, index, earlier) => new RareRelicFilter(relic, index, earlier),
            FilterTheSpire2Config.RareRelic,
            FilterTheSpire2Config.SecondRareRelic,
            FilterTheSpire2Config.ThirdRareRelic);
    }

    /// <param name="relics">The configured first, second, third... relic of one rarity.</param>
    private static void AddRelicFilters(
        List<IFilter> filters,
        Func<RelicOptions, int, IReadOnlyCollection<RelicOptions>, BaseRelicFilter> create,
        params RelicOptions[] relics)
    {
        for (var index = 0; index < relics.Length; index++)
        {
            if (relics[index] != RelicOptions.Any)
            {
                filters.Add(create(relics[index], index, relics.Take(index).Where(RelicRules.IsCharacterRelic).ToList()));
            }
        }
    }

    private static void AddEliteRelicFilter(List<IFilter> filters)
    {
        List<EliteRelicSlot> elites =
        [
            new(FilterTheSpire2Config.EliteRelic1, FilterTheSpire2Config.FightsBeforeElite1,
                FilterTheSpire2Config.ChestBeforeElite1),
            new(FilterTheSpire2Config.EliteRelic2, FilterTheSpire2Config.FightsBeforeElite2,
                FilterTheSpire2Config.ChestBeforeElite2),
            new(FilterTheSpire2Config.EliteRelic3, FilterTheSpire2Config.FightsBeforeElite3,
                FilterTheSpire2Config.ChestBeforeElite3),
        ];

        // Elites after the last chosen relic don't matter, but ones set to Any before it still have to be simulated.
        var count = elites.FindLastIndex(elite => elite.Relic != RelicOptions.Any) + 1;
        if (count == 0)
        {
            return;
        }

        filters.Add(new EliteRelicFilter(elites.Take(count).ToList(), GetNeowPickups()));
    }

    /// <summary>The relics picked up at Neow, in the order the other filters assume.</summary>
    private static IReadOnlyList<NeowOptions> GetNeowPickups()
    {
        if (FilterTheSpire2Config.NeowOptions != NeowOptions.NeowsBones)
        {
            return [FilterTheSpire2Config.NeowOptions];
        }

        var (option1, option2) = GetRequiredNeowOrder(
            FilterTheSpire2Config.NeowsBonesRelicOption1,
            FilterTheSpire2Config.NeowsBonesRelicOption2);
        return [option1, option2];
    }

    private static bool ShouldSuppressGenericRelicFilters()
    {
        return GetTotalCapsuleRelicCount() > 0 &&
               (
                   FilterTheSpire2Config.CapsuleRelicOption1 != RelicOptions.Any ||
                   FilterTheSpire2Config.CapsuleRelicOption2 != RelicOptions.Any ||
                   FilterTheSpire2Config.CapsuleRelicOption3 != RelicOptions.Any
               );
    }

    /// <summary>
    ///     For specifically the outcome of what Neow relic is chosen. Such as card transforms or specific relics
    /// </summary>
    /// <param name="filters"></param>
    private static void AddNeowRelicOutcomeFilters(List<IFilter> filters)
    {
        if (FilterTheSpire2Config.NeowOptions == NeowOptions.NeowsBones)
        {
            var configuredOption1 = FilterTheSpire2Config.NeowsBonesRelicOption1;
            var configuredOption2 = FilterTheSpire2Config.NeowsBonesRelicOption2;

            var (orderedOption1, orderedOption2) = GetRequiredNeowOrder(
                configuredOption1,
                configuredOption2);

            var neowOptions = new List<NeowOptions>();
            if (orderedOption1 != NeowOptions.Any)
            {
                neowOptions.Add(orderedOption1);
            }

            if (orderedOption2 != NeowOptions.Any)
            {
                neowOptions.Add(orderedOption2);
            }

            CardOptions? curseOption = FilterTheSpire2Config.NeowsBonesCurseOption != CardOptions.Any
                ? FilterTheSpire2Config.NeowsBonesCurseOption
                : null;

            var bonesBaseConsumption = RngHelper.GetNeowsBonesBaseConsumption();
            var option1Consumption = GetDeterministicConsumption(orderedOption1);

            var requireSequence =
                orderedOption1 != NeowOptions.Any &&
                orderedOption2 != NeowOptions.Any &&
                DoRngStreamsOverlap(
                    GetRngStreams(orderedOption1),
                    GetRngStreams(orderedOption2));

            if (neowOptions.Count != 0 || curseOption != null)
            {
                filters.Add(new NeowsBonesFilter([..neowOptions], curseOption, requireSequence));
            }

            var option1Filter = BuildNeowOutcomeFilter(orderedOption1, bonesBaseConsumption);

            if (!requireSequence)
            {
                if (option1Filter != null)
                {
                    filters.Add(option1Filter);
                }

                var option2Filter = BuildNeowOutcomeFilter(orderedOption2, bonesBaseConsumption);
                if (option2Filter != null)
                {
                    filters.Add(option2Filter);
                }

                return;
            }

            if (option1Filter != null)
            {
                filters.Add(option1Filter);
            }

            if (orderedOption2 == NeowOptions.Any)
            {
                return;
            }
            
            var slot2Consumption = AddConsumption(
                bonesBaseConsumption,
                option1Consumption);

            var slot2Filter = BuildNeowOutcomeFilter(orderedOption2, slot2Consumption);
            if (slot2Filter != null)
            {
                filters.Add(slot2Filter);
            }

            return;
        }

        var directFilter = BuildNeowOutcomeFilter(FilterTheSpire2Config.NeowOptions, null);
        if (directFilter != null)
        {
            filters.Add(directFilter);
        }
    }

    private static IFilter? BuildNeowOutcomeFilter(
        NeowOptions option,
        PriorRngConsumption? slot1Consumption)
    {
        return option switch
        {
            NeowOptions.NewLeaf when FilterTheSpire2Config.NewLeafOption != CardOptions.Any =>
                new NewLeafFilter(FilterTheSpire2Config.NewLeafOption, slot1Consumption),

            NeowOptions.LeafyPoultice => BuildLeafyPoulticeFilter(slot1Consumption),

            NeowOptions.LeadPaperweight when FilterTheSpire2Config.LeadPaperweightOption != CardOptions.Any =>
                new LeadPaperweightFilter([FilterTheSpire2Config.LeadPaperweightOption], slot1Consumption),

            NeowOptions.LostCoffer when
                FilterTheSpire2Config.LostCofferCardOption != CardOptions.Any ||
                FilterTheSpire2Config.LostCofferPotionOption != PotionOptions.Any =>
                new LostCofferFilter(
                    [FilterTheSpire2Config.LostCofferCardOption],
                    FilterTheSpire2Config.LostCofferPotionOption,
                    slot1Consumption),

            NeowOptions.Kaleidoscope => BuildKaleidoscopeFilter(slot1Consumption),

            NeowOptions.ArcaneScroll when FilterTheSpire2Config.ArcaneScrollOption != CardOptions.Any =>
                new ArcaneScrollFilter([FilterTheSpire2Config.ArcaneScrollOption], slot1Consumption),

            _ => null
        };
    }

    private static IFilter? BuildLeafyPoulticeFilter(PriorRngConsumption? slot1Consumption)
    {
        var cardOptions = new List<CardOptions>();
        if (FilterTheSpire2Config.LeafyPoulticeOption1 != CardOptions.Any)
        {
            cardOptions.Add(FilterTheSpire2Config.LeafyPoulticeOption1);
        }

        if (FilterTheSpire2Config.LeafyPoulticeOption2 != CardOptions.Any)
        {
            cardOptions.Add(FilterTheSpire2Config.LeafyPoulticeOption2);
        }

        return cardOptions.Count > 0
            ? new LeafyPoulticeFilter(cardOptions, slot1Consumption)
            : null;
    }

    private static IFilter? BuildKaleidoscopeFilter(PriorRngConsumption? slot1Consumption)
    {
        var cardOptions = new List<CardOptions>();
        if (FilterTheSpire2Config.KaleidoscopeOption1 != CardOptions.Any)
        {
            cardOptions.Add(FilterTheSpire2Config.KaleidoscopeOption1);
        }

        if (FilterTheSpire2Config.KaleidoscopeOption2 != CardOptions.Any)
        {
            cardOptions.Add(FilterTheSpire2Config.KaleidoscopeOption2);
        }

        return cardOptions.Count > 0
            ? new KaleidoscopeFilter(cardOptions, slot1Consumption)
            : null;
    }

    private static void AddActLocationFilters(List<IFilter> filters)
    {
        if (FilterTheSpire2Config.Act1Location != ActLocations.Any)
        {
            filters.Add(new ActLocationFilter(FilterTheSpire2Config.Act1Location, 1));
        }

        if (FilterTheSpire2Config.Act2Location != ActLocations.Any)
        {
            filters.Add(new ActLocationFilter(FilterTheSpire2Config.Act2Location, 2));
        }

        if (FilterTheSpire2Config.Act3Location != ActLocations.Any)
        {
            filters.Add(new ActLocationFilter(FilterTheSpire2Config.Act3Location, 3));
        }
    }
    
    private static void AddBossFilters(List<IFilter> filters)
    {
        if (FilterTheSpire2Config.Act1Boss != BossOptions.Any)
        {
            filters.Add(new BossFilter(FilterTheSpire2Config.Act1Boss, 1));
        }

        if (FilterTheSpire2Config.Act2Boss != BossOptions.Any)
        {
            filters.Add(new BossFilter(FilterTheSpire2Config.Act2Boss, 2));
        }

        if (FilterTheSpire2Config.Act3FirstBoss != BossOptions.Any)
        {
            filters.Add(new BossFilter(FilterTheSpire2Config.Act3FirstBoss, 3));
        }

        if (FilterTheSpire2Config.Act3SecondBoss != BossOptions.Any)
        {
            filters.Add(new BossFilter(FilterTheSpire2Config.Act3SecondBoss, 3, isSecondBoss: true));
        }
    }

    private static void AddFirstEventFilters(List<IFilter> filters)
    {
        if (FilterTheSpire2Config.Act1FirstEvent != EventOptions.Any)
        {
            filters.Add(new FirstEventFilter(FilterTheSpire2Config.Act1FirstEvent, 1));
        }

        if (FilterTheSpire2Config.Act2FirstEvent != EventOptions.Any)
        {
            filters.Add(new FirstEventFilter(FilterTheSpire2Config.Act2FirstEvent, 2));
        }

        if (FilterTheSpire2Config.Act3FirstEvent != EventOptions.Any)
        {
            filters.Add(new FirstEventFilter(FilterTheSpire2Config.Act3FirstEvent, 3));
        }
    }

    private static void AddCapsuleRelicOutcomeFilter(List<IFilter> filters)
    {
        var generatedRelicCount = GetTotalCapsuleRelicCount();

        if (generatedRelicCount == 0)
        {
            return;
        }

        var selectedRelics = new List<RelicOptions>
            {
                FilterTheSpire2Config.CapsuleRelicOption1,
                FilterTheSpire2Config.CapsuleRelicOption2,
                FilterTheSpire2Config.CapsuleRelicOption3,
            }
            .Take(generatedRelicCount)
            // Intentionally collapse Any slots. Capsule relic filters are treated as
            // "match these selected relics in order from the first generated relic",
            // not as positional slot constraints.
            .Where(relic => relic != RelicOptions.Any)
            .Distinct()
            .ToList();

        if (selectedRelics.Count == 0)
        {
            return;
        }

        filters.Add(new CapsuleRelicFilter(
            selectedRelics,
            generatedRelicCount,
            GetCapsulePriorConsumption()));
    }

    #region helpers

    [Flags]
    private enum RngStreams
    {
        None = 0,
        Rewards = 1 << 0,
        Transformations = 1 << 1,
        NonCombatGeneration = 1 << 2,
    }

    private static RngStreams GetRngStreams(NeowOptions option)
    {
        return option switch
        {
            NeowOptions.SmallCapsule or
                NeowOptions.LargeCapsule or
                NeowOptions.LeadPaperweight or
                NeowOptions.LostCoffer or
                NeowOptions.ArcaneScroll or
                NeowOptions.HeftyTablet or
                NeowOptions.ScrollBoxes => RngStreams.Rewards,

            NeowOptions.Kaleidoscope => RngStreams.Rewards | RngStreams.NonCombatGeneration,
            NeowOptions.LeafyPoultice => RngStreams.Transformations,
            NeowOptions.NewLeaf => RngStreams.Transformations,
            NeowOptions.PhialHolster => RngStreams.NonCombatGeneration,
            _ => RngStreams.None
        };
    }

    private static bool DoRngStreamsOverlap(RngStreams a, RngStreams b)
    {
        return (a & b) != RngStreams.None;
    }

    // This can be tested by debugging in the respective relic and finding all RNG counts at the end of the pickup
    private static PriorRngConsumption GetDeterministicConsumption(NeowOptions option)
    {
        return option switch
        {
            NeowOptions.SmallCapsule => new PriorRngConsumption(1, 0),
            NeowOptions.LargeCapsule => new PriorRngConsumption(2, 0),
            NeowOptions.LeadPaperweight => new PriorRngConsumption(6, 0),
            // 9 for card reward, 2 for potion
            NeowOptions.LostCoffer => new PriorRngConsumption(11, 0),
            NeowOptions.Kaleidoscope => new PriorRngConsumption(18, 0, NonCombatGenerationRngSteps: RngHelper.RngCounters.KaleidoscopeNonCombatGenerationCounter),
            NeowOptions.ArcaneScroll => new PriorRngConsumption(1, 0),
            // 3 rare cards, with no rarity or upgrade rolls
            NeowOptions.HeftyTablet => new PriorRngConsumption(3, 0),
            NeowOptions.LeafyPoultice => new PriorRngConsumption(0, 2),
            NeowOptions.NewLeaf => new PriorRngConsumption(0, 1),
            NeowOptions.PhialHolster => new PriorRngConsumption(0, 0, NonCombatGenerationRngSteps: 4),

            NeowOptions.ScrollBoxes => PriorRngConsumption.None,
            _ => PriorRngConsumption.None
        };
    }
    
    private static void AddPhialHolsterPotionFilter(List<IFilter> filters)
    {
        var selectedPotions = new List<PotionOptions>
            {
                FilterTheSpire2Config.PhialHolsterPotionOption1,
                FilterTheSpire2Config.PhialHolsterPotionOption2,
            }
            .Where(potion => potion != PotionOptions.Any)
            .Distinct()
            .ToList();

        if (selectedPotions.Count == 0)
        {
            return;
        }

        if (FilterTheSpire2Config.NeowOptions == NeowOptions.PhialHolster)
        {
            filters.Add(new PhialHolsterFilter(selectedPotions));
            return;
        }

        if (FilterTheSpire2Config.NeowOptions != NeowOptions.NeowsBones)
        {
            return;
        }

        var option1 = FilterTheSpire2Config.NeowsBonesRelicOption1;
        var option2 = FilterTheSpire2Config.NeowsBonesRelicOption2;

        if (option1 == NeowOptions.PhialHolster)
        {
            filters.Add(new PhialHolsterFilter(
                selectedPotions,
                RngHelper.GetNeowsBonesBaseConsumption().NonCombatGenerationRngSteps));
        }
        else if (option2 == NeowOptions.PhialHolster)
        {
            var priorConsumption = AddConsumption(
                RngHelper.GetNeowsBonesBaseConsumption(),
                GetDeterministicConsumption(option1));

            filters.Add(new PhialHolsterFilter(
                selectedPotions,
                priorConsumption.NonCombatGenerationRngSteps));
        }
    }

    private static PriorRngConsumption GetCapsulePriorConsumption()
    {
        if (FilterTheSpire2Config.NeowOptions != NeowOptions.NeowsBones)
        {
            return PriorRngConsumption.None;
        }

        var configuredOption1 = FilterTheSpire2Config.NeowsBonesRelicOption1;
        var configuredOption2 = FilterTheSpire2Config.NeowsBonesRelicOption2;

        var (orderedOption1, _) = GetRequiredNeowOrder(
            configuredOption1,
            configuredOption2);

        var bonesBaseConsumption = RngHelper.GetNeowsBonesBaseConsumption();

        if (GetCapsuleRelicCount(orderedOption1) > 0)
        {
            return bonesBaseConsumption;
        }

        return AddConsumption(
            bonesBaseConsumption,
            GetDeterministicConsumption(orderedOption1));
    }

    

    private static (NeowOptions Option1, NeowOptions Option2) GetRequiredNeowOrder(
        NeowOptions option1,
        NeowOptions option2)
    {
        if (option1 == NeowOptions.ScrollBoxes &&
            DoRngStreamsOverlap(GetRngStreams(option1), GetRngStreams(option2)))
        {
            return (option2, option1);
        }

        return (option1, option2);
    }

    private static int GetTotalCapsuleRelicCount()
    {
        if (FilterTheSpire2Config.NeowOptions != NeowOptions.NeowsBones)
        {
            return GetCapsuleRelicCount(FilterTheSpire2Config.NeowOptions);
        }

        return GetCapsuleRelicCount(FilterTheSpire2Config.NeowsBonesRelicOption1) +
               GetCapsuleRelicCount(FilterTheSpire2Config.NeowsBonesRelicOption2);
    }

    public static int GetCapsuleRelicCount(NeowOptions option)
    {
        return option switch
        {
            NeowOptions.SmallCapsule => 1,
            NeowOptions.LargeCapsule => 2,
            _ => 0
        };
    }

    private static PriorRngConsumption AddConsumption(
        PriorRngConsumption a,
        PriorRngConsumption b)
    {
        return new PriorRngConsumption(
            RewardsRngSteps: a.RewardsRngSteps + b.RewardsRngSteps,
            TransformationsRngSteps: a.TransformationsRngSteps + b.TransformationsRngSteps,
            NonCombatGenerationRngSteps: a.NonCombatGenerationRngSteps + b.NonCombatGenerationRngSteps);
    }

    #endregion
}