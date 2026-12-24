using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Platform;
using MegaCrit.Sts2.Core.Runs;
using SpireHelper.SpireHelperCode.Game;
using SpireHelper.SpireHelperCode.Logic;
using SpireHelper.SpireHelperCode.UI;

namespace SpireHelper.SpireHelperCode.Coop;

/// <summary>
/// Co-op extras inside the combat overlay: a cloud with the effects held in hand above every teammate and the teammate's hand panel on hover.
/// Teammates = every player in the combat except the local one, so solo play has nothing to draw.
/// Hover is read from NCreature.IsFocused (set by the game on mouse/controller focus of the creature's hitbox).
/// </summary>
public partial class CoopView : Control
{
    private const double RefreshSeconds = 0.25;
    private const int TagFont = 18;
    private const float TagIconSize = 48;
    private const int TagColumns = 4;
    private const int MaxTags = 2 * TagColumns;
    private const int AmountFont = 24;
    private const int HandFont = 17;
    private const float TagGap = 36; // above the hitbox top, clear of the (local-only) HP label height
    private const float ForecastGap = 10;
    private const float PanelGap = 12;
    private const float Bob = 5;
    private const float CloudGap = 8;
    private const float ScreenMargin = 8;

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

    /// <param name="forecasts">HP forecasts of teammates; this view only places them, together with the clouds.</param>
    public void Update(double delta, CombatState state, bool showTags, bool showHand, IReadOnlyDictionary<Player, HpPreviewLabel> forecasts)
    {
        var teammates = TeammateEffects.Teammates(state);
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
        {
            if (refresh) foreach (var p in teammates) RefreshTags(p);
        }
        if (room != null) PlaceTags(room, forecasts);

        // Hover panel
        _shown = hovered;
        var node = hovered == null || room == null ? null : Node(room, hovered);
        _panel.Visible = node != null;
        if (node == null) { _panelSignature = ""; return; }
        if (refresh) RefreshPanel(hovered!);
        PlacePanel(node, state.Players.Select(p => Node(room!, p)).OfType<NCreature>());
    }

    private static NCreature? Node(NCombatRoom room, Player p)
    {
        var node = room.GetCreatureNode(p.Creature);
        return node != null && IsInstanceValid(node) ? node : null;
    }

    private static List<CardModelInfo> Hand(Player p) =>
        PileType.Hand.GetPile(p).Cards
            .Select(c => new CardModelInfo(c.Title, CombatReader.CostOf(c), c.EnergyCost.CostsX)).ToList();

    private record CardModelInfo(string Title, int Cost, bool IsX);

    private void RefreshTags(Player p)
    {
        var tags = TeammateEffects.Held(p).Take(MaxTags).ToList();
        string signature = string.Join("|", tags.Select(t => t.Effect.Id + t.Effect.Amount + (t.Muted ? "~" : "")));
        if (_tagSignatures.GetValueOrDefault(p) == signature && _tags.ContainsKey(p)) return;
        string previous = _tagSignatures.GetValueOrDefault(p) ?? "";
        _tagSignatures[p] = signature;
        if (!_tags.TryGetValue(p, out var bubble))
        {
            // A thought cloud: a rounded slate panel (the game's tooltip colours) with two trailing dots toward the head.
            bubble = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
            bubble.AddThemeStyleboxOverride("panel", UiStyle.Cloud(40, 18, 10, p.Character.NameColor));
            var icons = new GridContainer { MouseFilter = MouseFilterEnum.Ignore };
            icons.AddThemeConstantOverride("h_separation", 10);
            icons.AddThemeConstantOverride("v_separation", 6);
            bubble.AddChild(icons);
            // The container sizes its children, so the dots live in a free-layout overlay that spans the content area; they hang off its bottom.
            var trail = new Control { MouseFilter = MouseFilterEnum.Ignore };
            foreach (var (size, offset) in new[] { (16f, new Vector2(14, 6)), (9f, new Vector2(30, 24)) })
            {
                var dot = new Panel { MouseFilter = MouseFilterEnum.Ignore, AnchorTop = 1, AnchorBottom = 1, OffsetLeft = offset.X, OffsetTop = offset.Y, OffsetRight = offset.X + size, OffsetBottom = offset.Y + size };
                dot.AddThemeStyleboxOverride("panel", UiStyle.Cloud(size / 2, 0, 0, p.Character.NameColor));
                trail.AddChild(dot);
            }
            bubble.AddChild(trail);
            _tags[p] = bubble;
            AddChild(bubble);
        }
        var row = (GridContainer)bubble.GetChild(0);
        row.Columns = Math.Clamp(tags.Count, 1, TagColumns);
        foreach (var child in row.GetChildren()) { row.RemoveChild(child); child.QueueFree(); }
        bool wasEmpty = previous == "";
        foreach (var (effect, muted) in tags)
        {
            var icon = new TextureRect
            {
                Texture = effect.Icon,
                CustomMinimumSize = new Vector2(TagIconSize, TagIconSize),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                MouseFilter = MouseFilterEnum.Stop,
                Modulate = new Color(1, 1, 1, muted ? 0.4f : 1),
            };
            if (effect.Amount > 0) icon.AddChild(AmountLabel(effect));
            // The game's own tip: the power, like hovering it on a creature, or the card when no power stands behind the effect.
            icon.MouseEntered += () => NHoverTipSet.CreateAndShow(icon, effect.Tips)?.SetAlignmentBelow(icon.GlobalPosition + new Vector2(0, icon.Size.Y + 8));
            icon.MouseExited += () => NHoverTipSet.Remove(icon);
            icon.TreeExiting += () => NHoverTipSet.Remove(icon);
            row.AddChild(icon);
        }
        bubble.ResetSize();
        if (wasEmpty && tags.Count > 0) UiStyle.PopIn(bubble, 0.45);
    }

    /// <summary>Stacks in the icon's corner, like on a creature's powers: red for what enemies get, green for what allies get.</summary>
    private static Label AmountLabel(TeamEffect effect)
    {
        var label = UiStyle.MakeLabel(AmountFont, effect.Side == EffectSide.Enemy ? UiStyle.Red.Lightened(0.35f) : effect.Side == EffectSide.Ally ? UiStyle.Green : UiStyle.Cream);
        label.Text = effect.IsLoss ? $"−{effect.Amount}" : effect.Amount.ToString();
        label.AddThemeConstantOverride("outline_size", 8);
        label.HorizontalAlignment = HorizontalAlignment.Right;
        label.VerticalAlignment = VerticalAlignment.Bottom;
        label.SetAnchorsPreset(LayoutPreset.FullRect);
        label.OffsetRight = 5;
        label.OffsetBottom = 6;
        return label;
    }

    /// <summary>
    /// Clouds float above the heads, with the HP forecast (when there is one) between the head and the cloud.
    /// In a full party the ones on the left would hide under the player list, so both step aside together.
    /// </summary>
    private void PlaceTags(NCombatRoom room, IReadOnlyDictionary<Player, HpPreviewLabel> forecasts)
    {
        var shown = new List<(PanelContainer? Cloud, HpPreviewLabel? Forecast, Vector2 Head)>();
        foreach (var player in _tags.Keys.Union(forecasts.Keys))
        {
            var node = Node(room, player);
            bool inView = node != null && node.IsVisibleInTree();
            var forecast = forecasts.GetValueOrDefault(player);
            if (forecast != null) forecast.Visible = inView;
            var cloud = _tags.GetValueOrDefault(player);
            if (cloud != null && !(cloud.Visible = inView && cloud.GetChild(0).GetChildCount() > 0)) cloud = null;
            if (inView && (cloud != null || forecast != null)) shown.Add((cloud, forecast, node!.GetTopOfHitbox()));
        }
        if (shown.Count == 0) return;

        var taken = PlayerListRows();
        var view = GetViewportRect().Size;
        // Nothing moves above the player list: that is where the top bar and the relics are.
        float top = taken.Count > 0 ? taken.Min(r => r.Y) : 0;
        var screen = new Box(ScreenMargin, top, view.X - 2 * ScreenMargin, view.Y - top);
        foreach (var (cloud, forecast, head) in shown.OrderByDescending(s => s.Head.X))
        {
            var cloudSize = cloud?.Size ?? Vector2.Zero;
            var labelSize = forecast?.Size ?? Vector2.Zero;
            float width = Math.Max(cloudSize.X, labelSize.X);
            // The trailing dots of the cloud need TagGap below it; a forecast on its own sits close to the head, like the local player's.
            float height = (cloud == null ? 0 : cloudSize.Y + Bob) + (forecast == null ? 0 : labelSize.Y + (cloud == null ? 0 : TagGap));
            float gap = forecast == null ? TagGap : ForecastGap;
            var spot = TagLayout.Place(new Box(head.X - width / 2, head.Y - height - gap, width, height), taken, screen, CloudGap);
            taken.Add(spot);
            float middle = spot.X + width / 2;
            if (cloud != null) cloud.Position = new Vector2(middle - cloudSize.X / 2, spot.Y + Bob * (1 - UiStyle.Wave(3))) - GlobalPosition; // slow bob
            if (forecast != null) forecast.Position = new Vector2(middle - labelSize.X / 2, spot.Y + height - labelSize.Y) - GlobalPosition;
        }
    }

    /// <summary>What the game's player list (top left) really covers: name line with counters and potions, and the health bar.</summary>
    private static List<Box> PlayerListRows()
    {
        var rows = new List<Box>();
        var list = NRun.Instance?.GlobalUi?.MultiplayerPlayerContainer;
        if (list == null || !IsInstanceValid(list) || !list.IsVisibleInTree()) return rows;
        foreach (var row in list.GetChildren().OfType<NMultiplayerPlayerState>())
        {
            var area = row.Hitbox.GetGlobalRect();
            float right = new[] { "TopInfoContainer", "HealthBar/HpBarContainer" }
                .Select(path => row.GetNodeOrNull<Control>(path)?.GetGlobalRect().End.X ?? area.End.X).Max();
            rows.Add(new Box(area.Position.X, area.Position.Y, right - area.Position.X, area.Size.Y));
        }
        return rows;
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

    /// <summary>Right of the whole party, so it covers no player; level with the hovered creature's top. Flips to its left if it would leave the screen.</summary>
    private void PlacePanel(NCreature node, IEnumerable<NCreature> party)
    {
        var hitbox = node.Hitbox.GetGlobalRect();
        float x = party.Select(n => n.Hitbox.GetGlobalRect().End.X).Append(hitbox.End.X).Max() + PanelGap;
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
