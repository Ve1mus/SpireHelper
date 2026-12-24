# SpireHelper

**English** · [Русский](README.ru.md)

A helper mod for Slay the Spire 2, solo and co-op. It only shows information and never changes how the game plays. In co-op, only the player who installed it needs it.

## Features

**Combat**
- Above each enemy: how much it will deal to you this turn, e.g. `−15`, or `?` when the intent is hidden.
- Above your character: an HP forecast, `88 (−3)` (current and loss) or `88 (85)` (current and after the turn). Counts block (also from Plating, Frost orbs and end-of-turn relics), Osty (it takes unblocked attack damage first), poison, burns and other cards in hand, and self-damage. Enemies that poison will kill before they act are not counted as attackers. Under the forecast, a small plate shows with icons what your own cards and powers will cost at the end of the turn: HP, debuffs, gold. Shows `DEATH` (in your game language) when the turn is lethal.
- Harmful cards in your hand (Burn, Decay, Doubt, Regret and similar) glow red and carry a red tab with what they will do at the end of the turn: HP loss, a debuff or gold. When one triggers, the screen edges flash red.
- Cards that put a debuff on an enemy have a purple tab with that debuff's icon on the top edge, everywhere the game draws a card: hand, rewards, shop, deck.
- Above an enemy with Poison or Doom: `Dies before acting`, `Dies at end of turn`, or how much HP is still missing for the kill.
- Above an enemy that can die this turn: `You can kill: 34/30` when the attacks in your hand are enough, or `Together you kill: 34/30` when it takes your attacks plus your teammates'. The first number is damage, the second is the enemy's HP and block. It counts attacks in hand that each player can pay for now, so real damage can be higher. Enemies that gain block when hit, limit the damage they take or come back to life get no mark.
- On the left, above the energy orb: the cards left in your draw pile, grouped by cost. It shows what is in the pile, not the draw order.
- Above each card in your hand that will be played more than once on its next play (Burst, Duplication and similar): a gold `x2` / `x3` badge.
- With a single enemy left, attacks don't need aiming: drag the card up and release it anywhere. The card is played the normal way, on that enemy.
- When a card asks you to pick cards from your hand, the choice is confirmed as soon as you have picked the maximum.
- End-turn guard for co-op: if you already ended your turn and a teammate gives you energy or a card, your end turn is cancelled. If you haven't ended it yet, the button is locked for one second so you don't misclick.
- Hover an enemy's debuff, status or card-debuff intent to see which debuff or status card it will apply (Weak, Frail, Dazed, Slimed and so on), using the game's own tips under the usual intent tip.

**Deck**
- Hold **C** for a deck breakdown by type (attacks, skills, powers) and by cost.
- Card rewards show a framed build hint below the card, with distinct styles for priority, in-build, and off-build picks. Shop cards show the same badge below the price. Cards you already own show `In deck: N`. Relics get a hint when they support your archetype, including relic choices in events such as the Ancients. On the upgrade screen (rest site smith, events), a line at the top names up to three cards of your build worth upgrading. Builds cover all six characters. The mod detects your archetype from the cards in your deck using [`archetypes.json`](SpireHelper/SpireHelper/data/archetypes.json).
- When a whole grid of cards is offered for your deck (the Blitz starting pick, Sealed Deck, event choices), each card that belongs to a build carries its name on top.

**Co-op**
- Hover a teammate to see their hand, energy and gold.
- A thought cloud above a teammate, tinted with their character's colour, shows what their hand can do for the party, with the game's icons and the amounts from the cards (upgrades included): debuffs for enemies (Vulnerable, Weak, Strength loss from Piercing Wail, Dark Shackles, Mangle and others, stuns), gifts to allies (block, energy, cards, Strength and so on) and other co-op cards. Debuffs that only pay off for their owner, such as Poison and Doom, are left out. An icon is dimmed when they cannot afford the card; hover it for the game's description.
- While you hold a card that gives an ally block (Lift, Rally and others): an HP forecast above every teammate, like the one above your own character, so you can see who needs it.
- Optional, off by default: a small cloud above your own card that is better played after a teammate's: attacks when a teammate holds Vulnerable, block cards when a teammate holds Weak.
- Teammates' potions next to their name in the player list; hover one to see what it does.

**Map**
- Hover a map node to see a parchment tooltip with a column of the map icons (elite, rest site, shop, unknown, chest, fight) and the most of each you can visit on a single path from it to the boss, without the rest site every path has right before the boss. The count is highlighted when it is the best among the nodes you can enter next; a zero is dimmed.
- On a shop point: the current card removal price, e.g. `Card removal: 100 gold`.
- On a fight or elite point: the chance of a potion reward, e.g. `Potion chance: 40%`, and of at least one rare card in the reward, e.g. `Rare card chance: 6%`.
- On an unknown room you can enter next: the odds of what it turns into, e.g. `Enemy 10% · Shop 3% · Treasure 2% · Event 85%`.
- On a rest site: how much resting heals, e.g. `Rest: +24 HP → 80/80`.

**Other**
- Every feature can be turned off in the mod configuration menu, where the toggles are grouped: combat, cards, co-op, deck, map, saves.
- Works alongside BetterSpire2. Both show an HP forecast and an `x2` badge and confirm card picks automatically, so turn these off in one of the mods to avoid duplicates.
- Shared saves: when none of the loaded mods affect gameplay, the game keeps using your normal saves instead of a separate modded save folder.

**Languages.** The mod's text follows the game language and is translated into all 16 languages the game offers: English, Russian, German, French, Italian, Polish, Turkish, Spanish (Spain), Spanish (Latin America), Portuguese (Brazil), Japanese, Korean, Simplified and Traditional Chinese, Indonesian and Thai. Anything missing falls back to English. Texts live in `SpireHelper/SpireHelper/localization/<lang>/settings_ui.json` (the game merges a mod's file into its own `settings_ui` table; keys start with `SPIREHELPER`). To fix or add a translation, edit that file and keep the same keys and `{placeholders}` as `eng`; the tests check it.

## Install

**Steam Workshop:** subscribe to [SpireHelper](https://steamcommunity.com/sharedfiles/filedetails/?id=3856939947) — Steam installs BaseLib with it. On Windows and macOS alike.

**Manually:** requires [BaseLib](https://github.com/Alchyr/BaseLib-StS2) 3.4.10 or newer (for the settings menu).

1. Download the `SpireHelper` folder (`SpireHelper.dll`, `SpireHelper.json`, `SpireHelper.pck`) and BaseLib.
2. Put both folders into the `mods` folder next to the game:
   - macOS: `~/Library/Application Support/Steam/steamapps/common/Slay the Spire 2/SlayTheSpire2.app/Contents/MacOS/mods/`
   - Windows: `<Steam>/steamapps/common/Slay the Spire 2/mods/`
3. Start the game and check that both mods are enabled in the mod configuration menu.

## Build from source

Requires the [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) and Godot 4.5.1 .NET (mono). The Godot path is set in `SpireHelper/Directory.Build.props` (`GodotPath`).

```sh
dotnet publish SpireHelper/SpireHelper.csproj
```

This builds the mod and copies it into the game's `mods/SpireHelper` folder. If the game is installed elsewhere, add `-p:Sts2Path="<game folder>"`.

Logic tests (no game needed):

```sh
dotnet run --project tests/SpireHelper.Tests
```

Design notes (in Russian): [docs/superpowers/specs](docs/superpowers/specs).

Publishing to the Steam Workshop: [workshop/README.md](workshop/README.md) (in Russian).

## License

[MIT](LICENSE).
