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

static void TestHpPreview_Loss()
{
    var t = HpPreview.Format(DamageEstimate.Compute(3, 0, 0, 88, 0, false), 88, false);
    Same("88 (\u22123)", t.Main, "loss text");
    Same(BracketColor.Loss, t.Color, "loss colour");
    Check(t.Warning == null, "loss no warning");
}

static void TestHpPreview_Remaining()
{
    var t = HpPreview.Format(DamageEstimate.Compute(3, 0, 0, 88, 0, false), 88, true);
    Same("88 (85)", t.Main, "remaining text");
    Same(BracketColor.Loss, t.Color, "remaining colour");
}

static void TestHpPreview_Zero()
{
    var e = DamageEstimate.Compute(3, 0, 10, 88, 0, false);
    var t = HpPreview.Format(e, 88, false);
    Same("88 (0)", t.Main, "zero loss text");
    Same(BracketColor.Safe, t.Color, "zero colour");
    Same("88 (88)", HpPreview.Format(e, 88, true).Main, "zero remaining text");
}

static void TestHpPreview_Lethal()
{
    var t = HpPreview.Format(DamageEstimate.Compute(30, 5, 0, 35, 0, false), 35, false);
    Same("35 (\u221235)", t.Main, "lethal text");
    Same(BracketColor.Lethal, t.Color, "lethal colour");
    Same("СМЕРТЬ", t.Warning, "lethal warning");
}

static void TestHpPreview_DoomLethal()
{
    var t = HpPreview.Format(DamageEstimate.Compute(5, 0, 0, 20, 15, false), 20, false);
    Same(BracketColor.Lethal, t.Color, "doom colour");
    Same("СМЕРТЬ (Рок)", t.Warning, "doom warning");
}

static void TestHpPreview_Unknown()
{
    var e = DamageEstimate.Compute(3, 0, 0, 88, 0, true);
    var loss = HpPreview.Format(e, 88, false);
    Same("88 (\u22123+?)", loss.Main, "unknown loss text");
    Same(BracketColor.Unknown, loss.Color, "unknown colour");
    Same("88 (85?)", HpPreview.Format(e, 88, true).Main, "unknown remaining text");
}

static void TestEnemyDamageLabel()
{
    Same("\u221215", EnemyDamageLabel.Format(15, false), "attack");
    Same("?", EnemyDamageLabel.Format(0, true), "unknown");
    Check(EnemyDamageLabel.Format(0, false) == null, "no attack");
    Same("\u221215+?", EnemyDamageLabel.Format(15, true), "attack and unknown");
}

static PathCounts MapCounts(MapNode node, Dictionary<MapNode, PathCounts>? memo = null) =>
    MapPaths.Compute(node, n => n.Room, n => n.Next, memo ?? new());

static void TestMapPaths_ForkMaximisesEachTypeSeparately()
{
    // start -> A (elite -> elite -> boss) | B (rest -> rest -> shop -> boss), both rejoin at boss
    var boss = new MapNode("boss", MapRoom.Other);
    var a = new MapNode("a1", MapRoom.Elite, new MapNode("a2", MapRoom.Elite, boss));
    var b = new MapNode("b1", MapRoom.RestSite, new MapNode("b2", MapRoom.RestSite, new MapNode("b3", MapRoom.Shop, boss)));
    var start = new MapNode("start", MapRoom.Unknown, a, b);
    var memo = new Dictionary<MapNode, PathCounts>();
    Same(new PathCounts(2, 2, 1, 1, 0), MapCounts(start, memo), "fork maxima");
    Same(new PathCounts(2, 0, 0, 0, 0), memo[a], "branch A");
    Same(new PathCounts(0, 2, 1, 0, 0), memo[b], "branch B");
}

static void TestMapPaths_Chain()
{
    var chain = new MapNode("1", MapRoom.Treasure, new MapNode("2", MapRoom.Unknown,
        new MapNode("3", MapRoom.Unknown, new MapNode("4", MapRoom.Other))));
    Same(new PathCounts(0, 0, 0, 2, 1), MapCounts(chain), "chain");
}

static void TestMapPaths_NoChildren()
{
    Same(new PathCounts(1, 0, 0, 0, 0), MapCounts(new MapNode("e", MapRoom.Elite)), "leaf elite counts itself");
    Same(default(PathCounts), MapCounts(new MapNode("boss", MapRoom.Other)), "leaf other");
}

static void TestMapPaths_Format()
{
    Same("Элитки 3 \u00b7 Костры 2 \u00b7 Магазины 1 \u00b7 ? 4 \u00b7 Сундуки 1", MapPaths.Format(new PathCounts(3, 2, 1, 4, 1)), "all");
    Same("Костры 2 \u00b7 ? 4", MapPaths.Format(new PathCounts(0, 2, 0, 4, 0)), "zeros omitted");
    Check(MapPaths.Format(default) == null, "all zero shows nothing");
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
TestHpPreview_Loss();
TestHpPreview_Remaining();
TestHpPreview_Zero();
TestHpPreview_Lethal();
TestHpPreview_DoomLethal();
TestHpPreview_Unknown();
TestEnemyDamageLabel();
TestMapPaths_ForkMaximisesEachTypeSeparately();
TestMapPaths_Chain();
TestMapPaths_NoChildren();
TestMapPaths_Format();
Console.WriteLine("ALL PASSED");

record MapNode(string Name, MapRoom Room, params MapNode[] Next);
