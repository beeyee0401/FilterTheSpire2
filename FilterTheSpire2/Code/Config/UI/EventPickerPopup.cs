using Godot;
using static FilterTheSpire2.Code.Config.UI.RelicPickerPopup;

namespace FilterTheSpire2.Code.Config.UI;

/// <summary>One event (or "Any") the picker offers.</summary>
/// <param name="Name">The event's name.</param>
/// <param name="Picture">Makes the event's picture for a box of the given size, which only happens when it's shown.</param>
/// <param name="Condition">What the player needs for the event to appear, or null if nothing.</param>
/// <param name="Choices">Gets what the player can choose in the event, one paragraph each as BBCode.</param>
/// <param name="Select">Picks the event.</param>
public sealed record EventPickerChoice(
    string Name,
    Func<Vector2, Control?> Picture,
    string? Condition,
    Func<string> Choices,
    Action Select);

/// <summary>
/// The event list, drawn over the whole screen like <see cref="RelicPickerPopup"/>: names on the left, and the
/// picture, condition and choices of the event being pointed at on the right. Only uses plain Godot controls too.
/// </summary>
public static class EventPickerPopup
{
    private const int Columns = 2;
    private const int MaxRows = 12;
    private const float CellWidth = 340f; // fits the longest name, "Waterfall of Obvious Secrets"
    private const float CellHeight = 44f;
    private const float CellGap = 8f;
    private const float ScrollBarRoom = 20f;
    private const float DetailsWidth = 480f;
    private const float DetailsHeight = 700f; // fixed, so the popup keeps its size when pointing at another event
    private const float ImageHeight = 225f; // the game's event pictures are a bit over twice as wide as high

    private static readonly Color Orange = new(1f, 0.65f, 0.2f);

    /// <param name="title">What is being picked, e.g. "Act 1 first event".</param>
    /// <param name="any">The choice that clears the pick.</param>
    /// <param name="events">The events to show, in order.</param>
    /// <param name="selected">The current pick: one of the events, or <paramref name="any"/>.</param>
    /// <param name="font">Font for all text, or null for Godot's default.</param>
    /// <param name="close">Called when the player picks something or backs out. Has to free the returned node.</param>
    public static CanvasLayer Create(
        string title,
        EventPickerChoice any,
        IReadOnlyList<EventPickerChoice> events,
        EventPickerChoice selected,
        Font? font,
        Action close)
    {
        var (overlay, column) = CreateFrame(title, font, close);

        var body = new HBoxContainer();
        body.AddThemeConstantOverride("separation", 20);
        column.AddChild(body);

        var rows = Mathf.Min(Mathf.CeilToInt(events.Count / (float)Columns), MaxRows);
        var scroll = new ScrollContainer
        {
            CustomMinimumSize = new Vector2(
                Columns * (CellWidth + CellGap) - CellGap + ScrollBarRoom,
                rows * (CellHeight + CellGap) - CellGap),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            FollowFocus = true
        };
        body.AddChild(scroll);

        var grid = new GridContainer { Columns = Columns };
        grid.AddThemeConstantOverride("h_separation", (int)CellGap);
        grid.AddThemeConstantOverride("v_separation", (int)CellGap);
        scroll.AddChild(grid);

        var details = new VBoxContainer { CustomMinimumSize = new Vector2(DetailsWidth, DetailsHeight) };
        details.AddThemeConstantOverride("separation", 14);
        body.AddChild(details);

        var name = Text("", 28, Gold);
        details.AddChild(name);

        var pictureSize = new Vector2(DetailsWidth, ImageHeight);
        var pictureBox = new Control
        {
            CustomMinimumSize = pictureSize,
            ClipContents = true,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        details.AddChild(pictureBox);

        var condition = Text("", 22, Orange);
        condition.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        condition.CustomMinimumSize = new Vector2(DetailsWidth, 0f);
        details.AddChild(condition);

        var choices = new RichTextLabel
        {
            BbcodeEnabled = true,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill, // whatever height is left
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        choices.AddThemeFontSizeOverride("normal_font_size", 18);
        choices.AddThemeColorOverride("default_color", Cream);
        choices.AddThemeConstantOverride("paragraph_separation", 14);
        details.AddChild(choices);

        if (events.Any(e => e.Condition != null))
        {
            column.AddChild(Text(
                "* Has a condition. The search assumes you meet it. If you don't, you'll get a different event.",
                20,
                Orange));
        }

        EventPickerChoice? described = null;

        void Describe(EventPickerChoice choice)
        {
            if (choice == described)
            {
                return;
            }

            described = choice;
            name.Text = choice.Name;
            foreach (var old in pictureBox.GetChildren())
            {
                pictureBox.RemoveChild(old);
                old.QueueFree();
            }

            if (choice.Picture(pictureSize) is { } picture)
            {
                pictureBox.AddChild(picture);
            }

            condition.Text = choice.Condition == null ? "" : $"Needs: {choice.Condition}";
            condition.Visible = choice.Condition != null; // so it leaves no gap
            choices.Text = choice.Choices();
        }

        void Pick(EventPickerChoice choice)
        {
            close();
            choice.Select();
        }

        Button? focusFirst = null;
        foreach (var choice in events)
        {
            var cell = TextButton(choice.Condition == null ? choice.Name : $"{choice.Name} *", choice == selected);
            cell.CustomMinimumSize = new Vector2(CellWidth, CellHeight);
            cell.AddThemeFontSizeOverride("font_size", 20);
            cell.Pressed += () => Pick(choice == selected ? any : choice); // picking it again clears it
            cell.MouseEntered += () => Describe(choice);
            cell.FocusEntered += () => Describe(choice);
            cell.MouseExited += () => Describe(selected);
            grid.AddChild(cell);

            if (choice == selected)
            {
                focusFirst = cell;
            }
        }

        var anyButton = AddBottomButtons(column, any.Name, selected == any, () => Pick(any), close);

        Describe(selected);
        overlay.Ready += () => (focusFirst ?? anyButton).GrabFocus();

        return overlay;
    }
}
