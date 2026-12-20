using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Events;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Relics;
using MegaCrit.Sts2.Core.Nodes.Rewards;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
using MegaCrit.Sts2.Core.Nodes.Screens.TreasureRoomRelic;
using MegaCrit.Sts2.Core.Rewards;
using SpireHelper.SpireHelperCode.UI;

namespace SpireHelper.SpireHelperCode.Rewards;

/// <summary>
/// "★ усиливает Яд" next to a relic you are offered, and the build hint above a card for sale. All offering screens (relic reward, chest, shop, boss relic choice)
/// show the relic's hover tip through NHoverTipSet.CreateAndShow / Remove with the holder as owner, so one pair of
/// patches covers them and the hint lives exactly as long as the tip.
/// </summary>
[HarmonyPatch(typeof(NHoverTipSet), nameof(NHoverTipSet.CreateAndShow), typeof(Control), typeof(IEnumerable<IHoverTip>), typeof(HoverTipAlignment))]
public static class RelicHintShowPatch
{
    public static void Postfix(Control owner) => RelicHint.Show(owner);
}

[HarmonyPatch(typeof(NHoverTipSet), nameof(NHoverTipSet.Remove))]
public static class RelicHintHidePatch
{
    public static void Postfix(Control owner) => RelicHint.Hide(owner);
}

public static class RelicHint
{
    private const string NodeName = "SpireHelperRelicHint";

    public static void Show(Control owner)
    {
        Hide(owner);
        // Shop cards show their tip through the same call, so they get the card hint here.
        var shopCard = (owner as NMerchantCard)?.Entry is MerchantCardEntry { CreationResult.Card: var card } ? card : null;
        var relic = shopCard == null ? OfferedRelic(owner) : null;
        if (shopCard == null && relic == null) return;
        var archetypes = ArchetypeStore.ForMe();
        var label = ArchetypeStore.MakeLabel(shopCard != null ? archetypes?.Recommend(shopCard.Id.Entry) : archetypes?.RecommendRelic(relic!.Id.Entry), 22);
        if (label == null) return;
        label.Name = NodeName;
        // Reward rows stack vertically: put the hint to the right (the tip opens to the left). Relic icons: above.
        label.Position = owner is NRewardButton
            ? new Vector2(owner.Size.X + 12, (owner.Size.Y - label.Size.Y) / 2)
            : new Vector2((owner.Size.X - label.Size.X) / 2, -label.Size.Y - 8);
        owner.AddChild(label);
        // Shop cards: under the price, where nothing else is drawn.
        if (shopCard != null && owner.GetNodeOrNull<Control>("%CostLabel") is { } cost)
        {
            var r = cost.GetGlobalRect();
            label.GlobalPosition = new Vector2(r.GetCenter().X - label.Size.X / 2, r.End.Y + 2);
        }
    }

    public static void Hide(Control owner) => ArchetypeStore.RemoveLabel(owner, NodeName);

    private static RelicModel? OfferedRelic(Control owner) => owner switch
    {
        NRewardButton { Reward: RelicReward reward } => reward.Relic,
        NMerchantRelic shopRelic => (shopRelic.Entry as MerchantRelicEntry)?.Model,
        NTreasureRoomRelicHolder chest => chest.Relic?.Model,
        NRelicBasicHolder holder when IsUnder<NChooseARelicSelection>(holder) => holder.Relic?.Model,
        _ => null,
    };

    private static bool IsUnder<T>(Node node)
    {
        for (var p = node.GetParent(); p != null; p = p.GetParent()) if (p is T) return true;
        return false;
    }
}

/// <summary>
/// Event options that grant a relic (the Ancients' three choices, and other events built with EventOption.FromRelic):
/// the hint goes on the option's title line, so it never covers the description. _Ready is the only place the game
/// sets that text.
/// </summary>
[HarmonyPatch(typeof(NEventOptionButton), nameof(NEventOptionButton._Ready))]
public static class EventRelicHintPatch
{
    public static void Postfix(NEventOptionButton __instance)
    {
        var relic = __instance.Option?.Relic;
        if (relic == null) return;
        var rec = ArchetypeStore.ForMe()?.RecommendRelic(relic.Id.Entry);
        var text = __instance.GetNodeOrNull<RichTextLabel>("%Text");
        if (rec == null || text == null) return;
        var hint = $"   [color=#{UiStyle.Gold.ToHtml(false)}]{rec.Text}[/color]";
        var lineEnd = text.Text.IndexOf('\n');
        text.Text = lineEnd < 0 ? text.Text + hint : text.Text.Insert(lineEnd, hint);
    }
}
