# Публикация в Мастерской Steam

Загрузка — официальным [ModUploader](https://github.com/megacrit/sts2-mod-uploader/releases) от MegaCrit (для Mac — `ModUploader-osx-arm64.zip`). Эта папка и есть его рабочая папка: `workshop.json`, `description.txt`, `image.png`, `previews/`, `content/`.

1. Собрать мод в `content/`: `workshop/pack.sh`
2. Запустить Steam и войти в аккаунт, который владеет игрой.
3. Загрузить: `<путь к ModUploader> upload -w workshop`
4. После первой загрузки появятся `mod_id.txt` и `uploaded_content.txt` — их нужно закоммитить, по ним следующие загрузки обновляют тот же предмет, а не создают новый.
5. Статус проверки модераторами: `<путь к ModUploader> status -w workshop`

Обновление: поднять `version` в `SpireHelper/SpireHelper.json`, вписать `changeNote` в `workshop.json`, повторить шаги 1 и 3.

`dependencies` — id BaseLib в Мастерской (3737335127, числом, без кавычек). Правила MegaCrit для модов: https://megacrit.com/sts2-mod-rules/
