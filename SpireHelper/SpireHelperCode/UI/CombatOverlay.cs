using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Runs;
using SpireHelper.SpireHelperCode.Game;
using SpireHelper.SpireHelperCode.Logic;

namespace SpireHelper.SpireHelperCode.UI;

/// <summary>Full-screen, click-through container for all SpireHelper combat UI. Lives and dies with the combat UI.</summary>
public partial class CombatOverlay : Control
{
    private const double RefreshSeconds = 0.25;

    private readonly DrawPilePanel _drawPile = new();
    private readonly DamagePanel _damage = new();
    private double _sinceRefresh = RefreshSeconds;
    private bool _failed;

    private readonly EndTurnGuard _guard = new();
    private readonly Label _toast = new() { Visible = false, MouseFilter = MouseFilterEnum.Ignore };
    private double _toastUntil;
    private bool _canBackOut;
    private bool _dimmed;
    private PlayerCombatState? _combatState;
    private CardPile? _hand;

    /// <summary>The live overlay, or null outside combat.</summary>
    public static CombatOverlay? Current { get; private set; }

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
        _toast.AddThemeFontSizeOverride("font_size", 24);
        _toast.AddThemeConstantOverride("outline_size", 6);
        _toast.AddThemeColorOverride("font_outline_color", Colors.Black);
        AddChild(_toast);
    }

    public override void _EnterTree()
    {
        Current = this;
        _combatState = Me.PlayerCombatState;
        _hand = PileType.Hand.GetPile(Me);
        if (_combatState != null) _combatState.EnergyChanged += OnEnergyChanged;
        _hand.CardAdded += OnCardAdded;
        CombatManager.Instance.PlayerEndedTurn += OnPlayerEndedTurn;
    }

    public override void _ExitTree()
    {
        if (Current == this) Current = null;
        if (_combatState != null) _combatState.EnergyChanged -= OnEnergyChanged;
        if (_hand != null) _hand.CardAdded -= OnCardAdded;
        var manager = CombatManager.Instance;
        if (manager != null) manager.PlayerEndedTurn -= OnPlayerEndedTurn;
        SetDimmed(false);
    }

    /// <summary>True while a recent gain should swallow "End turn" (never the "Undo" press).</summary>
    public bool IsEndBlocked() =>
        _guard.IsEndBlocked(Now, CombatManager.Instance.IsPlayerReadyToEndTurn(Me));

    private static double Now => Time.GetTicksMsec() / 1000.0;

    private void OnPlayerEndedTurn(Player player, bool canBackOut)
    {
        if (LocalContext.IsMe(player)) _canBackOut = canBackOut;
    }

    private void OnEnergyChanged(int oldEnergy, int newEnergy)
    {
        if (newEnergy > oldEnergy) OnGain($"+{newEnergy - oldEnergy} энергии");
    }

    private void OnCardAdded(CardModel card) => OnGain($"+ карта: {card.Title}");

    private void OnGain(string what)
    {
        var manager = CombatManager.Instance;
        var action = _guard.OnResourceGained(
            Me.PlayerCombatState?.Phase == PlayerTurnPhase.Play,
            manager.IsPlayerReadyToEndTurn(Me), manager.AllPlayersReadyToEndTurn(), _canBackOut, Now);
        switch (action)
        {
            case GuardAction.UndoEndTurn:
                RunManager.Instance.ActionQueueSynchronizer.RequestEnqueue(
                    new UndoEndPlayerTurnAction(Me, Me.PlayerCombatState!.TurnNumber));
                ShowToast($"Ход отменён: {what}");
                MainFile.Log($"UndoEndTurn: {what}");
                break;
            case GuardAction.Lock:
                MainFile.Log($"Lock: {what}");
                break;
        }
    }

    private void ShowToast(string text)
    {
        _toast.Text = text;
        _toast.Visible = true;
        _toastUntil = Now + 2;
    }

    private NEndTurnButton? EndButton => NCombatRoom.Instance?.Ui?.EndTurnButton;

    private void SetDimmed(bool dim)
    {
        if (_dimmed == dim) return;
        _dimmed = dim;
        var button = EndButton;
        if (button != null && IsInstanceValid(button)) button.Modulate = new Color(1, 1, 1, dim ? 0.5f : 1f);
    }

    private void UpdateGuardVisuals()
    {
        SetDimmed(IsEndBlocked());
        if (_toast.Visible && Now >= _toastUntil) _toast.Visible = false;
        var button = EndButton;
        if (_toast.Visible && button != null)
            _toast.Position = button.GlobalPosition - GlobalPosition
                + new Vector2(button.Size.X - _toast.Size.X, -_toast.Size.Y - 10);
    }

    public override void _Process(double delta)
    {
        if (_failed) return;
        try
        {
            UpdateGuardVisuals();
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
