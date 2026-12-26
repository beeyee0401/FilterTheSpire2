using System.Reflection;
using System.Text.RegularExpressions;
using FilterTheSpire2.Code.Config.UI;
using FilterTheSpire2.Code.Events;
using MegaCrit.Sts2.Core.Models;

namespace FilterTheSpire2Tests.FilterTests;

/// <summary>The event picker lists an event's choices itself, so they have to follow the game's code.</summary>
[TestClass]
public class EventChoicesTests
{
    // Not readable from GenerateInitialOptions.
    private static readonly EventOptions[] Skipped =
    [
        EventOptions.HungryForMushrooms, // named after relic classes
        EventOptions.MuseumOfTorture, // shows the choices of a later page
        EventOptions.WaterfallOfObviousSecrets, // shows the choices of a later page
        EventOptions.WoodCarvings, // creates the second choice first
    ];

    [TestMethod]
    public void Choices_AreTheGamesInItsOrder()
    {
        foreach (var (option, choices) in EventChoices.GameChoices.Where(entry => !Skipped.Contains(entry.Key)))
        {
            var inGame = GetChoicesInCode(option);

            // Colossal Flower's code only has the start of the names, and adds a number.
            var same = inGame.Count == choices.Length && inGame.Zip(choices).All(pair => pair.Second.StartsWith(pair.First));
            Assert.IsTrue(same, $"{option}: the game has {string.Join(", ", inGame)}");
        }
    }

    /// <summary>The choices named in the event's GenerateInitialOptions, in the order the code creates them.</summary>
    private static List<string> GetChoicesInCode(EventOptions option)
    {
        const byte loadString = 0x72;
        const int stringTokens = 0x70;

        var method = typeof(EventModel).Assembly
            .GetType($"MegaCrit.Sts2.Core.Models.Events.{option}", throwOnError: true)!
            .GetMethod("GenerateInitialOptions", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;
        var code = method.GetMethodBody()!.GetILAsByteArray()!;

        return Enumerable.Range(0, code.Length - 4)
            .Where(i => code[i] == loadString && code[i + 4] == stringTokens)
            .Select(i => method.Module.ResolveString(BitConverter.ToInt32(code, i + 1)))
            .Select(text => Regex.Match(text, @"^(?:.*\.options\.)?([A-Z0-9_]+)$").Groups[1].Value)
            .Where(name => name != "" && name != "NO_OPTIONS" && !name.EndsWith("LOCKED"))
            .ToList();
    }
}
