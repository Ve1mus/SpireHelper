using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using SpireHelper.SpireHelperCode.Game;

namespace SpireHelper.SpireHelperCode.UI;

/// <summary>Full-screen, click-through container for all SpireHelper combat UI. Lives and dies with the combat UI.</summary>
public partial class CombatOverlay : Control
{
    private const double RefreshSeconds = 0.25;

    private readonly DrawPilePanel _drawPile = new();
    private readonly DamagePanel _damage = new();
    private double _sinceRefresh = RefreshSeconds;
    private bool _failed;

    public CombatState State { get; private set; } = null!;
    public Player Me { get; private set; } = null!;

    public static CombatOverlay Attach(Node parent, CombatState state)
    {
        foreach (var child in parent.GetChildren())
            if (child is CombatOverlay existing) return existing;

        var overlay = new CombatOverlay
        {
            Name = "SpireHelperOverlay",
            State = state,
            Me = LocalContext.GetMe(state)!,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        overlay.SetAnchorsPreset(LayoutPreset.FullRect);
        parent.AddChild(overlay);
        return overlay;
    }

    public override void _Ready()
    {
        _drawPile.Position = new Vector2(10, 130);
        AddChild(_drawPile);
        AddChild(_damage);
    }

    public override void _Process(double delta)
    {
        if (_failed) return;
        try
        {
            var phase = Me.PlayerCombatState?.Phase;
            _damage.Visible = phase == PlayerTurnPhase.Play;
            _sinceRefresh += delta;
            if (_sinceRefresh >= RefreshSeconds)
            {
                _sinceRefresh = 0;
                _drawPile.Refresh(CombatReader.DrawPile(Me));
                if (_damage.Visible)
                    _damage.Refresh(CombatReader.Damage(State, Me), Me.Creature.Block, Me.Creature.CurrentHp);
            }
            if (_damage.Visible) _damage.Reposition(this, Me.Creature);
        }
        catch (Exception e)
        {
            _failed = true; // one log line instead of one every frame
            MainFile.Log($"overlay disabled: {e}");
        }
    }
}
