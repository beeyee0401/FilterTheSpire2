using FilterTheSpire2.Code.Events;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace FilterTheSpire2.Code.Config.UI;

/// <summary>What the player can choose in an event, in the game's own words where it has them.</summary>
public static class EventChoices
{
    private const string FirstPage = "INITIAL";

    /// <summary>Events whose first page only has a button to go on, with the page the choices are on.</summary>
    private static readonly Dictionary<EventOptions, string> ChoicePages = new()
    {
        [EventOptions.MuseumOfTorture] = "DISPLAY",
        [EventOptions.WaterfallOfObviousSecrets] = "ENTER",
    };

    /// <summary>Events where the game's texts would list choices the player doesn't get, so only the mod's text is shown.</summary>
    private static readonly HashSet<EventOptions> OnlyOwnText =
    [
        EventOptions.ColorfulPhilosophers, // lists every character, but offers up to three others
        EventOptions.RelicTrader, // the same trade up to three times
    ];

    /// <summary>
    /// Stand-ins for what the game only works out when the player enters the event, from its CalculateVars and
    /// GenerateInitialOptions. Without them the texts would show the starting value, such as 0 gold.
    /// </summary>
    private static readonly Dictionary<EventOptions, (string Variable, string Text)[]> Unknowns = new()
    {
        [EventOptions.CrystalSphere] = [("UncoverFutureCost", "51-99")],
        [EventOptions.DenseVegetation] = [("Gold", "61-99"), ("Heal", "30% of your Max")],
        [EventOptions.JungleMazeAdventure] = [("SoloGold", "135-164"), ("JoinForcesGold", "35-64")],
        [EventOptions.LostWisp] = [("Gold", "45-75")],
        [EventOptions.LuminousChoir] = [("Gold", "100-149")],
        [EventOptions.RanwidTheElder] = [("Potion", "a random Potion"), ("Relic", "a random Relic")],
        [EventOptions.SlipperyBridge] = [("RandomCard", "A random card")],
        [EventOptions.SpiralingWhirlpool] = [("Heal", "33% of your Max")],
        [EventOptions.StoneOfAllTime] = [("DrinkRandomPotion", "a random Potion")],
        [EventOptions.SunkenStatue] = [("Gold", "101-121")],
        [EventOptions.SunkenTreasury] = [("SmallChestGold", "52-67"), ("LargeChestGold", "303-363")],
        [EventOptions.TheFutureOfPotions] = [("Potion", "the Potion"), ("Rarity", "same-rarity"), ("Type", "card")],
        [EventOptions.ThermaeNonupeipe] = [("DrinkRelicName", "a random Nonupeipe Relic")],
        [EventOptions.ThisOrThat] = [("Gold", "41-68")],
        [EventOptions.WelcomeToWongos] = [("RandomRelic", "a random Rare Relic")],
        [EventOptions.WhisperingHollow] = [("Gold", "26-44")],
        [EventOptions.WuppyInTrouble] = [("HpLoss", "5% of your current")],
    };

    /// <summary>One line per choice, as BBCode that a plain RichTextLabel can show. Empty for "Any".</summary>
    public static string GetText(object? option)
    {
        if (option is not EventOptions choice || EventDetails.FindEvent(option) is not { } model)
        {
            return "";
        }

        var lines = new List<string>();
        if (LocString.GetIfExists("settings_ui", $"FILTERTHESPIRE2-EVENT_CHOICES.{choice}") is { } ownText)
        {
            lines.Add(ownText.GetRawText());
        }

        if (!OnlyOwnText.Contains(choice))
        {
            try
            {
                lines.AddRange(GetGameLines(choice, model));
            }
            catch (Exception e)
            {
                // A game update can change an event's texts or variables. The event can still be picked without them.
                MainFile.Logger.Error($"Could not read the choices of {choice}: {e}");
            }
        }

        return RelicImages.ToPlainBbCode(string.Join("\n", lines));
    }

    private static IEnumerable<string> GetGameLines(EventOptions choice, EventModel model)
    {
        var prefix = $"{model.Id.Entry}.pages.{ChoicePages.GetValueOrDefault(choice, FirstPage)}.options.";

        return LocManager.Instance.GetTable(model.LocTable)
            .GetLocStringsWithPrefix(prefix)
            .Select(text => text.LocEntryKey[prefix.Length..].Split('.')[0])
            .Distinct()
            // What a choice turns into when the player can't take it.
            .Where(id => !id.EndsWith("LOCKED") && id != "NO_OPTIONS")
            .Select(id =>
            {
                var title = Format(choice, model, $"{prefix}{id}.title");
                var description = Format(choice, model, $"{prefix}{id}.description");
                if (description.Length == 0)
                {
                    // Choices that are just a relic use the relic's own text.
                    description = ModelDb.AllRelics.FirstOrDefault(relic => relic.Id.Entry == id)
                        ?.DynamicEventDescription.GetFormattedText() ?? "";
                }

                return description.Length == 0 ? $"[gold]{title}[/gold]" : $"[gold]{title}:[/gold] {description}";
            })
            .ToList();
    }

    private static string Format(EventOptions choice, EventModel model, string key)
    {
        if (LocString.GetIfExists(model.LocTable, key) is not { } text)
        {
            return "";
        }

        model.DynamicVars.AddTo(text);
        text.Add("IsMultiplayer", false);

        foreach (var (variable, standIn) in Unknowns.GetValueOrDefault(choice, []))
        {
            text.Add(variable, standIn);
        }

        switch (choice)
        {
            case EventOptions.MuseumOfTorture:
                text.Add("Relic", string.Join(" / ", new RelicModel[]
                {
                    ModelDb.Relic<ObsidianVice>(), ModelDb.Relic<Thumbscrew>(), ModelDb.Relic<TormentousCollar>()
                }.Select(relic => relic.Title.GetFormattedText())));
                break;
            case EventOptions.TheFutureOfPotions when key.EndsWith(".title"):
                text.Add("Rarity", "any"); // "Insert {Rarity} Potion"
                break;
            case EventOptions.ThermaeNonupeipe:
                text.Add("BathTowelDescription", ModelDb.Relic<BathTowel>().DynamicEventDescription);
                text.Add("BathRobesDescription", ModelDb.Relic<BathRobes>().DynamicEventDescription);
                break;
        }

        return text.GetFormattedText();
    }
}
