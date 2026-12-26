using FilterTheSpire2.Code.Events;
using Godot;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;

namespace FilterTheSpire2.Code.Config.UI;

/// <summary>What the settings show about an event besides its name.</summary>
public static class EventDetails
{
    /// <summary>
    /// What the player needs for the event to appear, or null if nothing. The texts follow each event's IsAllowed
    /// for a single player; what the seed decides is left out, because the filter checks that itself.
    /// </summary>
    public static string? GetCondition(object? option) =>
        LocString.GetIfExists("settings_ui", $"FILTERTHESPIRE2-EVENT_CONDITIONS.{option}")?.GetRawText();

    /// <summary>The picture the event opens with, or null for "Any" and for events without one.</summary>
    public static Texture2D? GetImage(object? option)
    {
        // Options are named after the game's event classes.
        var model = option is EventOptions and not EventOptions.Any
            ? ModelDb.AllEvents.FirstOrDefault(e => e.GetType().Name == option.ToString())
            : null;
        if (model == null)
        {
            return null;
        }

        // Loaded without the game's cache, which would keep every picture looked at in memory.
        var path = ImageHelper.GetImagePath($"events/{model.Id.Entry.ToLowerInvariant()}.png");
        return ResourceLoader.Exists(path) ? ResourceLoader.Load<Texture2D>(path) : null;
    }
}
