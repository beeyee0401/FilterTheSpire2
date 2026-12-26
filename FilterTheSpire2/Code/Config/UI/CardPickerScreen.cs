using System.Reflection;
using FilterTheSpire2.Code.Config.Logic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.CardLibrary;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext;
using MegaCrit.Sts2.Core.Saves;

namespace FilterTheSpire2.Code.Config.UI;

/// <summary>One card the picker offers.</summary>
/// <param name="ClassName">The name of the card's class in the game.</param>
/// <param name="Select">Picks the card.</param>
public sealed record CardPickerChoice(string ClassName, Action Select);

/// <summary>
/// The card grid: the Compendium's own card library with its search, filters and sorting, limited to the cards a
/// setting offers. Clicking a card picks it instead of enlarging it (right-click still does that).
///
/// It's a separate copy of the screen, so the real Compendium isn't changed. It lies on top of the settings rather
/// than being opened as the next menu, because the settings screen rebuilds itself whenever it's hidden and would
/// come back scrolled to the top.
/// </summary>
public static class CardPickerScreen
{
    private const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;

    private const float SidebarWidth = 288f;

    private static NCardLibrary? _library;
    private static NCardLibraryGrid? _grid;
    private static Label? _title;
    private static Button? _anyButton;

    /// <summary>Every card of the Compendium, in its order. The grid's own list is cut down to the offered cards.</summary>
    private static List<CardModel> _libraryCards = [];

    private static Session? _session;

    /// <summary>What is being picked while the screen is open.</summary>
    private sealed record Session(
        NSubmenu Settings,
        Color SettingsColor,
        Dictionary<string, CardPickerChoice> Choices,
        CardModel? Picked,
        Action PickAny,
        Action Close);

    public static bool IsPicker(NCardLibrary library) => _session != null && library == _library;

    /// <param name="settings">The settings screen, which the picker covers.</param>
    /// <param name="title">What is being picked, e.g. "Lead Paperweight card".</param>
    /// <param name="anyName">The name of the choice that clears the pick.</param>
    /// <param name="pickAny">Clears the pick.</param>
    /// <param name="choices">The cards to offer.</param>
    /// <param name="pickedClassName">The current pick, or null for none.</param>
    /// <param name="font">Font for the title and the button.</param>
    /// <param name="close">Called when the player picks something or backs out. Has to call <see cref="Close"/>.</param>
    public static void Open(
        NSubmenu settings,
        string title,
        string anyName,
        Action pickAny,
        IReadOnlyList<CardPickerChoice> choices,
        string? pickedClassName,
        Font font,
        Action close)
    {
        if (_session != null || GetLibrary(settings.GetParent(), font) is not { } library || _grid is not { } grid)
        {
            return;
        }

        var byClassName = choices.ToDictionary(choice => choice.ClassName);
        var offered = _libraryCards.Where(card => byClassName.ContainsKey(GetClassName(card))).ToList();
        var picked = offered.FirstOrDefault(card => GetClassName(card) == pickedClassName);

        _session = new Session(settings, settings.Modulate, byClassName, picked, pickAny, close);

        try
        {
            var gridCards = GetField<List<CardModel>>(grid, "_allCards");
            gridCards.Clear();
            gridCards.AddRange(offered);

            library.OnSubmenuOpened(); // resets the search and the filters

            // The game hides cards the player hasn't come across yet, but they can be picked all the same.
            var ids = offered.Select(card => card.Id).ToList();
            GetField<HashSet<ModelId>>(grid, "_seenCards").UnionWith(ids);
            GetField<HashSet<ModelId>>(grid, "_unlockedCards").UnionWith(ids);

            if (picked != null)
            {
                grid.HighlightCard(picked);
            }

            var firstPool = ShowPoolsOf(library, offered, picked);

            _title!.Text = title;
            _anyButton!.Text = anyName;
            RelicPickerPopup.SetSelected(_anyButton, picked == null);

            // Transparent rather than hidden, see above. It must not take clicks or the controller's focus meanwhile.
            settings.Modulate = Colors.Transparent;
            settings.MouseBehaviorRecursive = Control.MouseBehaviorRecursiveEnum.Disabled;
            settings.FocusBehaviorRecursive = Control.FocusBehaviorRecursiveEnum.Disabled;

            library.MoveToFront();
            library.Visible = true;
            NHotkeyManager.Instance?.AddBlockingScreen(library);
            firstPool?.TryGrabFocus();
        }
        catch
        {
            Close(); // or the settings would stay unusable
            throw;
        }
    }

    /// <summary>Hides the picker and shows the settings again. Does nothing if it isn't open.</summary>
    public static void Close()
    {
        if (_session is not { } session)
        {
            return;
        }

        _session = null;

        if (GodotObject.IsInstanceValid(session.Settings))
        {
            session.Settings.Modulate = session.SettingsColor;
            session.Settings.MouseBehaviorRecursive = Control.MouseBehaviorRecursiveEnum.Inherited;
            session.Settings.FocusBehaviorRecursive = Control.FocusBehaviorRecursiveEnum.Inherited;
        }

        if (!GodotObject.IsInstanceValid(_library) || _library is not { } library)
        {
            return;
        }

        NHotkeyManager.Instance?.RemoveBlockingScreen(library);
        if (session.Picked != null)
        {
            _grid?.UnhighlightCard(session.Picked);
        }

        // Gone already if the whole main menu is closing.
        if (library.IsInsideTree())
        {
            library.Visible = false;
            library.OnSubmenuClosed();
        }
    }

    /// <summary>
    /// The screen that should get the controller's focus: the game only knows about the settings below the picker.
    /// </summary>
    public static IScreenContext? GetCurrentScreen(IScreenContext? screen) =>
        _session != null && ReferenceEquals(screen, _session.Settings) ? _library : screen;

    /// <summary>Marks the picked card once the grid has made its cards, which it does without marking any.</summary>
    public static void MarkPicked(NCardLibraryGrid grid)
    {
        if (_session == null || grid != _grid)
        {
            return;
        }

        foreach (var holder in grid.CurrentlyDisplayedCardHolders)
        {
            if (holder.CardNode is not { } card)
            {
                continue;
            }

            card.CardHighlight.Modulate = NCardHighlight.gold; // also for cards scrolled into view later
            if (holder.CardModel == _session.Picked)
            {
                card.CardHighlight.AnimShow();
            }
        }
    }

    /// <summary>
    /// The Compendium's search leaves out cards the player hasn't come across yet. This adds the ones that match.
    /// </summary>
    public static Func<CardModel, bool> IncludeUndiscovered(NCardLibrary library, Func<CardModel, bool> filter)
    {
        var search = library.GetNode<NSearchBar>("%SearchBar").Text;
        if (string.IsNullOrWhiteSpace(search))
        {
            return filter;
        }

        var discovered = SaveManager.Instance.Progress.DiscoveredCards;
        var pools = GetOn<NCardPoolFilter>("_poolFilters", pool => pool.IsSelected);
        var types = GetOn<NCardTypeTickbox>("_cardTypeFilters", box => box.IsTicked);
        var rarities = GetOn<NCardRarityTickbox>("_rarityFilters", box => box.IsTicked && box.IsEnabled);
        var costs = GetOn<NCardCostTickbox>("_costFilters", box => box.IsTicked);

        return card => filter(card) ||
                       (!discovered.Contains(card.Id) &&
                        pools.Any(matches => matches(card)) &&
                        MatchesAny(types, card) &&
                        MatchesAny(rarities, card) &&
                        MatchesAny(costs, card) &&
                        MatchesSearch(card, search));

        List<Func<CardModel, bool>> GetOn<T>(string field, Func<T, bool> isOn) where T : notnull =>
            GetField<Dictionary<T, Func<CardModel, bool>>>(library, field)
                .Where(entry => isOn(entry.Key))
                .Select(entry => entry.Value)
                .ToList();

        static bool MatchesAny(List<Func<CardModel, bool>> filters, CardModel card) =>
            filters.Count == 0 || filters.Any(matches => matches(card));
    }

    /// <summary>Same as the Compendium: the name, the description, or exactly the name of a rarity.</summary>
    private static bool MatchesSearch(CardModel card, string search)
    {
        var description = card.GetDescriptionForPile(PileType.None).StripBbCode();
        var text = NSearchBar.Normalize($"{card.Title} {NSearchBar.RemoveHtmlTags(description)}");
        return text.Contains(search.ToLowerInvariant()) ||
               card.Rarity.ToString().Equals(search, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Shows only the buttons for characters (or curses, colorless cards...) with a card to pick, and starts with the
    /// picked card's.
    /// </summary>
    private static NCardPoolFilter? ShowPoolsOf(NCardLibrary library, List<CardModel> offered, CardModel? picked)
    {
        NCardPoolFilter? first = null;
        var pools = GetField<Dictionary<NCardPoolFilter, Func<CardModel, bool>>>(library, "_poolFilters");
        foreach (var (pool, contains) in pools)
        {
            pool.IsSelected = false;
            pool.Visible = offered.Any(contains);
            if (pool.Visible && (first == null || (picked != null && contains(picked))))
            {
                first = pool;
            }
        }

        if (first != null)
        {
            // Where the controller starts. By default that's Ironclad's button, which may be hidden now.
            SetField(library, "_lastHoveredControl", first);
            first.IsSelected = true;
            library.Call(NCardLibrary.MethodName.UpdateCardPoolFilter, first);
        }

        return first;
    }

    /// <summary>The picker's copy of the card library, which is kept until the main menu is gone.</summary>
    private static NCardLibrary? GetLibrary(Node parent, Font font)
    {
        if (GodotObject.IsInstanceValid(_library) && _library?.GetParent() == parent)
        {
            return _library;
        }

        var library = NCardLibrary.Create();
        if (library == null)
        {
            return null;
        }

        library.Name = "FilterTheSpireCardPicker";
        library.Visible = false;
        parent.AddChild(library);

        var grid = library.GetNode<NCardLibraryGrid>("%CardGrid");
        Reconnect(grid, NCardGrid.SignalName.HolderPressed, Callable.From<NCardHolder>(OnCardPressed));

        var backButton = library.GetNode<NBackButton>("BackButton");
        Reconnect(backButton, NClickableControl.SignalName.Released, Callable.From<NButton>(_ => _session?.Close()));

        AddTitleAndAnyButton(library, font);

        _library = library;
        _grid = grid;
        _libraryCards = GetField<List<CardModel>>(grid, "_allCards")
            .Where(card => !card.IsUpgraded) // Dingy Dagger is listed again with its upgrades
            .ToList();
        return library;
    }

    private static void OnCardPressed(NCardHolder holder)
    {
        if (_session is not { } session ||
            holder.CardModel is not { } card ||
            !session.Choices.TryGetValue(GetClassName(card), out var choice))
        {
            return;
        }

        session.Close();
        if (card == session.Picked)
        {
            session.PickAny(); // picking it again clears it
        }
        else
        {
            choice.Select();
        }
    }

    /// <summary>Replaces what the game does on a signal.</summary>
    private static void Reconnect(GodotObject source, StringName signal, Callable callable)
    {
        foreach (var connection in source.GetSignalConnectionList(signal))
        {
            var existing = connection["callable"].AsCallable();
            if (existing.Delegate != null) // not the engine's own link to the C# event
            {
                source.Disconnect(signal, existing);
            }
        }

        source.Connect(signal, callable);
    }

    private static string GetClassName(CardModel card) => card.GetType().Name;

    private static T GetField<T>(object owner, string name) =>
        (T)FindField(owner, name).GetValue(owner)!;

    private static void SetField(object owner, string name, object? value) =>
        FindField(owner, name).SetValue(owner, value);

    private static FieldInfo FindField(object owner, string name) =>
        owner.GetType().GetCachedField(name, Private) ??
        throw new MissingFieldException(owner.GetType().Name, name);

    /// <summary>Adds what the Compendium doesn't have, and leaves out its multiplayer toggle.</summary>
    private static void AddTitleAndAnyButton(NCardLibrary library, Font font)
    {
        var multiplayer = library.GetNode<Control>("%MultiplayerCards");
        multiplayer.Visible = false; // the mod's cards are all singleplayer

        // The button to clear the pick goes where the toggle was.
        var anyButton = RelicPickerPopup.TextButton("", false);
        anyButton.Name = "AnyButton";
        anyButton.AddThemeFontOverride("font", font);
        anyButton.Pressed += () =>
        {
            var session = _session;
            session?.Close();
            session?.PickAny();
        };
        RelicPicker.PressOnControllerSelect(anyButton);
        RelicPicker.ShowFocusOnlyForController(anyButton);

        var toggles = multiplayer.GetParent();
        toggles.AddChild(anyButton);
        toggles.MoveChild(anyButton, multiplayer.GetIndex());

        var above = library.GetNode<Control>("%AlphabetSorter");
        var below = library.GetNode<Control>("%Stats");
        above.FocusNeighborBottom = above.GetPathTo(anyButton);
        anyButton.FocusNeighborTop = anyButton.GetPathTo(above);
        anyButton.FocusNeighborBottom = anyButton.GetPathTo(below);
        below.FocusNeighborTop = below.GetPathTo(anyButton);

        // The grid leaves its top 80 pixels free until it's scrolled.
        var center = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        center.SetAnchorsPreset(Control.LayoutPreset.TopWide);
        center.OffsetLeft = SidebarWidth;
        center.OffsetTop = 10f;
        library.AddChild(center);

        var panel = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        panel.AddThemeStyleboxOverride(
            "panel",
            RelicPickerPopup.Box(new Color(0.09f, 0.13f, 0.17f, 0.95f), RelicPickerPopup.Cream with { A = 0.35f }, 2, 8));
        center.AddChild(panel);

        var line = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        line.AddThemeConstantOverride("separation", 24);
        panel.AddChild(line);

        var title = RelicPickerPopup.Text("", 28, RelicPickerPopup.Gold);
        var hint = RelicPickerPopup.Text("Click a card to pick it, right-click to enlarge it", 20, RelicPickerPopup.Cream);
        foreach (var label in new[] { title, hint })
        {
            label.AddThemeFontOverride("font", font);
            line.AddChild(label);
        }

        _title = title;
        _anyButton = anyButton;
    }
}
