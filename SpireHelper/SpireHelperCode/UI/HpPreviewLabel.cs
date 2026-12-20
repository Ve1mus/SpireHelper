using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using SpireHelper.SpireHelperCode.Game;
using SpireHelper.SpireHelperCode.Logic;

namespace SpireHelper.SpireHelperCode.UI;

/// <summary>"88 (−3)" above the local player's character, with an optional death warning and extra sources.</summary>
public partial class HpPreviewLabel : VBoxContainer
{
    private readonly Label _hp = UiStyle.MakeLabel(26, UiStyle.Cream);
    private readonly Label _bracket = UiStyle.MakeLabel(26, UiStyle.Red);
    private readonly Label _warning = UiStyle.MakeLabel(18, UiStyle.Red);
    private readonly Label _extra = UiStyle.MakeLabel(18, UiStyle.Muted);

    public HpPreviewLabel()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeConstantOverride("separation", 0);
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
        row.AddThemeConstantOverride("separation", 6);
        row.AddChild(_hp);
        row.AddChild(_bracket);
        AddChild(row);
        foreach (var label in new[] { _warning, _extra })
        {
            label.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
            AddChild(label);
        }
    }

    public void Refresh(DamageSources src, int block, int hp, bool showRemaining)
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
        _extra.Text = string.Join(" · ", src.Extra.Take(2));
        _extra.Visible = src.Extra.Count > 0;
        ResetSize();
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
