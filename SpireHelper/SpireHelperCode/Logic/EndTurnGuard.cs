namespace SpireHelper.SpireHelperCode.Logic;

public enum GuardAction { None, UndoEndTurn, Lock }

public class EndTurnGuard
{
    public const double LockSeconds = 1.0;

    private double _lockUntil;

    public GuardAction OnResourceGained(bool inPlayPhase, bool iAmReady, bool allReady, bool canBackOut, double now)
    {
        if (!inPlayPhase) return GuardAction.None;
        if (iAmReady) return !allReady && canBackOut ? GuardAction.UndoEndTurn : GuardAction.None;
        _lockUntil = now + LockSeconds;
        return GuardAction.Lock;
    }

    // When I am ready the button is "Undo", which must always work.
    public bool IsEndBlocked(double now, bool iAmReady) => !iAmReady && now < _lockUntil;
}
