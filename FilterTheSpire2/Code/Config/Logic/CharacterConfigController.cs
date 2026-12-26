using System.Reflection;
using BaseLib.Config;
using BaseLib.Config.UI;
using FilterTheSpire2.Code.Ancients.Config;
using FilterTheSpire2.Code.Cards;
using FilterTheSpire2.Code.Characters;
using FilterTheSpire2.Code.Relics;
using Godot;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Localization;

namespace FilterTheSpire2.Code.Config.Logic;

public static class CharacterConfigController
{
    private static CharacterOptions _currentCharacterSelection;
    private static readonly Dictionary<RelicRarity, NConfigDropdown> RelicDropdowns = new();
    private static readonly Dictionary<RelicRarity, List<NConfigDropdownItem.ItemData>> RelicMasterItems = new();
    private static readonly Dictionary<string, ColorRect> CardDividers = new();
    
    private static Control? _optionContainer;
    private static Control? _cardSectionContainer;
    private static readonly Dictionary<string, NConfigDropdown> CardDropdowns = new();
    private static readonly Dictionary<string, NConfigOptionRow> CardRows = new();
    private static readonly Dictionary<RelicRarity, NConfigOptionRow> RelicRows = new();
    private static readonly Dictionary<RelicRarity, ColorRect> RelicDividers = new();
    private static readonly Dictionary<string, List<NConfigDropdownItem.ItemData>> CardMasterItems = new();
    private static readonly Dictionary<string, bool> CardRowVisibility = new();
    private static MegaRichTextLabel? _characterNote;
    
    private static readonly (string PropName, NeowOptions option)[] CardSlots =
    [
        (nameof(FilterTheSpire2Config.LeafyPoulticeOption1), NeowOptions.LeafyPoultice),
        (nameof(FilterTheSpire2Config.LeafyPoulticeOption2), NeowOptions.LeafyPoultice),
        (nameof(FilterTheSpire2Config.NewLeafOption), NeowOptions.NewLeaf),
        (nameof(FilterTheSpire2Config.LostCofferCardOption), NeowOptions.LostCoffer),
        (nameof(FilterTheSpire2Config.KaleidoscopeOption1), NeowOptions.Kaleidoscope),
        (nameof(FilterTheSpire2Config.KaleidoscopeOption2), NeowOptions.Kaleidoscope),
        (nameof(FilterTheSpire2Config.ArcaneScrollOption), NeowOptions.ArcaneScroll)
    ];
    
    private readonly struct CharacterOnSetHandler(
        CharacterOptions character,
        Action originalOnSet)
    {
        public void Invoke()
        {
            originalOnSet.Invoke();
            var characterChanged = character != _currentCharacterSelection;
            _currentCharacterSelection = character;
            SyncAllDropdowns(characterChanged);
        }
    }
    
    public static void SetupCharacterDropdownConfig(Control optionContainer)
    {
        _optionContainer = optionContainer;
        _cardSectionContainer = null;
        CardDropdowns.Clear();
        CardRows.Clear();
        CardRowVisibility.Clear();
        CardDividers.Clear();
        _characterNote = null;
        
        _currentCharacterSelection = FilterTheSpire2Config.Character;
        RebuildCharacterDropdown(optionContainer);

        SetRelicDropdownsFromCharacter(optionContainer, RelicRarity.Common, nameof(FilterTheSpire2Config.CommonRelic));
        SetRelicDropdownsFromCharacter(optionContainer, RelicRarity.Uncommon, nameof(FilterTheSpire2Config.UncommonRelic));
        SetRelicDropdownsFromCharacter(optionContainer, RelicRarity.Rare, nameof(FilterTheSpire2Config.RareRelic));
        SetRelicDropdownsFromCharacter(optionContainer, RelicRarity.Shop, nameof(FilterTheSpire2Config.ShopRelic));

        SyncRelicRowVisibility();
        
        EnsureCardRows(optionContainer, characterChanged: false);
    }
    
    #region Relic dropdowns
    private static void RegisterDropdown(RelicRarity relicRarity, NConfigDropdown dropdown)
    {
        RelicDropdowns[relicRarity] = dropdown;
    }
    
    private static void SetRelicDropdownsFromCharacter(Control optionContainer, RelicRarity relicRarity, string propName)
    {
        var row = optionContainer.GetNodeOrNull<NConfigOptionRow>("%" + propName);
        if (row != null)
        {
            RelicRows[relicRarity] = row;

            var parent = row.GetParent();
            var rowIndex = row.GetIndex();
            if (parent != null && rowIndex > 0 && parent.GetChild(rowIndex - 1) is ColorRect divider)
            {
                RelicDividers[relicRarity] = divider;
            }
        }

        var (dropdown, items) = ConfigDropdownUtilities.GetDropdownListItems(optionContainer, propName);
        
        RegisterDropdown(relicRarity, dropdown);
        
        if (!RelicMasterItems.ContainsKey(relicRarity))
        {
            RelicMasterItems[relicRarity] = items.ToList();
        }
        
        RebuildDropdownForCharacter(relicRarity, dropdown, false);
    }
    
    private static void RebuildDropdownForCharacter(RelicRarity relicRarity, NConfigDropdown dropdown, bool shouldCheckToReset)
    {
        var source = RelicMasterItems[relicRarity];

        // Character relics can never be guaranteed as the first common/uncommon/rare relic, because
        // treasure chests draw from the shared bag, which never contains them. Shop relics only come from shops.
        var relicPool = (relicRarity == RelicRarity.Shop
            ? RelicRules.GetRelicPool(relicRarity)
            : RelicRules.GetSharedRelicPool(relicRarity)).ToHashSet();
        
        var rebuilt = new List<NConfigDropdownItem.ItemData>();
        foreach (var item in source)
        {
            var value = (RelicOptions)item.Value!;

            if (value == RelicOptions.Any)
            {
                rebuilt.Add(item);
                continue;
            }

            if (!relicPool.Contains(value))
            {
                continue;
            }

            rebuilt.Add(item);
        }

        var characterSpecificRelics = RelicRules.CharacterSpecificRelics.Values
            .SelectMany(c => c.Values)
            .SelectMany(r => r);

        ConfigDropdownUtilities.RefreshDropdownItems(dropdown, rebuilt);

        // Reset to Any if a selection is a character relic that's no longer listed: either the character changed,
        // or (for common/uncommon/rare) a saved config picked a character relic before they were removed.
        if ((shouldCheckToReset || relicRarity != RelicRarity.Shop) &&
            RelicSlots.Reset(relicRarity, relic => characterSpecificRelics.Contains(relic) && !relicPool.Contains(relic)))
        {
            dropdown.SetFromProperty();
            ModConfig.SaveDebounced<FilterTheSpire2Config>();
        }
    }

    #endregion
    
    #region Dependency dropdowns
    
    private static void RebuildCharacterDropdown(Control optionContainer)
    {
        var (dropdown, items) = ConfigDropdownUtilities.GetDropdownListItems(optionContainer, nameof(FilterTheSpire2Config.Character));
        var rebuilt = new List<NConfigDropdownItem.ItemData>();
        foreach (var item in items)
        {
            var value = (CharacterOptions)item.Value!;
            var wrappedOnSet = WrapOnSet(value, item.OnSet);

            rebuilt.Add(new NConfigDropdownItem.ItemData(
                item.Text,
                item.Value,
                wrappedOnSet
            ));
        }
        
        ConfigDropdownUtilities.RefreshDropdownItems(dropdown, rebuilt);
    }
    
    private static Action WrapOnSet(CharacterOptions character, Action originalOnSet)
    {
        var handler = new CharacterOnSetHandler(character, originalOnSet);
        return handler.Invoke;
    }
    #endregion
    
    #region Card dropdowns
    private static void SyncAllDropdowns(bool shouldCheckToReset)
    {
        foreach (var kvp in RelicDropdowns)
        {
            RebuildDropdownForCharacter(kvp.Key, kvp.Value, shouldCheckToReset);
        }

        NeowConfigController.RefreshSubOptionRows(_optionContainer!);
        SyncRelicRowVisibility();
        EnsureCardRows(_optionContainer!, shouldCheckToReset);
    }
    
    private static void ResetCardOptions(string propName)
    {
        var property = typeof(FilterTheSpire2Config)
            .GetCachedProperty(propName, BindingFlags.Public | BindingFlags.Static);

        if (property == null)
        {
            throw new InvalidOperationException($"Property '{propName}' not found.");
        }

        property.SetValue(null, CardOptions.Any);
        ModConfig.SaveDebounced<FilterTheSpire2Config>();
    }
    
    private static List<CardOptions> GetCardPoolForProperty(string propName)
    {
        if (propName is nameof(FilterTheSpire2Config.KaleidoscopeOption1) or 
            nameof(FilterTheSpire2Config.KaleidoscopeOption2))
        {
            return CardRules.AvailableCardPools
                .Where(kvp => kvp.Key != _currentCharacterSelection && kvp.Key != CharacterOptions.Any)
                .SelectMany(kvp => kvp.Value)
                .ToList();
        }

        if (propName is nameof(FilterTheSpire2Config.ArcaneScrollOption))
        {
            return CardRules.RareCardPools[_currentCharacterSelection].ToList();
        }

        return CardRules.AvailableCardPools[_currentCharacterSelection].ToList();
    }
    
    private static void EnsureCardRows(Control optionContainer, bool characterChanged)
    {
        var container = GetCardSectionContainer(optionContainer);
        if (container == null)
        {
            return;
        }

        foreach (var (propName, option) in CardSlots)
        {
            var isRelevant = FilterTheSpire2Config.IsCharacterDependentNeowOutcomeActive(option);
            var wasRelevant = CardRowVisibility.GetValueOrDefault(propName);
            CardRowVisibility[propName] = isRelevant;

            if (!CardDropdowns.TryGetValue(propName, out var dropdown))
            {
                if (isRelevant)
                {
                    BuildCardRow(container, propName);
                }
                continue;
            }

            CardRows[propName].Visible = isRelevant;
            if (CardDividers.TryGetValue(propName, out var divider))
            {
                divider.Visible = isRelevant;
            }

            if (isRelevant && (characterChanged || !wasRelevant))
            {
                RebuildCardDropdownForCharacter(propName, dropdown, shouldCheckToReset: true);
            }
        }

        UpdateCharacterNote(container);
        SimpleModConfig.SetupFocusNeighbors(optionContainer);
    }

    /// <summary>The picked Neow relics whose card rows are hidden because no character is picked.</summary>
    public static List<NeowOptions> GetRelicsNeedingCharacter()
    {
        return FilterTheSpire2Config.Character != CharacterOptions.Any
            ? []
            : CardSlots
                .Select(slot => slot.option)
                .Distinct()
                .Where(FilterTheSpire2Config.IsNeowOutcomeActive)
                .ToList();
    }

    /// <summary>
    /// Which cards those relics can give depends on the character, so without one there is nothing to choose from.
    /// This says so where the rows would be.
    /// </summary>
    private static void UpdateCharacterNote(Control container)
    {
        var relics = GetRelicsNeedingCharacter();

        if (_characterNote == null)
        {
            if (relics.Count == 0)
            {
                return;
            }

            _characterNote = ModConfig.CreateRawLabelControl("", 24);
            _characterNote.Name = "CharacterNote";
            _characterNote.CustomMinimumSize = new Vector2(0f, 64f);
            container.AddChild(_characterNote);
        }

        _characterNote.Visible = relics.Count > 0;

        var prefix = ModConfigRegistry.Get<FilterTheSpire2Config>()?.ModPrefix;
        var names = relics.Select(relic =>
            LocString.GetIfExists("settings_ui", $"{prefix}NEOW_OPTIONS.{relic}")?.GetRawText() ?? relic.ToString());
        var note = LocString.GetIfExists("settings_ui", $"{prefix}CHOOSE_CHARACTER_NOTE")?.GetRawText();
        _characterNote.Text = $"[gold]{string.Join(", ", names)}:[/gold] {note}";
    }
    
    public static void RefreshCardRows(Control optionContainer)
    {
        EnsureCardRows(optionContainer, characterChanged: false);
    }
    
    public static void RefreshRelicRows(Control optionContainer)
    {
        _optionContainer = optionContainer;
        SyncRelicRowVisibility();
        SimpleModConfig.SetupFocusNeighbors(optionContainer);
    }

    private static Control? GetCardSectionContainer(Control optionContainer)
    {
        if (_cardSectionContainer != null)
        {
            return _cardSectionContainer;
        }
        var siblingRow = optionContainer.GetNodeOrNull<NConfigOptionRow>("%" + nameof(FilterTheSpire2Config.NeowOptions));
        _cardSectionContainer = siblingRow?.GetParent() as Control;
        return _cardSectionContainer;
    }

    private static void BuildCardRow(Control container, string propName)
    {
        var configInstance = ModConfigRegistry.Get<FilterTheSpire2Config>();
        if (configInstance == null)
        {
            return;
        }

        var row = configInstance.CreateHiddenOptionRow(propName, out var masterItems);
        CardMasterItems.TryAdd(propName, masterItems);

        var dropdown = ConfigDropdownUtilities.GetDropdownFromRow(row);
        if (dropdown == null)
        {
            return;
        }

        var filtered = FilterCardItems(propName, CardMasterItems[propName]);

        if (!filtered.Any(i => Equals((CardOptions)i.Value!, GetCardOptionValue(propName))))
        {
            ResetCardOptions(propName); // clears a stale value from an earlier session/character before it's ever displayed
        }

        ConfigDropdownUtilities.SeedItemsBeforeReady(dropdown, filtered);
        var divider = FilterTheSpire2Config.CreateCardDivider();
        container.AddChild(divider);
        container.AddChild(row);

        CardDividers[propName] = divider;
        CardDropdowns[propName] = dropdown;
        CardRows[propName] = row;
    }

    private static CardOptions GetCardOptionValue(string propName)
    {
        var property = typeof(FilterTheSpire2Config).GetCachedProperty(propName, BindingFlags.Public | BindingFlags.Static);
        return (CardOptions)property!.GetValue(null)!;
    }

    private static List<NConfigDropdownItem.ItemData> FilterCardItems(string propName, List<NConfigDropdownItem.ItemData> source)
    {
        var cardPool = GetCardPoolForProperty(propName);
        var rebuilt = new List<NConfigDropdownItem.ItemData>();
        foreach (var item in source)
        {
            var value = (CardOptions)item.Value!;
            if (value == CardOptions.Any || cardPool.Contains(value))
            {
                rebuilt.Add(item);
            }
        }
        return rebuilt;
    }

    private static void RebuildCardDropdownForCharacter(string propName, NConfigDropdown dropdown, bool shouldCheckToReset)
    {
        var rebuilt = FilterCardItems(propName, CardMasterItems[propName]);

        if (shouldCheckToReset)
        {
            var currentOptionLabelField = dropdown.GetType()
                .GetCachedField("_currentOptionLabel", BindingFlags.NonPublic | BindingFlags.Instance);
            var currentOptionLabel = (MegaLabel)currentOptionLabelField?.GetValue(dropdown)!;
            currentOptionLabel.SetTextAutoSize(nameof(CardOptions.Any));
            ResetCardOptions(propName);
        }

        ConfigDropdownUtilities.RefreshDropdownItems(dropdown, rebuilt);
    }
    
    private static void SyncRelicRowVisibility()
    {
        var hideRarityRelicRows = ShouldHideRarityRelicRows();

        foreach (var rarity in new[] { RelicRarity.Common, RelicRarity.Uncommon, RelicRarity.Rare })
        {
            if (RelicRows.TryGetValue(rarity, out var row))
            {
                row.Visible = !hideRarityRelicRows;
            }

            if (RelicDividers.TryGetValue(rarity, out var divider))
            {
                divider.Visible = !hideRarityRelicRows;
            }
        }

        // Shop relics are not affected because capsules never roll shop relics.
        if (RelicRows.TryGetValue(RelicRarity.Shop, out var shopRow))
        {
            shopRow.Visible = true;
        }

        if (RelicDividers.TryGetValue(RelicRarity.Shop, out var shopDivider))
        {
            shopDivider.Visible = true;
        }
    }

    private static bool ShouldHideRarityRelicRows()
    {
        return GetVisibleCapsuleRelicCount() > 0;
    }

    private static int GetVisibleCapsuleRelicCount()
    {
        if (FilterTheSpire2Config.NeowOptions != NeowOptions.NeowsBones)
        {
            return FilterTheSpire2Config.NeowOptions switch
            {
                NeowOptions.SmallCapsule => 1,
                NeowOptions.LargeCapsule => 2,
                _ => 0
            };
        }

        return GetCapsuleRelicCount(FilterTheSpire2Config.NeowsBonesRelicOption1) +
               GetCapsuleRelicCount(FilterTheSpire2Config.NeowsBonesRelicOption2);
    }

    private static int GetCapsuleRelicCount(NeowOptions option)
    {
        return option switch
        {
            NeowOptions.SmallCapsule => 1,
            NeowOptions.LargeCapsule => 2,
            _ => 0
        };
    }
    #endregion
}