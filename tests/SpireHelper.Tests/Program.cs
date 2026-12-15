using SpireHelper.SpireHelperCode.Logic;

static void Check(bool ok, string msg)
{
    if (!ok) throw new Exception("FAILED: " + msg);
}

static void Same<T>(T expected, T actual, string msg) =>
    Check(EqualityComparer<T>.Default.Equals(expected, actual), $"{msg}: expected {expected}, got {actual}");

static void SameLines(IReadOnlyList<DrawPileLine> expected, IReadOnlyList<DrawPileLine> actual, string msg) =>
    Check(expected.SequenceEqual(actual),
        $"{msg}: expected [{string.Join(", ", expected)}], got [{string.Join(", ", actual)}]");

static void TestSmoke() => Check(true, "smoke");

var pileInput = new[]
{
    new CardInfo("Удар", 1), new CardInfo("Защита", 1), new CardInfo("Удар", 1),
    new CardInfo("Бэш", 2), new CardInfo("Ожог", -1), new CardInfo("Удар+", 1),
};
var pileExpected = new[]
{
    new DrawPileLine("Защита", 1, 1), new DrawPileLine("Удар", 1, 2), new DrawPileLine("Удар+", 1, 1),
    new DrawPileLine("Бэш", 2, 1), new DrawPileLine("Ожог", -1, 1),
};

static void TestDrawPile_GroupsAndSorts(CardInfo[] input, DrawPileLine[] expected) =>
    SameLines(expected, DrawPileSummary.Summarize(input), "groups and sorts");

static void TestDrawPile_OrderIndependent(CardInfo[] input, DrawPileLine[] expected) =>
    SameLines(expected, DrawPileSummary.Summarize(input.Reverse()), "order independent");

static void TestDrawPile_Empty() =>
    Check(DrawPileSummary.Summarize(Array.Empty<CardInfo>()).Count == 0, "empty");

static void TestDamage_Basic()
{
    var d = DamageEstimate.Compute(27, 0, 10, 50, 0, false);
    Same(17, d.HpLoss, "basic hp loss");
    Same(DamageSeverity.Normal, d.Severity, "basic severity");
}

static void TestDamage_BlockDoesNotReduceUnblockable()
{
    var d = DamageEstimate.Compute(12, 4, 15, 50, 0, false);
    Same(4, d.HpLoss, "unblockable hp loss");
    Same(DamageSeverity.Normal, d.Severity, "unblockable severity");
}

static void TestDamage_Safe()
{
    var d = DamageEstimate.Compute(12, 0, 15, 50, 0, false);
    Same(0, d.HpLoss, "safe hp loss");
    Same(DamageSeverity.Safe, d.Severity, "safe severity");
}

static void TestDamage_Lethal()
{
    var d = DamageEstimate.Compute(30, 5, 0, 35, 0, false);
    Same(35, d.HpLoss, "lethal hp loss");
    Same(DamageSeverity.Lethal, d.Severity, "lethal severity");
}

static void TestDamage_Doom()
{
    Check(DamageEstimate.Compute(5, 0, 0, 20, 15, false).DoomLethal, "doom lethal");
    Check(!DamageEstimate.Compute(5, 0, 0, 30, 15, false).DoomLethal, "doom not lethal");
}

static void TestGuard_IgnoresOutsidePlayPhase()
{
    var g = new EndTurnGuard();
    Same(GuardAction.None, g.OnResourceGained(false, false, false, true, 0), "outside play phase");
    Check(!g.IsEndBlocked(0.5, false), "not blocked outside play phase");
}

static void TestGuard_UndoWhenReady() =>
    Same(GuardAction.UndoEndTurn, new EndTurnGuard().OnResourceGained(true, true, false, true, 0), "undo when ready");

static void TestGuard_NoUndoWhenAllReadyOrCantBackOut()
{
    var g = new EndTurnGuard();
    Same(GuardAction.None, g.OnResourceGained(true, true, true, true, 0), "all ready");
    Same(GuardAction.None, g.OnResourceGained(true, true, false, false, 0), "cannot back out");
}

static void TestGuard_LockOneSecond()
{
    var g = new EndTurnGuard();
    Same(GuardAction.Lock, g.OnResourceGained(true, false, false, true, 10), "lock");
    Check(g.IsEndBlocked(10.5, false), "blocked at 10.5");
    Check(!g.IsEndBlocked(11.01, false), "unblocked at 11.01");
}

static void TestGuard_UndoAllowedDuringLock()
{
    var g = new EndTurnGuard();
    g.OnResourceGained(true, false, false, true, 10);
    Check(!g.IsEndBlocked(10.5, true), "undo allowed during lock");
}

TestSmoke();
TestDrawPile_GroupsAndSorts(pileInput, pileExpected);
TestDrawPile_OrderIndependent(pileInput, pileExpected);
TestDrawPile_Empty();
TestDamage_Basic();
TestDamage_BlockDoesNotReduceUnblockable();
TestDamage_Safe();
TestDamage_Lethal();
TestDamage_Doom();
TestGuard_IgnoresOutsidePlayPhase();
TestGuard_UndoWhenReady();
TestGuard_NoUndoWhenAllReadyOrCantBackOut();
TestGuard_LockOneSecond();
TestGuard_UndoAllowedDuringLock();
Console.WriteLine("ALL PASSED");
