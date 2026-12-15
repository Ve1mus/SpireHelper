using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using SpireHelper.SpireHelperCode.UI;

namespace SpireHelper.SpireHelperCode.Patches;

[HarmonyPatch(typeof(NEndTurnButton), nameof(NEndTurnButton.Initialize))]
public static class CombatOverlayPatch
{
    // Called once per combat from NCombatUi.Activate.
    public static void Postfix(NEndTurnButton __instance, CombatState state)
    {
        Node? parent = __instance;
        while (parent != null && parent is not NCombatUi) parent = parent.GetParent();
        parent ??= NCombatRoom.Instance?.Ui;
        if (parent == null) { MainFile.Log("combat UI not found, overlay not attached"); return; }
        CombatOverlay.Attach(parent, state);
    }
}
