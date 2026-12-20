using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Screens.CardSelection;

namespace SpireHelper.SpireHelperCode.Rewards;

/// <summary>
/// The build hint and the number of copies already in the deck under each offered card on the card reward screen. RefreshOptions runs from _Ready and on re-rolls,
/// and takes an NGridCardHolder per card from the game's node pool. Pooled holders are reused by other screens
/// (deck view, card grids), so the badge is removed when a holder goes back to the pool.
/// </summary>
[HarmonyPatch(typeof(NCardRewardSelectionScreen), nameof(NCardRewardSelectionScreen.RefreshOptions))]
public static class CardRewardHints
{
    internal const string NodeName = "SpireHelperCardHint";

    public static void Postfix(NCardRewardSelectionScreen __instance)
    {
        var archetypes = ArchetypeStore.ForMe();
        if (archetypes == null) return;
        var row = __instance.GetNodeOrNull("UI/CardRow");
        if (row == null) return;
        foreach (var holder in row.GetChildren().OfType<NGridCardHolder>().Where(h => !h.IsQueuedForDeletion()))
        {
            ArchetypeStore.RemoveHint(holder, NodeName);
            var card = holder.CardModel;
            if (card == null) continue;
            var rec = archetypes.Recommend(card.Id.Entry);
            int copies = archetypes.InDeck(card.Id.Entry);
            var detail = copies > 0 ? Loc.F("SPIREHELPER.ui.in_deck", ("n", copies)) : null;
            var badge = ArchetypeStore.AddCardBadge(holder, NodeName, rec, detail);
            if (badge == null) continue;
            // The holder origin is at the card centre. Keep the top of the badge below the card.
            void PlaceBadge() => badge.Position = new Vector2(-badge.Size.X / 2, NCard.defaultSize.Y / 2 + 10);
            badge.Resized += PlaceBadge;
            PlaceBadge();
        }
    }
}

[HarmonyPatch(typeof(NGridCardHolder), nameof(NGridCardHolder.OnFreedToPool))]
public static class CardHintPoolPatch
{
    public static void Postfix(NGridCardHolder __instance) => ArchetypeStore.RemoveHint(__instance, CardRewardHints.NodeName);
}
