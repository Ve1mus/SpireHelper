using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using SpireHelper.SpireHelperCode.Logic;

namespace SpireHelper.SpireHelperCode.UI;

/// <summary>One damage label per attacking enemy, floating above that enemy's intent icons.</summary>
public partial class EnemyDamageLabels : Control
{
    private const int FontSize = 26;
    private const float Gap = 6;

    private readonly Dictionary<Creature, Label> _labels = new();

    public EnemyDamageLabels() => MouseFilter = MouseFilterEnum.Ignore;

    public void Refresh(IReadOnlyList<(Creature Enemy, int Damage, bool Unknown)> data)
    {
        var seen = new HashSet<Creature>();
        foreach (var (enemy, damage, unknown) in data)
        {
            string? text = EnemyDamageLabel.Format(damage, unknown);
            if (text == null) continue;
            seen.Add(enemy);
            if (!_labels.TryGetValue(enemy, out var label))
            {
                label = UiStyle.MakeLabel(FontSize, UiStyle.Red);
                _labels[enemy] = label;
                AddChild(label);
            }
            label.Text = text;
            UiStyle.Paint(label, damage > 0 ? UiStyle.Red : UiStyle.Amber);
            label.ResetSize();
        }
        Clear(except: seen);
    }

    /// <summary>Removes labels of enemies that are gone or no longer attack; with no argument removes all.</summary>
    public void Clear(HashSet<Creature>? except = null)
    {
        foreach (var creature in _labels.Keys.Where(c => except == null || !except.Contains(c)).ToList())
        {
            _labels[creature].QueueFree();
            _labels.Remove(creature);
        }
    }

    /// <summary>Space the enemy's label takes above its intents; 0 without one.</summary>
    public float HeightFor(Creature creature) => Visible && _labels.TryGetValue(creature, out var label) ? label.Size.Y + Gap : 0;

    /// <summary>Follows the intent container every frame (enemies move, intents fade in and out).</summary>
    public void Reposition()
    {
        foreach (var (creature, label) in _labels)
        {
            var container = NCombatRoom.Instance?.GetCreatureNode(creature)?.IntentContainer;
            if (container == null || !GodotObject.IsInstanceValid(container)) { label.Visible = false; continue; }
            var top = container.GetGlobalTransform() * new Vector2(container.Size.X / 2, 0);
            label.Visible = container.IsVisibleInTree();
            label.Modulate = new Color(1, 1, 1, container.Modulate.A);
            label.Position = top - GlobalPosition - new Vector2(label.Size.X / 2, label.Size.Y + Gap);
        }
    }
}
