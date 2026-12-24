using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using SpireHelper.SpireHelperCode.Logic;

namespace SpireHelper.SpireHelperCode.UI;

/// <summary>
/// Plate above an enemy with poison or doom: when they will kill it, or how much HP is left to remove so that they do.
/// Lethal plates pop in and pulse in the game's poison green or doom pink.
/// </summary>
public partial class EnemyDotLabels : Control
{
    private const float IconSize = 30;
    private const float Gap = 6;
    private static readonly Color PoisonGreen = new("#76FF40");
    private static readonly Color DoomPink = new("#FB8DFF");

    private readonly Dictionary<Creature, (PanelContainer Plate, string Signature, bool Lethal)> _plates = new();

    public EnemyDotLabels() => MouseFilter = MouseFilterEnum.Ignore;

    public void Refresh(IReadOnlyList<(Creature Enemy, int Poison, int Doom, DotForecast Forecast)> data)
    {
        Clear(except: data.Select(d => d.Enemy).ToHashSet());
        foreach (var (enemy, poison, doom, forecast) in data)
        {
            string signature = $"{Loc.Language}|{poison > 0}|{doom > 0}|{forecast}";
            if (_plates.TryGetValue(enemy, out var old))
            {
                if (old.Signature == signature) continue;
                old.Plate.QueueFree();
            }
            bool lethal = forecast.Outcome != DotOutcome.Survives;
            var plate = Build(poison > 0, doom > 0, forecast);
            AddChild(plate);
            plate.ResetSize();
            if (lethal && !old.Lethal) UiStyle.PopIn(plate, 0.4);
            _plates[enemy] = (plate, signature, lethal);
        }
    }

    private static PanelContainer Build(bool poison, bool doom, DotForecast f)
    {
        // Poison alone does the killing when the enemy dies before acting; otherwise doom has the last word.
        if (f.Outcome == DotOutcome.DiesBeforeActing) doom = false;
        var color = f.Outcome switch
        {
            DotOutcome.DiesBeforeActing => PoisonGreen,
            DotOutcome.DiesAtTurnEnd => DoomPink,
            _ => UiStyle.Cream,
        };
        bool lethal = f.Outcome != DotOutcome.Survives;
        var plate = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
        plate.AddThemeStyleboxOverride("panel", UiStyle.Box(new Color("#0E0A06", lethal ? 0.85f : 0.55f), lethal ? color : new Color("#5A4526"), lethal ? 2 : 1, 6, 7, 2));
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 4);
        if (poison) row.AddChild(UiStyle.Icon(ModelDb.Power<PoisonPower>().Icon, IconSize));
        if (doom) row.AddChild(UiStyle.Icon(ModelDb.Power<DoomPower>().Icon, IconSize));
        row.AddChild(UiStyle.MakeLabel(lethal ? 22 : 18, color).WithText(f.Outcome switch
        {
            DotOutcome.DiesBeforeActing => Loc.Get("SPIREHELPER.ui.dot_dies_first"),
            DotOutcome.DiesAtTurnEnd => Loc.Get("SPIREHELPER.ui.dot_dies_end"),
            _ => Loc.F("SPIREHELPER.ui.dot_to_go", ("n", f.HpToGo)),
        }));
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

    /// <summary>Space the enemy's plate takes; 0 without one.</summary>
    public float HeightFor(Creature creature) => _plates.TryGetValue(creature, out var p) ? p.Plate.Size.Y + Gap : 0;

    /// <summary>Above the intents, and above the damage label when there is one.</summary>
    public void Reposition(Func<Creature, float> labelHeight)
    {
        foreach (var (creature, (plate, _, lethal)) in _plates)
        {
            var node = NCombatRoom.Instance?.GetCreatureNode(creature);
            if (node == null || !IsInstanceValid(node)) { plate.Visible = false; continue; }
            plate.Visible = node.IsVisibleInTree();
            var intents = node.IntentContainer;
            var top = intents.GetGlobalTransform() * new Vector2(intents.Size.X / 2, 0);
            plate.Position = top - GlobalPosition - new Vector2(plate.Size.X / 2, plate.Size.Y + Gap + labelHeight(creature));
            plate.SelfModulate = Colors.White * (lethal ? 1 + 0.4f * UiStyle.Wave(1.2) : 1);
        }
    }
}
