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
/// "★ усиливает Яд" next to a relic you are offered. All offering screens (relic reward, chest, shop, boss relic choice)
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
        var relic = OfferedRelic(owner);
        if (relic == null) return;
        var label = ArchetypeStore.MakeLabel(ArchetypeStore.ForMe()?.RecommendRelic(relic.Id.Entry), 22);
        if (label == null) return;
        label.Name = NodeName;
        // Reward rows stack vertically: put the hint to the right (the tip opens to the left). Relic icons: above.
        label.Position = owner is NRewardButton
            ? new Vector2(owner.Size.X + 12, (owner.Size.Y - label.Size.Y) / 2)
            : new Vector2((owner.Size.X - label.Size.X) / 2, -label.Size.Y - 8);
        owner.AddChild(label);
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

/// <summary>
/// Build hint under the price of every card for sale, shown all the time (not only on hover). UpdateVisual runs when
/// the slot is filled and on every entry change (gold, sale, purchase), so the hint follows the deck.
/// </summary>
[HarmonyPatch(typeof(NMerchantCard), "UpdateVisual")]
public static class ShopCardHint
{
    private const string NodeName = "SpireHelperShopCardHint";

    public static void Postfix(NMerchantCard __instance)
    {
        ArchetypeStore.RemoveLabel(__instance, NodeName);
        if (__instance.Entry is not MerchantCardEntry { CreationResult.Card: var card }) return;
        var label = ArchetypeStore.MakeLabel(ArchetypeStore.ForMe()?.Recommend(card.Id.Entry), 26);
        if (label == null) return;
        label.Name = NodeName;
        label.AddThemeConstantOverride("outline_size", 8);
        label.HorizontalAlignment = HorizontalAlignment.Center;
        __instance.AddChild(label);
        // The price label is laid out after the slot is filled: place the hint next frame, in the slot's own
        // coordinates so the shop's slide-in animation carries it along.
        Callable.From(() => Place(__instance, label)).CallDeferred();
    }

    private static void Place(Control slot, Label label)
    {
        if (!GodotObject.IsInstanceValid(label) || slot.GetNodeOrNull<Control>("%CostLabel") is not { } cost) return;
        var r = cost.GetGlobalRect();
        var below = slot.GetGlobalTransform().AffineInverse() * new Vector2(r.GetCenter().X, r.End.Y + 2);
        label.Position = new Vector2(below.X - label.Size.X / 2, below.Y);
    }
}
