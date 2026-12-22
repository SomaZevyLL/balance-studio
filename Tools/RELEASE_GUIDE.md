# Публикация Balance Studio

Выполняйте команды из `D:\LocalExile`. При сбое обязательной проверки или нерешённом противоречии остановитесь до коммита и публикации.

## Структура

- В Git оставляйте `Server/*.cs`. Не добавляйте `mods.json`, `RawAccess`, `scratch/`, `.env`, DLL и проекты csproj. Не меняйте старые теги и релизы.
- Для каталога выпускайте `balance-studio-X.Y.Z.zip` с `mod.json` и всеми скриптами в корне. [Archives mods.py](https://github.com/LocalExile/Archives/blob/2cb219fd2fd165ead5074123785c47a1dd3493b0/catalogue/mods.py#L421) проверяет исходники и пакет. [discover.py](https://github.com/LocalExile/Archives/blob/2cb219fd2fd165ead5074123785c47a1dd3493b0/catalogue/discover.py#L286) выбирает ровно один загруженный ZIP по точному имени. Второй ZIP с суффиксом `-manual` разрешён. К каждому прикладывайте одноимённый файл `.zip.sha256`.
- [Waypoint](https://github.com/LocalExile/Waypoint/blob/3484f4e43beaecd80e1058bc85478b2e48aaaefc/src/Launcher.Core/ModRepository.cs#L766) сохраняет относительные пути после снятия общей папки-обёртки. Скриптовый мод попадает в `Mods/Binaries/balance-studio/`. [Gateway](https://github.com/LocalExile/LocalExile/blob/36df93568/src/GameServer.Gateway/Modding/ModScripts.cs#L30) собирает файлы верхнего уровня и `Server/`. Для ручной установки распакуйте только `-manual.zip` в пустую папку мода. Не дублируйте скрипты. `mod.json` остаётся в корне. Включите мод в лиге по README.

## До коммита

1. Сохраните все изменяемые файлы и внешний упаковщик в отдельную датированную папку `D:\LocalExile_backups`. Сверьте копии. Не трогайте живые настройки и сейвы.
2. Проверьте актуальные правила Archives и Waypoint. Обновите версию в mod.json, README и именах архивов. Подготовьте двуязычный RELEASE_NOTES_X.Y.Z.md в папке выпуска и проверьте изменения в игре.
3. Укажите каталог актуальной копии Archives в `$archives`. Выполните команды по одной, проверяя код 0.

```powershell
$m = 'Mods/Binaries/balance-studio'
$v = (Get-Content "$m/mod.json" -Raw -Encoding UTF8 | ConvertFrom-Json).version
$tag = "balance-studio-v$v"
$d = "D:\LocalExile_backups\releases\balance-studio-$v"
powershell -NoProfile -ExecutionPolicy Bypass -File D:\LocalExile_backups\releases\package-balance-studio.ps1 -ModDir $m -Version $v -OutDir $d
$env:BS_RELEASE_ZIP = "$d/balance-studio-$v.zip"
$env:BS_LEAGUE_SHOTS = $d
$env:BS_CHECK_HTTP = '1'
$env:BS_TOOLS_BROWSER = '1'
$env:BS_FILTER_BROWSER = '1'
node Mods/Binaries/balance-studio/Tools/verify-web.js
powershell -NoProfile -ExecutionPolicy Bypass -File Mods/Binaries/balance-studio/Tools/verify-mod.ps1
python "$archives/catalogue/discover.py" check --local $m --zip $env:BS_RELEASE_ZIP
git -C $m status --short
git -C $m diff --stat
git -C $m diff --check
```

4. С BS_RELEASE_ZIP проверка распаковывает ZIP во временную папку, сверяет скрипты с Server/ и компилирует через Gateway Roslyn. Требуются 0 ошибок, 0 предупреждений, выполненные HTTP и Chrome и `RESULT: ALL CHECKS PASSED`. Сравните содержимое обоих ZIP с учётом Server/. Просмотрите скриншоты RU/EN. Проверьте SHA-256.
5. Добавьте только проверенные пути через git add. Проверьте `git -C $m diff --cached --stat`, адрес origin, ветку main и отсутствие нового тега на сервере.

## Публикация и контроль

Только с разрешением владельца. Замените текст коммита английским описанием изменений.

```powershell
$repo = 'SomaZevyLL/balance-studio'
git -C $m commit -m "fix: describe the verified changes"
git -C $m tag -a $tag -m "Balance Studio v$v"
git -C $m push --atomic origin main "refs/tags/$tag"
$z = $env:BS_RELEASE_ZIP
$manual = "$d/balance-studio-$v-manual.zip"
gh release create $tag $z "$z.sha256" $manual "$manual.sha256" -R $repo --title "Balance Studio v$v" --notes-file "$d/RELEASE_NOTES_$v.md" --draft=false --prerelease=false --latest --verify-tag
python "$archives/catalogue/discover.py" check $repo
gh release view $tag -R $repo --json tagName,isDraft,isPrerelease,assets,url
Get-FileHash $z,"$z.sha256",$manual,"$manual.sha256" -Algorithm SHA256
```

Сверьте каждый digest с локальным SHA-256, latest, тег и коммит. Проверьте сохранность предыдущих версий. Удалите только созданные этой задачей временные каталоги после проверки их абсолютных путей и содержимого. Сохраните бэкап, артефакты и журнал.
