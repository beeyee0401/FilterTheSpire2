using FilterTheSpire2.Code.Config.UI;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Screens.CardLibrary;
using MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext;

namespace FilterTheSpire2.Code.Patches;

// These only act on the card picker's own copy of the card library, not on the Compendium.

[HarmonyPatch(typeof(NCardLibrary), "UpdateFilter")]
internal class CardPickerSearchPatch
{
    [HarmonyPrefix]
    private static bool Prefix(NCardLibrary __instance) =>
        !(CardPickerScreen.IsResetting && CardPickerScreen.IsPicker(__instance));

    // The game applies the filter a moment later, so it's not too late to change it.
    [HarmonyPostfix]
    private static void Postfix(NCardLibrary __instance, ref Func<CardModel, bool> ____filter)
    {
        if (CardPickerScreen.IsPicker(__instance) && !CardPickerScreen.IsResetting)
        {
            ____filter = CardPickerScreen.IncludeUndiscovered(__instance, ____filter);
        }
    }
}

[HarmonyPatch(typeof(NCardLibraryGrid), "InitGrid")]
internal class CardPickerHighlightPatch
{
    [HarmonyPostfix]
    private static void Postfix(NCardLibraryGrid __instance)
    {
        CardPickerScreen.MarkPicked(__instance);
        CardPickerScreen.CheckLoaded(__instance);
    }
}

// The cards fade in and out. While the picker is hidden, that would only delay it.
[HarmonyPatch(typeof(NCardGrid), "AnimateIn")]
internal class CardPickerAnimateInPatch
{
    [HarmonyPrefix]
    private static bool Prefix(NCardGrid __instance, ref Task __result) =>
        CardPickerAnimations.PlayUnlessHidden(__instance, ref __result);
}

[HarmonyPatch(typeof(NCardGrid), nameof(NCardGrid.AnimateOut))]
internal class CardPickerAnimateOutPatch
{
    [HarmonyPrefix]
    private static bool Prefix(NCardGrid __instance, ref Task __result) =>
        CardPickerAnimations.PlayUnlessHidden(__instance, ref __result);
}

internal static class CardPickerAnimations
{
    public static bool PlayUnlessHidden(NCardGrid grid, ref Task result)
    {
        if (!CardPickerScreen.IsHiddenGrid(grid))
        {
            return true;
        }

        result = Task.CompletedTask;
        return false;
    }
}

[HarmonyPatch(typeof(ActiveScreenContext), nameof(ActiveScreenContext.GetCurrentScreen))]
internal class CardPickerFocusPatch
{
    [HarmonyPostfix]
    private static void Postfix(ref IScreenContext? __result) =>
        __result = CardPickerScreen.GetCurrentScreen(__result);
}
