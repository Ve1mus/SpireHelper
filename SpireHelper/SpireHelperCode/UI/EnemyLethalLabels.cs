using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using SpireHelper.SpireHelperCode.Logic;

namespace SpireHelper.SpireHelperCode.UI;

/// <summary>Plate above an enemy that can be killed this turn: gold when the local player's attacks are enough, blue when it takes the whole party.</summary>
public partial class EnemyLethalLabels : Control
{
    private const float IconSize = 32;
    private const float Gap = 6;
    private static readonly Color TeamBlue = new("#7FD4FF");

    private readonly Dictionary<Creature, (PanelContainer Plate, string Signature)> _plates = new();

    public EnemyLethalLabels() => MouseFilter = MouseFilterEnum.Ignore;

    public void Refresh(IReadOnlyList<(Creature Enemy, Lethal Result, int Damage, int ToKill)> data)
    {
        Clear(except: data.Select(d => d.Enemy).ToHashSet());
        foreach (var (enemy, result, damage, toKill) in data)
        {
            string signature = $"{Loc.Language}|{result}|{damage}|{toKill}";
            bool known = _plates.TryGetValue(enemy, out var old);
            if (known && old.Signature == signature) continue;
            if (known) old.Plate.QueueFree();
            var plate = Build(result, damage, toKill);
            AddChild(plate);
            plate.ResetSize();
            if (!known) UiStyle.PopIn(plate, 0.4);
            _plates[enemy] = (plate, signature);
        }
    }

    private static PanelContainer Build(Lethal result, int damage, int toKill)
    {
        var color = result == Lethal.Alone ? UiStyle.Gold : TeamBlue;
        var plate = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
        plate.AddThemeStyleboxOverride("panel", UiStyle.Box(new Color("#0E0A06", 0.85f), color, 2, 6, 7, 2));
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 4);
        row.AddChild(UiStyle.Icon(ResourceLoader.Load<Texture2D>("res://images/atlases/intent_atlas.sprites/intent_death_blow.tres", null, ResourceLoader.CacheMode.Reuse), IconSize));
        row.AddChild(UiStyle.MakeLabel(22, color).WithText(Loc.F(
            result == Lethal.Alone ? "SPIREHELPER.ui.lethal_alone" : "SPIREHELPER.ui.lethal_together", ("dmg", damage), ("hp", toKill))));
        plate.AddChild(row);
        return plate;
    }

    public void Clear(HashSet<Creature>? except = null)
    {
        foreach (var creature in _plates.Keys.Where(c => except == null || !except.Contains(c)).ToList())
        {
            _plates[creature].Plate.QueueFree();
            _plates.Remove(creature);
        }
    }

    /// <summary>Above the intents and whatever other labels the enemy has.</summary>
    public void Reposition(Func<Creature, float> labelHeight)
    {
        foreach (var (creature, (plate, _)) in _plates)
        {
            var node = NCombatRoom.Instance?.GetCreatureNode(creature);
            if (node == null || !IsInstanceValid(node)) { plate.Visible = false; continue; }
            plate.Visible = node.IsVisibleInTree();
            var intents = node.IntentContainer;
            var top = intents.GetGlobalTransform() * new Vector2(intents.Size.X / 2, 0);
            plate.Position = top - GlobalPosition - new Vector2(plate.Size.X / 2, plate.Size.Y + Gap + labelHeight(creature));
        }
    }
}
