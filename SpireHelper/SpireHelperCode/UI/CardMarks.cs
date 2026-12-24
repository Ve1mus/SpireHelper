using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.UI;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using SpireHelper.SpireHelperCode.Game;

namespace SpireHelper.SpireHelperCode.UI;

/// <summary>
/// Icons on the top edge of a card: purple tabs for debuffs it puts on enemies, a red tab for what it does to you at the
/// end of the turn. They stand above the frame, so the title and the cost stay readable. The marks are a child
/// of the card's body, so they scale and move with it everywhere the game draws a card. In the hand the red tab pulses.
/// </summary>
[HarmonyPatch(typeof(NCard), nameof(NCard.UpdateVisuals))]
public static class CardMarksPatch
{
    public static void Postfix(NCard __instance) => CardMarks.Refresh(__instance);
}

/// <summary>Curses and statuses that will hurt you glow red in the hand, with the game's own card highlight.</summary>
[HarmonyPatch(typeof(NHandCardHolder), "ShouldGlowRed", MethodType.Getter)]
public static class HarmGlowPatch
{
    public static void Postfix(NHandCardHolder __instance, ref bool __result)
    {
        if (__result || !SpireHelperConfig.ShowCurseWarnings) return;
        var card = __instance.CardNode?.Model;
        __result = card is { HasTurnEndInHandEffect: true } && card.Owner?.PlayerCombatState?.Phase == PlayerTurnPhase.Play;
    }
}

public partial class CardMarks : HBoxContainer
{
    private const string NodeName = "SpireHelperMarks";
    private const int MaxDebuffs = 3;
    private const float IconSize = 40;
    // Card-local coordinates: the centre is (0, 0), the frame spans ±150 x ±211. The tabs overlap the frame a little.
    private const float BottomEdge = -203;

    private string _signature = "";
    private Control? _harm;
    private bool _pulse;

    public static void Refresh(NCard card)
    {
        try
        {
            var marks = card.Body.GetNodeOrNull<CardMarks>(NodeName);
            var model = card.Visibility == ModelVisibility.Visible ? card.Model : null;
            var debuffs = model != null && SpireHelperConfig.ShowCardDebuffs
                ? CardHints.EnemyDebuffs(model).Take(MaxDebuffs).ToList() : new List<PowerModel>();
            var harm = model != null && SpireHelperConfig.ShowCurseWarnings ? CardHints.HarmOf(model) : null;
            if (debuffs.Count == 0 && harm == null)
            {
                if (marks != null) marks.Visible = false;
                return;
            }
            if (marks == null)
            {
                marks = new CardMarks { Name = NodeName, MouseFilter = MouseFilterEnum.Ignore };
                marks.AddThemeConstantOverride("separation", 3);
                card.Body.AddChild(marks);
            }
            marks.Visible = true;
            marks._pulse = card.DisplayingPile == PileType.Hand;
            marks.Fill(debuffs, harm);
        }
        catch (Exception e)
        {
            MainFile.Log($"card marks: {e.Message}");
        }
    }

    private void Fill(List<PowerModel> debuffs, TurnEndHarm? harm)
    {
        // Cards are pooled and refreshed often; rebuild only when the content changes.
        string signature = string.Join(",", debuffs.Select(d => d.Id.Entry)) + "|" + harm;
        if (signature == _signature) return;
        _signature = signature;
        foreach (var child in GetChildren()) { RemoveChild(child); child.QueueFree(); }
        _harm = null;
        if (harm != null) AddChild(_harm = HarmTab(harm));
        foreach (var debuff in debuffs) AddChild(Tab(new Color("#2B1638"), new Color("#C07BEB"), UiStyle.Icon(debuff.Icon, IconSize)));
        ResetSize();
        Position = new Vector2(-Size.X / 2, BottomEdge - Size.Y);
    }

    public override void _Process(double delta)
    {
        if (_harm == null || !Visible) return;
        float wave = _pulse ? UiStyle.Wave(1.1) : 0;
        _harm.PivotOffset = _harm.Size / 2;
        _harm.Scale = Vector2.One * (1 + 0.1f * wave);
        _harm.Modulate = new Color(1 + 0.35f * wave, 1 + 0.35f * wave, 1 + 0.35f * wave);
    }

    /// <summary>The marks shown on a card, or null: badges above hand cards have to clear them.</summary>
    public static CardMarks? On(NCard? card) => card?.Body.GetNodeOrNull<CardMarks>(NodeName) is { Visible: true } marks ? marks : null;

    /// <summary>Red tab: heart and HP loss, the debuff's icon and stacks, or coins.</summary>
    private static PanelContainer HarmTab(TurnEndHarm harm)
    {
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 2);
        if (harm.Debuff != null) Add(harm.Debuff.Icon, harm.DebuffAmount.ToString());
        else if (harm.Gold > 0) Add(UiStyle.GameIcon("top_bar/top_bar_gold"), $"−{harm.Gold}");
        else Add(UiStyle.GameIcon("top_bar/top_bar_heart"), $"−{harm.Damage}");
        return Tab(new Color("#5A0F0F"), new Color("#FF6A5A"), row);

        void Add(Texture2D texture, string text)
        {
            row.AddChild(UiStyle.Icon(texture, IconSize));
            var label = UiStyle.MakeLabel(26, UiStyle.Cream).WithText(text);
            label.AddThemeConstantOverride("outline_size", 6);
            label.VerticalAlignment = VerticalAlignment.Center;
            row.AddChild(label);
        }
    }

    private static PanelContainer Tab(Color fill, Color rim, Control content)
    {
        var tab = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
        tab.AddThemeStyleboxOverride("panel", UiStyle.Box(fill, rim, 2, 9, 4, 2));
        tab.AddChild(content);
        return tab;
    }
}
