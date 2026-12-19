using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Screens.CardSelection;

namespace SpireHelper.SpireHelperCode.Rewards;

/// <summary>
/// One line under each offered card on the card reward screen. RefreshOptions runs from _Ready and on re-rolls,
/// and takes an NGridCardHolder per card from the game's node pool. Pooled holders are reused by other screens
/// (deck view, card grids), so the label is removed when a holder goes back to the pool.
/// </summary>
[HarmonyPatch(typeof(NCardRewardSelectionScreen), nameof(NCardRewardSelectionScreen.RefreshOptions))]
public static class CardRewardHints
{
    internal const string NodeName = "SpireHelperCardHint";
    private const float HalfCardHeight = 211; // NCard.defaultSize.Y / 2; the holder origin is the card centre

    public static void Postfix(NCardRewardSelectionScreen __instance)
    {
        var archetypes = ArchetypeStore.ForMe();
        if (archetypes == null) return;
        var row = __instance.GetNodeOrNull("UI/CardRow");
        if (row == null) return;
        foreach (var holder in row.GetChildren().OfType<NGridCardHolder>().Where(h => !h.IsQueuedForDeletion()))
        {
            ArchetypeStore.RemoveLabel(holder, NodeName);
            var card = holder.CardModel;
            // The holder is scaled by 0.8, so 22 px reads as about 18 px.
            var label = card == null ? null : ArchetypeStore.MakeLabel(archetypes.Recommend(card.Id.Entry), 22);
            if (label == null) continue;
            label.Name = NodeName;
            label.Position = new Vector2(-label.Size.X / 2, HalfCardHeight + 10);
            holder.AddChild(label);
        }
    }
}

[HarmonyPatch(typeof(NGridCardHolder), nameof(NGridCardHolder.OnFreedToPool))]
public static class CardHintPoolPatch
{
    public static void Postfix(NGridCardHolder __instance) => ArchetypeStore.RemoveLabel(__instance, CardRewardHints.NodeName);
}
