using System.Diagnostics;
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

/// <summary>What to pick a card for.</summary>
/// <param name="Settings">The settings screen, which the picker covers.</param>
/// <param name="Title">What is being picked, e.g. "Lead Paperweight card".</param>
/// <param name="AnyName">The name of the choice that clears the pick.</param>
/// <param name="PickAny">Clears the pick.</param>
/// <param name="Choices">The cards to offer.</param>
/// <param name="PickedClassName">The current pick, or null for none.</param>
/// <param name="Font">Font for the title and the button.</param>
public sealed record CardPickerRequest(
    NSubmenu Settings,
    string Title,
    string AnyName,
    Action PickAny,
    IReadOnlyList<CardPickerChoice> Choices,
    string? PickedClassName,
    Font Font);

/// <summary>
/// The card grid: the Compendium's own card library with its search, filters and sorting, limited to the cards a
/// setting offers. Clicking a card picks it instead of enlarging it (right-click still does that).
///
/// It's a separate copy of the screen, so the real Compendium isn't changed. It lies on top of the settings rather
/// than being opened as the next menu, because the settings screen rebuilds itself whenever it's hidden and would
/// come back scrolled to the top.
///
/// Making the screen and its cards takes a noticeable moment, so <see cref="Prepare"/> does it ahead of time.
/// </summary>
public static class CardPickerScreen
{
    private const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;

    private const float SidebarWidth = 288f;

    /// <summary>There are about 200 pixels between the filters above the button and the toggles below it.</summary>
    private const float AnyButtonGap = 24f;

    private static NCardLibrary? _library;
    private static NCardLibraryGrid? _grid;
    private static Label? _title;
    private static Button? _anyButton;

    /// <summary>Every card of the Compendium, in its order. The grid's own list is cut down to the offered cards.</summary>
    private static List<CardModel> _libraryCards = [];

    private static Session? _session;

    /// <summary>The cards and character the hidden screen is ready to show, or null if it has to be filled first.</summary>
    private static (List<CardModel> Offered, NCardPoolFilter? Pool)? _prepared;

    /// <summary>Whether the cards for <see cref="_prepared"/> are in the grid. The game makes them a moment later.</summary>
    private static bool _isLoaded;

    /// <summary>Opens the screen the player is waiting for, once it's loaded.</summary>
    private static Action? _onLoaded;

    /// <summary>Set while the filters are being reset, so that the grid is only filled once, afterwards.</summary>
    public static bool IsResetting { get; private set; }

    /// <summary>What is being picked while the screen is open.</summary>
    private sealed record Session(
        NSubmenu Settings,
        Color SettingsColor,
        Dictionary<string, CardPickerChoice> Choices,
        CardModel? Picked,
        Action PickAny,
        Action Close);

    public static bool IsPicker(NCardLibrary library) => library == _library;

    /// <summary>Whether this is the picker's grid while nobody sees it, so that animating it would only take time.</summary>
    public static bool IsHiddenGrid(NCardGrid grid) => grid == _grid && _session == null;

    /// <summary>Makes the hidden screen ready for this request, so that opening it only has to show it.</summary>
    /// <returns>Whether it's loaded already. If not, see <see cref="WhenLoaded"/>.</returns>
    public static bool Prepare(CardPickerRequest request)
    {
        var timer = Stopwatch.StartNew();
        if (_session != null || GetLibrary(request.Settings.GetParent(), request.Font) is not { } library)
        {
            return false;
        }

        var offered = GetOffered(request);
        if (Fill(library, offered, FindPicked(offered, request)))
        {
            MainFile.Logger.Info($"Card picker prepared in {timer.ElapsedMilliseconds} ms");
        }

        return _isLoaded;
    }

    /// <summary>
    /// Does this once the screen is loaded, unless the settings are closed or something else is opened first.
    /// </summary>
    public static void WhenLoaded(Action action) => _onLoaded = action;

    /// <summary>Has to be called whenever the grid has made its cards, to notice when the screen is loaded.</summary>
    public static void CheckLoaded(NCardLibraryGrid grid)
    {
        if (grid != _grid || _isLoaded || _prepared is not { } prepared)
        {
            return;
        }

        // It can also be the previous cards that were still on their way.
        var filter = GetField<Func<CardModel, bool>>(_library!, "_filter");
        if (!grid.VisibleCards.ToHashSet().SetEquals(prepared.Offered.Where(filter)))
        {
            return;
        }

        _isLoaded = true;
        if (_onLoaded is { } onLoaded)
        {
            _onLoaded = null;
            Callable.From(onLoaded).CallDeferred(); // the grid isn't quite done yet
        }
    }

    /// <summary>Shows the screen. Call <see cref="Prepare"/> first, or the player sees the cards change.</summary>
    /// <param name="request">What to pick a card for.</param>
    /// <param name="close">Called when the player picks something or backs out. Has to call <see cref="Close"/>.</param>
    public static void Open(CardPickerRequest request, Action close)
    {
        var timer = Stopwatch.StartNew();
        var settings = request.Settings;
        if (_session != null || GetLibrary(settings.GetParent(), request.Font) is not { } library || _grid is not { } grid)
        {
            return;
        }

        var offered = GetOffered(request);
        var picked = FindPicked(offered, request);
        var choices = request.Choices.ToDictionary(choice => choice.ClassName);
        _session = new Session(settings, settings.Modulate, choices, picked, request.PickAny, close);

        try
        {
            var wasPrepared = !Fill(library, offered, picked);
            var pool = _prepared?.Pool;
            _prepared = null; // the player can change the filters from here on

            if (picked != null)
            {
                grid.HighlightCard(picked);
            }

            _title!.Text = request.Title;
            _anyButton!.Text = request.AnyName;
            RelicPickerPopup.SetSelected(_anyButton, picked == null);

            // Transparent rather than hidden, see above. It must not take clicks or the controller's focus meanwhile.
            settings.Modulate = Colors.Transparent;
            settings.MouseBehaviorRecursive = Control.MouseBehaviorRecursiveEnum.Disabled;
            settings.FocusBehaviorRecursive = Control.FocusBehaviorRecursiveEnum.Disabled;

            library.MoveToFront();
            library.Visible = true;
            NHotkeyManager.Instance?.AddBlockingScreen(library);
            pool?.TryGrabFocus();

            MainFile.Logger.Info($"Card picker opened in {timer.ElapsedMilliseconds} ms (prepared: {wasPrepared})");
        }
        catch
        {
            Close(); // or the settings would stay unusable
            throw;
        }
    }

    private static List<CardModel> GetOffered(CardPickerRequest request)
    {
        var names = request.Choices.Select(choice => choice.ClassName).ToHashSet();
        return _libraryCards.Where(card => names.Contains(GetClassName(card))).ToList();
    }

    private static CardModel? FindPicked(List<CardModel> offered, CardPickerRequest request) =>
        offered.FirstOrDefault(card => GetClassName(card) == request.PickedClassName);

    /// <summary>Resets the screen's filters and fills it with these cards, unless that's what it's prepared for.</summary>
    /// <returns>Whether it had to be filled.</returns>
    private static bool Fill(NCardLibrary library, List<CardModel> offered, CardModel? picked)
    {
        var pools = GetField<Dictionary<NCardPoolFilter, Func<CardModel, bool>>>(library, "_poolFilters");

        // Start with the picked card's character (or curses, colorless cards...).
        var pool = pools.FirstOrDefault(entry => picked != null && entry.Value(picked)).Key ??
                   pools.FirstOrDefault(entry => offered.Any(entry.Value)).Key;

        if (_isLoaded && _prepared is { } prepared && prepared.Pool == pool && prepared.Offered.SequenceEqual(offered))
        {
            return false;
        }

        _prepared = null;
        _isLoaded = false;
        var grid = _grid!;
        var gridCards = GetField<List<CardModel>>(grid, "_allCards");
        gridCards.Clear();
        gridCards.AddRange(offered);

        IsResetting = true;
        try
        {
            library.OnSubmenuOpened(); // resets the search and the filters
        }
        finally
        {
            IsResetting = false;
        }

        // The game hides cards the player hasn't come across yet, but they can be picked all the same.
        var ids = offered.Select(card => card.Id).ToList();
        GetField<HashSet<ModelId>>(grid, "_seenCards").UnionWith(ids);
        GetField<HashSet<ModelId>>(grid, "_unlockedCards").UnionWith(ids);

        // Only show the buttons for characters with a card to pick.
        foreach (var (button, contains) in pools)
        {
            button.IsSelected = button == pool;
            button.Visible = offered.Any(contains);
        }

        if (pool != null)
        {
            // Where the controller starts. By default that's Ironclad's button, which may be hidden now.
            SetField(library, "_lastHoveredControl", pool);
            library.Call(NCardLibrary.MethodName.UpdateCardPoolFilter, pool); // fills the grid
        }

        _prepared = (offered, pool);
        _isLoaded = pool == null; // nothing to wait for
        return true;
    }

    /// <summary>Hides the picker and shows the settings again, or stops waiting to open it.</summary>
    public static void Close()
    {
        _onLoaded = null;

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
        if (grid != _grid)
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
            if (_session?.Picked != null && holder.CardModel == _session.Picked)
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

        _prepared = null;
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

        // The toggles are lined up from the bottom, so a gap below the button moves it up, away from them.
        var gap = new Control
        {
            CustomMinimumSize = new Vector2(0f, AnyButtonGap),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        toggles.AddChild(gap);
        toggles.MoveChild(gap, anyButton.GetIndex() + 1);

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
