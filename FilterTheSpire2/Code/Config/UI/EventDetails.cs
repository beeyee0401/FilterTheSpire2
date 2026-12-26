using FilterTheSpire2.Code.Events;
using Godot;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Nodes.Combat;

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

    /// <summary>
    /// The picture the event opens with, filling a box of the given size, or null for "Any" and for events without
    /// one. Two events show something else: The Merchant??? is a scene with no picture, so it shows the fake merchant
    /// himself, and The Trial opens on a nearly black picture, so it shows the courtroom you see after accepting.
    /// </summary>
    public static Control? CreatePicture(object? option, Vector2 size)
    {
        return FindEvent(option) is not { } model ? null : model switch
        {
            FakeMerchant => CreateFakeMerchant(size),
            Trial => CreateImage("trial_started", size),
            _ => CreateImage(model.Id.Entry.ToLowerInvariant(), size)
        };
    }

    /// <summary>The game's event for the option, or null for "Any". Options are named after the game's event classes.</summary>
    internal static EventModel? FindEvent(object? option) =>
        option is EventOptions and not EventOptions.Any
            ? ModelDb.AllEvents.FirstOrDefault(e => e.GetType().Name == option.ToString())
            : null;

    private static TextureRect? CreateImage(string name, Vector2 size)
    {
        // Loaded without the game's cache, which would keep every picture looked at in memory.
        var path = ImageHelper.GetImagePath($"events/{name}.png");
        return ResourceLoader.Exists(path)
            ? new TextureRect
            {
                Texture = ResourceLoader.Load<Texture2D>(path),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                Size = size,
                MouseFilter = Control.MouseFilterEnum.Ignore
            }
            : null;
    }

    /// <summary>The animated character from the fight with him, whose texture is cut-up body parts.</summary>
    private static ColorRect? CreateFakeMerchant(Vector2 size)
    {
        const float height = 350f; // of the character in the scene, whose origin is at his feet
        const float margin = 10f;

        var path = SceneHelper.GetScenePath("creature_visuals/fake_merchant_monster");
        if (!ResourceLoader.Exists(path))
        {
            return null;
        }

        var merchant = ResourceLoader.Load<PackedScene>(path).Instantiate<NCreatureVisuals>();
        merchant.Position = new Vector2(size.X / 2f, size.Y - margin);
        merchant.Scale = Vector2.One * ((size.Y - 2f * margin) / height);
        merchant.Ready += () =>
        {
            if (merchant.SpineBody is { } body)
            {
                merchant.RunWhenSpineReady(body, animation => animation.SetAnimation("combat_idle_loop"));
            }
        };

        var backdrop = new ColorRect
        {
            Color = new Color(0.17f, 0.07f, 0.08f), // dim red, like his tent
            Size = size,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        backdrop.AddChild(merchant);
        return backdrop;
    }
}
