using System.Reflection;
using BaseLib.Config;
using BaseLib.Config.UI;
using FilterTheSpire2.Code.Ancients.Config;
using FilterTheSpire2.Code.Cards;
using FilterTheSpire2.Code.Config.Logic;
using FilterTheSpire2.Code.Events;
using FilterTheSpire2.Code.Relics;
using Godot;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.ControllerInput;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using MegaCrit.Sts2.Core.Nodes.Screens.Settings;
using MegaCrit.Sts2.addons.mega_text;

namespace FilterTheSpire2.Code.Config.UI;

/// <summary>
/// Replaces a relic setting's dropdown with buttons that show the picked relic's image and open
/// <see cref="RelicPickerPopup"/>. Event settings get the same button, which opens <see cref="EventPickerPopup"/>, and
/// so do card settings, which open <see cref="CardPickerScreen"/>.
///
/// The dropdown stays in the row, hidden, and still decides which options are offered and what picking one does.
/// That way the config controllers, which filter and wrap dropdown items, work the same for both.
/// </summary>
public static class RelicPicker
{
    private const float RowControlWidth = 324f;
    private const float RowControlHeight = 64f;
    private const int SlotGap = 6;

    private static readonly string[] Ordinals = ["1st", "2nd", "3rd"];

    private static readonly HashSet<Type> RelicOptionTypes =
    [
        typeof(RelicOptions),
        typeof(NeowOptions),
        typeof(OrobasOptions),
        typeof(PaelOptions),
        typeof(TezcataraOptions),
        typeof(DarvOptions),
        typeof(NonupeipeOptions),
        typeof(TanxOptions),
        typeof(VakuuOptions),
    ];

    /// <summary>Ends the relic's description and leaves a small gap: an empty line in a small font.</summary>
    private const string WarningGap = "\n[font_size=8]\n[/font_size]";

    /// <summary>Lets the settings settle first, as preparing the card screen can briefly stop the game.</summary>
    private const double CardScreenDelay = 0.5;

    private static CanvasLayer? _openPopup;

    /// <summary>The button the card screen is kept ready for: the last one clicked, or else the first one shown.</summary>
    private static Button? _preparedFor;

    public static bool HasPicker(PropertyInfo property) =>
        IsRelicSetting(property) || IsEventSetting(property) || IsCardSetting(property);

    public static bool IsRelicSetting(PropertyInfo property) => RelicOptionTypes.Contains(property.PropertyType);

    private static bool IsEventSetting(PropertyInfo property) => property.PropertyType == typeof(EventOptions);

    private static bool IsCardSetting(PropertyInfo property) => property.PropertyType == typeof(CardOptions);

    /// <param name="config">The mod's config.</param>
    /// <param name="row">The setting's generated row.</param>
    /// <param name="slots">
    /// The settings this row picks. The first is the row's own; any others (second relic, third relic) share its
    /// list of relics, and no relic can be picked twice.
    /// </param>
    public static void Attach(FilterTheSpire2Config config, NConfigOptionRow row, IReadOnlyList<PropertyInfo> slots)
    {
        var dropdown = ConfigDropdownUtilities.GetDropdownFromRow(row);
        if (dropdown == null)
        {
            return;
        }

        row.SettingControl.Visible = false;
        dropdown.FocusMode = Control.FocusModeEnum.None; // or controller navigation would stop on it

        var container = new HBoxContainer
        {
            Name = "RelicPickers",
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter
        };
        container.AddThemeConstantOverride("separation", SlotGap);

        var width = (RowControlWidth - SlotGap * (slots.Count - 1)) / slots.Count;
        var refreshes = new List<Action>();

        for (var i = 0; i < slots.Count; i++)
        {
            var slot = slots[i];
            var emptyText = slots.Count > 1 ? Ordinals[i] : null;

            var slotButton = new RelicSlotButton(new Vector2(width, RowControlHeight));
            var button = slotButton.Button;
            button.Pressed += () => Open(config, dropdown, slots, slot, button);
            PressOnControllerSelect(button);
            ShowFocusOnlyForController(button);
            container.AddChild(button);

            refreshes.Add(() => ShowCurrent(slotButton, dropdown, slot, emptyText));

            if (IsCardSetting(slot))
            {
                refreshes.Add(() => PrepareCardScreenSoon(config, dropdown, slot, button));
                // Also when the settings are opened, or the row turns up because of another setting.
                button.VisibilityChanged += () => PrepareCardScreenSoon(config, dropdown, slot, button);
            }
        }

        if (slots.Count > 1)
        {
            var infoTip = HoverTipField?.GetValue(row);
            refreshes.Add(() => HoverTipField?.SetValue(row, GetPickedRelicsTip(config, row, dropdown, slots) ?? infoTip));
        }
        else
        {
            var infoTip = HoverTipField?.GetValue(row);
            refreshes.Add(() => HoverTipField?.SetValue(row, GetPickedConditionTip(config, dropdown, slots[0]) ?? infoTip));
        }

        // Deferred, so it runs after any controller reacting to the same change has reset or re-filtered this setting.
        void Refresh() => Callable.From(() =>
        {
            if (GodotObject.IsInstanceValid(container))
            {
                refreshes.ForEach(refresh => refresh());
            }
        }).CallDeferred();

        void OnChanged(object? sender, EventArgs args) => Refresh();

        // Rows can move between sections, which takes them out of the tree and back in.
        container.TreeEntered += () =>
        {
            config.ConfigChanged += OnChanged;
            config.OnConfigReloaded += Refresh;
            Refresh();
        };
        container.TreeExiting += () =>
        {
            config.ConfigChanged -= OnChanged;
            config.OnConfigReloaded -= Refresh;
            ClosePopup();
        };

        row.AddChild(container);
    }

    private static Font GameFont =>
        PreloadManager.Cache.GetAsset<FontVariation>("res://themes/kreon_bold_glyph_space_two.tres");

    /// <summary>BaseLib only offers fixed localized texts for a row's tooltip.</summary>
    private static FieldInfo? HoverTipField =>
        typeof(NConfigOptionRow).GetCachedField("_hoverTip", BindingFlags.NonPublic | BindingFlags.Instance);

    private static void ShowCurrent(RelicSlotButton button, NConfigDropdown dropdown, PropertyInfo slot, string? emptyText)
    {
        // The dropdown finds its label when it becomes ready.
        var labelField = typeof(NSettingsDropdown)
            .GetCachedField("_currentOptionLabel", BindingFlags.NonPublic | BindingFlags.Instance);
        if (labelField?.GetValue(dropdown) is not MegaLabel style)
        {
            return;
        }

        var value = slot.GetValue(null);
        var picked = !IsAny(value);
        var name = GetName(dropdown, value);
        var icon = IsEventSetting(slot) ? null : RelicImages.GetIcon(value);

        // Rows with several slots have no room for names, so those are in the row's tooltip.
        var text = emptyText == null || (picked && icon == null) ? name : picked ? "" : emptyText;
        button.Show(icon, text, picked, style, style.MaxFontSize);
    }

    /// <summary>A tooltip listing the relic picked in each of the row's slots, or null if there are none.</summary>
    private static HoverTip? GetPickedRelicsTip(
        FilterTheSpire2Config config,
        NConfigOptionRow row,
        NConfigDropdown dropdown,
        IReadOnlyList<PropertyInfo> slots)
    {
        if (slots.All(slot => IsAny(slot.GetValue(null))))
        {
            return null;
        }

        var lines = slots.Select(slot =>
        {
            var value = slot.GetValue(null);
            return $"{GetTitle(config, slot)}: {(IsAny(value) ? "Not set" : $"[gold]{GetName(dropdown, value)}[/gold]")}";
        });

        var title = new LocString("settings_ui", config.ModPrefix + StringHelper.Slugify(row.Name) + ".title");
        var text = string.Join("\n", lines);
        if (slots.Any(slot => NeedsChestWarning(slots, slot.GetValue(null))))
        {
            text += $"\n\n[orange]{ChestWarning(config)}[/orange]";
        }

        return new HoverTip(title, text);
    }

    /// <summary>The setting's tooltip with the condition of the picked event or relic added, or null if it has none.</summary>
    private static HoverTip? GetPickedConditionTip(FilterTheSpire2Config config, NConfigDropdown dropdown, PropertyInfo setting)
    {
        var value = setting.GetValue(null);
        var condition = IsEventSetting(setting) ? EventDetails.GetCondition(value) : AncientRelicDetails.GetCondition(value);
        if (condition == null)
        {
            return null;
        }

        var key = config.ModPrefix + StringHelper.Slugify(setting.Name);
        var info = IsEventSetting(setting)
            ? LocString.GetIfExists("settings_ui", key + ".hover.desc")?.GetRawText()
            : AncientRelicDetails.ConditionNote;
        return new HoverTip(
            new LocString("settings_ui", key + ".title"),
            $"{info}\n\n[gold]{GetName(dropdown, value)}[/gold]\n[orange]Needs: {condition}[/orange]");
    }

    /// <summary>
    /// Whether this is a character relic in a row for relics that chests give too. The search can't promise the
    /// player finds it before a chest gives them another relic, so the settings have to say so.
    /// </summary>
    private static bool NeedsChestWarning(IReadOnlyList<PropertyInfo> slots, object? value) =>
        slots.Count > 1 &&
        slots[0] != RelicSlots.GetSlots(RelicRarity.Shop)[0] &&
        value is RelicOptions relic && RelicRules.IsCharacterRelic(relic);

    private static string ChestWarning(FilterTheSpire2Config config) =>
        LocString.GetIfExists("settings_ui", config.ModPrefix + "CHARACTER_RELIC_NOTE")?.GetRawText() ?? "";

    private static string GetName(NConfigDropdown dropdown, object? value) =>
        ConfigDropdownUtilities.GetItems(dropdown).FirstOrDefault(item => Equals(item.Value, value))?.Text ??
        value?.ToString() ?? "";

    private static void Open(
        FilterTheSpire2Config config,
        NConfigDropdown dropdown,
        IReadOnlyList<PropertyInfo> slots,
        PropertyInfo slot,
        Button openedFrom)
    {
        if (IsCardSetting(slot))
        {
            OpenCardScreen(config, dropdown, slot, openedFrom);
        }
        else if (IsEventSetting(slot))
        {
            OpenPopup(config, dropdown, slots, slot, openedFrom, ToEventChoice, EventPickerPopup.Create);
        }
        else
        {
            OpenPopup(config, dropdown, slots, slot, openedFrom, ToRelicChoice, RelicPickerPopup.Create);
        }

        return;

        void SelectItem(NConfigDropdownItem.ItemData item) =>
            Select(config, dropdown, slot, isOwnSetting: slot == slots[0], item);

        RelicPickerChoice ToRelicChoice(NConfigDropdownItem.ItemData item) => new(
            NeedsChestWarning(slots, item.Value) ? $"{item.Text} (elites and events only)" : item.Text,
            RelicImages.GetIcon(item.Value),
            () => GetWarning(item.Value) is { } warning
                ? $"{RelicImages.GetDescription(item.Value)}{WarningGap}[color=#{StsColors.orange.ToHtml(false)}]{warning}[/color]"
                : RelicImages.GetDescription(item.Value),
            () => SelectItem(item));

        string? GetWarning(object? value)
        {
            if (NeedsChestWarning(slots, value))
            {
                return ChestWarning(config);
            }

            var condition = AncientRelicDetails.GetCondition(value);
            return condition == null ? null : $"Needs: {condition}\n{AncientRelicDetails.ConditionNote}";
        }

        EventPickerChoice ToEventChoice(NConfigDropdownItem.ItemData item) => new(
            item.Text,
            size => EventDetails.CreatePicture(item.Value, size),
            EventDetails.GetCondition(item.Value),
            () => EventChoices.GetText(item.Value),
            () => SelectItem(item));
    }

    private static void OpenPopup<TChoice>(
        FilterTheSpire2Config config,
        NConfigDropdown dropdown,
        IReadOnlyList<PropertyInfo> slots,
        PropertyInfo slot,
        Button openedFrom,
        Func<NConfigDropdownItem.ItemData, TChoice> toChoice,
        Func<string, TChoice, IReadOnlyList<TChoice>, TChoice, Font?, Action, CanvasLayer> createPopup)
    {
        if (_openPopup != null)
        {
            return;
        }

        var pickedInOtherSlots = slots
            .Where(other => other != slot)
            .Select(other => other.GetValue(null))
            .Where(value => !IsAny(value))
            .ToList();

        var items = ConfigDropdownUtilities.GetItems(dropdown);
        var anyItem = items.FirstOrDefault(item => IsAny(item.Value));
        if (anyItem == null)
        {
            return;
        }

        var current = slot.GetValue(null);
        var any = toChoice(anyItem);
        var selected = any;
        var choices = new List<TChoice>();

        foreach (var item in items)
        {
            if (item == anyItem || pickedInOtherSlots.Contains(item.Value))
            {
                continue;
            }

            var choice = toChoice(item);
            choices.Add(choice);
            if (Equals(item.Value, current))
            {
                selected = choice;
            }
        }

        var popup = createPopup(GetTitle(config, slot), any, choices, selected, GameFont, Close);

        foreach (var button in popup.FindChildren("*", nameof(Button), owned: false).OfType<Button>())
        {
            PressOnControllerSelect(button);
            ShowFocusOnlyForController(button);
        }

        _openPopup = popup;
        openedFrom.GetTree().Root.AddChild(popup);
        BlockHotkeysBehind(popup, Close);
        return;

        void Close() => CloseAndFocus(openedFrom);
    }

    private static void CloseAndFocus(Button openedFrom)
    {
        ClosePopup();
        if (GodotObject.IsInstanceValid(openedFrom) && openedFrom.IsVisibleInTree())
        {
            openedFrom.GrabFocus();
        }
    }

    private static void OpenCardScreen(
        FilterTheSpire2Config config,
        NConfigDropdown dropdown,
        PropertyInfo setting,
        Button openedFrom)
    {
        if (GetCardRequest(config, dropdown, setting, openedFrom) is not { } request)
        {
            return;
        }

        _preparedFor = openedFrom;
        if (!CardPickerScreen.Prepare(request))
        {
            // Try again from the start, as the settings can change meanwhile.
            CardPickerScreen.WhenLoaded(() =>
            {
                if (IsShown(openedFrom))
                {
                    OpenCardScreen(config, dropdown, setting, openedFrom);
                }
            });
            return;
        }

        CardPickerScreen.Open(request, () =>
        {
            CloseAndFocus(openedFrom);
            PrepareCardScreenSoon(config, dropdown, setting, openedFrom); // for the next time
        });
    }

    private static void PrepareCardScreenSoon(
        FilterTheSpire2Config config,
        NConfigDropdown dropdown,
        PropertyInfo setting,
        Button button)
    {
        if (!button.IsInsideTree() || !button.IsVisibleInTree())
        {
            return;
        }

        button.GetTree().CreateTimer(CardScreenDelay).Timeout += () =>
        {
            if (!IsShown(button) || (_preparedFor != button && IsShown(_preparedFor)))
            {
                return;
            }

            if (GetCardRequest(config, dropdown, setting, button) is { } request)
            {
                _preparedFor = button;
                CardPickerScreen.Prepare(request);
            }
        };
    }

    private static bool IsShown(Button? button) =>
        GodotObject.IsInstanceValid(button) && button!.IsVisibleInTree();

    private static CardPickerRequest? GetCardRequest(
        FilterTheSpire2Config config,
        NConfigDropdown dropdown,
        PropertyInfo setting,
        Button button)
    {
        var items = ConfigDropdownUtilities.GetItems(dropdown);
        var anyItem = items.FirstOrDefault(item => IsAny(item.Value));
        if (anyItem == null || GetSettingsScreen(button) is not { } settings)
        {
            return null;
        }

        return new CardPickerRequest(
            settings,
            GetTitle(config, setting),
            anyItem.Text,
            () => SelectItem(anyItem),
            items
                .Where(item => item != anyItem)
                .Select(item => new CardPickerChoice(item.Value!.ToString()!, () => SelectItem(item)))
                .ToList(),
            setting.GetValue(null)?.ToString(),
            GameFont);

        void SelectItem(NConfigDropdownItem.ItemData item) => Select(config, dropdown, setting, isOwnSetting: true, item);
    }

    private static NSubmenu? GetSettingsScreen(Node node)
    {
        for (var parent = node.GetParent(); parent != null; parent = parent.GetParent())
        {
            if (parent is NSubmenu screen)
            {
                return screen;
            }
        }

        return null;
    }

    private static void Select(
        FilterTheSpire2Config config,
        NConfigDropdown dropdown,
        PropertyInfo slot,
        bool isOwnSetting,
        NConfigDropdownItem.ItemData item)
    {
        if (isOwnSetting)
        {
            // Same as picking it in the dropdown, including whatever the config controllers added to it.
            item.OnSet();
            dropdown.SetFromProperty();
            return;
        }

        slot.SetValue(null, item.Value);
        config.Changed();
    }

    /// <summary>
    /// Stops the settings screen from reacting to keys while the popup is open, and closes the popup on Escape or
    /// the controller's back button. That's on release because the screen's own back button is: closing on press
    /// would let the release close the settings too.
    /// </summary>
    private static void BlockHotkeysBehind(CanvasLayer popup, Action close)
    {
        var hotkeys = NHotkeyManager.Instance;
        if (hotkeys == null)
        {
            return;
        }

        string[] backKeys = [MegaInput.cancel, MegaInput.pauseAndBack, MegaInput.back];

        hotkeys.AddBlockingScreen(popup);
        foreach (var key in backKeys)
        {
            hotkeys.PushHotkeyReleasedBinding(key, popup, close);
        }

        popup.TreeExiting += () =>
        {
            hotkeys.RemoveBlockingScreen(popup);
            foreach (var key in backKeys)
            {
                hotkeys.RemoveHotkeyReleasedBinding(key, popup, close);
            }
        };
    }

    private static void ClosePopup()
    {
        CardPickerScreen.Close();

        var popup = _openPopup;
        _openPopup = null;
        if (popup != null && GodotObject.IsInstanceValid(popup))
        {
            popup.QueueFree();
        }
    }

    /// <summary>Godot's own buttons only listen to ui_accept; the game's select action is ui_select.</summary>
    internal static void PressOnControllerSelect(Button button)
    {
        button.GuiInput += input =>
        {
            if (input.IsActionPressed(MegaInput.select) && !input.IsEcho())
            {
                button.AcceptEvent();
                button.EmitSignal(BaseButton.SignalName.Pressed);
            }
        };
    }

    /// <summary>
    /// A clicked button keeps the focus until something else takes it, which only matters when navigating by
    /// controller or keyboard. So, like the game's dropdowns, it's only shown then.
    /// </summary>
    internal static void ShowFocusOnlyForController(Button button)
    {
        button.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
        button.FocusEntered += () => button.AddThemeStyleboxOverride(
            "focus",
            NControllerManager.Instance?.IsUsingDirectionalNavigation == true
                ? new StyleBoxFlat { BgColor = new Color(1f, 1f, 1f, 0.2f) }
                : new StyleBoxEmpty());
    }

    private static bool IsAny(object? value) => value?.ToString() == nameof(RelicOptions.Any);

    /// <summary>A row with several slots has a general title, so its first slot has a separate one for the popup.</summary>
    private static string GetTitle(FilterTheSpire2Config config, PropertyInfo slot)
    {
        var key = config.ModPrefix + StringHelper.Slugify(slot.Name);
        return (LocString.GetIfExists("settings_ui", key + ".picker") ??
                LocString.GetIfExists("settings_ui", key + ".title"))?.GetFormattedText() ?? slot.Name;
    }
}
