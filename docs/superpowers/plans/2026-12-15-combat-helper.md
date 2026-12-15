# SpireHelper — боевая часть: план реализации

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** мод SpireHelper для Slay the Spire 2: стопка добора слева, плашка входящего урона, защита кнопки «Завершить ход».

**Architecture:** C#-мод из шаблона `alchyrsts2mod`, без BaseLib. Чистая логика (группировка стопки, расчёт урона, правила кнопки) — в `Logic/` без ссылок на игру, покрыта консольным тестом. Чтение состояния игры — в `Game/`, UI — Godot-узлы, создаваемые кодом в `UI/`, подключение — Harmony-патчи в `Patches/`.

**Tech Stack:** .NET 9, Godot.NET.Sdk 4.5.1, Harmony (из игры), игра v0.115.0.

**Spec:** `docs/superpowers/specs/2026-12-15-combat-helper-design.md` — читать целиком перед началом.

## Global Constraints

- Окружение: `export DOTNET_ROOT=$HOME/.dotnet PATH=$HOME/.dotnet:$PATH`. Godot: `$(HOME)/Applications/Godot_mono_4.5.1.app/Contents/MacOS/Godot`.
- Декомпилированный код игры (только чтение, для сверки API): `/private/tmp/claude-501/s/899913361541/scratchpad/sts2src`.
- id мода `SpireHelper`, `affects_gameplay: false`, `dependencies: []`, без `Alchyr.Sts2.BaseLib`.
- Никогда не показывать реальный порядок стопки добора.
- Тексты UI — по-русски, строками в коде.
- В репозиторий не попадают абсолютные пути с именем пользователя (репо публичный): только `$(HOME)`.
- Все C#-классы, наследующие Godot `Node`, — `partial`; в `Initialize` вызвать `Godot.Bridge.ScriptManagerBridge.LookupScriptsInAssembly(assembly)`.
- Не коммитить в `main`, работать в ветке `feat/combat-helper` (текущий ворктри). Не пушить.

## Review Focus

1. Стартовый добор/сброс энергии в начале хода не должны блокировать кнопку и не должны отменять ход — тест `Guard_IgnoresOutsidePlayPhase`.
2. Нажатие «Отменить» во время 1-секундного блока проходит — тест `Guard_UndoAllowedDuringLock`.
3. Две копии одной карты с разным улучшением группируются отдельно, порядок вывода не зависит от порядка входа — тест `DrawPile_OrderIndependent`.
4. Броня больше блокируемого урона не даёт отрицательного урона, а урон мимо брони всё равно проходит — тест `Damage_BlockDoesNotReduceUnblockable`.
5. Конец боя / выход в меню посреди хода не оставляет подписок на события игры (утечка, исключения в следующем бою) — проверка в Task 5 Step 4 по логу.

---

### Task 1: Каркас мода и тестового проекта

**Files:**
- Create: `SpireHelper/` (шаблон), `SpireHelper/SpireHelper.sln`
- Modify: `SpireHelper/SpireHelper.json`, `SpireHelper/SpireHelper.csproj`, `SpireHelper/Directory.Build.props`, `SpireHelper/SpireHelperCode/MainFile.cs`
- Create: `tests/SpireHelper.Tests/SpireHelper.Tests.csproj`, `tests/SpireHelper.Tests/Program.cs`

**Interfaces:**
- Produces: `MainFile.ModId = "SpireHelper"`, `MainFile.Logger`, `static void MainFile.Log(string line)` — пишет в `MainFile.Logger.Info` и `ModStorage.For(ModId).WriteLog`.
- Produces: тест-раннер — `Program.cs` вызывает статические `Test*`-методы и печатает `ALL PASSED`, при провале — исключение и ненулевой код.

- [ ] **Step 1:** В корне ворктри: `dotnet new alchyrsts2mod --ModAuthor Ve1mus -o SpireHelper`; `cd SpireHelper && dotnet new sln -n SpireHelper --format sln && dotnet sln add SpireHelper.csproj`.
- [ ] **Step 2:** Манифест: `description` «Подсказки в бою: стопка добора, входящий урон, защита кнопки конца хода», `version` `v0.1.0`, `dependencies: []`, `affects_gameplay: false`. В csproj удалить `PackageReference Alchyr.Sts2.BaseLib` и цель `UpdateDependencyVersions`. В `Directory.Build.props` — `<GodotPath>$(HOME)/Applications/Godot_mono_4.5.1.app/Contents/MacOS/Godot</GodotPath>`.
- [ ] **Step 3:** `MainFile.Initialize`: `LookupScriptsInAssembly`, `new Harmony(ModId).PatchAll(assembly)`, `Log("SpireHelper loaded")`.
- [ ] **Step 4:** Тестовый проект: консольный `net9.0`, `<Compile Include="../../SpireHelper/SpireHelperCode/Logic/**/*.cs" />`, без ссылок на игру. `Program.cs` пока с одним `TestSmoke()` (assert true).
- [ ] **Step 5:** Проверка: `dotnet build SpireHelper/SpireHelper.csproj` → `Build succeeded`, файлы в `…/MacOS/mods/SpireHelper/`; `dotnet run --project tests/SpireHelper.Tests` → `ALL PASSED`.
- [ ] **Step 6:** Commit `chore: scaffold SpireHelper mod and logic tests`.

### Task 2: Логика — стопка, урон, правила кнопки

**Files:**
- Create: `SpireHelper/SpireHelperCode/Logic/DrawPileSummary.cs`, `Logic/DamageEstimate.cs`, `Logic/EndTurnGuard.cs`
- Test: `tests/SpireHelper.Tests/Program.cs`

**Interfaces:**
- Produces:
  - `record CardInfo(string Name, int Cost)` — `Name` уже с «+» для улучшенных; `Cost < 0` — неиграбельные/X.
  - `record DrawPileLine(string Name, int Cost, int Count)`;
    `static IReadOnlyList<DrawPileLine> DrawPileSummary.Summarize(IEnumerable<CardInfo> cards)` — группировка по (Name, Cost), сортировка: сначала `Cost >= 0` по возрастанию, затем `Cost < 0`; внутри — по `Name` (`StringComparer.CurrentCulture`).
  - `enum DamageSeverity { Safe, Normal, Lethal }`;
    `record DamageEstimate(int Blockable, int Unblockable, int Block, int HpLoss, DamageSeverity Severity, bool DoomLethal, bool HasUnknown)`;
    `static DamageEstimate DamageEstimate.Compute(int blockable, int unblockable, int block, int currentHp, int doom, bool hasUnknown)` — `HpLoss = max(0, blockable − block) + unblockable`; `Safe` если `HpLoss == 0`, `Lethal` если `HpLoss >= currentHp`, иначе `Normal`; `DoomLethal = doom > 0 && currentHp − HpLoss <= doom`.
  - `enum GuardAction { None, UndoEndTurn, Lock }`;
    `class EndTurnGuard` с `const double LockSeconds = 1.0`,
    `GuardAction OnResourceGained(bool inPlayPhase, bool iAmReady, bool allReady, bool canBackOut, double now)`,
    `bool IsEndBlocked(double now, bool iAmReady)`.
    Правила: вне Play-фазы → `None`; `iAmReady && !allReady && canBackOut` → `UndoEndTurn`; `iAmReady` иначе → `None`; `!iAmReady` → `Lock` и блок до `now + LockSeconds`. `IsEndBlocked` → `false`, если `iAmReady` (это «Отменить»), иначе `now < lockUntil`.

- [ ] **Step 1: тесты** в `Program.cs`:
  - `DrawPile_GroupsAndSorts`: вход `[Удар(1), Защита(1), Удар(1), Бэш(2), Ожог(-1), Удар+(1)]` → `[Защита 1 ×1, Удар 1 ×2, Удар+ 1 ×1, Бэш 2 ×1, Ожог -1 ×1]`.
  - `DrawPile_OrderIndependent`: тот же вход в обратном порядке → тот же результат.
  - `DrawPile_Empty`: пустой вход → пустой список.
  - `Damage_Basic`: `Compute(27, 0, 10, 50, 0, false)` → `HpLoss 17, Normal`.
  - `Damage_BlockDoesNotReduceUnblockable`: `Compute(12, 4, 15, 50, 0, false)` → `HpLoss 4, Normal`.
  - `Damage_Safe`: `Compute(12, 0, 15, 50, 0, false)` → `HpLoss 0, Safe`.
  - `Damage_Lethal`: `Compute(30, 5, 0, 35, 0, false)` → `HpLoss 35, Lethal`.
  - `Damage_Doom`: `Compute(5, 0, 0, 20, 15, false)` → `DoomLethal true`; `Compute(5, 0, 0, 30, 15, false)` → `false`.
  - `Guard_IgnoresOutsidePlayPhase`: `OnResourceGained(false, false, false, true, 0)` → `None`, `IsEndBlocked(0.5, false)` → `false`.
  - `Guard_UndoWhenReady`: `OnResourceGained(true, true, false, true, 0)` → `UndoEndTurn`.
  - `Guard_NoUndoWhenAllReadyOrCantBackOut`: `(true, true, true, true, 0)` → `None`; `(true, true, false, false, 0)` → `None`.
  - `Guard_LockOneSecond`: `OnResourceGained(true, false, false, true, 10)` → `Lock`; `IsEndBlocked(10.5, false)` → `true`; `IsEndBlocked(11.01, false)` → `false`.
  - `Guard_UndoAllowedDuringLock`: после `Lock` в момент 10 → `IsEndBlocked(10.5, true)` → `false`.
- [ ] **Step 2:** `dotnet run --project tests/SpireHelper.Tests` → падает (типов нет).
- [ ] **Step 3:** Реализовать три файла по сигнатурам выше.
- [ ] **Step 4:** `dotnet run --project tests/SpireHelper.Tests` → `ALL PASSED`; `dotnet build SpireHelper/SpireHelper.csproj` → `Build succeeded`.
- [ ] **Step 5:** Commit `feat: pure logic for draw pile, damage estimate, end-turn guard`.

### Task 3: Чтение состояния игры

**Files:**
- Create: `SpireHelper/SpireHelperCode/Game/CombatReader.cs`

**Interfaces:**
- Consumes: `CardInfo`, `DamageEstimate` (Task 2).
- Produces:
  - `static IReadOnlyList<CardInfo> CombatReader.DrawPile(Player me)` — из `PileType.Draw.GetPile(me).Cards`; имя — отображаемое название карты (как в игре, с «+» для улучшенных — сверить по `CardModel`), стоимость — текущая энергостоимость, `-1` для неиграбельных и X.
  - `record DamageSources(int Blockable, int Unblockable, bool HasUnknown, int Doom, IReadOnlyList<string> Extra)` — `Extra` — подписи источников не от атак, «Ожог 2», «Яд 4» (суммировать одинаковые).
  - `static DamageSources CombatReader.Damage(CombatState state, Player me)`.

Состав `Damage` (значения и классы — из спеки, раздел «Входящий урон»):
- атаки: по `state.Enemies` где `IsAlive`, по `Monster.NextMove.Intents` → `AttackIntent.GetTotalDamage(state.Allies, enemy)` в `Blockable`; `HiddenIntent`/`UnknownIntent` → `HasUnknown = true`;
- карты в руке с `HasTurnEndInHandEffect`: `DynamicVars` содержит Damage → `Blockable`; HpLoss → `Unblockable`; `Regret` → число карт в руке в `Unblockable`; прочие (Shame, Doubt, Debt) — пропуск;
- эффекты на `me.Creature`: `ConstrictPower`, `DisintegrationPower`, `MagicBombPower` → `Amount` в `Blockable`; `DemisePower` → `Amount` в `Unblockable`; `PoisonPower.CalculateTotalDamageNextTurn()` → `Unblockable`; `CrimsonMantlePower`, `InfernoPower` → их `DamageVar.BaseValue` в `Unblockable`; `DoomPower` → `Doom = Amount`.
- Каждый источник — одна запись в одной таблице/switch в этом файле (по спеке «список живёт в одном месте»).

- [ ] **Step 1:** Сверить по декомпиляту точные имена: свойство названия карты и стоимости в `CardModel`, доступ к `DynamicVars.Damage`/`HpLoss`, `Creature.GetPower<T>()`, `LocalContext.GetMe`.
- [ ] **Step 2:** Реализовать `CombatReader`.
- [ ] **Step 3:** `dotnet build` → `Build succeeded`, без предупреждений nullable в новом файле.
- [ ] **Step 4:** Commit `feat: read draw pile and incoming damage sources from combat state`.

### Task 4: UI — оверлей, стопка, плашка урона

**Files:**
- Create: `SpireHelper/SpireHelperCode/UI/CombatOverlay.cs`, `UI/DrawPilePanel.cs`, `UI/DamagePanel.cs`
- Create: `SpireHelper/SpireHelperCode/Patches/CombatOverlayPatch.cs`

**Interfaces:**
- Consumes: `CombatReader` (Task 3), `DrawPileSummary`, `DamageEstimate` (Task 2).
- Produces: `partial class CombatOverlay : Control` с `static CombatOverlay Attach(Node parent, CombatState state)`; свойства `CombatState State`, `Player Me`; обновляет панели в `_Process` раз в 0.25 с. Task 5 добавляет в него охрану кнопки.

- [ ] **Step 1:** Патч: Harmony Postfix на `NEndTurnButton.Initialize(CombatState state)` → `CombatOverlay.Attach(NCombatRoom.Instance.Ui, state)` (не дублировать, если уже есть дочерний `CombatOverlay`). Оверлей — во весь экран, `MouseFilter = Ignore`.
- [ ] **Step 2:** `DrawPilePanel` (по спеке, раздел «Стопка добора слева»): заголовок «Добор (N)», строки «Название ×K» (×1 не писать), «Добор пуст», `ScrollContainer`, левый край, между верхней панелью и рукой; `MouseFilter` панели — `Stop` только для прокрутки.
- [ ] **Step 3:** `DamagePanel` (раздел «Входящий урон»): строка «⚔ {Blockable}{ +Unblockable если > 0}{+? если HasUnknown} · 🛡 {Block} → −{HpLoss}» (при `HpLoss == 0` — «→ 0»), вторая строка — `Extra` через « · »; цвет: Safe зелёный, Lethal красный, иначе белый; `DoomLethal` → красный и «☠ Doom». Позиция — над узлом персонажа `NCombatRoom.Instance.GetCreatureNode(Me.Creature)`. Видна только когда `Me.PlayerCombatState.Phase == PlayerTurnPhase.Play`.
- [ ] **Step 4:** `dotnet build` → `Build succeeded`; запустить игру, начать бой: в логе мода `SpireHelper loaded`, слева список добора, над персонажем плашка; сыграть «Защиту» — броня в плашке растёт. Скриншот.
- [ ] **Step 5:** Commit `feat: combat overlay with draw pile list and incoming damage`.

### Task 5: Охрана кнопки «Завершить ход»

**Files:**
- Modify: `SpireHelper/SpireHelperCode/UI/CombatOverlay.cs`
- Create: `SpireHelper/SpireHelperCode/Patches/EndTurnGuardPatch.cs`

**Interfaces:**
- Consumes: `EndTurnGuard`, `GuardAction` (Task 2); `CombatOverlay.State/Me` (Task 4).
- Produces: `static CombatOverlay? CombatOverlay.Current` (живой оверлей или `null`).

- [ ] **Step 1:** В `CombatOverlay`: подписка в `_EnterTree`, отписка в `_ExitTree` на `Me.PlayerCombatState.EnergyChanged` (только `new > old`) и `PileType.Hand.GetPile(Me).CardAdded`. На событие → `guard.OnResourceGained(Phase == Play, CombatManager.Instance.IsPlayerReadyToEndTurn(Me), CombatManager.Instance.AllPlayersReadyToEndTurn(), canBackOut, Time.GetTicksMsec()/1000.0)`; `canBackOut` — последнее значение из `CombatManager.Instance.PlayerEndedTurn(player, canBackOut)` для `Me` (подписка там же). `UndoEndTurn` → `RunManager.Instance.ActionQueueSynchronizer.RequestEnqueue(new UndoEndPlayerTurnAction(Me, Me.PlayerCombatState.TurnNumber))` и всплывающая надпись над кнопкой на 2 с: «Ход отменён: +N энергии» / «Ход отменён: + карта: {название}». `Lock` → кнопка `NEndTurnButton` полупрозрачная (`Modulate.A = 0.5`) до конца блока. Каждое действие → `MainFile.Log`.
- [ ] **Step 2:** Harmony Prefix на `NEndTurnButton.CallReleaseLogic()`: если `CombatOverlay.Current?.IsEndBlocked() == true` → `return false` и `MainFile.Log("end turn blocked")`.
- [ ] **Step 3:** `dotnet build` → `Build succeeded`; `dotnet run --project tests/SpireHelper.Tests` → `ALL PASSED`.
- [ ] **Step 4:** В игре (соло): начало хода — в логе нет `Lock`; сыграть карту на добор/энергию и сразу нажать E — в логе `end turn blocked`, через секунду ход завершается. Закончить бой и начать следующий — нет исключений в `godot.log`, нет повторных подписок (одна запись лога на событие).
- [ ] **Step 5:** Commit `feat: end-turn guard (auto-undo in co-op, 1s lock on gains)`.

### Task 6: Публикация мода локально и README

**Files:**
- Modify: `README.md`

- [ ] **Step 1:** `dotnet publish SpireHelper/SpireHelper.csproj` → в `…/MacOS/mods/SpireHelper/` есть `SpireHelper.dll`, `.json`, `.pck`.
- [ ] **Step 2:** README: раздел «Установка и сборка» — требования (.NET 9 SDK, Godot 4.5.1 .NET), `dotnet publish`, путь папки mods на macOS/Windows, что мод не нужен остальным игрокам в коопе.
- [ ] **Step 3:** Commit `docs: install and build instructions`.
