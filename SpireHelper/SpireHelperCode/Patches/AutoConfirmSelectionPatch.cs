using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace SpireHelper.SpireHelperCode.Patches;

/// <summary>
/// Choosing cards from the hand (discard, exhaust, retain...): once the maximum is picked there is nothing left to decide,
/// so the game's own confirm handler is called for the player. An input shortcut only.
/// </summary>
[HarmonyPatch(typeof(NPlayerHand), "SelectCardInSimpleMode")]
public static class AutoConfirmSelectionPatch
{
    private static readonly AccessTools.FieldRef<NPlayerHand, CardSelectorPrefs> Prefs = AccessTools.FieldRefAccess<NPlayerHand, CardSelectorPrefs>("_prefs");
    private static readonly AccessTools.FieldRef<NPlayerHand, List<CardModel>> Selected = AccessTools.FieldRefAccess<NPlayerHand, List<CardModel>>("_selectedCards");
    private static readonly System.Reflection.MethodInfo Confirm = AccessTools.Method(typeof(NPlayerHand), "OnSelectModeConfirmButtonPressed");

    public static void Postfix(NPlayerHand __instance)
    {
        if (!SpireHelperConfig.AutoConfirmSelection || !Complete(__instance)) return;
        // Deferred: the click that picked the card finishes first, and a deselect in the same frame still counts.
        Callable.From(() =>
        {
            if (GodotObject.IsInstanceValid(__instance) && __instance.IsInCardSelection && Complete(__instance))
                Confirm.Invoke(__instance, new object?[] { null });
        }).CallDeferred();
    }

    private static bool Complete(NPlayerHand hand) => Selected(hand).Count > 0 && Selected(hand).Count == Prefs(hand).MaxSelect;
}
