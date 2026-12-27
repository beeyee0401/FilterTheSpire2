using System.Reflection;
using BaseLib;
using BaseLib.Config;
using BaseLib.Config.UI;
using FilterTheSpire2.Code.Acts;
using FilterTheSpire2.Code.Ancients.Config;
using FilterTheSpire2.Code.Cards;
using FilterTheSpire2.Code.Characters;
using FilterTheSpire2.Code.Config.Logic;
using FilterTheSpire2.Code.Config.UI;
using FilterTheSpire2.Code.Events;
using FilterTheSpire2.Code.Helpers;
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
    [ConfigHoverTip]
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
    [ConfigHoverTip]
    [ConfigDropdownOverrideLocalization("EVENT_OPTIONS")]
    public static EventOptions Act2FirstEvent { get; set; } = EventOptions.Any;
    
    public static Ancient Act2Ancient { get; set; } = Ancient.Any;
    
    [ConfigVisibleIf(nameof(Act2Ancient), Ancient.Orobas)]
    public static OrobasOptions OrobasOptions { get; set; } = OrobasOptions.Any;
    
    [ConfigVisibleIf(nameof(ShouldShowSeaGlassCharacters))]
    public static CharacterOptions SeaGlassCharacter { get; set; } = CharacterOptions.Any;



    [ConfigVisibleIf(nameof(Act2Ancient), Ancient.Pael)]
    public static PaelOptions PaelOptions { get; set; } = PaelOptions.Any;




    [ConfigVisibleIf(nameof(Act2Ancient), Ancient.Tezcatara)]
    public static TezcataraOptions TezcataraOptions { get; set; } = TezcataraOptions.Any;

    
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
    [ConfigHoverTip]
    [ConfigDropdownOverrideLocalization("EVENT_OPTIONS")]
    public static EventOptions Act3FirstEvent { get; set; } = EventOptions.Any;
    
    public static Ancient Act3Ancient { get; set; } = Ancient.Any;
    
    [ConfigVisibleIf(nameof(Act3Ancient), Ancient.Nonupeipe)]
    public static NonupeipeOptions NonupeipeOptions { get; set; } = NonupeipeOptions.Any;


    [ConfigVisibleIf(nameof(Act3Ancient), Ancient.Tanx)]
    public static TanxOptions TanxOptions { get; set; } = TanxOptions.Any;


    [ConfigVisibleIf(nameof(Act3Ancient), Ancient.Vakuu)]
    public static VakuuOptions VakuuOptions { get; set; } = VakuuOptions.Any;

    [ConfigHideInUI]
    public static DarvOptions DarvOptions { get; set; } = DarvOptions.Any;
    
    [ConfigSection("RelicsSection")]
    [ConfigHoverTip]
    [ConfigDropdownOverrideLocalization("RELIC_OPTIONS")]
    public static RelicOptions CommonRelic { get; set; } = RelicOptions.Any;

    [ConfigHideInUI]
    [ConfigDropdownOverrideLocalization("RELIC_OPTIONS")]
    public static RelicOptions SecondCommonRelic { get; set; } = RelicOptions.Any;

    [ConfigHideInUI]
    [ConfigDropdownOverrideLocalization("RELIC_OPTIONS")]
    public static RelicOptions ThirdCommonRelic { get; set; } = RelicOptions.Any;
    
    [ConfigHoverTip]
    [ConfigDropdownOverrideLocalization("RELIC_OPTIONS")]
    public static RelicOptions UncommonRelic { get; set; } = RelicOptions.Any;

    [ConfigHideInUI]
    [ConfigDropdownOverrideLocalization("RELIC_OPTIONS")]
    public static RelicOptions SecondUncommonRelic { get; set; } = RelicOptions.Any;

    [ConfigHideInUI]
    [ConfigDropdownOverrideLocalization("RELIC_OPTIONS")]
    public static RelicOptions ThirdUncommonRelic { get; set; } = RelicOptions.Any;
    
    [ConfigHoverTip]
    [ConfigDropdownOverrideLocalization("RELIC_OPTIONS")]
    public static RelicOptions RareRelic { get; set; } = RelicOptions.Any;

    [ConfigHideInUI]
    [ConfigDropdownOverrideLocalization("RELIC_OPTIONS")]
    public static RelicOptions SecondRareRelic { get; set; } = RelicOptions.Any;

    [ConfigHideInUI]
    [ConfigDropdownOverrideLocalization("RELIC_OPTIONS")]
    public static RelicOptions ThirdRareRelic { get; set; } = RelicOptions.Any;
    
    [ConfigHoverTip]
    [ConfigDropdownOverrideLocalization("RELIC_OPTIONS")]
    public static RelicOptions ShopRelic { get; set; } = RelicOptions.Any;

    [ConfigHideInUI]
    [ConfigDropdownOverrideLocalization("RELIC_OPTIONS")]
    public static RelicOptions SecondShopRelic { get; set; } = RelicOptions.Any;

    [ConfigHideInUI]
    [ConfigDropdownOverrideLocalization("RELIC_OPTIONS")]
    public static RelicOptions ThirdShopRelic { get; set; } = RelicOptions.Any;

    [ConfigSection("EliteRelicsSection")]
    [ConfigHoverTip]
    [ConfigDropdownOverrideLocalization("RELIC_OPTIONS")]
    public static RelicOptions EliteRelic1 { get; set; } = RelicOptions.Any;

    [ConfigHoverTip]
    [ConfigVisibleIf(nameof(ShouldShowFightsBeforeElite1))]
    [ConfigSlider(0, 15)]
    public static int FightsBeforeElite1 { get; set; } = 3;

    [ConfigHoverTip]
    [ConfigVisibleIf(nameof(ShouldShowFightsBeforeElite1))]
    public static bool ChestBeforeElite1 { get; set; } = false;

    [ConfigHoverTip]
    [ConfigDropdownOverrideLocalization("RELIC_OPTIONS")]
    public static RelicOptions EliteRelic2 { get; set; } = RelicOptions.Any;

    [ConfigHoverTip]
    [ConfigVisibleIf(nameof(ShouldShowFightsBeforeElite2))]
    [ConfigSlider(0, 15)]
    public static int FightsBeforeElite2 { get; set; } = 1;

    [ConfigHoverTip]
    [ConfigVisibleIf(nameof(ShouldShowFightsBeforeElite2))]
    public static bool ChestBeforeElite2 { get; set; } = false;

    [ConfigHoverTip]
    [ConfigDropdownOverrideLocalization("RELIC_OPTIONS")]
    public static RelicOptions EliteRelic3 { get; set; } = RelicOptions.Any;

    [ConfigHoverTip]
    [ConfigVisibleIf(nameof(ShouldShowFightsBeforeElite3))]
    [ConfigSlider(0, 15)]
    public static int FightsBeforeElite3 { get; set; } = 1;

    [ConfigHoverTip]
    [ConfigVisibleIf(nameof(ShouldShowFightsBeforeElite3))]
    public static bool ChestBeforeElite3 { get; set; } = false;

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
        if (RelicPicker.HasPicker(property))
        {
            RelicPicker.Attach(this, row, [property]);
        }
        return row;
    }
    
    public override void SetupConfigUI(Control optionContainer)
    {
        if (!UnlockHelper.HasEverythingUnlocked(SaveManager.Instance.GenerateUnlockStateFromProgress().ToSerializable()))
        {
            var label = new Label
            {
                Text = LocString.GetIfExists("settings_ui", $"{ModPrefix}unlock_message")?.GetRawText() ?? 
                       "You must have everything unlocked and revealed on the Timeline to use Filter the Spire 2. Play more or use the 'unlock all' console command!",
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

        AttachPickers(optionContainer);
        SetupFocusNeighbors(optionContainer);

        AncientConfigController.SetupAncientDropdownConfig(optionContainer);
        MultiActAncientController.SetupMultiActAncientConfig(optionContainer);
        CharacterConfigController.SetupCharacterDropdownConfig(optionContainer);
        NeowConfigController.SetupNeowDropdownConfig(optionContainer);
        BossConfigController.SetupBossDropdownConfig(optionContainer);
        EventConfigController.SetupEventDropdownConfig(optionContainer);
        EliteRelicConfigController.SetupEliteRelicDropdownConfig(optionContainer);
        
        var bottomSpacer = new Control
        {
            Name = "BottomScrollSpacer",
            CustomMinimumSize = new Vector2(0, 400),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        optionContainer.AddChild(bottomSpacer);
    }
    
    /// <summary>
    /// Shows a picker instead of a dropdown on every generated relic and event row. Rows built later get theirs in
    /// <see cref="CreateHiddenOptionRow"/>.
    /// </summary>
    private void AttachPickers(Control optionContainer)
    {
        foreach (var property in ConfigProperties.Where(RelicPicker.HasPicker))
        {
            var row = optionContainer.GetNodeOrNull<NConfigOptionRow>("%" + property.Name);
            if (row != null)
            {
                RelicPicker.Attach(this, row, RelicSlots.GetSlots(property));
            }
        }
    }

    public static bool IsCharacterDependentNeowOutcomeActive(NeowOptions option)
    {
        return Character != CharacterOptions.Any && IsNeowOutcomeActive(option);
    }

    /// <summary>Whether this relic is picked, as Neow's option or as one of the relics from Neow's Bones.</summary>
    public static bool IsNeowOutcomeActive(NeowOptions option)
    {
        return NeowOptions == option ||
               (NeowOptions == NeowOptions.NeowsBones &&
                (NeowsBonesRelicOption1 == option || NeowsBonesRelicOption2 == option));
    }
    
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

    // A later elite's relic also depends on the fights before the earlier ones.
    private static bool ShouldShowFightsBeforeElite1()
    {
        return EliteRelic1 != RelicOptions.Any || ShouldShowFightsBeforeElite2();
    }

    private static bool ShouldShowFightsBeforeElite2()
    {
        return EliteRelic2 != RelicOptions.Any || ShouldShowFightsBeforeElite3();
    }

    private static bool ShouldShowFightsBeforeElite3()
    {
        return EliteRelic3 != RelicOptions.Any;
    }
}