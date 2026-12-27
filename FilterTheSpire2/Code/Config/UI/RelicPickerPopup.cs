using Godot;

namespace FilterTheSpire2.Code.Config.UI;

/// <summary>One relic (or "Any", which has no icon) the picker offers.</summary>
public sealed record RelicPickerChoice(string Name, Texture2D? Icon, Func<string> Description, Action Select);

/// <summary>
/// The relic grid, drawn over the whole screen: click a relic's image to pick it. Only uses plain Godot controls,
/// so it knows nothing about the game or the config; <see cref="RelicPicker"/> connects it to both.
/// </summary>
public static class RelicPickerPopup
{
    private const int Columns = 10;
    private const float CellSize = 84f;
    private const float CellGap = 8f;
    private const float ScrollBarRoom = 20f;
    private const float MaxGridHeight = 5.5f * (CellSize + CellGap);

    internal static readonly Color Cream = new(0.91f, 0.86f, 0.74f);
    internal static readonly Color Gold = new(0.94f, 0.78f, 0.32f);

    /// <param name="title">What is being picked, e.g. "Second rare relic".</param>
    /// <param name="any">The choice that clears the pick.</param>
    /// <param name="relics">The relics to show, in order.</param>
    /// <param name="selected">The current pick: one of the relics, or <paramref name="any"/>.</param>
    /// <param name="font">Font for all text, or null for Godot's default.</param>
    /// <param name="close">Called when the player picks something or backs out. Has to free the returned node.</param>
    public static CanvasLayer Create(
        string title,
        RelicPickerChoice any,
        IReadOnlyList<RelicPickerChoice> relics,
        RelicPickerChoice selected,
        Font? font,
        Action close)
    {
        var (overlay, column) = CreateFrame(title, font, close);

        var gridWidth = Columns * (CellSize + CellGap) - CellGap;
        var rows = Mathf.CeilToInt(relics.Count / (float)Columns);
        var scroll = new ScrollContainer
        {
            CustomMinimumSize = new Vector2(
                gridWidth + ScrollBarRoom,
                Mathf.Min(rows * (CellSize + CellGap) - CellGap, MaxGridHeight)),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            FollowFocus = true
        };
        column.AddChild(scroll);

        var grid = new GridContainer { Columns = Columns };
        grid.AddThemeConstantOverride("h_separation", (int)CellGap);
        grid.AddThemeConstantOverride("v_separation", (int)CellGap);
        scroll.AddChild(grid);

        var name = Text("", 24, Gold);
        var description = new RichTextLabel
        {
            BbcodeEnabled = true,
            CustomMinimumSize = new Vector2(gridWidth, 150f),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        description.AddThemeFontSizeOverride("normal_font_size", 20);
        description.AddThemeColorOverride("default_color", Cream);

        void Describe(RelicPickerChoice choice)
        {
            name.Text = choice.Name;
            description.Text = choice.Description();
        }

        void Pick(RelicPickerChoice choice)
        {
            close();
            choice.Select();
        }

        Button? focusFirst = null;
        foreach (var relic in relics)
        {
            var cell = IconButton(relic, new Vector2(CellSize, CellSize), relic == selected);
            cell.Pressed += () => Pick(relic == selected ? any : relic); // picking it again clears it
            cell.MouseEntered += () => Describe(relic);
            cell.FocusEntered += () => Describe(relic);
            cell.MouseExited += () => Describe(selected);
            grid.AddChild(cell);

            if (relic == selected)
            {
                focusFirst = cell;
            }
        }

        column.AddChild(name);
        column.AddChild(description);

        var anyButton = AddBottomButtons(column, any.Name, selected == any, () => Pick(any), close);

        Describe(selected);
        overlay.Ready += () => (focusFirst ?? anyButton).GrabFocus();

        return overlay;
    }

    /// <summary>The dimmed screen with a titled panel in the middle, which the picker fills from top to bottom.</summary>
    internal static (CanvasLayer Overlay, VBoxContainer Column) CreateFrame(string title, Font? font, Action close)
    {
        var overlay = new CanvasLayer { Name = "OptionPicker", Layer = 100 };

        var root = new Control { MouseFilter = Control.MouseFilterEnum.Stop };
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        if (font != null)
        {
            root.Theme = new Theme { DefaultFont = font };
        }
        overlay.AddChild(root);

        var dim = new ColorRect { Color = new Color(0f, 0f, 0f, 0.8f) };
        dim.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        dim.GuiInput += input =>
        {
            if (input is InputEventMouseButton { Pressed: false, ButtonIndex: MouseButton.Left })
            {
                close();
            }
        };
        root.AddChild(dim);

        var center = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        center.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(center);

        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", Box(new Color(0.09f, 0.13f, 0.17f), Cream with { A = 0.35f }, 2, 24));
        center.AddChild(panel);

        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 14);
        panel.AddChild(column);

        column.AddChild(Text(title, 34, Gold));
        return (overlay, column);
    }

    /// <summary>The buttons below the choices, to clear the pick or keep it.</summary>
    /// <returns>The button that clears the pick.</returns>
    internal static Button AddBottomButtons(VBoxContainer column, string anyName, bool anySelected, Action pickAny, Action close)
    {
        var buttons = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        buttons.AddThemeConstantOverride("separation", 24);
        column.AddChild(buttons);

        var anyButton = TextButton(anyName, anySelected);
        anyButton.Pressed += pickAny;
        buttons.AddChild(anyButton);

        var cancelButton = TextButton("Cancel", false);
        cancelButton.Pressed += close;
        buttons.AddChild(cancelButton);

        return anyButton;
    }

    /// <summary>A button showing the relic's image, or its name if it has none.</summary>
    private static Button IconButton(RelicPickerChoice choice, Vector2 size, bool selected)
    {
        var button = TextButton("", selected);
        button.CustomMinimumSize = size;
        SetContent(button, choice.Icon, choice.Icon == null ? choice.Name : "");
        return button;
    }

    internal static Button TextButton(string text, bool selected)
    {
        var button = new Button
        {
            Text = text,
            CustomMinimumSize = new Vector2(180f, 52f),
            ExpandIcon = true,
            IconAlignment = HorizontalAlignment.Center,
            ClipText = true,
            FocusMode = Control.FocusModeEnum.All
        };
        button.AddThemeFontSizeOverride("font_size", 22);
        foreach (var color in new[] { "font_color", "font_hover_color", "font_focus_color", "font_pressed_color", "font_hover_pressed_color" })
        {
            button.AddThemeColorOverride(color, Cream);
        }

        SetSelected(button, selected);
        return button;
    }

    /// <summary>Shows the icon, the text, or the icon with the text beside it.</summary>
    private static void SetContent(Button button, Texture2D? icon, string text)
    {
        button.Icon = icon;
        button.Text = text;
        button.IconAlignment = text.Length == 0 ? HorizontalAlignment.Center : HorizontalAlignment.Left;
    }

    internal static void SetSelected(Button button, bool selected)
    {
        var fill = selected ? new Color(0.36f, 0.30f, 0.12f) : new Color(0.16f, 0.23f, 0.28f);
        var border = selected ? Gold : Cream with { A = 0.2f };

        button.AddThemeStyleboxOverride("normal", Box(fill, border, 2, 6));
        button.AddThemeStyleboxOverride("hover", Box(fill.Lightened(0.15f), border, 2, 6));
        button.AddThemeStyleboxOverride("pressed", Box(fill.Darkened(0.2f), border, 2, 6));
    }

    internal static Label Text(string text, int size, Color color)
    {
        var label = new Label { Text = text, HorizontalAlignment = HorizontalAlignment.Center };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color);
        return label;
    }

    internal static StyleBoxFlat Box(Color fill, Color border, int borderWidth, int padding)
    {
        var box = new StyleBoxFlat { BgColor = fill, BorderColor = border };
        box.SetBorderWidthAll(borderWidth);
        box.SetCornerRadiusAll(8);
        box.SetContentMarginAll(padding);
        return box;
    }
}
