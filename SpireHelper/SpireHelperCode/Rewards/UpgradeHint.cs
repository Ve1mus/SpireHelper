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
            var label = UiStyle.MakeLabel(26, UiStyle.Gold);
            label.Text = Loc.F("SPIREHELPER.ui.upgrade_hint", ("cards", string.Join(", ", names)));
            label.ZIndex = 100;
            label.Size = label.GetCombinedMinimumSize();
            label.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterTop, Control.LayoutPresetMode.KeepSize, 96);
            __result.AddChild(label);
        }
        catch (Exception e)
        {
            MainFile.Log($"upgrade hint: {e.Message}");
        }
    }
}
