using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Screens.CardSelection;
using MegaCrit.Sts2.Core.Runs;
using SpireHelper.SpireHelperCode.UI;

namespace SpireHelper.SpireHelperCode.Rewards;

/// <summary>
/// "★ Upgrade: A, B, C" at the top of the upgrade screen (rest site smith and other upgrade choices). One line on the
/// screen instead of labels on cards: the grid recycles its card holders while scrolling.
/// </summary>
[HarmonyPatch(typeof(NDeckUpgradeSelectScreen), nameof(NDeckUpgradeSelectScreen.ShowScreen))]
public static class UpgradeHint
{
    public static void Postfix(IReadOnlyList<CardModel> cards, NDeckUpgradeSelectScreen __result)
    {
        try
        {
            var archetypes = ArchetypeStore.ForMe();
            if (archetypes == null) return;
            var upgradable = cards.Where(c => c.IsUpgradable).ToList();
            var picks = archetypes.UpgradePicks(upgradable.Select(c => c.Id.Entry));
            if (picks.Count == 0) return;
            var names = picks.Select(id => upgradable.First(c => c.Id.Entry == id).Title);
            var text = Loc.F("SPIREHELPER.ui.upgrade_hint", ("cards", string.Join(", ", names)));
            var badge = UiStyle.AddBadge(__result, "SpireHelperUpgradeHint", text, HintTone.Priority, 1200);
            void Place() => badge.Position = new Vector2((__result.Size.X - badge.Size.X) / 2, 96);
            badge.Resized += Place;
            __result.Resized += Place;
            badge.TreeExiting += () => __result.Resized -= Place;
            Place();
        }
        catch (Exception e)
        {
            MainFile.Log($"upgrade hint: {e.Message}");
        }
    }
}
