using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using SpireHelper.SpireHelperCode.Logic;

namespace SpireHelper.SpireHelperCode.UI;

/// <summary>
/// "x2" above hand cards that will be played more than once. Strikes and Defends stay clean.
/// The play count is recomputed on Refresh (slow tick);
/// positions follow each holder's top edge every frame (the hand fans out, re-lays out and raises hovered cards).
/// Holders are the children of NPlayerHand.CardHolderContainer; the top-centre of a holder's Hitbox is mapped through
/// its global transform, so scale and rotation are respected.
/// </summary>
public partial class PlayCountBadges : Control
{
    private const float Gap = 2;

    private readonly Dictionary<CardModel, string> _marks = new();
    private readonly List<Label> _pool = new();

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
        foreach (var holder in Holders())
        {
            var card = holder.CardModel!;
            if (card.Rarity == CardRarity.Basic && (card.Tags.Contains(CardTag.Strike) || card.Tags.Contains(CardTag.Defend))) continue;
            try
            {
                int count = Hook.ModifyCardPlayCount(state, card, card.GetEnchantedReplayCount() + 1, null, out _);
                if (PlayCount.Badge(count) is { } text) _marks[card] = text;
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
                if (!_marks.TryGetValue(holder.CardModel!, out var text)) continue;
                var label = Badge(used++);
                label.Text = text;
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

    private Label Badge(int index)
    {
        if (index == _pool.Count)
        {
            var label = UiStyle.MakeLabel(22, UiStyle.Gold);
            label.ZIndex = 100;
            AddChild(label);
            _pool.Add(label);
        }
        _pool[index].Visible = true;
        return _pool[index];
    }
}
