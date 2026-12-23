# Как воспроизвести результаты RC13 Save

[Итог приёмки](README.md) · [Что считается полным сезоном](../Methods-v2.md) · [Версия игры](https://github.com/AgathF/HockeyOffice/commit/e1e0e3c5a521f42669c2d6a4202c0d161d1e4afe) · [Версия стенда](https://github.com/AgathF/HockeyOffice/commit/9248975de479b9c2770b8516b1cb4fff60a39247)

Испытание 0.42.0-rc13-g43-save завершено 23.12.2026. Сохранены исходные планы, начальные числа генератора, делегирование, интервал 30, нагрузка parallel и исходный исполняемый файл. Старая серия до исправления XML исключена. Ветка исследования research/rc13-g43-v2 продолжает [отчёт v1](https://github.com/AgathF/HockeyOffice/commit/f24ee34f1af6bcf0a2c0c2a5b82889317ffa72ec).

## Восстановление

K1 была продолжена от дня 2617 в третьем сегменте. При следующем обрыве на диске уже были десять лет K1 и пять лет K2. Проверены отсутствие активного писателя, контрольные суммы и последняя целая точка K2. Продолжение через resume-matrix от дня 1826 создало второй сегмент K2. Сравнение пересекающегося участка дало 6 180 совпадающих игровых строк. Незаконченные записи и повторы в зачёт не вошли. После этого контроллер обработал все оставшиеся карьеры и завершился с кодом 1 из-за N1 и N3. Команда возобновления в ранних памятках устарела.

## Получение таблиц

Команды выполняются в PowerShell 7 из корня закреплённого стенда с локальными данными. Игра для экспорта не запускается. Необходимы три рабочие копии проекта, принятый bin и локальная Matrix13. В публичной ветке находятся сводные CSV и код анализа. Слоты, двоичные ресурсы и машинные журналы остаются локально.

~~~powershell
$ErrorActionPreference = 'Stop'
$t = '.\tools\RC12Checks\rc12.mjs'
$r = '..\Work-042-RC13-Report-v2\tools\RC13Report'
$m = '.\artifacts\Matrix13'
$w = '.\artifacts\Watch13'
$s = Get-Date -Format yyyyMMdd-HHmmssfff
$a = "$w\Aggregate-$s"
$x = "$w\Export-$s"
$d = "$w\Review-$s"
$l = "$w\Ledger-$s"
node $t aggregate $m "--out=$a"
if ($LASTEXITCODE) {throw 'aggregate'}
node "$r\collect.mjs" $m $a $x
if ($LASTEXITCODE) {throw 'collect'}
node "$r\diagnose.mjs" $m $a $x $d
if ($LASTEXITCODE) {throw 'diagnose'}
$inputs = foreach ($id in 'K1','K2','K3','V1','V2','V3','N1','N2','N3') { Join-Path $a $id }
node "$r\ledger.mjs" $m $l @inputs
if ($LASTEXITCODE) {throw 'ledger'}
node "$r\final.mjs" $x $d $l "$w\Tables-$s"
if ($LASTEXITCODE) {throw 'tables'}
~~~

Финальный collect выполнен без --snapshot. При первом сборе исходный technical.csv не показал случай 4:5. В окончательной выгрузке проверяются флаги всех матчей и их равенство сумме technical в balance. Отдельно проверены строки по сторонам с нулевым счётом. Изменения находятся только в инструментах отчёта. В первичном стенде остался старый счётчик.

[ledger.mjs](../../../tools/RC13Report/ledger.mjs) при проведении исследования применялся к трём группам завершённых попыток по мере поступления данных. Таблицы Debt и Entries объединены по исходным карьерам. [final.mjs](../../../tools/RC13Report/final.mjs) сверил уникальные ключи и суммы по всем 756 строкам клуба в карьере и 6 636 строкам клуба за год. Из них 5 880 полных, 588 на новой границе десятилетия и 168 за частичные годы N1 и N3. Для воспроизведения выше дана одна команда на девять каталогов.

## Контрольные повторы на отдельной копии

Все три коротких повтора уже выполнены. Их результат не добавляется к исходным карьерам. Даты и номера дней приведены относительно 01.08.2026.

| Карьера | Предшествующий целый слот | Последний день повтора | Совпало игровых строк | Результат |
|---|---|---|---:|---|
| N1 | segment-00001/day-00117, 26.11.2026 | 122, 01.12.2026 | 1 839 | blocked, превышение 535 333 USD |
| N3 | segment-00001/day-00087, 27.10.2026 | 106, 15.11.2026 | 4 842 | blocked, превышение 242 083 USD |
| N2 | segment-00001/day-00848, 26.11.2028 | 861, 09.12.2028 | 3 606 | verified, технический итог 4:5 |

Для N1 и N3 совпали также все восемь строк состояния в каждой карьере и текст причины остановки. Для N2 исходное окно заканчивалось на дне 878. Сверена только общая часть до 861-го дня включительно. Время и память не участвуют в сравнении. Имена игроков и личные данные в сводку не записываются.

Следующий блок нужен только для независимого повторения на тех же входах. У N1 и N3 ожидается код 1. Причину и целостность проверяет [replays.mjs](../../../tools/RC13Report/replays.mjs). Он также читает сохранённый протокол HS41 из sheets.bin в слоте N2. Каталог для копий должен быть новым и находиться за пределами Matrix13.

~~~powershell
$t = '.\tools\RC12Checks\rc12.mjs'
$m = '.\artifacts\Matrix13'
$r = '..\Work-042-RC13-Report-v2\tools\RC13Report'
$bin = '.\artifacts\RC12Checks\bin-c21a019a04fa49b083ca8be43326c3e7'
$sha = 'e1e0e3c5a521f42669c2d6a4202c0d161d1e4afe'
if ((Get-FileHash "$bin\pin.json").Hash -ne '810979ba1e2017bc4aa12db77f5da000a69e0dc181e06fb1d5958465a1c0d167') {throw 'pin'}
if ((Get-FileHash "$bin\Study.exe").Hash -ne 'cd2b71a1109839419dc82fa7838067701e34d36c53fc12a3a1cc723248cf7e6e') {throw 'binary'}
$copies = ".\artifacts\Watch13\Diagnostics-$(Get-Date -Format yyyyMMdd-HHmmssfff)"
$null = New-Item -ItemType Directory -Path $copies -ErrorAction Stop
$flags = @("--bin=$bin","--accept=$sha",'--interval=30','--load=parallel')
node $t replay "$m\N1" --point=2026-11-26 --until=2026-12-01 "--out=$copies\N1" @flags
if ($LASTEXITCODE -ne 1) {throw 'N1'}
node $t replay "$m\N3" --point=2026-10-27 --until=2026-11-15 "--out=$copies\N3" @flags
if ($LASTEXITCODE -ne 1) {throw 'N3'}
node $t replay "$m\N2" --point=2028-11-26 --until=2028-12-09 "--out=$copies\N2" @flags
if ($LASTEXITCODE) {throw 'N2'}
node "$r\replays.mjs" $m $copies
if ($LASTEXITCODE) {throw 'comparison'}
~~~

Чтобы проверить уже готовые три копии, достаточно выполнить последнюю команду с существующим каталогом копий. Запуск новой десятилетней серии для этого не требуется.
