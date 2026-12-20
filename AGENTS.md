# AGENTS.md

SpireHelper is a helper mod for Slay the Spire 2, for solo and co-op play. It is written in C# (.NET 9) on Godot 4.5.1 mono, with Harmony and BaseLib. Build and test commands are in [README.md](README.md#build-from-source). Releasing to the Steam Workshop is described in [workshop/README.md](workshop/README.md).

## Scope: display-only

The mod reads game state and draws UI. It never changes game state, and the manifest keeps `affects_gameplay: false`.

This matters for two reasons:
- In co-op, only the players who want the hints need the mod. Nobody else has to install it.
- `Patches/SharedSavesPatch.cs` keeps the player on their normal saves. It works only while no loaded mod affects gameplay.

Input shortcuts are fine when the action still goes through the game's own play path, for example `Patches/SingleEnemyTargetPatch.cs` (a lone enemy is the target without aiming). A feature that needs to write game state belongs in a different mod.

## Game API

The game has no public API docs. The source of truth is the game assembly itself:

```
<game>/SlayTheSpire2.app/Contents/Resources/data_sts2_macos_arm64/sts2.dll
```

Decompile it with `ilspycmd -p -o <out> sts2.dll`. The tool targets .NET 8, so set `DOTNET_ROLL_FORWARD=Major` to run it on .NET 9.

Prefer the game's own `Hook.*` methods over re-deriving a formula, for example `Hook.ModifyCardPlayCount` and `Hook.ModifyMerchantPrice`. Relics, powers and future content then stay covered for free.

Write features on the game's API. Code from other mods stays out of this repo, even when it does the same thing: their licenses are not ours. BetterSpire2 overlaps with this mod (HP forecast, `x2` badge), and the README tells users how to avoid duplicates.

## Code layout

- `SpireHelper/SpireHelperCode/Logic/` holds pure logic. It has no game types, and all text goes through the `Tr` delegate. It is unit-tested in `tests/SpireHelper.Tests` with console asserts; the run must end with `ALL PASSED`.
- The feature folders (`UI/`, `Map/`, `Deck/`, `Rewards/`, `Coop/`, `Patches/`) talk to the game. Harmony patches use attributes and are applied by `PatchAll` in `MainFile.cs`.
- A toggle is a `static bool` in `SpireHelperConfig.cs`. BaseLib shows it in the game's mod settings.

## Localization

A mod can only merge keys into tables the game already ships. So all mod text lives in a single table:

```
SpireHelper/SpireHelper/localization/<lang>/settings_ui.json
```

- **Key format:**
  - `SPIREHELPER-<PROPERTY_IN_SNAKE_CASE>.title` for toggle labels (BaseLib's convention);
  - `SPIREHELPER.<area>.<key>` for UI text, with `{name}` placeholders.
- **Languages:** every key exists in all 16: `eng rus deu fra ita pol tur spa esp ptb jpn kor zhs zht ind tha`.
- **Tests:** they check that every language has the same keys and placeholders as `eng`, that every key the code uses exists, and that `.cs` string literals contain no Cyrillic.

## Building and checking in game

- `dotnet build` copies the DLL and the manifest into the game's `mods/SpireHelper`. Text and asset changes live in the `.pck`, so they need `dotnet publish`.
- The game loads the local `mods/SpireHelper` copy rather than the Workshop one. Check which copy loaded in the log: `~/Library/Application Support/SlayTheSpire2/logs/godot.log`.
- Tests cover `Logic/` only. Label positions, node lookups and game API calls are verified in the game itself.
  - Launch: `open steam://rungameid/2868840`.
  - Quit: `osascript -e 'quit app id "com.megacrit.SlayTheSpire2"'`.
  - A healthy start logs `SpireHelper loaded` and a `shared saves:` line.

## Docs that describe features

The feature list exists in three places:
- `README.md`
- `README.ru.md`
- `workshop/description.txt` (English and Russian parts, Steam BBCode)

A feature change updates all three.

## Repository

- The repo is public. Paths in committed files use `~`, `$(HOME)` or `<game>`.
- `main` is protected, so changes land through a pull request. No approval is required.
- A release bumps `version` in `SpireHelper/SpireHelper.json` and sets `changeNote` in `workshop/workshop.json`.
