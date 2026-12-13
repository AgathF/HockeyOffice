# HockeyOffice · G31-start-v2

[Отчёт](REPORT.md) · [Инструкция интегратору](INTEGRATION.md) · [22 клуба](clubs-22.csv) · [Версии и отпечатки входов](versions.json)

Исследование на 01.08.2026 00:00 МСК. Ветка `research/g31-start-v2` продолжает [v1](https://github.com/AgathF/HockeyOffice/commit/03234b108314305f33939426e162543550b3952f). Проверены [0.41.5](https://github.com/AgathF/HockeyOffice/commit/527a3e11ab5c6cac89521134e228dcde43b79f09) и [P1](https://github.com/AgathF/HockeyOffice/commit/d8cad478f9bbdae72a86abb18d12224f955247ab). Публичная папка `review2` содержит код, схему, тесты и агрегаты. Архив хоста содержит также исходные снимки и построчные решения. Не передавайте архив клиентам и не включайте его в публичную сборку игры.

## Навигация по архиву

| Файлы | Содержимое |
|---|---|
| `cases-34.csv`, `case-sources.csv`, `side-queue.csv` | Все исключения, источники с датами и 11 нерешённых ID. Клуб относится к исходному игровому составу. Уверенность относится к выводу в строке |
| `ordinary.csv`, `deferred.csv` | Только обычный режим, показ стороны сейчас или при фактическом появлении |
| `pairs.csv`, `aliases.csv` | Четыре пары и неактивное сопоставление ID |
| `roles-152.csv`, `role-queue.csv`, `role-evidence.csv`, `year-check.csv` | Все рекомендации, остаток для archive, документы по ролям и сверка личностей. Для строгого остатка по этой группе отберите пустой `strict` |
| `changes.csv` | 119 решений по ID, режиму и полю. Повтор одного поля в двух сценариях не означает двух игроков |
| `strict/`, `archive/`, `evidence.sqlite` | Две независимые выборки и общая база с раздельными режимами |
| `inputs/` | Неизменённый ZIP v1 со своим снимком, P1, минимальные извлечения и ручная разметка с URL. Файлы `provenance.csv` и `SHA256.txt` фиксируют происхождение и содержимое |
| `validation/` | Четыре сравнения Import31, исходные карточки, проверки 10 обычных и 13 отложенных ID |
| `start/schema.sql`, `review2/schema.sql` | Схема v1 и расширение v2. Расширение применяется сборщиком к копии базы v1 |
| `SHA256.txt` | Контрольные суммы всех остальных файлов внутри ZIP |

CSV имеют заголовок и разделитель запятую, PSV используют вертикальную черту. Кодировка UTF-8. Внутри текстовых ячеек несколько ссылок разделены ` | `. У исходного `PublicPositions32.csv` свой формат P1. Ссылку `snapshot/case-refs.csv` в унаследованных описаниях ищите внутри `inputs/G31-start-v1.zip`. Собранные свидетельства также доступны в `case-sources.csv`.

## Проверка без сети

Рабочая среда — Windows, PowerShell 7, Python 3.12.14 со встроенными SQLite 3.53.1 и zlib 1.3.2. Другие версии SQLite могут давать иной двоичный файл. В чистой публичной копии команда `python -B review2/tests.py` выполняет автономные тесты на синтетических данных. Для полной проверки используйте закрытый архив хоста и свободное имя каталога. Не создавайте дополнительные файлы внутри распакованного пакета.

```powershell
$ErrorActionPreference = 'Stop'
$root = 'F:\KHL\Data-G31-v2'
$zip = Join-Path $root 'artifacts\G31-start-v2.zip'
$target = Join-Path $root 'private\unpacked-v2'
if (Test-Path -LiteralPath $target) { throw 'Choose a new directory' }
$expected = ((Get-Content -LiteralPath ($zip -replace '\.zip$', '.sha256') -Raw) -split '\s+')[0]
if ((Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash -ne $expected) { throw 'Digest' }
[IO.Compression.ZipFile]::ExtractToDirectory($zip,$target)
python -B "$target\review2\tests.py" $target
if ($LASTEXITCODE) { throw 'Verification failed' }
```

Проверка сверяет манифест, проверяет зафиксированные результаты игровых тестов и повторяет сборку данных в соседней временной папке. Для исходных тестов v1 извлеките вложенный архив отдельно и следуйте его README с Node.js 26.14.0. Сеть и правка входов не нужны.

## Повторное чтение двумя сборками

Нужны Git с обоими объектами игры, Roslyn и .NET Framework из среды HockeyOffice. Выполняйте из корня ветки v2 после предыдущего шага. Каталоги вывода должны быть новыми. Скрипт `probe.ps1` извлекает зафиксированные коммиты через `git archive`, компилирует проверки и задаёт временные HOCKEY_HOME, TMP и TEMP только для своих запусков.

```powershell
Set-Location -LiteralPath $root
python -B review2/build.py "$target\inputs" private\repeat-data
if ($LASTEXITCODE) { throw 'Build failed' }
& .\review2\probe.ps1 -GameRepo ..\Work-G32-View -Data "$target\inputs" -Package private\repeat-data -Run private\repeat-test
python -B review2/tests.py private\repeat-data private\repeat-test "$target\inputs"
if ($LASTEXITCODE) { throw 'Probe failed' }
python -B review2/pack.py "$target\inputs" private\repeat-data private\repeat-test private\repeat-zip\G31-start-v2.zip
if ($LASTEXITCODE) { throw 'Packaging failed' }
```

Для повторного извлечения из неизменённых рабочих источников используйте `python -B review2/capture.py .. private\repeat-test "$target\inputs" private\repeat-inputs`. Ручная разметка из шести PSV остаётся фиксированным входом. Проверка не запрашивает заново изменяемые веб-страницы. Изменение входов требует отдельной версии и проверки выводов.
