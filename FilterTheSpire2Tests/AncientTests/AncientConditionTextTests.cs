using System.Runtime.CompilerServices;
using System.Text.Json;
using FilterTheSpire2.Code.Ancients.Config;

namespace FilterTheSpire2Tests.AncientTests;

/// <summary>The settings have to say when an Ancient only offers a relic under some condition.</summary>
[TestClass]
public class AncientConditionTextTests
{
    private const string KeyPrefix = "FILTERTHESPIRE2-ANCIENT_RELIC_CONDITIONS.";

    private static readonly Type[] AncientRelicOptionTypes =
    [
        typeof(OrobasOptions),
        typeof(PaelOptions),
        typeof(TezcataraOptions),
        typeof(DarvOptions),
        typeof(NonupeipeOptions),
        typeof(TanxOptions),
        typeof(VakuuOptions),
    ];

    [TestMethod]
    public void EveryConditionTheFiltersKnow_HasAText()
    {
        CollectionAssert.AreEquivalent(Enum.GetNames<AncientCondition>(), DescribedRelics());
    }

    /// <summary>The settings look the text up by the relic's option name.</summary>
    [TestMethod]
    public void EveryText_BelongsToAnAncientsRelic()
    {
        var relics = AncientRelicOptionTypes.SelectMany(Enum.GetNames).ToList();

        CollectionAssert.IsSubsetOf(DescribedRelics(), relics);
    }

    private static List<string> DescribedRelics() =>
        JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(LocalizationPath()))!
            .Keys
            .Where(key => key.StartsWith(KeyPrefix))
            .Select(key => key[KeyPrefix.Length..])
            .ToList();

    private static string LocalizationPath([CallerFilePath] string testFile = "") => Path.Combine(
        Path.GetDirectoryName(testFile)!, "..", "..", "FilterTheSpire2", "FilterTheSpire2", "localization", "eng", "settings_ui.json");
}
