using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using FilterTheSpire2.Code.Events;
using MegaCrit.Sts2.Core.Models;

namespace FilterTheSpire2Tests.FilterTests;

/// <summary>The settings have to say when the game only shows an event under some condition.</summary>
[TestClass]
public class EventConditionTests
{
    private const string KeyPrefix = "FILTERTHESPIRE2-EVENT_CONDITIONS.";

    // These have an IsAllowed too, but a single player always passes it, or the seed decides it and the filter checks it.
    private static readonly EventOptions[] WithoutConditionForThePlayer =
    [
        EventOptions.BrainLeech, // act
        EventOptions.DollRoom, // act
        EventOptions.MuseumOfTorture, // act
        EventOptions.PotionCourier, // act
        EventOptions.RoomFullOfCheese, // act
        EventOptions.Symbiote, // act
        EventOptions.ShrineOfTheWarlord, // the act's Ancient
        EventOptions.WarHistorianRepy, // never offered
        EventOptions.DenseVegetation, // multiplayer only
        EventOptions.JungleMazeAdventure, // multiplayer only
        EventOptions.ColorfulPhilosophers, // needs a second character unlocked, and the mod needs all of them
    ];

    [TestMethod]
    public void EveryEventTheGameCanHoldBack_HasAConditionText()
    {
        var conditional = Enum.GetValues<EventOptions>()
            .Where(option => option != EventOptions.Any)
            .Where(option => GetEventClass(option).GetMethod("IsAllowed", BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly) != null)
            .Except(WithoutConditionForThePlayer)
            .Select(option => option.ToString())
            .ToList();

        var described = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(LocalizationPath()))!
            .Keys
            .Where(key => key.StartsWith(KeyPrefix))
            .Select(key => key[KeyPrefix.Length..])
            .ToList();

        CollectionAssert.AreEquivalent(conditional, described);
    }

    private static Type GetEventClass(EventOptions option) =>
        typeof(EventModel).Assembly.GetType($"MegaCrit.Sts2.Core.Models.Events.{option}", throwOnError: true)!;

    private static string LocalizationPath([CallerFilePath] string testFile = "") => Path.Combine(
        Path.GetDirectoryName(testFile)!, "..", "..", "FilterTheSpire2", "FilterTheSpire2", "localization", "eng", "settings_ui.json");
}
