using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Combat;
using SpireHelper.SpireHelperCode.UI;

namespace SpireHelper.SpireHelperCode.Patches;

// Mouse, hotkey, long press and controller all end up in CallReleaseLogic.
[HarmonyPatch(typeof(NEndTurnButton), nameof(NEndTurnButton.CallReleaseLogic))]
public static class EndTurnGuardPatch
{
    public static bool Prefix()
    {
        if (CombatOverlay.Current?.IsEndBlocked() != true) return true;
        MainFile.Log("end turn blocked");
        return false;
    }
}
