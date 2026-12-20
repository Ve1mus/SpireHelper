using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace SpireHelper.SpireHelperCode.Patches;

/// <summary>
/// With exactly one hittable enemy, a single-target card dragged with the mouse plays like an all-enemies card:
/// release it anywhere in the play zone and it hits that enemy. The game's own multi-target drag already previews
/// damage on a lone enemy (NCardPlay.ShowMultiCreatureTargetingVisuals), and the card still goes through the game's
/// normal TryPlayCard, so nothing about the play itself changes. Controller play is untouched.
/// </summary>
[HarmonyPatch(typeof(NMouseCardPlay), "TargetSelection")]
public static class SingleEnemyTargetPatch
{
    private static readonly MethodInfo MultiTargeting = AccessTools.Method(typeof(NMouseCardPlay), "MultiCreatureTargeting");
    private static readonly MethodInfo ShowEvokingOrbs = AccessTools.Method(typeof(NCardPlay), "TryShowEvokingOrbs");
    private static readonly AccessTools.FieldRef<NMouseCardPlay, Creature?> Target = AccessTools.FieldRefAccess<NMouseCardPlay, Creature?>("_target");

    public static bool Prefix(NMouseCardPlay __instance, TargetMode targetMode, ref Task __result)
    {
        if (!SpireHelperConfig.AutoTargetSingleEnemy) return true;
        var card = __instance.Holder?.CardModel;
        if (card?.TargetType != TargetType.AnyEnemy || card.CombatState?.HittableEnemies is not { Count: 1 } enemies) return true;
        __result = Drag(__instance, targetMode, enemies[0]);
        return false;
    }

    private static async Task Drag(NMouseCardPlay play, TargetMode mode, Creature enemy)
    {
        ShowEvokingOrbs.Invoke(play, null);
        await (Task)MultiTargeting.Invoke(play, new object[] { mode })!;
        Target(play) = enemy;
    }
}
