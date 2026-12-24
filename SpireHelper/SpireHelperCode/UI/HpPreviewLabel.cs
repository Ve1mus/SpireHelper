using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using SpireHelper.SpireHelperCode.Game;
using SpireHelper.SpireHelperCode.Logic;

namespace SpireHelper.SpireHelperCode.UI;

/// <summary>"88 (−3)" above a player's character, with an optional death warning. Under it, a plate with what
/// the end of the turn costs besides enemy attacks: small pictures with numbers, no words.</summary>
public partial class HpPreviewLabel : VBoxContainer
{
    private readonly Label _hp = UiStyle.MakeLabel(26, UiStyle.Cream);
    private readonly Label _bracket = UiStyle.MakeLabel(26, UiStyle.Red);
    private readonly Label _warning = UiStyle.MakeLabel(18, UiStyle.Red);
    private const int MaxCosts = 5;
    private const float CostIcon = 28;

    private readonly PanelContainer _extra = new() { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
    private readonly HBoxContainer _costs = new() { MouseFilter = MouseFilterEnum.Ignore };
    private string _signature = "";

    private readonly StyleBoxFlat? _plate;

    /// <param name="tint">Teammates' forecasts can stand away from their owner, so they get a plate in the character's colour.</param>
    public HpPreviewLabel(Color? tint = null)
    {
        if (tint != null) _plate = UiStyle.Cloud(10, 0, 0, tint.Value);
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeConstantOverride("separation", 0);
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
        row.AddThemeConstantOverride("separation", 6);
        row.AddChild(_hp);
        row.AddChild(_bracket);
        AddChild(row);
        _warning.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        AddChild(_warning);
        _extra.AddThemeStyleboxOverride("panel", UiStyle.Box(new Color("#2A0E10", 0.88f), new Color("#B8483F"), 2, 12, 10, 4));
        _costs.AddThemeConstantOverride("separation", 12);
        _extra.AddChild(_costs);
        AddChild(_extra);
    }

    public override void _Draw()
    {
        if (_plate != null) DrawStyleBox(_plate, new Rect2(Vector2.Zero, Size).GrowIndividual(10, 0, 10, 0));
    }

    public void Refresh(DamageSources src, int block, int hp, bool showRemaining, bool showCosts)
    {
        var est = DamageEstimate.Compute(src.Blockable, src.Unblockable, block, hp, src.Doom, src.HasUnknown, src.Attack, src.PetHp);
        var text = HpPreview.Format(est, hp, showRemaining, Loc.Tr);
        _hp.Text = text.Hp;
        _bracket.Text = text.Bracket;
        var bracketColor = text.Color switch
        {
            BracketColor.Safe => UiStyle.Green,
            BracketColor.Unknown => UiStyle.Amber,
            _ => UiStyle.Red, // Loss and Lethal
        };
        UiStyle.Paint(_hp, text.Color == BracketColor.Lethal ? UiStyle.Red : UiStyle.Cream);
        UiStyle.Paint(_bracket, bracketColor);
        _warning.Text = text.Warning ?? "";
        _warning.Visible = text.Warning != null;
        _extra.Visible = showCosts && src.Extra.Count > 0;
        ShowCosts(src.Extra);
        ResetSize();
    }

    private void ShowCosts(IReadOnlyList<TurnEndCost> costs)
    {
        string signature = string.Join(",", costs.Select(c => $"{c.Id}:{c.Amount}"));
        if (signature == _signature) return;
        _signature = signature;
        foreach (var child in _costs.GetChildren()) { _costs.RemoveChild(child); child.QueueFree(); }
        foreach (var cost in costs.Take(MaxCosts))
        {
            var pair = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            pair.AddThemeConstantOverride("separation", 4);
            pair.AddChild(UiStyle.Icon(cost.Icon, CostIcon));
            var amount = UiStyle.MakeLabel(22, cost.IsLoss ? new Color("#FF8A7A") : UiStyle.Cream)
                .WithText(cost.IsLoss ? $"−{cost.Amount}" : cost.Amount.ToString());
            amount.VerticalAlignment = VerticalAlignment.Center;
            pair.AddChild(amount);
            _costs.AddChild(pair);
        }
    }

    /// <summary>Centres the label above the creature's hitbox; hides it if the creature node is gone.</summary>
    public void Reposition(Control overlay, Creature creature)
    {
        var node = NCombatRoom.Instance?.GetCreatureNode(creature);
        if (node == null) { Visible = false; return; }
        Visible = true;
        var top = node.GetTopOfHitbox() - overlay.GlobalPosition;
        Position = top - new Vector2(Size.X / 2, Size.Y + 10);
    }
}
