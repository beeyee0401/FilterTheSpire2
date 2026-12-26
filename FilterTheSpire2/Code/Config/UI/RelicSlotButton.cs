using Godot;

namespace FilterTheSpire2.Code.Config.UI;

/// <summary>
/// A button in a settings row that shows the picked relic, styled like the dropdowns in the other rows. Like
/// <see cref="RelicPickerPopup"/>, it only uses plain Godot controls.
/// </summary>
public sealed class RelicSlotButton
{
    private const int Padding = 8;
    private const int MinFontSize = 12;

    // The dropdowns' own colours (NSettingsDropdown).
    private static readonly Color Fill = new("2C434F");
    private static readonly Color HoverFill = new("3C5B6B");
    private static readonly Color PickedFill = new("5C4C1F");
    private static readonly Color PickedHoverFill = new("75622B");
    private static readonly Color PickedBorder = new("EFC851");

    private readonly TextureRect _icon;
    private readonly Label _label;
    private readonly float _width;

    public Button Button { get; }

    public RelicSlotButton(Vector2 size)
    {
        _width = size.X;
        Button = new Button { CustomMinimumSize = size, FocusMode = Control.FocusModeEnum.All };
        Button.AddThemeStyleboxOverride("focus", Box(Colors.Transparent, Colors.White, 3));

        var content = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        content.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        content.OffsetLeft = Padding;
        content.OffsetRight = -Padding;
        content.OffsetTop = 4;
        content.OffsetBottom = -4;
        content.AddThemeConstantOverride("separation", Padding);
        Button.AddChild(content);

        _icon = new TextureRect
        {
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        content.AddChild(_icon);

        _label = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.Fill,
            ClipText = true,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        content.AddChild(_label);
    }

    /// <summary>Shows the icon, the text, or the icon with the text beside it.</summary>
    /// <param name="icon">The relic's image, or null for none.</param>
    /// <param name="text">The text, or empty to give the icon the whole button.</param>
    /// <param name="picked">Whether a relic is picked, which highlights the button.</param>
    /// <param name="style">A dropdown's label, to take the look of the text from.</param>
    /// <param name="fontSize">The size of the text, if it fits.</param>
    public void Show(Texture2D? icon, string text, bool picked, Label style, int fontSize)
    {
        var iconSize = Button.CustomMinimumSize.Y - 8f;

        _icon.Texture = icon;
        _icon.Visible = icon != null;
        _icon.CustomMinimumSize = new Vector2(iconSize, 0f);
        _icon.SizeFlagsHorizontal = text.Length == 0 ? Control.SizeFlags.ExpandFill : Control.SizeFlags.Fill;

        _label.Text = text;
        _label.Visible = text.Length > 0;
        CopyTextStyle(style, _label);

        var room = _width - 2 * Padding - (icon != null ? iconSize + Padding : 0f);
        _label.AddThemeFontSizeOverride("font_size", FitFontSize(_label.GetThemeFont("font"), text, fontSize, room));

        var border = picked ? PickedBorder : Colors.Transparent;
        var borderWidth = picked ? 2 : 0;
        Button.AddThemeStyleboxOverride("normal", Box(picked ? PickedFill : Fill, border, borderWidth));
        Button.AddThemeStyleboxOverride("hover", Box(picked ? PickedHoverFill : HoverFill, border, borderWidth));
        Button.AddThemeStyleboxOverride("pressed", Box(picked ? PickedFill : Fill, border, borderWidth));
    }

    private static void CopyTextStyle(Label from, Label to)
    {
        to.AddThemeFontOverride("font", from.GetThemeFont("font"));

        foreach (var color in new[] { "font_color", "font_shadow_color", "font_outline_color" })
        {
            to.AddThemeColorOverride(color, from.GetThemeColor(color));
        }

        foreach (var constant in new[] { "shadow_offset_x", "shadow_offset_y", "shadow_outline_size", "outline_size" })
        {
            to.AddThemeConstantOverride(constant, from.GetThemeConstant(constant));
        }

        to.Modulate = from.Modulate;
        to.SelfModulate = from.SelfModulate;
    }

    private static int FitFontSize(Font font, string text, int size, float width)
    {
        while (size > MinFontSize && font.GetStringSize(text, fontSize: size).X > width)
        {
            size--;
        }

        return size;
    }

    private static StyleBoxFlat Box(Color fill, Color border, int borderWidth)
    {
        var box = new StyleBoxFlat { BgColor = fill, BorderColor = border };
        box.SetBorderWidthAll(borderWidth);
        return box;
    }
}
