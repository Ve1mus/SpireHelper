# SpireHelper

Мод-подсказчик для Slay the Spire 2 (соло и кооп).

План по этапам:
1. **Бой** — стопка добора на экране, входящий урон против брони, защита кнопки «Завершить ход».
2. **Колода** — разбивка по стоимости и типам, рекомендации карт и реликвий по архетипам.
3. **Кооп** — бафы/дебафы в руке союзника, рука союзника по наведению, синхронизация модов.
4. **Карта** — подсказка по путям (элитки, костры, магазины).

Дизайн: [docs/superpowers/specs](docs/superpowers/specs).

## Установка и сборка

Требования: [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) и Godot 4.5.1 .NET (mono). Путь к Godot задан в `SpireHelper/Directory.Build.props` (`GodotPath`, по умолчанию `$(HOME)/Applications/Godot_mono_4.5.1.app/Contents/MacOS/Godot`).

```sh
dotnet publish SpireHelper/SpireHelper.csproj
```

Команда собирает `SpireHelper.dll`, `SpireHelper.json` и `SpireHelper.pck` и кладёт их в папку `mods/SpireHelper` рядом с игрой:

- macOS: `~/Library/Application Support/Steam/steamapps/common/Slay the Spire 2/SlayTheSpire2.app/Contents/MacOS/mods/`
- Windows: `<Steam>/steamapps/common/Slay the Spire 2/mods/`

Если игра установлена в другом месте, передайте `-p:Sts2Path="<путь к папке игры>"`.

Мод помечен `affects_gameplay: false`, поэтому в коопе он нужен только тому, кто его поставил. Для меню настроек нужен мод [BaseLib](https://github.com/Alchyr/BaseLib-Unified) 3.4.10+ (ставится отдельно, остальным игрокам в коопе он не нужен). Переключатели функций и «общие сохранения с обычной игрой» — в настройках модов.

Тест логики (без игры): `dotnet run --project tests/SpireHelper.Tests`.
