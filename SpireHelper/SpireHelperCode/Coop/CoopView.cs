using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Platform;
using MegaCrit.Sts2.Core.Runs;
using SpireHelper.SpireHelperCode.Game;
using SpireHelper.SpireHelperCode.Logic;
using SpireHelper.SpireHelperCode.UI;

namespace SpireHelper.SpireHelperCode.Coop;

/// <summary>
/// Co-op extras inside the combat overlay: key-card tags above every teammate and the teammate's hand panel on hover.
/// Teammates = every player in the combat except the local one, so solo play has nothing to draw.
/// Hover is read from NCreature.IsFocused (set by the game on mouse/controller focus of the creature's hitbox).
/// </summary>
public partial class CoopView : Control
{
    private const double RefreshSeconds = 0.25;
    private const int TagFont = 18;
    private const float TagIconSize = 48;
    private const int HandFont = 17;
    private const float TagGap = 36; // above the hitbox top, clear of the (local-only) HP label height
    private const float PanelGap = 12;

    private readonly Dictionary<Player, PanelContainer> _tags = new();
    private readonly Dictionary<Player, string> _tagSignatures = new();
    private readonly PanelContainer _panel = new() { Visible = false, MouseFilter = MouseFilterEnum.Ignore };
    private readonly VBoxContainer _panelBox = new() { MouseFilter = MouseFilterEnum.Ignore };
    private Player? _shown;
    private string _panelSignature = "";
    private double _sinceRefresh = RefreshSeconds;

    public CoopView()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        _panel.CustomMinimumSize = new Vector2(210, 0);
        _panel.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color("#0E0A06", 0.8f),
            BorderColor = new Color("#5A4526"),
            BorderWidthLeft = 1, BorderWidthRight = 1, BorderWidthTop = 1, BorderWidthBottom = 1,
            CornerRadiusTopLeft = 4, CornerRadiusTopRight = 4, CornerRadiusBottomLeft = 4, CornerRadiusBottomRight = 4,
            ContentMarginLeft = 8, ContentMarginRight = 8, ContentMarginTop = 8, ContentMarginBottom = 8,
        });
        _panelBox.AddThemeConstantOverride("separation", 2);
        _panel.AddChild(_panelBox);
        _panel.ZIndex = 50;
        AddChild(_panel);
    }

    public void Update(double delta, CombatState state, bool showTags, bool showHand)
    {
        var teammates = state.Players
            .Where(p => !LocalContext.IsMe(p) && p.Creature.IsAlive && p.PlayerCombatState != null).ToList();
        var room = NCombatRoom.Instance;

        var hovered = showHand && room != null
            ? teammates.FirstOrDefault(p => Node(room, p) is { IsFocused: true })
            : null;
        _sinceRefresh += delta;
        bool refresh = _sinceRefresh >= RefreshSeconds || hovered != _shown;
        if (refresh) _sinceRefresh = 0;

        // Tags
        foreach (var gone in _tags.Keys.Where(p => !showTags || !teammates.Contains(p)).ToList())
        {
            _tags[gone].QueueFree();
            _tags.Remove(gone);
            _tagSignatures.Remove(gone);
        }
        if (showTags && room != null)
            foreach (var p in teammates)
            {
                if (refresh) RefreshTags(p);
                if (_tags.TryGetValue(p, out var row)) PlaceTags(row, Node(room, p));
            }

        // Hover panel
        _shown = hovered;
        var node = hovered == null || room == null ? null : Node(room, hovered);
        _panel.Visible = node != null;
        if (node == null) { _panelSignature = ""; return; }
        if (refresh) RefreshPanel(hovered!);
        PlacePanel(node);
    }

    private static NCreature? Node(NCombatRoom room, Player p)
    {
        var node = room.GetCreatureNode(p.Creature);
        return node != null && IsInstanceValid(node) ? node : null;
    }

    private static List<CardModelInfo> Hand(Player p) =>
        PileType.Hand.GetPile(p).Cards
            .Select(c => new CardModelInfo(c.Title, CombatReader.CostOf(c), c.EnergyCost.CostsX, CardEffects.Of(c))).ToList();

    private record CardModelInfo(string Title, int Cost, bool IsX, CardEffect Effects);

    private void RefreshTags(Player p)
    {
        var tags = TeammateTags.Build(Hand(p).Select(c => new TagCard(c.Effects, c.Cost)), p.PlayerCombatState!.Energy, Loc.Tr);
        string signature = string.Join("|", tags.Select(t => t.Text + (t.Muted ? "~" : "")));
        if (_tagSignatures.GetValueOrDefault(p) == signature && _tags.ContainsKey(p)) return;
        _tagSignatures[p] = signature;
        if (!_tags.TryGetValue(p, out var bubble))
        {
            // A thought cloud: a rounded slate panel (the game's tooltip colours) with two trailing dots toward the head.
            bubble = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
            bubble.AddThemeStyleboxOverride("panel", CloudStyle(40, 18, 10));
            var icons = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            icons.AddThemeConstantOverride("separation", 10);
            bubble.AddChild(icons);
            // The container sizes its children, so the dots live in a free-layout overlay that spans the content area.
            var trail = new Control { MouseFilter = MouseFilterEnum.Ignore };
            foreach (var (size, offset) in new[] { (16f, new Vector2(-6, 14)), (9f, new Vector2(-16, 34)) })
            {
                var dot = new Panel { MouseFilter = MouseFilterEnum.Ignore, Size = new Vector2(size, size), Position = offset };
                dot.AddThemeStyleboxOverride("panel", CloudStyle(size / 2, 0, 0));
                trail.AddChild(dot);
            }
            bubble.AddChild(trail);
            _tags[p] = bubble;
            AddChild(bubble);
        }
        var row = (HBoxContainer)bubble.GetChild(0);
        foreach (var child in row.GetChildren()) { row.RemoveChild(child); child.QueueFree(); }
        foreach (var tag in tags)
        {
            var power = PowerOf(tag.Effect);
            var icon = new TextureRect
            {
                Texture = power.Icon,
                CustomMinimumSize = new Vector2(TagIconSize, TagIconSize),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                MouseFilter = MouseFilterEnum.Stop,
                Modulate = new Color(1, 1, 1, tag.Muted ? 0.4f : 1),
            };
            // The game's own power tip (icon, name, description), like hovering the power on a creature.
            icon.MouseEntered += () => NHoverTipSet.CreateAndShow(icon, power.HoverTips)?.SetAlignmentBelow(icon.GlobalPosition + new Vector2(0, icon.Size.Y + 8));
            icon.MouseExited += () => NHoverTipSet.Remove(icon);
            icon.TreeExiting += () => NHoverTipSet.Remove(icon);
            row.AddChild(icon);
        }
        bubble.ResetSize();
    }

    private static PowerModel PowerOf(CardEffect effect) =>
        effect == CardEffect.Weak ? ModelDb.Power<WeakPower>() : ModelDb.Power<VulnerablePower>();

    private static StyleBoxFlat CloudStyle(float radius, int marginX, int marginY) => new()
    {
        BgColor = new Color("#17222C", 0.92f),
        BorderColor = new Color("#8FA7B8"),
        BorderWidthTop = 2, BorderWidthBottom = 2, BorderWidthLeft = 2, BorderWidthRight = 2,
        CornerRadiusTopLeft = (int)radius, CornerRadiusTopRight = (int)radius,
        CornerRadiusBottomLeft = (int)radius, CornerRadiusBottomRight = (int)radius,
        ContentMarginLeft = marginX, ContentMarginRight = marginX, ContentMarginTop = marginY, ContentMarginBottom = marginY,
        ShadowSize = 3, ShadowColor = new Color(0, 0, 0, 0.5f),
    };

    private void PlaceTags(PanelContainer row, NCreature? node)
    {
        row.Visible = node != null && ((HBoxContainer)row.GetChild(0)).GetChildCount() > 0 && node.IsVisibleInTree();
        if (node == null) return;
        row.Position = node.GetTopOfHitbox() - GlobalPosition - new Vector2(row.Size.X / 2, row.Size.Y + TagGap);
    }

    private void RefreshPanel(Player p)
    {
        var hand = Hand(p);
        int energy = p.PlayerCombatState!.Energy;
        int gold = p.Gold;
        string name = PlayerName(p);
        string signature = $"{Loc.Language}|{p.NetId}|{name}|{energy}|{gold}|{string.Join(";", hand.Select(c => $"{c.Title}/{c.Cost}"))}";
        if (signature == _panelSignature) return;
        _panelSignature = signature;
        foreach (var child in _panelBox.GetChildren()) { _panelBox.RemoveChild(child); child.QueueFree(); }

        var header = UiStyle.MakeLabel(TagFont, UiStyle.Gold);
        header.Text = Loc.F("SPIREHELPER.ui.coop_header", ("name", name), ("n", energy), ("gold", gold));
        _panelBox.AddChild(header);
        if (hand.Count == 0)
        {
            var empty = UiStyle.MakeLabel(HandFont, UiStyle.Muted);
            empty.Text = Loc.Get("SPIREHELPER.ui.coop_hand_empty");
            _panelBox.AddChild(empty);
        }
        foreach (var card in hand)
        {
            var color = card.Cost > energy ? UiStyle.Muted : UiStyle.Cream;
            var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            row.AddThemeConstantOverride("separation", 8);
            var cost = UiStyle.MakeLabel(HandFont, UiStyle.Cost);
            cost.Text = card.IsX ? "X" : card.Cost < 0 ? "–" : card.Cost.ToString();
            cost.CustomMinimumSize = new Vector2(16, 0);
            cost.HorizontalAlignment = HorizontalAlignment.Center;
            var title = UiStyle.MakeLabel(HandFont, color);
            title.Text = card.Title;
            title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            title.ClipText = true;
            row.AddChild(cost);
            row.AddChild(title);
            _panelBox.AddChild(row);
        }
        _panel.ResetSize();
    }

    /// <summary>Right of the creature, vertically aligned to its top; flips to the left if it would leave the screen.</summary>
    private void PlacePanel(NCreature node)
    {
        var hitbox = node.Hitbox.GetGlobalRect();
        float x = hitbox.End.X + PanelGap;
        float screenWidth = GetViewportRect().Size.X;
        if (x + _panel.Size.X > screenWidth) x = hitbox.Position.X - PanelGap - _panel.Size.X;
        float y = Mathf.Clamp(hitbox.Position.Y, 0, Math.Max(0, GetViewportRect().Size.Y - _panel.Size.Y));
        _panel.Position = new Vector2(x, y) - GlobalPosition;
    }

    private static string PlayerName(Player p)
    {
        try { return PlatformUtil.GetPlayerNameRaw(RunManager.Instance.NetService.Platform, p.NetId); }
        catch { return p.Character.Id.Entry; }
    }
}
