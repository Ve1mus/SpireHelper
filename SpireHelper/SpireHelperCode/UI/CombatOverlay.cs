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
    private readonly HpPreviewLabel _hpPreview = new();
    private readonly Dictionary<Player, HpPreviewLabel> _allyHp = new();
    private readonly EnemyDamageLabels _enemyDamage = new();
    private readonly EnemyDotLabels _dots = new();
    private readonly EnemyLethalLabels _lethal = new();
    private readonly PlayCountBadges _badges = new();
    private readonly Coop.CoopView _coop = new();
    private double _sinceRefresh = RefreshSeconds;
    private bool _failed;

    private readonly EndTurnGuard _guard = new();
    // MakeLabel applies the game's locale font (CJK, Thai, Cyrillic) that a bare Label would lack.
    private readonly Label _toast = UiStyle.MakeLabel(24, UiStyle.Cream);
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
        AddChild(_drawPile);
        AddChild(_hpPreview);
        AddChild(_enemyDamage);
        AddChild(_dots);
        AddChild(_lethal);
        AddChild(_badges);
        AddChild(_coop);
        _toast.Visible = false;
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
        SpireHelperConfig.GuardEndTurn && _guard.IsEndBlocked(Now, CombatManager.Instance.IsPlayerReadyToEndTurn(Me));

    private static double Now => Time.GetTicksMsec() / 1000.0;

    private void OnPlayerEndedTurn(Player player, bool canBackOut)
    {
        if (LocalContext.IsMe(player)) _canBackOut = canBackOut;
    }

    private void OnEnergyChanged(int oldEnergy, int newEnergy)
    {
        if (newEnergy > oldEnergy) OnGain(Loc.F("SPIREHELPER.ui.energy_gain", ("n", newEnergy - oldEnergy)));
    }

    private void OnCardAdded(CardModel card) => OnGain(Loc.F("SPIREHELPER.ui.card_gain", ("name", card.Title)));

    private void OnGain(string what)
    {
        if (!SpireHelperConfig.GuardEndTurn) return;
        var manager = CombatManager.Instance;
        var action = _guard.OnResourceGained(
            Me.PlayerCombatState?.Phase == PlayerTurnPhase.Play,
            manager.IsPlayerReadyToEndTurn(Me), manager.AllPlayersReadyToEndTurn(), _canBackOut, Now);
        switch (action)
        {
            case GuardAction.UndoEndTurn:
                RunManager.Instance.ActionQueueSynchronizer.RequestEnqueue(
                    new UndoEndPlayerTurnAction(Me, Me.PlayerCombatState!.TurnNumber));
                ShowToast(Loc.F("SPIREHELPER.ui.turn_undone", ("what", what)));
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

    private NDrawPileButton? DrawPileButton => NCombatRoom.Instance?.Ui?.DrawPile;

    private Control? EnergyAnchor
    {
        get
        {
            var energy = NCombatRoom.Instance?.Ui?.EnergyCounterContainer;
            return energy != null && IsInstanceValid(energy) && energy.Visible ? energy : null;
        }
    }

    private void RefreshHp(HpPreviewLabel label, Player player, bool showCosts) =>
        label.Refresh(CombatReader.Damage(State, player), player.Creature.Block + CombatReader.EndTurnBlock(State, player), player.Creature.CurrentHp,
            SpireHelperConfig.ShowRemainingHp, showCosts);

    /// <summary>Teammates get a forecast only while the local player holds a card that can give them block.</summary>
    private void RefreshAllyHp(bool enabled)
    {
        var shown = enabled && Coop.TeammateEffects.CanBlockForAlly(Me) ? Coop.TeammateEffects.Teammates(State) : Array.Empty<Player>();
        foreach (var gone in _allyHp.Keys.Except(shown).ToList())
        {
            _allyHp[gone].QueueFree();
            _allyHp.Remove(gone);
        }
        foreach (var player in shown)
        {
            if (!_allyHp.TryGetValue(player, out var label)) AddChild(_allyHp[player] = label = new HpPreviewLabel(player.Character.NameColor));
            RefreshHp(label, player, showCosts: false);
        }
    }

    public override void _Process(double delta)
    {
        if (_failed) return;
        try
        {
            UpdateGuardVisuals();
            bool myTurn = Me.PlayerCombatState?.Phase == PlayerTurnPhase.Play;
            bool showEnemy = SpireHelperConfig.ShowEnemyDamage && myTurn;
            bool showHp = SpireHelperConfig.ShowHpPreview && myTurn;
            bool inCombat = CombatManager.Instance.IsInProgress && !CombatManager.Instance.IsEnding;
            bool showPile = SpireHelperConfig.ShowDrawPile && inCombat;
            bool showBadges = (SpireHelperConfig.ShowCardPlayCount || SpireHelperConfig.ShowTeammateSynergy) && inCombat;
            bool showDots = SpireHelperConfig.ShowDotForecast && myTurn;
            bool showLethal = SpireHelperConfig.ShowLethal && inCombat && State.Players.Any(p => p.PlayerCombatState?.Phase == PlayerTurnPhase.Play);
            var pileButton = DrawPileButton;
            _drawPile.Visible = showPile && pileButton != null && IsInstanceValid(pileButton);
            _hpPreview.Visible = showHp;
            _enemyDamage.Visible = showEnemy;
            if (!showEnemy) _enemyDamage.Clear();
            if (!showDots) _dots.Clear();
            if (!showLethal) _lethal.Clear();
            if (!showBadges) _badges.Clear();

            _sinceRefresh += delta;
            if (_sinceRefresh >= RefreshSeconds)
            {
                _sinceRefresh = 0;
                if (_drawPile.Visible) _drawPile.Refresh(CombatReader.DrawPile(Me));
                if (showBadges) _badges.Refresh(State);
                if (showDots) _dots.Refresh(CombatReader.Dots(State));
                if (showEnemy) _enemyDamage.Refresh(CombatReader.EnemyDamage(State, Me));
                if (showLethal) _lethal.Refresh(LethalReader.Read(State));
                if (showHp) RefreshHp(_hpPreview, Me, SpireHelperConfig.ShowTurnEndCosts);
                RefreshAllyHp(SpireHelperConfig.ShowTeammateHp && myTurn && inCombat);
            }
            if (_drawPile.Visible) _drawPile.Reposition(this, EnergyAnchor ?? pileButton!);
            if (showHp) _hpPreview.Reposition(this, Me.Creature);
            if (showEnemy) _enemyDamage.Reposition();
            if (showDots) _dots.Reposition(_enemyDamage.HeightFor);
            if (showLethal) _lethal.Reposition(c => _enemyDamage.HeightFor(c) + _dots.HeightFor(c));
            if (showBadges) _badges.Reposition();
            _coop.Update(delta, State, SpireHelperConfig.ShowTeammateTags, SpireHelperConfig.ShowTeammateHand, _allyHp);
        }
        catch (Exception e)
        {
            _failed = true; // one log line instead of one every frame
            MainFile.Log($"overlay disabled: {e}");
        }
    }
}
