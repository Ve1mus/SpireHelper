using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Screens.CardSelection;
using SpireHelper.SpireHelperCode.UI;

namespace SpireHelper.SpireHelperCode.Rewards;

/// <summary>
/// The build hint on top of each card in a "pick cards for your deck" grid: the Blitz starting pick, Sealed Deck, Sea
/// Glass and event card choices. These are NSimpleCardSelectScreen built from card creation results; the same screen
/// built from the player's own cards gets no hints. The grid recycles its holders while scrolling, so the hint is
/// redone every time a holder gets a card.
/// </summary>
[HarmonyPatch]
public static class PickScreenHints
{
    [HarmonyPatch(typeof(NCardGrid), "InitGrid", new Type[0])]
    [HarmonyPostfix]
    public static void AfterInit(NCardGrid __instance) => Apply(__instance, __instance.CurrentlyDisplayedCardHolders);

    [HarmonyPatch(typeof(NCardGrid), "AssignCardsToRow")]
    [HarmonyPostfix]
    public static void AfterAssign(NCardGrid __instance, List<NGridCardHolder> row) => Apply(__instance, row);

    private static void Apply(NCardGrid grid, IEnumerable<NGridCardHolder> holders)
    {
        try
        {
            if (!SpireHelperConfig.ShowPickHints || !IsPickScreen(grid)) return;
            var archetypes = ArchetypeStore.ForMe();
            if (archetypes == null) return;
            foreach (var holder in holders)
            {
                ArchetypeStore.RemoveHint(holder, CardRewardHints.NodeName);
                var card = holder.CardModel;
                if (card == null) continue;
                var rec = archetypes.Recommend(card.Id.Entry);
                var badge = ArchetypeStore.AddCardBadge(holder, CardRewardHints.NodeName, rec == null ? null : rec with { Text = rec.Short });
                if (badge == null) continue;
                badge.ZIndex = 0; // cards scroll under the top bar, and the badge has to go with them
                // The holder origin is at the card centre. The badge sits in the gap above the card, clear
                // of the cost gem, and above the debuff icons if there are any.
                float edge = CardMarks.On(holder.CardNode)?.Position.Y ?? -NCard.defaultSize.Y / 2 - 12;
                void PlaceBadge() => badge.Position = new Vector2(-badge.Size.X / 2, edge - badge.Size.Y);
                badge.Resized += PlaceBadge;
                PlaceBadge();
            }
        }
        catch (Exception e)
        {
            MainFile.Log($"pick screen hints: {e.Message}");
        }
    }

    private static bool IsPickScreen(Node node)
    {
        for (var parent = node.GetParent(); parent != null; parent = parent.GetParent())
            if (parent is NSimpleCardSelectScreen screen)
                return Traverse.Create(screen).Field("_cardResults").GetValue() != null;
        return false;
    }
}
