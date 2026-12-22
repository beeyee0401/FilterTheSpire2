using System.Reflection;
using BaseLib;
using BaseLib.Config;
using BaseLib.Config.UI;
using FilterTheSpire2.Code.Acts;
using FilterTheSpire2.Code.Ancients.Config;
using FilterTheSpire2.Code.Cards;
using FilterTheSpire2.Code.Characters;
using FilterTheSpire2.Code.Config.Logic;
using FilterTheSpire2.Code.Events;
using FilterTheSpire2.Code.Potions;
using FilterTheSpire2.Code.Relics;
using Godot;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Unlocks;

namespace FilterTheSpire2.Code.Config;

public class FilterTheSpire2Config : SimpleModConfig
{
    [ConfigHoverTip]
    public static CharacterOptions Character { get; set; } = CharacterOptions.Any;
    
    [ConfigSection("Act1Section")] 
    public static ActLocations Act1Location { get; set; } = ActLocations.Any;
    
    [ConfigVisibleIf(nameof(ShouldShowAct1LocationFilters))]
    [ConfigDropdownOverrideLocalization("BOSS_OPTIONS")]
    public static BossOptions Act1Boss { get; set; } = BossOptions.Any;

    [ConfigVisibleIf(nameof(ShouldShowAct1LocationFilters))]
    [ConfigDropdownOverrideLocalization("EVENT_OPTIONS")]
    public static EventOptions Act1FirstEvent { get; set; } = EventOptions.Any;
    
    public static NeowOptions NeowOptions { get; set; } = NeowOptions.Any;
    
    [ConfigHideInUI]
    [ConfigDropdownOverrideLocalization("NEOW_OPTIONS")]
    [ConfigHoverTip]
    public static NeowOptions NeowsBonesRelicOption1 { get; set; } = NeowOptions.Any;
    
    [ConfigHideInUI]
    [ConfigDropdownOverrideLocalization("NEOW_OPTIONS")]
    [ConfigHoverTip]
    public static NeowOptions NeowsBonesRelicOption2 { get; set; } = NeowOptions.Any;
    
    [ConfigHideInUI]
    public static CardOptions NeowsBonesCurseOption { get; set; } = CardOptions.Any;
    
    [ConfigHideInUI]
    [ConfigDropdownOverrideLocalization("RELIC_OPTIONS")]
    public static RelicOptions CapsuleRelicOption1 { get; set; } = RelicOptions.Any;

    [ConfigHideInUI]
    [ConfigDropdownOverrideLocalization("RELIC_OPTIONS")]
    public static RelicOptions CapsuleRelicOption2 { get; set; } = RelicOptions.Any;
    
    [ConfigHideInUI]
    [ConfigDropdownOverrideLocalization("RELIC_OPTIONS")]
    public static RelicOptions CapsuleRelicOption3 { get; set; } = RelicOptions.Any;
    
    [ConfigHideInUI]
    [ConfigDropdownOverrideLocalization("CARD_OPTIONS")]
    public static CardOptions LeadPaperweightOption { get; set; } = CardOptions.Any;
    
    [ConfigHideInUI]
    [ConfigDropdownOverrideLocalization("CARD_OPTIONS")]
    public static CardOptions NewLeafOption { get; set; } = CardOptions.Any;
    
    [ConfigHideInUI]
    [ConfigDropdownOverrideLocalization("CARD_OPTIONS")]
    public static CardOptions LeafyPoulticeOption1 { get; set; } = CardOptions.Any;
    
    [ConfigHideInUI]
    [ConfigDropdownOverrideLocalization("CARD_OPTIONS")]
    public static CardOptions LeafyPoulticeOption2 { get; set; } = CardOptions.Any;
    
    [ConfigHideInUI]
    [ConfigDropdownOverrideLocalization("CARD_OPTIONS")]
    public static CardOptions LostCofferCardOption { get; set; } = CardOptions.Any;
    
    [ConfigHideInUI]
    [ConfigDropdownOverrideLocalization("POTION_OPTIONS")]
    public static PotionOptions LostCofferPotionOption { get; set; } = PotionOptions.Any;
    
    [ConfigHideInUI]
    [ConfigDropdownOverrideLocalization("CARD_OPTIONS")]
    public static CardOptions KaleidoscopeOption1 { get; set; } = CardOptions.Any;
    
    [ConfigHideInUI]
    [ConfigDropdownOverrideLocalization("CARD_OPTIONS")]
    public static CardOptions KaleidoscopeOption2 { get; set; } = CardOptions.Any;
    
    [ConfigHideInUI]
    [ConfigDropdownOverrideLocalization("CARD_OPTIONS")]
    public static CardOptions ArcaneScrollOption { get; set; } = CardOptions.Any;
    
    [ConfigHideInUI]
    [ConfigDropdownOverrideLocalization("POTION_OPTIONS")]
    public static PotionOptions PhialHolsterPotionOption1 { get; set; } = PotionOptions.Any;

    [ConfigHideInUI]
    [ConfigDropdownOverrideLocalization("POTION_OPTIONS")]
    public static PotionOptions PhialHolsterPotionOption2 { get; set; } = PotionOptions.Any;
    
    [ConfigSection("Act2Section")]
    public static ActLocations Act2Location { get; set; } = ActLocations.Any;
    
    [ConfigVisibleIf(nameof(ShouldShowAct2LocationFilters))]
    [ConfigDropdownOverrideLocalization("BOSS_OPTIONS")]
    public static BossOptions Act2Boss { get; set; } = BossOptions.Any;

    [ConfigVisibleIf(nameof(ShouldShowAct2LocationFilters))]
    [ConfigDropdownOverrideLocalization("EVENT_OPTIONS")]
    public static EventOptions Act2FirstEvent { get; set; } = EventOptions.Any;
    
    public static Ancient Act2Ancient { get; set; } = Ancient.Any;
    
    [ConfigVisibleIf(nameof(Act2Ancient), Ancient.Orobas)]
    public static OrobasOptions OrobasOptions { get; set; } = OrobasOptions.Any;
    
    [ConfigVisibleIf(nameof(ShouldShowSeaGlassCharacters))]
    public static CharacterOptions SeaGlassCharacter { get; set; } = CharacterOptions.Any;

    [ConfigVisibleIf(nameof(ShouldShowOrobasTouchCondition))]
    [ConfigHoverTip]
    [ConfigDropdownOverrideLocalization("CONDITION_ASSUMPTION")]
    public static ConditionAssumption OrobasTouchCondition { get; set; } = ConditionAssumption.AssumeMet;

    [ConfigVisibleIf(nameof(ShouldShowOrobasToothCondition))]
    [ConfigHoverTip]
    [ConfigDropdownOverrideLocalization("CONDITION_ASSUMPTION")]
    public static ConditionAssumption OrobasToothCondition { get; set; } = ConditionAssumption.AssumeMet;

    [ConfigVisibleIf(nameof(Act2Ancient), Ancient.Pael)]
    public static PaelOptions PaelOptions { get; set; } = PaelOptions.Any;

    [ConfigVisibleIf(nameof(ShouldShowPaelClawCondition))]
    [ConfigHoverTip]
    [ConfigDropdownOverrideLocalization("CONDITION_ASSUMPTION")]
    public static ConditionAssumption PaelClawCondition { get; set; } = ConditionAssumption.AssumeMet;

    [ConfigVisibleIf(nameof(ShouldShowPaelToothCondition))]
    [ConfigHoverTip]
    [ConfigDropdownOverrideLocalization("CONDITION_ASSUMPTION")]
    public static ConditionAssumption PaelToothCondition { get; set; } = ConditionAssumption.AssumeMet;

    [ConfigVisibleIf(nameof(ShouldShowPaelLegionCondition))]
    [ConfigHoverTip]
    [ConfigDropdownOverrideLocalization("CONDITION_ASSUMPTION")]
    public static ConditionAssumption PaelLegionCondition { get; set; } = ConditionAssumption.AssumeMet;

    [ConfigVisibleIf(nameof(Act2Ancient), Ancient.Tezcatara)]
    public static TezcataraOptions TezcataraOptions { get; set; } = TezcataraOptions.Any;

    [ConfigVisibleIf(nameof(ShouldShowTezcataraSoupCondition))]
    [ConfigHoverTip]
    [ConfigDropdownOverrideLocalization("CONDITION_ASSUMPTION")]
    public static ConditionAssumption TezcataraSoupCondition { get; set; } = ConditionAssumption.AssumeMet;
    
    [ConfigSection("Act3Section")]
    public static ActLocations Act3Location { get; set; } = ActLocations.Any;
    
    [ConfigVisibleIf(nameof(ShouldShowAct3LocationFilters))]
    [ConfigDropdownOverrideLocalization("BOSS_OPTIONS")]
    public static BossOptions Act3FirstBoss { get; set; } = BossOptions.Any;
    
    [ConfigVisibleIf(nameof(ShouldShowAct3LocationFilters))]
    [ConfigHoverTip]
    [ConfigDropdownOverrideLocalization("BOSS_OPTIONS")]
    public static BossOptions Act3SecondBoss { get; set; } = BossOptions.Any;

    [ConfigVisibleIf(nameof(ShouldShowAct3LocationFilters))]
    [ConfigDropdownOverrideLocalization("EVENT_OPTIONS")]
    public static EventOptions Act3FirstEvent { get; set; } = EventOptions.Any;
    
    public static Ancient Act3Ancient { get; set; } = Ancient.Any;
    
    [ConfigVisibleIf(nameof(Act3Ancient), Ancient.Nonupeipe)]
    public static NonupeipeOptions NonupeipeOptions { get; set; } = NonupeipeOptions.Any;

    [ConfigVisibleIf(nameof(ShouldShowNonupeipeBraceletCondition))]
    [ConfigHoverTip]
    [ConfigDropdownOverrideLocalization("CONDITION_ASSUMPTION")]
    public static ConditionAssumption NonupeipeBraceletCondition { get; set; } = ConditionAssumption.AssumeMet;

    [ConfigVisibleIf(nameof(Act3Ancient), Ancient.Tanx)]
    public static TanxOptions TanxOptions { get; set; } = TanxOptions.Any;

    [ConfigVisibleIf(nameof(ShouldShowTanxBoomerangCondition))]
    [ConfigHoverTip]
    [ConfigDropdownOverrideLocalization("CONDITION_ASSUMPTION")]
    public static ConditionAssumption TanxBoomerangCondition { get; set; } = ConditionAssumption.AssumeMet;

    [ConfigVisibleIf(nameof(Act3Ancient), Ancient.Vakuu)]
    public static VakuuOptions VakuuOptions { get; set; } = VakuuOptions.Any;

    [ConfigHideInUI]
    public static DarvOptions DarvOptions { get; set; } = DarvOptions.Any;
    
    [ConfigSection("RelicsSection")]
    [ConfigHoverTip]
    [ConfigDropdownOverrideLocalization("RELIC_OPTIONS")]
    public static RelicOptions CommonRelic { get; set; } = RelicOptions.Any;
    
    [ConfigHoverTip]
    [ConfigDropdownOverrideLocalization("RELIC_OPTIONS")]
    public static RelicOptions UncommonRelic { get; set; } = RelicOptions.Any;
    
    [ConfigHoverTip]
    [ConfigDropdownOverrideLocalization("RELIC_OPTIONS")]
    public static RelicOptions RareRelic { get; set; } = RelicOptions.Any;
    
    [ConfigDropdownOverrideLocalization("RELIC_OPTIONS")]
    public static RelicOptions ShopRelic { get; set; } = RelicOptions.Any;

    /// <summary>
    /// Experimental: pre-filter seeds on the GPU before the normal CPU checks. Off by default; when
    /// off, the original CPU-only search runs exactly as before. See GpuSeedSearchRunner.
    /// </summary>
    [ConfigSection("PerformanceSection")]
    [ConfigHoverTip]
    public static bool UseGpuAcceleration { get; set; } = false;
    
    public static ColorRect CreateCardDivider() => CreateDividerControl();

    public NConfigOptionRow CreateHiddenOptionRow(string propertyName, out List<NConfigDropdownItem.ItemData> masterItems)
    {
        var property = typeof(FilterTheSpire2Config).GetCachedProperty(propertyName, BindingFlags.Public | BindingFlags.Static)!;
        var row = GenerateOptionFromProperty(property);
        var dropdown = ConfigDropdownUtilities.GetDropdownFromRow(row);
        masterItems = dropdown != null ? ConfigDropdownUtilities.GetItems(dropdown) : [];
        return row;
    }
    
    public override void SetupConfigUI(Control optionContainer)
    {
        if (SaveManager.Instance.GetUnlocksRemaining() > 0)
        {
            var label = new Label
            {
                Text = LocString.GetIfExists("settings_ui", $"{ModPrefix}unlock_message")?.GetRawText() ?? 
                       "You must have everything unlocked to use Filter the Spire. Play more or use the 'unlock all' console command!",
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                AutowrapMode = TextServer.AutowrapMode.WordSmart
            };
            
            label.AddThemeFontSizeOverride("font_size", 24);

            optionContainer.AddChild(label);
            return;
        }
        base.SetupConfigUI(optionContainer);

        for (var i = 1; i <= 3; i++)
        {
            var (dropdown, items) =
                ConfigDropdownUtilities.GetDropdownListItems(
                    optionContainer,
                    $"Act{i}Location");

            var newItems = items
                .Where(item =>
                {
                    var location = (ActLocations)item.Value!;
                    return location == ActLocations.Any ||
                           ActLocationRules.IsValidForAct(i, location);
                }).ToList();

            ConfigDropdownUtilities.RefreshDropdownItems(dropdown, newItems);
        }

        var resetContainer = optionContainer.GetNodeOrNull<Control>("ResetDefaultsButtonContainer");
        if (resetContainer != null)
        {
            optionContainer.MoveChild(resetContainer, -1);
        }

        SetupFocusNeighbors(optionContainer);

        AncientConfigController.SetupAncientDropdownConfig(optionContainer);
        MultiActAncientController.SetupMultiActAncientConfig(optionContainer);
        CharacterConfigController.SetupCharacterDropdownConfig(optionContainer);
        NeowConfigController.SetupNeowDropdownConfig(optionContainer);
        BossConfigController.SetupBossDropdownConfig(optionContainer);
        EventConfigController.SetupEventDropdownConfig(optionContainer);
        
        var bottomSpacer = new Control
        {
            Name = "BottomScrollSpacer",
            CustomMinimumSize = new Vector2(0, 400),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        optionContainer.AddChild(bottomSpacer);
    }
    
    public static bool IsCharacterDependentNeowOutcomeActive(NeowOptions option)
    {
        return Character != CharacterOptions.Any && 
               (NeowOptions == option ||
                (NeowOptions == NeowOptions.NeowsBones && 
                 (NeowsBonesRelicOption1 == option || NeowsBonesRelicOption2 == option)));
    }
    
    /// <summary>The ancient-condition settings, as the ancient filters take them.</summary>
    public static AncientConditionSettings GetAncientConditionSettings() => new(
        new Dictionary<AncientCondition, ConditionAssumption>
        {
            [AncientCondition.BeautifulBracelet] = NonupeipeBraceletCondition,
            [AncientCondition.TriBoomerang] = TanxBoomerangCondition,
            [AncientCondition.PaelsClaw] = PaelClawCondition,
            [AncientCondition.PaelsTooth] = PaelToothCondition,
            [AncientCondition.PaelsLegion] = PaelLegionCondition,
            [AncientCondition.NutritiousSoup] = TezcataraSoupCondition,
            [AncientCondition.TouchOfOrobas] = OrobasTouchCondition,
            [AncientCondition.ArchaicTooth] = OrobasToothCondition,
        });

    // A condition row only shows when it can change whether the wanted relic is offered: the
    // wanted relic is in the same pool as the conditional one, and is not that relic itself.

    private static bool ShouldShowOrobasTouchCondition() =>
        Act2Ancient == Ancient.Orobas && OrobasOptions == OrobasOptions.ArchaicTooth;

    private static bool ShouldShowOrobasToothCondition() =>
        Act2Ancient == Ancient.Orobas && OrobasOptions == OrobasOptions.TouchOfOrobas;

    private static bool ShouldShowPaelClawCondition() =>
        Act2Ancient == Ancient.Pael &&
        PaelOptions is PaelOptions.PaelsWing or PaelOptions.PaelsTooth or PaelOptions.PaelsGrowth;

    private static bool ShouldShowPaelToothCondition() =>
        Act2Ancient == Ancient.Pael &&
        PaelOptions is PaelOptions.PaelsWing or PaelOptions.PaelsClaw or PaelOptions.PaelsGrowth;

    private static bool ShouldShowPaelLegionCondition() =>
        Act2Ancient == Ancient.Pael && PaelOptions is PaelOptions.PaelsEye or PaelOptions.PaelsBlood;

    private static bool ShouldShowTezcataraSoupCondition() =>
        Act2Ancient == Ancient.Tezcatara &&
        TezcataraOptions is TezcataraOptions.VeryHotCocoa or TezcataraOptions.YummyCookie;

    private static bool ShouldShowNonupeipeBraceletCondition() =>
        Act3Ancient == Ancient.Nonupeipe &&
        NonupeipeOptions is not (NonupeipeOptions.Any or NonupeipeOptions.BeautifulBracelet);

    private static bool ShouldShowTanxBoomerangCondition() =>
        Act3Ancient == Ancient.Tanx && TanxOptions is not (TanxOptions.Any or TanxOptions.TriBoomerang);

    private static bool ShouldShowSeaGlassCharacters()
    {
        return Character != CharacterOptions.Any && 
               Act2Ancient == Ancient.Orobas && 
               OrobasOptions == OrobasOptions.SeaGlass;
    }
    
    private static bool ShouldShowAct1LocationFilters()
    {
        return Act1Location != ActLocations.Any;
    }

    private static bool ShouldShowAct2LocationFilters()
    {
        return Act2Location != ActLocations.Any;
    }

    private static bool ShouldShowAct3LocationFilters()
    {
        return Act3Location != ActLocations.Any;
    }
}