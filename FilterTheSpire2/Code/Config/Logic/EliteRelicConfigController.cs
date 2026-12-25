using System.Reflection;
using BaseLib.Config;
using BaseLib.Config.UI;
using FilterTheSpire2.Code.Relics;
using Godot;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace FilterTheSpire2.Code.Config.Logic;

/// <summary>
/// Limits the elite relic dropdowns to relics elites can drop: common, uncommon and rare ones, including
/// the chosen character's.
/// </summary>
public static class EliteRelicConfigController
{
    private static readonly string[] PropNames =
    [
        nameof(FilterTheSpire2Config.EliteRelic1),
        nameof(FilterTheSpire2Config.EliteRelic2),
        nameof(FilterTheSpire2Config.EliteRelic3),
    ];

    private static readonly Dictionary<string, List<NConfigDropdownItem.ItemData>> MasterItems = new();
    private static readonly Dictionary<string, NConfigDropdown> Dropdowns = new();

    public static void SetupEliteRelicDropdownConfig(Control optionContainer)
    {
        MasterItems.Clear();
        Dropdowns.Clear();

        foreach (var propName in PropNames)
        {
            var (dropdown, items) = ConfigDropdownUtilities.GetDropdownListItems(optionContainer, propName);
            Dropdowns[propName] = dropdown;
            MasterItems[propName] = items.ToList();
        }

        RefreshDropdowns();
    }

    /// <summary>Call when the character changes.</summary>
    public static void RefreshDropdowns()
    {
        var relics = RelicRules.GetRelicDisplayPool(RelicRarity.Common)
            .Concat(RelicRules.GetRelicDisplayPool(RelicRarity.Uncommon))
            .Concat(RelicRules.GetRelicDisplayPool(RelicRarity.Rare))
            .ToHashSet();

        foreach (var (propName, dropdown) in Dropdowns)
        {
            var items = MasterItems[propName]
                .Where(item => (RelicOptions)item.Value! == RelicOptions.Any || relics.Contains((RelicOptions)item.Value!))
                .OrderBy(item => (RelicOptions)item.Value! == RelicOptions.Any ? 0 : 1)
                .ThenBy(item => ((RelicOptions)item.Value!).ToString())
                .ToList();

            ResetIfNotListed(propName, dropdown, items);
            ConfigDropdownUtilities.RefreshDropdownItems(dropdown, items);
        }
    }

    private static void ResetIfNotListed(
        string propName,
        NConfigDropdown dropdown,
        List<NConfigDropdownItem.ItemData> items)
    {
        var property = typeof(FilterTheSpire2Config)
            .GetCachedProperty(propName, BindingFlags.Public | BindingFlags.Static)!;

        if (items.Any(item => Equals(item.Value, property.GetValue(null))))
        {
            return;
        }

        property.SetValue(null, RelicOptions.Any);

        var labelField = dropdown.GetType()
            .GetCachedField("_currentOptionLabel", BindingFlags.NonPublic | BindingFlags.Instance);
        var label = (MegaLabel?)labelField?.GetValue(dropdown);
        label?.SetTextAutoSize(nameof(RelicOptions.Any));

        ModConfig.SaveDebounced<FilterTheSpire2Config>();
    }
}
