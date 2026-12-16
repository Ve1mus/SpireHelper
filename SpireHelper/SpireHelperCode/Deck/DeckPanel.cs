using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using SpireHelper.SpireHelperCode.Logic;
using SpireHelper.SpireHelperCode.UI;

namespace SpireHelper.SpireHelperCode.Deck;

/// <summary>
/// Deck breakdown shown in the middle of the screen while <see cref="HoldKey"/> is held during a run (combat, map, rewards, shop).
/// Tab is the game's own "view map" key, so the panel uses C (physical key: works with any keyboard layout).
/// Lives in a CanvasLayer on the scene root, so one instance covers every screen.
/// </summary>
public partial class DeckPanel : CanvasLayer
{
    public const Key HoldKey = Key.C;
    private const float BarMaxHeight = 90;

    private readonly Control _root = new() { MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };

    public DeckPanel()
    {
        Layer = 100;
        _root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_root);
    }

    /// <summary>Called once from MainFile.Initialize; deferred because the scene root may still be busy.</summary>
    public static void Install() => Callable.From(() => ((SceneTree)Engine.GetMainLoop()).Root.AddChild(new DeckPanel())).CallDeferred();

    public override void _Process(double delta)
    {
        bool want = SpireHelperConfig.ShowDeckBreakdown && Input.IsPhysicalKeyPressed(HoldKey) && !Typing();
        if (!want)
        {
            if (_root.Visible) _root.Visible = false;
            return;
        }
        if (_root.Visible) return;
        var cards = MyDeck();
        if (cards == null) return;
        Rebuild(DeckBreakdown.Summarize(cards));
        _root.Visible = true;
    }

    private bool Typing() => GetViewport()?.GuiGetFocusOwner() is LineEdit or TextEdit;

    private static List<DeckCard>? MyDeck()
    {
        try
        {
            var me = LocalContext.GetMe((IPlayerCollection?)RunManager.Instance.DebugOnlyGetState());
            return me?.Deck.Cards.Select(ToDeckCard).ToList();
        }
        catch (Exception e)
        {
            MainFile.Log($"deck breakdown: no local player ({e.Message})");
            return null;
        }
    }

    // Base cost incl. upgrades but without combat modifiers: the deck, not the hand.
    private static DeckCard ToDeckCard(CardModel c)
    {
        var kind = c.Type switch
        {
            CardType.Attack => CardKind.Attack,
            CardType.Skill => CardKind.Skill,
            CardType.Power => CardKind.Power,
            _ => CardKind.Other,
        };
        int cost = c.EnergyCost.CostsX ? DeckBreakdown.CostX : c.EnergyCost.GetWithModifiers(CostModifiers.None);
        if (cost < 0 || c.Keywords.Contains(CardKeyword.Unplayable)) cost = DeckBreakdown.Unplayable;
        return new DeckCard(kind, cost);
    }

    private void Rebuild(DeckSummary s)
    {
        foreach (var child in _root.GetChildren())
        {
            _root.RemoveChild(child);
            child.QueueFree();
        }

        var center = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        center.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        var panel = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        panel.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color("#0E0A06", 0.8f),
            BorderColor = new Color("#5A4526"),
            BorderWidthLeft = 1, BorderWidthRight = 1, BorderWidthTop = 1, BorderWidthBottom = 1,
            CornerRadiusTopLeft = 4, CornerRadiusTopRight = 4, CornerRadiusBottomLeft = 4, CornerRadiusBottomRight = 4,
            ContentMarginLeft = 20, ContentMarginRight = 20, ContentMarginTop = 16, ContentMarginBottom = 16,
        });
        var box = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        box.AddThemeConstantOverride("separation", 10);

        box.AddChild(Text(Loc.F("SPIREHELPER.ui.deck_total", ("n", s.Total)), 26, UiStyle.Gold, HorizontalAlignment.Center));
        box.AddChild(Text(Loc.F("SPIREHELPER.ui.deck_types", ("attacks", s.Attacks), ("skills", s.Skills), ("powers", s.Powers), ("other", s.Other)), 22, UiStyle.Cream, HorizontalAlignment.Center));

        var bars = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
        bars.AddThemeConstantOverride("separation", 18);
        int max = Math.Max(1, s.CostBuckets.Max());
        for (int i = 0; i < s.CostBuckets.Count; i++)
        {
            var column = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.End };
            column.CustomMinimumSize = new Vector2(44, BarMaxHeight + 60);
            column.AddThemeConstantOverride("separation", 4);
            column.AddChild(Text(s.CostBuckets[i].ToString(), 22, UiStyle.Cream, HorizontalAlignment.Center));
            column.AddChild(new ColorRect
            {
                Color = UiStyle.Cost,
                CustomMinimumSize = new Vector2(0, s.CostBuckets[i] == 0 ? 2 : Math.Max(4, BarMaxHeight * s.CostBuckets[i] / max)),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            });
            column.AddChild(Text(DeckSummary.BucketNames[i], 22, UiStyle.Cost, HorizontalAlignment.Center));
            bars.AddChild(column);
        }
        box.AddChild(bars);

        panel.AddChild(box);
        center.AddChild(panel);
        _root.AddChild(center);
    }

    private static Label Text(string text, int size, Color color, HorizontalAlignment align)
    {
        var label = UiStyle.MakeLabel(size, color);
        label.Text = text;
        label.HorizontalAlignment = align;
        return label;
    }
}
