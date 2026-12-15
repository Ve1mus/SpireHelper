using Godot;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using SpireHelper.SpireHelperCode.Game;
using SpireHelper.SpireHelperCode.Logic;

namespace SpireHelper.SpireHelperCode.UI;

/// <summary>Incoming damage plate above the local player's character.</summary>
public partial class DamagePanel : PanelContainer
{
    private static readonly Color Green = new(0.45f, 0.95f, 0.45f);
    private static readonly Color Red = new(1f, 0.35f, 0.35f);

    private readonly Label _main = new();
    private readonly Label _extra = new();

    public DamagePanel()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0, 0, 0, 0.6f),
            CornerRadiusTopLeft = 6, CornerRadiusTopRight = 6, CornerRadiusBottomLeft = 6, CornerRadiusBottomRight = 6,
            ContentMarginLeft = 10, ContentMarginRight = 10, ContentMarginTop = 4, ContentMarginBottom = 4,
        });
        var box = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        _main.AddThemeFontSizeOverride("font_size", 24);
        _extra.AddThemeFontSizeOverride("font_size", 16);
        _main.HorizontalAlignment = _extra.HorizontalAlignment = HorizontalAlignment.Center;
        _main.MouseFilter = _extra.MouseFilter = MouseFilterEnum.Ignore;
        box.AddChild(_main);
        box.AddChild(_extra);
        AddChild(box);
    }

    public void Refresh(DamageSources src, int block, int hp)
    {
        var est = DamageEstimate.Compute(src.Blockable, src.Unblockable, block, hp, src.Doom, src.HasUnknown);
        string unblockable = est.Unblockable > 0 ? $" +{est.Unblockable}" : "";
        string unknown = est.HasUnknown ? " +?" : "";
        string loss = est.HpLoss == 0 ? "0" : $"−{est.HpLoss}";
        string doom = est.DoomLethal ? " · ☠ Doom" : "";
        _main.Text = $"⚔ {est.Blockable}{unblockable}{unknown} · 🛡 {est.Block} → {loss}{doom}";
        _main.AddThemeColorOverride("font_color",
            est.DoomLethal || est.Severity == DamageSeverity.Lethal ? Red
            : est.Severity == DamageSeverity.Safe ? Green
            : Colors.White);
        _extra.Text = string.Join(" · ", src.Extra);
        _extra.Visible = src.Extra.Count > 0;
        ResetSize();
    }

    /// <summary>Centres the plate above the creature's hitbox; hides it if the creature node is gone.</summary>
    public void Reposition(Control overlay, MegaCrit.Sts2.Core.Entities.Creatures.Creature creature)
    {
        var node = NCombatRoom.Instance?.GetCreatureNode(creature);
        if (node == null) { Visible = false; return; }
        var top = node.GetTopOfHitbox() - overlay.GlobalPosition;
        Position = top - new Vector2(Size.X / 2, Size.Y + 10);
    }
}
