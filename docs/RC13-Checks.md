# RC13 · стенд одиночной приёмки

Исходный стенд [1da2cfd1](https://github.com/AgathF/HockeyOffice/commit/1da2cfd1cce9ec40a3fcfd8ef4207989ec19e4f8). Игровые исходники берутся отдельно из [7e46dbb1](https://github.com/AgathF/HockeyOffice/commit/7e46dbb19e521a7e1613d01f1c83105fdd4440ac). Ветка стенда не предназначена для слияния в игру. Для RC13 нужны восстановленные входы игры и распакованная Windows из той же поставки в её artifacts/Play-RC13.

~~~powershell
$game = '..\Work-042-RC13-G43'
$sha = '7e46dbb19e521a7e1613d01f1c83105fdd4440ac'
.\tools\RC12Checks\Build.ps1 -Game $game -Data $game
if (!$?) { throw 'Build' }
$bin = (Get-Content .\artifacts\RC12Checks\current -Raw).Trim()
$tool = '.\tools\RC12Checks\rc12.mjs'
node $tool verify --bin=$bin --accept=$sha
if ($LASTEXITCODE) { throw 'Verify' }
node $tool proof .\artifacts\Proof13 --bin=$bin
if ($LASTEXITCODE) { throw 'Proof' }
node $tool matrix .\artifacts\Matrix13 --bin=$bin --accept=$sha --interval=30 --load=parallel
~~~

Проверяется дерево, игровой SHA по путям, контрольная сумма распакованной Windows, точное совпадение EXE после пересборки, ресурсов в EXE и Study, внешних входов, CF1 с переводами строк LF и CRLF. При возобновлении берите сохранённое значение $bin, а не указатель current. Не пересобирайте стенд внутри серии. Отдельно запускайте только при завершившемся процессе. Сохраняйте журналы, pin.json, все каталоги segment и слоты. Подробности контрольных точек описаны в [RC12-Checks](RC12-Checks.md).

~~~powershell
node $tool resume-matrix .\artifacts\Matrix13 --bin=$bin --accept=$sha --interval=30 --load=parallel
node $tool aggregate .\artifacts\Matrix13 --out=.\artifacts\Aggregate13
node $tool analyze .\artifacts\Matrix13\K1 --out=.\artifacts\AnalyzeK1
~~~

Каждый выходной каталог отчёта должен быть новым. При игровом отказе режим replay использует отдельный каталог. Попытки с вмешательствами не включаются в приёмку.

Дополнительно фиксируются диапазон летней нагрузки и льготы, состояние на контролях и в дни технических результатов, объединение пяти последних игр каждого клуба в общем календаре и оба края финансового года СКА. В post13 учитываются все зарегистрированные межлиговые переходы вида «переход» с известными сторонами, минуты в новом клубе строго после даты перехода до следующего выбытия этого вида или конца сезона. Неполные протоколы ВХЛ отмечены отдельно. Показатель первого появления означает первую игру с положительным временем за период наблюдения. Дебют до старта наблюдений исключить нельзя. Число подтверждённых сезонов одной карьеры равно числу лет с полным набором из трёх лиг, максимум десять. Эпизоды в отдельных контрольных срезах не измеряют непрерывную длительность нарушения.
