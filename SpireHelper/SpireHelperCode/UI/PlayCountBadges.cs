using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using SpireHelper.SpireHelperCode.Coop;
using SpireHelper.SpireHelperCode.Logic;

namespace SpireHelper.SpireHelperCode.UI;

/// <summary>
/// Badges above hand cards: "x2" when the card will be played more than once, and in co-op the icon of a debuff worth
/// waiting for because a teammate can apply it first. The play count is recomputed on Refresh (slow tick);
/// positions follow each holder's top edge every frame (the hand fans out, re-lays out and raises hovered cards).
/// Holders are the children of NPlayerHand.CardHolderContainer; the top-centre of a holder's Hitbox is mapped through
/// its global transform, so scale and rotation are respected.
/// </summary>
public partial class PlayCountBadges : Control
{
    private const float Gap = 2;

    private readonly Dictionary<CardModel, (int Count, IReadOnlyList<PowerModel> Wait)> _marks = new();
    private readonly List<Row> _pool = new();

    public PlayCountBadges() => MouseFilter = MouseFilterEnum.Ignore;

    private static IEnumerable<NHandCardHolder> Holders()
    {
        var container = NCombatRoom.Instance?.Ui?.Hand?.CardHolderContainer;
        if (container == null || !IsInstanceValid(container)) yield break;
        foreach (var child in container.GetChildren())
            if (child is NHandCardHolder { Visible: true } holder && holder.IsVisibleInTree() && holder.CardModel != null)
                yield return holder;
    }

    /// <summary>Recomputes the badges of every card in the hand.</summary>
    public void Refresh(ICombatState state)
    {
        _marks.Clear();
        var offered = SpireHelperConfig.ShowTeammateSynergy
            ? TeammateEffects.Teammates(state).SelectMany(TeammateEffects.Held)
                .Where(h => !h.Muted && h.Effect.Side == EffectSide.Enemy).Select(h => h.Effect.Power).OfType<PowerModel>().ToList()
            : new List<PowerModel>();
        foreach (var holder in Holders())
        {
            var card = holder.CardModel!;
            try
            {
                int count = SpireHelperConfig.ShowCardPlayCount
                    ? Hook.ModifyCardPlayCount(state, card, card.GetEnchantedReplayCount() + 1, null, out _) : 1;
                var wait = TeammateEffects.WorthWaitingFor(card, state, offered);
                if (PlayCount.Badge(count) != null || wait.Count > 0) _marks[card] = (count, wait);
            }
            catch (Exception e)
            {
                MainFile.Log($"hand badges of {card.Id}: {e.Message}"); // no badge for this card
            }
        }
    }

    /// <summary>Moves the badges to the current holder positions. Call every frame.</summary>
    public void Reposition()
    {
        int used = 0;
        if (_marks.Count > 0)
        {
            var toLocal = GetGlobalTransform().AffineInverse();
            foreach (var holder in Holders())
            {
                if (!_marks.TryGetValue(holder.CardModel!, out var mark)) continue;
                var label = Badge(used++);
                label.Set(PlayCount.Badge(mark.Count), mark.Wait);
                label.Size = label.GetCombinedMinimumSize();
                var hitbox = holder.Hitbox;
                var top = CardMarks.On(holder.CardNode) is { } marks
                    ? marks.GetGlobalTransform() * new Vector2(marks.Size.X / 2, 0)
                    : hitbox.GetGlobalTransform() * new Vector2(hitbox.Size.X / 2, 0);
                label.Position = toLocal * top - new Vector2(label.Size.X / 2, label.Size.Y + Gap);
            }
        }
        for (int i = used; i < _pool.Count; i++) _pool[i].Visible = false;
    }

    /// <summary>Hides every badge (toggle off, no combat in progress).</summary>
    public void Clear()
    {
        _marks.Clear();
        foreach (var label in _pool) label.Visible = false;
    }

    private Row Badge(int index)
    {
        if (index == _pool.Count)
        {
            var label = new Row { ZIndex = 100 };
            AddChild(label);
            _pool.Add(label);
        }
        _pool[index].Visible = true;
        return _pool[index];
    }

    /// <summary>"x2" and the teammate's debuffs in a small thought cloud, like the one above the teammate.</summary>
    private partial class Row : HBoxContainer
    {
        private readonly Label _count = UiStyle.MakeLabel(22, UiStyle.Gold);
        private readonly PanelContainer _cloud = new() { MouseFilter = MouseFilterEnum.Ignore };
        private readonly HBoxContainer _icons = new() { MouseFilter = MouseFilterEnum.Ignore };
        private string? _signature;

        public Row()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            AddThemeConstantOverride("separation", 6);
            _cloud.AddThemeStyleboxOverride("panel", UiStyle.Cloud(16, 7, 3));
            _cloud.AddChild(_icons);
            AddChild(_count);
            AddChild(_cloud);
        }

        public void Set(string? count, IReadOnlyList<PowerModel> wait)
        {
            string signature = $"{count}|{string.Join(",", wait.Select(p => p.Id.Entry))}";
            if (signature == _signature) return;
            _signature = signature;
            _count.Text = count ?? "";
            _count.Visible = count != null;
            _cloud.Visible = wait.Count > 0;
            foreach (var child in _icons.GetChildren()) { _icons.RemoveChild(child); child.QueueFree(); }
            foreach (var power in wait) _icons.AddChild(UiStyle.Icon(power.Icon, 26));
        }

        public override void _Process(double delta)
        {
            if (_cloud.Visible) _cloud.Modulate = Colors.White * (1 + 0.3f * UiStyle.Wave(1.6));
        }
    }
}
