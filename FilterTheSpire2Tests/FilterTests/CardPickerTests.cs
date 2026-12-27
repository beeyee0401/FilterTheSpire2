using System.Reflection;
using FilterTheSpire2.Code.Cards;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Screens.CardLibrary;
using MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext;

namespace FilterTheSpire2Tests.FilterTests;

/// <summary>The card picker is the game's own card library, so both have to know the same cards and members.</summary>
[TestClass]
public class CardPickerTests
{
    private const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;

    [TestMethod]
    public void EveryCard_IsInTheGamesCardLibrary()
    {
        foreach (var option in Enum.GetValues<CardOptions>().Where(option => option != CardOptions.Any))
        {
            var type = typeof(CardModel).Assembly.GetType($"MegaCrit.Sts2.Core.Models.Cards.{option}");
            Assert.IsNotNull(type, $"The game has no card class named {option}, so the picker can't show it.");

            var card = (CardModel)Activator.CreateInstance(type)!;
            Assert.IsTrue(card.ShouldShowInCardLibrary, $"The game's card library leaves out {option}.");
            Assert.AreNotEqual(CardMultiplayerConstraint.MultiplayerOnly, card.MultiplayerConstraint, $"{option}");
        }
    }

    [TestMethod]
    [DataRow(typeof(NCardLibrary), "_poolFilters")]
    [DataRow(typeof(NCardLibrary), "_cardTypeFilters")]
    [DataRow(typeof(NCardLibrary), "_rarityFilters")]
    [DataRow(typeof(NCardLibrary), "_costFilters")]
    [DataRow(typeof(NCardLibrary), "_lastHoveredControl")]
    [DataRow(typeof(NCardLibrary), "_filter")]
    [DataRow(typeof(NCardLibraryGrid), "_allCards")]
    [DataRow(typeof(NCardLibraryGrid), "_seenCards")]
    [DataRow(typeof(NCardLibraryGrid), "_unlockedCards")]
    public void PrivateFields_StillExist(Type type, string field) =>
        Assert.IsNotNull(type.GetField(field, Private), $"{type.Name}.{field}");

    [TestMethod]
    [DataRow(typeof(NCardLibrary), "UpdateFilter")]
    [DataRow(typeof(NCardLibrary), "UpdateCardPoolFilter")]
    [DataRow(typeof(NCardLibraryGrid), "InitGrid")]
    [DataRow(typeof(NCardGrid), "AnimateIn")]
    [DataRow(typeof(NCardGrid), "AnimateOut")]
    [DataRow(typeof(ActiveScreenContext), "GetCurrentScreen")]
    public void Methods_StillExist(Type type, string method) =>
        Assert.IsNotNull(type.GetMethod(method, Private | BindingFlags.Public | BindingFlags.DeclaredOnly), $"{type.Name}.{method}");
}
