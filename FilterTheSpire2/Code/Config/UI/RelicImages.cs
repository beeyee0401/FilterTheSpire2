using System.Text.RegularExpressions;
using Godot;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;

namespace FilterTheSpire2.Code.Config.UI;

/// <summary>Finds the game's relic for one of the mod's relic options (RelicOptions, NeowOptions, PaelOptions...).</summary>
public static class RelicImages
{
    /// <summary>The game's own colour tags, which Godot's text label doesn't know.</summary>
    private static readonly Dictionary<string, Color> ColorTags = new()
    {
        ["aqua"] = StsColors.aqua,
        ["blue"] = StsColors.blue,
        ["gold"] = StsColors.gold,
        ["green"] = StsColors.green,
        ["orange"] = StsColors.orange,
        ["pink"] = StsColors.pink,
        ["purple"] = StsColors.purple,
        ["red"] = StsColors.red,
    };

    /// <summary>The game's animated text tags. They only make sense in its own label, so they're dropped.</summary>
    private static readonly Regex AnimationTags = new(@"\[/?(sine|jitter|fade_in|fly_in|scramble|thinky_dots)\b[^\]]*\]");

    private static Dictionary<string, RelicModel>? _relicsByName;

    /// <summary>
    /// The name of the option's relic class, ignoring case (WhetStone is the game's Whetstone). Options are named
    /// after those classes, except that Darv's act 2 relics have the act added.
    /// </summary>
    public static string GetRelicClassName(object? option)
    {
        const string actSuffix = "Act2";
        var name = option?.ToString() ?? "";
        return name.EndsWith(actSuffix) ? name[..^actSuffix.Length] : name;
    }

    private static RelicModel? Find(object? option)
    {
        _relicsByName ??= ModelDb.AllRelics
            .GroupBy(relic => relic.GetType().Name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);

        return _relicsByName.GetValueOrDefault(GetRelicClassName(option));
    }

    /// <summary>The relic's image, or null if there is none ("Any", or a relic the game no longer has).</summary>
    public static Texture2D? GetIcon(object? option) => Find(option)?.Icon;

    /// <summary>The relic's description, as BBCode that a plain RichTextLabel can show.</summary>
    public static string GetDescription(object? option) => ToPlainBbCode(Find(option)?.HoverTip.Description ?? "");

    /// <summary>Turns one of the game's texts into BBCode that a plain RichTextLabel can show.</summary>
    internal static string ToPlainBbCode(string text)
    {
        text = AnimationTags.Replace(text, "");

        foreach (var (tag, color) in ColorTags)
        {
            text = text
                .Replace($"[{tag}]", $"[color=#{color.ToHtml(false)}]")
                .Replace($"[/{tag}]", "[/color]");
        }

        return text;
    }
}
