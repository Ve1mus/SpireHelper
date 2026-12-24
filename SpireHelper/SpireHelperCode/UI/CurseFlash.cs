using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using SpireHelper.SpireHelperCode.Game;

namespace SpireHelper.SpireHelperCode.UI;

/// <summary>The moment a curse or status in your hand goes off: the game's own hurt vignette, also for debuffs and gold.</summary>
[HarmonyPatch(typeof(CardModel), nameof(CardModel.OnTurnEndInHandWrapper))]
public static class CurseFlashPatch
{
    public static void Prefix(CardModel __instance)
    {
        try
        {
            if (!SpireHelperConfig.ShowCurseFlash || !LocalContext.IsMine(__instance)) return;
            if (CardHints.HarmOf(__instance) != null) PlayerHurtVignetteHelper.Play();
        }
        catch (Exception e)
        {
            MainFile.Log($"curse flash: {e.Message}");
        }
    }
}
