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

static void TestTags()
{
    const string V = "VULNERABLE", W = "WEAK", A = "ANKLE";
    var first = new[] { V, W };
    TagCard Card(bool affordable, params (string Id, int Amount)[] effects) => new(effects.Select(e => new TagEffect(e.Id, e.Amount)).ToList(), affordable);
    IReadOnlyList<Tag> Tags(params TagCard[] hand) => TeammateTags.Build(hand, first);

    Check(Tags().Count == 0, "tags: empty hand");
    Check(Tags(Card(true)).Count == 0, "tags: no effect card, no cloud");
    Same("VULNERABLE,WEAK,ANKLE", string.Join(",", Tags(Card(true, (A, 1), (W, 1), (V, 1)), Card(true, (W, 1))).Select(t => t.Effect)), "tags: fixed order, no duplicates");

    // Muted only when every card giving the effect is unaffordable; the number comes from what can be played.
    Same(new Tag(V, 2, false), Tags(Card(false, (V, 5)), Card(true, (V, 2)), Card(true, (V, 1))).Single(), "tags: biggest affordable amount");
    Same(new Tag(W, 3, true), Tags(Card(false, (W, 3)), Card(false, (W, 1))).Single(), "tags: nothing affordable mutes, biggest amount");
    Same(new Tag(W, 0, false), Tags(Card(true, (W, 0))).Single(), "tags: no amount");
}

static void TestDotForecast()
{
    Same(new DotForecast(DotOutcome.None, 0), DotForecast.Compute(20, 0, 0), "dot: nothing applied");
    Same(new DotForecast(DotOutcome.None, 0), DotForecast.Compute(0, 5, 5), "dot: already dead");
    Same(new DotForecast(DotOutcome.DiesBeforeActing, 0), DotForecast.Compute(12, 12, 0), "dot: poison equal to HP kills");
    Same(new DotForecast(DotOutcome.Survives, 1), DotForecast.Compute(13, 12, 0), "dot: one HP short");
    Same(new DotForecast(DotOutcome.DiesAtTurnEnd, 0), DotForecast.Compute(10, 0, 10), "dot: doom equal to HP kills at turn end");
    Same(new DotForecast(DotOutcome.DiesAtTurnEnd, 0), DotForecast.Compute(20, 8, 12), "dot: poison brings HP down to doom");
    Same(new DotForecast(DotOutcome.Survives, 3), DotForecast.Compute(23, 8, 12), "dot: both, not enough");
    Same(new DotForecast(DotOutcome.DiesBeforeActing, 0), DotForecast.Compute(10, 10, 99), "dot: poison comes before doom");
}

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

static void TestLethal()
{
    AttackOption A(int cost, int dmg, int bonus = 0) => new(cost, 0, dmg, bonus);
    Attacker P(int energy, params AttackOption[] cards) => new(cards, energy, 0);

    Same(0, LethalCheck.Best(P(3)), "lethal: no attacks");
    Same(18, LethalCheck.Best(P(3, A(1, 6), A(1, 6), A(1, 6), A(1, 6))), "lethal: only what the energy pays for");
    Same(20, LethalCheck.Best(P(3, A(3, 14), A(2, 12), A(1, 8))), "lethal: best mix, not the biggest card");
    Same(12 + 5, LethalCheck.Best(P(2, A(1, 6, 5), A(1, 6, 5))), "lethal: next-attack bonus counts once");
    Same(6 + 5 * 2, LethalCheck.Best(P(3, A(1, 6), new(0, 0, 5, PerEnergy: true))), "lethal: X takes the leftover energy");
    Same(9, LethalCheck.Best(new(new[] { A(0, 9), A(0, 4) }, 0, 0, MaxCards: 1)), "lethal: play limit");
    Same(7, LethalCheck.Best(new(new[] { new AttackOption(0, 3, 20), new AttackOption(0, 1, 7) }, 0, 2)), "lethal: stars");
    Same(15, LethalCheck.Best(new(new[] { new AttackOption(0, 0, 15, Arrows: 1), new AttackOption(0, 0, 8, Arrows: 1) }, 0, 0, Arrows: 1)), "lethal: one arrow, one shot");

    Same((Lethal.Alone, 30), LethalCheck.Compute(30, 30, 50), "lethal: alone comes first");
    Same((Lethal.Together, 31), LethalCheck.Compute(30, 11, 20), "lethal: together");
    Same((Lethal.No, 0), LethalCheck.Compute(30, 11, 18), "lethal: not enough");
    Same((Lethal.Together, 30), LethalCheck.Compute(30, 0, 30), "lethal: teammates only");
}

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

static void TestDamage_PetSoaksAttacks()
{
    // 20 attack, 5 block, Osty 10 HP: 15 gets through block, Osty takes 10, face takes 5.
    Same(5, DamageEstimate.Compute(20, 0, 5, 50, 0, false, attack: 20, petHp: 10).HpLoss, "pet soaks");
    Same(0, DamageEstimate.Compute(12, 0, 0, 50, 0, false, attack: 12, petHp: 20).HpLoss, "pet soaks all");
    // 6 end-of-turn damage eats the block first; Osty only covers attacks; unblockable goes to the face.
    Same(4 + 3, DamageEstimate.Compute(16, 3, 2, 50, 0, false, attack: 10, petHp: 10).HpLoss, "pet skips non-attacks");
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
    var t = HpPreview.Format(DamageEstimate.Compute(3, 0, 0, 88, 0, false), 88, false, TestLoc.Rus);
    Same("88 (\u22123)", t.Main, "loss text");
    Same(BracketColor.Loss, t.Color, "loss colour");
    Check(t.Warning == null, "loss no warning");
}

static void TestHpPreview_Remaining()
{
    var t = HpPreview.Format(DamageEstimate.Compute(3, 0, 0, 88, 0, false), 88, true, TestLoc.Rus);
    Same("88 (85)", t.Main, "remaining text");
    Same(BracketColor.Loss, t.Color, "remaining colour");
}

static void TestHpPreview_Zero()
{
    var e = DamageEstimate.Compute(3, 0, 10, 88, 0, false);
    var t = HpPreview.Format(e, 88, false, TestLoc.Rus);
    Same("88 (0)", t.Main, "zero loss text");
    Same(BracketColor.Safe, t.Color, "zero colour");
    Same("88 (88)", HpPreview.Format(e, 88, true, TestLoc.Rus).Main, "zero remaining text");
}

static void TestHpPreview_Lethal()
{
    var t = HpPreview.Format(DamageEstimate.Compute(30, 5, 0, 35, 0, false), 35, false, TestLoc.Rus);
    Same("35 (\u221235)", t.Main, "lethal text");
    Same(BracketColor.Lethal, t.Color, "lethal colour");
    Same("СМЕРТЬ", t.Warning, "lethal warning");
}

static void TestHpPreview_DoomLethal()
{
    var t = HpPreview.Format(DamageEstimate.Compute(5, 0, 0, 20, 15, false), 20, false, TestLoc.Rus);
    Same(BracketColor.Lethal, t.Color, "doom colour");
    Same("СМЕРТЬ (Рок)", t.Warning, "doom warning");
}

static void TestHpPreview_Unknown()
{
    var e = DamageEstimate.Compute(3, 0, 0, 88, 0, true);
    var loss = HpPreview.Format(e, 88, false, TestLoc.Rus);
    Same("88 (\u22123+?)", loss.Main, "unknown loss text");
    Same(BracketColor.Unknown, loss.Color, "unknown colour");
    Same("88 (85?)", HpPreview.Format(e, 88, true, TestLoc.Rus).Main, "unknown remaining text");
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
    Same(new PathCounts(0, 0, 0, 0, 0, 2), MapCounts(new MapNode("m1", MapRoom.Monster, new MapNode("m2", MapRoom.Monster))), "fights");
}

static void TestTagLayout()
{
    var screen = new Box(0, 100, 1000, 900);
    var home = new Box(100, 200, 140, 70);
    Same(home, TagLayout.Place(home, Array.Empty<Box>(), screen, 8), "tags: free spot stays");
    Same(home with { X = 0 }, TagLayout.Place(home with { X = -30 }, Array.Empty<Box>(), screen, 8), "tags: pulled into the screen");
    var list = new Box(10, 150, 200, 200);
    Same(home with { X = 218 }, TagLayout.Place(home, new[] { list }, screen, 8), "tags: steps right of the list");
    var neighbour = new Box(230, 190, 140, 70);
    var moved = TagLayout.Place(home, new[] { list, neighbour }, screen, 8);
    Check(!moved.Overlaps(list) && !moved.Overlaps(neighbour) && moved.Inside(screen), "tags: clears both " + moved);
    Same(home, TagLayout.Place(home, new[] { screen }, screen, 8), "tags: nowhere to go stays");
}

static void TestMapPaths_Rows()
{
    var best = MapPaths.BestOf(new[] { new PathCounts(2, 1, 0, 3, 0), new PathCounts(1, 2, 0, 3, 0) });
    Same(new PathCounts(2, 2, 0, 3, 0), best, "best: per-type maxima");
    Same(default(PathCounts), MapPaths.BestOf(Array.Empty<PathCounts>()), "best: no options");
    var rows = MapPaths.Rows(new PathCounts(2, 1, 0, 3, 0), best);
    Same("Elite,RestSite,Shop,Unknown,Treasure,Monster", string.Join(",", rows.Select(r => r.Room)), "rows: order");
    Same("2,1,0,3,0,0", string.Join(",", rows.Select(r => r.Count)), "rows: counts");
    Same("True,False,False,True,False,False", string.Join(",", rows.Select(r => r.Best)), "rows: best only when equal to the max");
    Check(MapPaths.Rows(new PathCounts(5, 0, 0, 0, 0), default).All(r => !r.Best), "rows: nothing travelable, nothing best");
}

static ArchetypeData TestData() => ArchetypeData.Parse("""
{ "characters": { "SILENT": [
  { "id": "poison", "cards": { "DEADLY_POISON": "core", "NOXIOUS_FUMES": "core", "BOUNCING_FLASK": "core", "CATALYST": "support", "BACKFLIP": "support" },
    "priority": [ { "min": 3, "cards": [ "BLUR", "CATALYST" ] } ], "relics": [ "SNECKO_SKULL" ] },
  { "id": "shiv", "cards": { "BLADE_DANCE": "core", "ACCURACY": "core", "CLOAK_AND_DAGGER": "support", "BACKFLIP": "support" },
    "priority": [], "relics": [ "KUNAI" ] }
] } }
""");

static Archetypes Silent(params string[] deck) => new(TestData(), "SILENT", deck, TestLoc.Rus);

static void TestDeck_Counts()
{
    var s = DeckBreakdown.Summarize(new[]
    {
        new DeckCard(CardKind.Attack, 1), new DeckCard(CardKind.Attack, 0), new DeckCard(CardKind.Skill, 2),
        new DeckCard(CardKind.Skill, 5), new DeckCard(CardKind.Power, 3), new DeckCard(CardKind.Attack, DeckBreakdown.CostX),
        new DeckCard(CardKind.Other, DeckBreakdown.Unplayable), new DeckCard(CardKind.Other, 1),
    });
    Same(8, s.Total, "total");
    Same(3, s.Attacks, "attacks");
    Same(2, s.Skills, "skills");
    Same(1, s.Powers, "powers");
    Same(2, s.Other, "other");
    Check(s.CostBuckets.SequenceEqual(new[] { 1, 2, 1, 2, 1 }), "buckets: " + string.Join(",", s.CostBuckets));
}

static void TestDeck_Empty() =>
    Check(DeckBreakdown.Summarize(Array.Empty<DeckCard>()).CostBuckets.All(b => b == 0), "empty deck buckets");

static void TestArch_ThresholdAndTie()
{
    // core 2 + support 1 = 3: below the threshold of 4 -> no path.
    Check(Silent("DEADLY_POISON", "CATALYST").Path == null, "score 3 is no path");
    Same("poison", Silent("DEADLY_POISON", "NOXIOUS_FUMES").Path?.Id, "score 4 is a path");
    // poison 2+1 = 3 ... shiv 2+2 = 4 -> shiv wins by max.
    Same("shiv", Silent("DEADLY_POISON", "CATALYST", "BLADE_DANCE", "ACCURACY").Path?.Id, "max wins");
    // tie 4 vs 4 -> none.
    Check(Silent("DEADLY_POISON", "NOXIOUS_FUMES", "BLADE_DANCE", "ACCURACY").Path == null, "tie is no path");
    Check(new Archetypes(TestData(), "UNKNOWN", new[] { "BASH" }, TestLoc.Rus).Recommend("BASH") == null, "unknown character");
}

static void TestArch_RecommendTexts()
{
    var path = Silent("DEADLY_POISON", "NOXIOUS_FUMES", "BACKFLIP"); // poison, 3 cards, score 5
    Same("★ Яд в бокале · у тебя 3", path.Recommend("BOUNCING_FLASK")?.Text, "path card");
    Same(RecColor.Gold, path.Recommend("BOUNCING_FLASK")!.Color, "path card color");
    Same(1, path.Recommend("BOUNCING_FLASK")!.Stars, "path card stars");
    Same("★★ Яд в бокале — приоритет", path.Recommend("BLUR")?.Text, "priority-only card (not in cards)");
    Same("★★ Яд в бокале — приоритет", path.Recommend("CATALYST")?.Text, "priority beats plain path card");
    Same(2, path.Recommend("BLUR")!.Stars, "priority stars");
    Same("мимо сборки (Перо в бок)", path.Recommend("BLADE_DANCE")?.Text, "off-path card");
    Same(RecColor.Muted, path.Recommend("BLADE_DANCE")!.Color, "off-path color");
    Same(0, path.Recommend("BLADE_DANCE")!.Stars, "off-path stars");
    Check(path.Recommend("STRIKE") == null, "card not in table");
    // Backflip is in both archetypes; on the poison path it is a path card.
    Same("★ Яд в бокале · у тебя 3", path.Recommend("BACKFLIP")?.Text, "shared card goes to the path");

    var none = Silent("BLADE_DANCE"); // no path yet
    Same("Перо в бок · у тебя 1", none.Recommend("CLOAK_AND_DAGGER")?.Text, "other archetype, no path");
    Same(RecColor.Cream, none.Recommend("CLOAK_AND_DAGGER")!.Color, "no-path color");
    Same("Яд в бокале", none.Recommend("DEADLY_POISON")?.Text, "no-path, zero owned");
    Check(none.Recommend("BLUR") == null, "priority-only card without a fired rule");
}

static void TestArch_PriorityNeedsMin()
{
    // 2 poison cards: rule (min 3) not fired.
    Check(Silent("DEADLY_POISON", "NOXIOUS_FUMES").Recommend("BLUR") == null, "rule below min");
    // 3 poison cards but no path (support only): rule fires.
    Same("★★ Яд в бокале — приоритет", Silent("CATALYST", "BACKFLIP", "DEADLY_POISON").Recommend("BLUR")?.Text, "rule at min");
}

static void TestArch_InDeck()
{
    var a = new Archetypes(TestData(), "SILENT", new[] { "DEADLY_POISON", "DEADLY_POISON", "BACKFLIP" }, TestLoc.Rus);
    Same(2, a.InDeck("DEADLY_POISON"), "in deck: two copies");
    Same(0, a.InDeck("BLADE_DANCE"), "in deck: none");
}

static void TestArch_UpgradePicks()
{
    // Poison is the path (2+2+1). Priority card first, then core in deck order; shiv's BLADE_DANCE is off-build.
    var a = Silent("DEADLY_POISON", "NOXIOUS_FUMES", "CATALYST");
    var picks = a.UpgradePicks(new[] { "BLADE_DANCE", "BACKFLIP", "DEADLY_POISON", "CATALYST", "NOXIOUS_FUMES", "DEADLY_POISON" });
    Same("CATALYST,DEADLY_POISON,NOXIOUS_FUMES", string.Join(",", picks), "upgrade: priority, then core, max 3");
    Same(0, Silent("STRIKE_SILENT").UpgradePicks(new[] { "STRIKE_SILENT" }).Count, "upgrade: no build, no picks");
}

static void TestArch_Relic()
{
    var path = Silent("DEADLY_POISON", "NOXIOUS_FUMES");
    Same("★ усиливает Яд в бокале", path.RecommendRelic("SNECKO_SKULL")?.Text, "relic of the path");
    Check(path.RecommendRelic("KUNAI") == null, "relic of another archetype");
    Check(Silent("BLADE_DANCE").RecommendRelic("KUNAI") == null, "no path, no relic hint");
}

static void TestArch_RealFile()
{
    var dir = new DirectoryInfo(AppContext.BaseDirectory);
    while (dir != null && !File.Exists(Path.Combine(dir.FullName, "SpireHelper", "SpireHelper", "data", "archetypes.json"))) dir = dir.Parent;
    Check(dir != null, "archetypes.json not found");
    var data = ArchetypeData.Parse(File.ReadAllText(Path.Combine(dir!.FullName, "SpireHelper", "SpireHelper", "data", "archetypes.json")));
    Check(data.Characters.Count == 6 && data.Characters.Values.All(l => l.Count > 0 && l.All(a => a.Cards.Count > 0)), "real file parsed");
    // Every card that summons Osty belongs to the summon build.
    var necro = new Archetypes(data, "NECROBINDER", new[] { "CALCIFY", "RATTLE" }, TestLoc.Eng);
    foreach (var id in new[] { "AFTERLIFE", "INVOKE", "SPUR", "CLEANSE" })
        Check(necro.Recommend(id) is { Stars: 1 } r && r.Short == "★ " + r.Name, $"summon build: {id}");
    Check(necro.Recommend("COUNTDOWN") is { Stars: 0 } off && off.Short == off.Name, "off build: name only");
}

static void TestLoc_English()
{
    var en = TestLoc.Eng;
    Same("DEATH (Doom)", HpPreview.Format(DamageEstimate.Compute(5, 0, 0, 20, 15, false), 20, false, en).Warning, "en doom");
    Same("Dies before acting", en("SPIREHELPER.ui.dot_dies_first"), "en dot");
    var path = new Archetypes(TestData(), "SILENT", new[] { "DEADLY_POISON", "NOXIOUS_FUMES", "BACKFLIP" }, en);
    Same("\u2605 Poison \u00b7 you have 3", path.Recommend("BOUNCING_FLASK")?.Text, "en path card");
    Same("\u2605\u2605 Poison \u2014 priority", path.Recommend("BLUR")?.Text, "en priority");
    Same("off-build (Shivs)", path.Recommend("BLADE_DANCE")?.Text, "en off-path");
    Same("\u2605 boosts Poison", path.RecommendRelic("SNECKO_SKULL")?.Text, "en relic");
    Same("Attacks 3 \u00b7 Skills 2 \u00b7 Powers 1 \u00b7 Other 0", en.F("SPIREHELPER.ui.deck_types", ("attacks", 3), ("skills", 2), ("powers", 1), ("other", 0)), "en deck types");
}

// Every language has exactly the keys of eng, the same {placeholders} per key, no empty text; the C hint keeps the letter C.
static void TestLoc_SameKeysInAllLanguages()
{
    var eng = TestLoc.Load("eng");
    var langs = TestLoc.Languages();
    Same(16, langs.Count, "16 languages");
    foreach (var lang in langs)
    {
        var table = TestLoc.Load(lang);
        Check(table.Keys.ToHashSet().SetEquals(eng.Keys), $"{lang}: key set differs from eng: missing [{string.Join(", ", eng.Keys.Except(table.Keys))}], extra [{string.Join(", ", table.Keys.Except(eng.Keys))}]");
        foreach (var (key, text) in table)
        {
            Check(!string.IsNullOrWhiteSpace(text), $"{lang}: empty {key}");
            Check(TestLoc.Placeholders(text).SetEquals(TestLoc.Placeholders(eng[key])), $"{lang}: placeholders of {key} differ from eng: {text}");
        }
        Check(table["SPIREHELPER-SHOW_DECK_BREAKDOWN.title"].Contains('C'), $"{lang}: deck breakdown title must name the key C");
    }
    Same(102, eng.Count, "key count");
}

static void TestPlayCount_Badge()
{
    Check(PlayCount.Badge(0) == null, "badge: 0");
    Check(PlayCount.Badge(1) == null, "badge: 1");
    Same("x2", PlayCount.Badge(2), "badge: 2");
    Same("x4", PlayCount.Badge(4), "badge: 4");
}

static void TestPotionOdds_Percent()
{
    Same(40, PotionOdds.Percent(0.4f, false, false), "potion: base");
    Same(53, PotionOdds.Percent(0.4f, true, false), "potion: elite 52.5 rounds away from zero");
    Same(100, PotionOdds.Percent(0.95f, true, false), "potion: clamp high");
    Same(0, PotionOdds.Percent(-0.1f, false, false), "potion: clamp low");
    Same(100, PotionOdds.Percent(0.3f, false, true), "potion: forced");
}

static void TestRareCardOdds()
{
    // Offsets rise by growth after every non-rare card; negative odds never roll rare.
    Same(0, RareCardOdds.Percent(-0.05f, 0.03f, 0.01f), "rare: start of run");
    Same(12, RareCardOdds.Percent(0f, 0.03f, 0.01f), "rare: 1 - .97*.96*.95");
    Same(51, RareCardOdds.Percent(0.1f, 0.1f, 0.01f), "rare: elite, 1 - .8*.79*.78");
    Same(81, RareCardOdds.Percent(0.4f, 0.03f, 0.01f), "rare: offset capped at 0.4");
    Same(100, RareCardOdds.Percent(0.95f, 0.1f, 0.01f), "rare: clamp high");
    Same(6, RareCardOdds.Percent(0.0f, 0.0149f, 0.005f), "rare: scarcity ascension");
}

static void TestRestHeal()
{
    Same((24, 54), RestHeal.Apply(24m, 30, 80), "heal: plain");
    Same((10, 80), RestHeal.Apply(24m, 70, 80), "heal: clamped to max");
    Same((23, 53), RestHeal.Apply(23.1m, 30, 77), "heal: fractional amount truncates like the game");
    Same((0, 80), RestHeal.Apply(24m, 80, 80), "heal: full");
}

static HashSet<UnknownRoom> Rooms(params UnknownRoom[] r) => r.ToHashSet();

static string Unknown(IReadOnlyList<(UnknownRoom, float)> odds, HashSet<UnknownRoom> allowed) =>
    string.Join(",", UnknownRoomOdds.Compute(odds, allowed).Select(o => $"{o.Room}:{o.Pct}"));

static void TestUnknownRoomOdds()
{
    var start = new (UnknownRoom, float)[] { (UnknownRoom.Monster, 0.1f), (UnknownRoom.Elite, -1f), (UnknownRoom.Treasure, 0.02f), (UnknownRoom.Shop, 0.03f) };
    var all = Rooms(UnknownRoom.Monster, UnknownRoom.Elite, UnknownRoom.Treasure, UnknownRoom.Shop, UnknownRoom.Event);
    Same("Monster:10,Shop:3,Treasure:2,Event:85", Unknown(start, all), "unknown: base odds, negative elite never rolls");
    all.Remove(UnknownRoom.Shop);
    Same("Monster:10,Treasure:2,Event:88", Unknown(start, all), "unknown: shop blacklisted");
    Same("Shop:3,Treasure:2,Event:95", Unknown(start, Rooms(UnknownRoom.Treasure, UnknownRoom.Shop, UnknownRoom.Event)), "unknown: Juzu Bracelet");
    Same("Event:100", Unknown(start, Rooms(UnknownRoom.Event)), "unknown: only events");
    var grown = new (UnknownRoom, float)[] { (UnknownRoom.Monster, 0.7f), (UnknownRoom.Elite, 0.2f), (UnknownRoom.Treasure, 0.5f), (UnknownRoom.Shop, 0.03f) };
    Same("Monster:70,Elite:20,Treasure:10", Unknown(grown, Rooms(UnknownRoom.Monster, UnknownRoom.Elite, UnknownRoom.Treasure, UnknownRoom.Shop, UnknownRoom.Event)), "unknown: running total passes 1");
    Same("Treasure:100", Unknown(new (UnknownRoom, float)[] { (UnknownRoom.Treasure, 0f), (UnknownRoom.Shop, 0f) }, Rooms(UnknownRoom.Shop, UnknownRoom.Treasure)), "unknown: no Event falls back to lowest room");
    Same(null, UnknownRoomOdds.FirstRunOverride(5, 0), "first run: veterans use normal odds");
    Same(UnknownRoom.Event, UnknownRoomOdds.FirstRunOverride(0, 1), "first run: second ? is an event");
    Same(UnknownRoom.Monster, UnknownRoomOdds.FirstRunOverride(0, 2), "first run: third ? is a fight");
    Same(null, UnknownRoomOdds.FirstRunOverride(0, 3), "first run: later normal");
    Same("Fight 10% \u00b7 Shop 3% \u00b7 Event 87%", UnknownRoomOdds.Format(new[] { (UnknownRoom.Monster, 10), (UnknownRoom.Shop, 3), (UnknownRoom.Event, 87) }, TestLoc.Eng), "unknown: format");
}

// Every literal SPIREHELPER key written in the code (UI, Logic) exists.
static void TestLoc_KeysUsedByCodeExist()
{
    var eng = TestLoc.Load("eng");
    var code = Path.Combine(TestLoc.Root(), "SpireHelper", "SpireHelperCode");
    var used = Directory.GetFiles(code, "*.cs", SearchOption.AllDirectories)
        .SelectMany(f => System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(f), "\"(SPIREHELPER\\.(?:ui|map|mod_title)[A-Za-z_.]*)\"").Select(m => m.Groups[1].Value))
        .ToHashSet();
    Check(used.Count >= 24, "found keys in code: " + used.Count);
    foreach (var key in used) Check(eng.ContainsKey(key), $"key used in code is missing from eng: {key}");
    // No Cyrillic string literals left in the code (comments are fine).
    foreach (var f in Directory.GetFiles(code, "*.cs", SearchOption.AllDirectories))
        foreach (var line in File.ReadAllLines(f))
            Check(!System.Text.RegularExpressions.Regex.IsMatch(line.Split("//")[0], "[\u0400-\u04FF]"), $"Cyrillic literal in {Path.GetFileName(f)}: {line.Trim()}");
}

// Every toggle and settings section has a label, every label a toggle, and every toggle is read by some feature.
static void TestLoc_Settings()
{
    var code = Path.Combine(TestLoc.Root(), "SpireHelper", "SpireHelperCode");
    string config = File.ReadAllText(Path.Combine(code, "SpireHelperConfig.cs"));
    var toggles = System.Text.RegularExpressions.Regex.Matches(config, @"static bool (\w+)").Select(m => m.Groups[1].Value).ToList();
    var sections = System.Text.RegularExpressions.Regex.Matches(config, "ConfigSection\\(\"(\\w+)\"").Select(m => m.Groups[1].Value);
    var expected = toggles.Concat(sections)
        .Select(n => $"SPIREHELPER-{System.Text.RegularExpressions.Regex.Replace(n, "(?<!^)([A-Z])", "_$1").ToUpperInvariant()}.title").ToHashSet();
    var labels = TestLoc.Load("eng").Keys.Where(k => k.StartsWith("SPIREHELPER-")).ToHashSet();
    Check(expected.SetEquals(labels), $"settings labels: missing [{string.Join(", ", expected.Except(labels))}], extra [{string.Join(", ", labels.Except(expected))}]");
    string all = string.Concat(Directory.GetFiles(code, "*.cs", SearchOption.AllDirectories).Select(File.ReadAllText));
    foreach (var toggle in toggles) Check(all.Contains("SpireHelperConfig." + toggle), "toggle is never read: " + toggle);
}

// Every archetype of the real archetypes.json has a name in every language.
static void TestLoc_ArchetypeNames()
{
    var data = ArchetypeData.Parse(File.ReadAllText(Path.Combine(TestLoc.Root(), "SpireHelper", "SpireHelper", "data", "archetypes.json")));
    var wanted = data.Characters.SelectMany(c => c.Value.Select(a => $"SPIREHELPER.arch.{c.Key}.{a.Id}")).ToList();
    Same(33, wanted.Count, "archetype count");
    foreach (var lang in TestLoc.Languages())
    {
        var table = TestLoc.Load(lang);
        foreach (var key in wanted) Check(table.ContainsKey(key), $"{lang}: no archetype name {key}");
    }
}


TestSmoke();
TestLethal();
TestDrawPile_GroupsAndSorts(pileInput, pileExpected);
TestDrawPile_OrderIndependent(pileInput, pileExpected);
TestDrawPile_Empty();
TestDamage_Basic();
TestDamage_BlockDoesNotReduceUnblockable();
TestDamage_Safe();
TestDamage_Lethal();
TestDamage_Doom();
TestDamage_PetSoaksAttacks();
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
TestMapPaths_Rows();
TestTagLayout();
TestDeck_Counts();
TestDeck_Empty();
TestTags();
TestDotForecast();
TestArch_ThresholdAndTie();
TestArch_RecommendTexts();
TestArch_PriorityNeedsMin();
TestArch_InDeck();
TestArch_UpgradePicks();
TestArch_Relic();
TestArch_RealFile();
TestPlayCount_Badge();
TestPotionOdds_Percent();
TestRareCardOdds();
TestRestHeal();
TestUnknownRoomOdds();
TestLoc_English();
TestLoc_SameKeysInAllLanguages();
TestLoc_KeysUsedByCodeExist();
TestLoc_ArchetypeNames();
TestLoc_Settings();
Console.WriteLine("ALL PASSED");

record MapNode(string Name, MapRoom Room, params MapNode[] Next);

static class TestLoc
{
    public static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "SpireHelper", "SpireHelper", "data", "archetypes.json"))) dir = dir.Parent;
        return dir?.FullName ?? throw new Exception("repo root not found");
    }

    static string LocDir() => Path.Combine(Root(), "SpireHelper", "SpireHelper", "localization");

    public static List<string> Languages() =>
        Directory.GetDirectories(LocDir()).Select(d => Path.GetFileName(d)!).OrderBy(n => n).ToList();

    public static Dictionary<string, string> Load(string lang) =>
        System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(Path.Combine(LocDir(), lang, "settings_ui.json")))!;

    public static HashSet<string> Placeholders(string text) =>
        System.Text.RegularExpressions.Regex.Matches(text, "\\{(\\w+)\\}").Select(m => m.Groups[1].Value).ToHashSet();

    static Tr From(string lang)
    {
        var eng = Load("eng");
        var table = Load(lang);
        return key => table.TryGetValue(key, out var v) ? v : eng[key]; // same fallback as the game: English per key
    }

    public static readonly Tr Rus = From("rus");
    public static readonly Tr Eng = From("eng");
}
