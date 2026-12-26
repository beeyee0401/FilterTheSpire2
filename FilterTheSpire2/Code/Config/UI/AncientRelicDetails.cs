using MegaCrit.Sts2.Core.Localization;

namespace FilterTheSpire2.Code.Config.UI;

/// <summary>What the settings show about an Ancient's relic besides its name and description.</summary>
public static class AncientRelicDetails
{
    /// <summary>
    /// What the player needs for the Ancient to offer the relic, or null if nothing. The texts are named after the
    /// relics in <see cref="Ancients.Config.AncientCondition"/>, which say what the game checks.
    /// </summary>
    public static string? GetCondition(object? option) =>
        LocString.GetIfExists("settings_ui", $"FILTERTHESPIRE2-ANCIENT_RELIC_CONDITIONS.{option}")?.GetRawText();

    /// <summary>What happens if the player doesn't meet a condition.</summary>
    public static string ConditionNote =>
        LocString.GetIfExists("settings_ui", "FILTERTHESPIRE2-ANCIENT_RELIC_CONDITION_NOTE")?.GetRawText() ?? "";
}
