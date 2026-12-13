# HockeyOffice 0.41.5 G21-IP3 · сборка и проверки

Это эксперимент от 0.41.5. Ветка experiment/v0.41.5-g21-ip. Числовые FileVersion и VERSION сохранены. Метка этапа в ProductVersion определяет имя архива. Проверьте, что при получении исходников Git не заменил LF во встроенных CSV. Для воспроизведения подходят git archive и чистый клон с core.autocrlf=false.

## Проверка G2.1

Выполняйте последовательно из корня своей копии, без пользовательских слотов. Скрипты проверки создают изолированные профили. Для отдельного стандартного вызова build.ps1 задайте свои TEMP, TMP и HOCKEY_HOME. Флаг -Release в VerifyG2 сам запускает build.ps1 -Test -Package.

~~~powershell
.\tools\VerifyG2.ps1 -Release -Season -Screen
.\tools\SmokeIp.ps1 -Zip .\artifacts\HockeyOffice-Windows-0.41.5-G21-IP3.zip
.\tools\PackG21Tests.ps1
$dir = Join-Path $PWD ('artifacts\verify-'+[guid]::NewGuid().ToString('N'))
Expand-Archive .\artifacts\HockeyOffice-Tests-0.41.5-G21-IP3.zip $dir
& "$dir\Test-G21.ps1" -Transport both
~~~

Если политика Windows запрещает подключение к сокету, повторите независимый набор с -Transport pipe. Для реального localhost в разрешённой среде используйте -Transport tcp. Папки private и scratch не распространяйте. Сценарий LanSeries принимает только pipe, tcp и 127.0.0.1. Третий параметр ip выбирает новый вход. Нужен отдельный CSV для каждого сочетания. [Протокол и ограничения](docs/G21/protocol.md) · [Инструкция для двух ПК](G21-Guide.md).

Рабочая основа — снимок исходников 0.41. Он был восстановлен из сборки 0.40, поэтому структура классов и локальные имена местами отличаются от исходного дерева 0.40. Итоги и путь для продолжения разработки находятся в [docs/GOAL-STATUS.md](docs/GOAL-STATUS.md).

## Windows

Распакуйте исходники в отдельную папку, откройте в ней PowerShell. Нужна .NET Framework 4.8 или выше. Для долгих карьер используйте 64-разрядную Windows. Выберите один из вариантов компиляции.

- Visual Studio Build Tools с Roslyn и поддержкой C# 7.3. Скрипт ищет компилятор через vswhere. При отсутствии пакета эталонных сборок v4.8 он использует установленные сборки .NET Framework. Этот вариант проверен на Windows с Build Tools 2019, Roslyn 3.11 и PowerShell 7.6.9. Установка .NET SDK для него не требуется.
- .NET SDK 8 и .NET Framework 4.8 Developer Pack. Откройте HockeyOffice.csproj в Visual Studio или выполните команду dotnet из примера ниже. Путь SDK оставлен для удобства, при проверке G1 на этой машине он был недоступен.

~~~powershell
.\build.ps1
.\build.ps1 -Test -Package

# Принудительный выбор компилятора при наличии обоих
.\build.ps1 -Toolchain Roslyn
.\build.ps1 -Toolchain Sdk
# Сборка напрямую через SDK
dotnet build HockeyOffice.csproj -c Release -o artifacts/windows
~~~

По умолчанию используется найденный Roslyn, затем SDK. Для нестандартной установки передайте параметр -CompilerPath с полным путём к Roslyn\csc.exe. Встроенный старый csc из папки .NET Framework не поддерживает нужную версию C#.

После сборки запустите artifacts/windows/HockeyOffice.exe. Для переноса используйте полный архив artifacts/HockeyOffice-Windows-0.41.5-G21-IP3.zip. В него попадают только игра и файлы из перечня GameFiles в проекте, включая шесть эффектов. Личные слоты, исполняемые файлы проверок, снимки тестов и дополнительные треки в поставку не входят.

## Профили 0.41.5

[Порядок проверок, импорт и ограничения](docs/G31/checks.md) · [Ключи и веса](docs/G31/skills.md). В стандартную проверку включены ProfilesCheck31, ContractCheck31 и ViewerCheck31. Проверки с предыдущей версией выполняются на отдельных копиях.

## Проверки и стенд

Параметр -Test собирает и выполняет семь штатных групп 0.41 и пять групп G1, G1.1, G1.2, CoopChecks и LinkChecks в интерактивной сессии Windows. Временные слоты создаются отдельно. Снимки окон Tests41 остаются в artifacts/tests. Ошибка компиляции или теста останавливает выполнение до упаковки.

Параметр -Study выбирает класс с методом Main, собирает консольную программу artifacts/tests/Study.exe и оставляет её для запуска с нужными аргументами. Каждая новая сборка стенда заменяет предыдущую. Дождитесь окончания процесса перед следующей сборкой в той же папке. Для классов в пространстве имён укажите полное имя, например HockeyOffice.Tests41.

~~~powershell
# Контроль СКА, помощь при летней комплектации, без интерфейса
.\build.ps1 -Seasons 5 -Seed 42191

# Тот же сценарий с отдельным каталогом результатов
.\build.ps1 -Study Season41
.\artifacts\tests\Study.exe 5 42191 artifacts/study-repeat

# Проверка чтения, старого повтора и перехода на следующий день
.\build.ps1 -Study Reload41
.\artifacts\tests\Study.exe artifacts/study/season.xml

# Независимый тест ВХЛ
.\build.ps1 -Study VhlCheck41
.\artifacts\tests\Study.exe

# Проверка копий слотов с матчами. Последний каталог должен быть новым
.\build.ps1 -Study CompatibilityG1
.\artifacts\tests\Study.exe samples/040.xml samples/041.xml artifacts/compat-run

# Вариант сборки стенда напрямую через SDK
dotnet build HockeyOffice.csproj -c Release --no-incremental -p:Study=Season41 -o artifacts/season
~~~

Короткая команда с -Seasons пишет в artifacts/study. Перед повтором сохраните нужные результаты либо вызовите Season41 с новой папкой. Для TestSaves передайте программе путь к копии XML 0.40 с сыгранными матчами. В отдельном каталоге храните оригиналы, которые не будут перезаписаны.

## Код и данные

- HockeyOffice/ содержит игровые классы и формы WinForms. Актуальные проверки находятся в tests/. В старом Check.cs остались ожидания по составам и данным прошлых выпусков.
- Value41.cs, WageCurve41.cs, Deals41.cs, Planning41.cs и Renewal41.cs описывают рынок, расчёт стоимости, контракты, планы ИИ и диалог продления.
- YouthGames41.cs, YouthUI41.cs, Academy41.cs, Coaches41.cs и Vhl41.cs отвечают за развитие, школы и младшие лиги.
- Lines41.cs, Playoff41.cs и Tables41.cs содержат логику сочетаний, матча и интерфейса. Saves41.cs содержит код чтения старых слотов, предпросмотра и упаковки повторов.
- CSV в корне встраиваются в exe. Пересоберите программу после их изменения. Данные исследований, протоколы и источники лежат в docs/.

## Проверка 0.41.3

Работайте из корня исходников. Понадобится отдельная копия 0.41.2 в соседней папке HockeyOffice-Compact. Выбирайте новые папки для результатов, держите пользовательские слоты отдельно. Инструменты под tools предназначены для Windows PowerShell или PowerShell 7 с Roslyn. Вариант SDK отдельно не проверялся.

~~~powershell
.\build.ps1 -Test -Package

# Сравнение двух версий с перезапусками на 8 датах и ежедневной сверкой
.\tools\VerifyRolling.ps1 -Output ..\pair
.\tools\TimeRolling.ps1 -Pair ..\pair -Output ..\timing1 -Days 150,231,364,365 -Samples 3

# Отдельные прогоны без промежуточного восстановления
Push-Location ..\HockeyOffice-Compact
.\build.ps1 -Study Season41
.\artifacts\tests\Study.exe 10 42191 ..\before10 0 true true
.\build.ps1 -Study ReadG1
.\tools\ReadSlotsG1.ps1 -Reader .\artifacts\tests\Study.exe -Folder ..\before10
Pop-Location
.\build.ps1 -Study Season41
.\artifacts\tests\Study.exe 10 42191 ..\after10 0 true true
.\build.ps1 -Study ReadG1
.\tools\ReadSlotsG1.ps1 -Reader .\artifacts\tests\Study.exe -Folder ..\after10
.\tools\CompareCompact.ps1 ..\before10 ..\after10 -From0412 -CheckTiming

# Сравнение приложенных CSV без повторного запуска симуляций
.\tools\CompareCompact.ps1 .\docs\Compact\final10 .\docs\Rolling\decade -From0412 -CheckTiming

# Ветка из одной карьеры перед десятым сезоном и импорт в середине сезона
.\tools\VerifyRolling.ps1 -Output ..\year10 -Slot ..\before10\year-2034.xml
.\tools\TimeRolling.ps1 -Pair ..\year10 -Output ..\timing10 -Days 3519,3652 -Samples 3
.\tools\VerifyRolling.ps1 -Output ..\migration -Slot ..\pair\0.41.2\day-515.xml
.\build.ps1 -Study CompactChecks
.\artifacts\tests\Study.exe --migrate ..\pair\0.41.2\day-515.xml

# Чистый Windows ZIP и проверка двух процессов
.\tools\SmokeCompact.ps1 .\artifacts\HockeyOffice-Windows-0.41.3.zip ..\after10\season.xml ..\pair\0.41.3\day-231.xml ..\ui-check
~~~

В VerifyRolling.ps1 параметр -Reference позволяет указать другое расположение 0.41.2. Проверка повторяет одни и те же команды для двух отдельных исполняемых файлов. Первый набор сверяет все контрольные суммы между версиями. Второй сверяет значения до и после чтения одного слота. Для полных повторов проверяются и исходные байты, и отдельно кадры, события и заново сериализованные данные. Для XML учитывается изменение последнего знака чисел double на .NET Framework только при совпадении с поведением исходной версии. Подробности и образцы журналов приведены в docs/GOAL-STATUS.md.

Утилита VerifyCompact.ps1 и старые примеры в docs/Compact относятся к предыдущей проверке 0.41.1 и 0.41.2. Для их воспроизведения берите соответствующие исходники.


## Воспроизведение G2

Работайте в своей копии. Внешнего сервера нет. Скрипт создаёт временные профили под artifacts, затем возвращает переменные окружения. Временный каталог scratch с тестовыми карьерами и ключами не распространяйте. Сборку и исследования запускайте последовательно, они используют один путь Study.exe.

~~~powershell
.\build.ps1 -Test -Package
.\tools\VerifyG2.ps1 -Screen
.\tools\VerifyG2.ps1 -Release -Season -Screen -Tcp
.\tools\CheckG2Log.ps1 .\docs\G2\tcp.csv
.\tools\CheckG2Log.ps1 .\docs\G2\peers-final.csv
~~~

Вариант с -Release повторяет проверку 15 групп, распаковывает новый Windows ZIP и вызывает точку входа с --coop в реальном цикле WinForms. Без этого ключа выполняются только проверки G2. В обоих вариантах запускается LanSeries с отдельными процессами через защищённые каналы Windows. Ключ -Tcp дополнительно запускает LinkChecks и LanSeries на 127.0.0.1. В изолированной среде подключение может блокироваться с ошибкой Windows 10013. На обычном ПК для проверки TCP можно запустить Test-G2-TCP.cmd из каталога проверки в распакованном архиве испытаний. Будут созданы tcp.csv и tcp.log рядом с программой. Ключ -Screen включает тесты окон, а -Season — календарный год четырёх менеджеров со сверкой полных протоколов.

~~~powershell
.\build.ps1 -Study Season41
.\artifacts\tests\Study.exe 5 42191 artifacts\five 0 true true
.\build.ps1 -Study ReadG1
.\tools\ReadSlotsG1.ps1 -Reader .\artifacts\tests\Study.exe -Folder .\artifacts\five
.\tools\CompareCompact.ps1 .\docs\G2\pair-A .\artifacts\five -From0412 -CheckTiming
~~~

Флаг -From0412 унаследован от прошлой проверки. Он здесь выбирает проверку равенства числа кадров и предела роста слота на 1 024 байта. Исходная версия для сравнения — 0.41.3. Файлы полного состояния из контрольных прогонов не распространяются. Для сопоставления двух заново рассчитанных карьер получите оба набора CSV и слотов в отдельных копиях.

Проверка старого одиночного слота без обращения к пользовательскому профилю выполняется на сгенерированных данных. Положите проверенную старую сборку в artifacts\reference. Используйте свежие имена для выходных каталогов и файлов.

~~~powershell
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
& $csc /nologo /optimize+ /r:Microsoft.CSharp.dll /out:artifacts\CompatG2.exe tools\CompatG2.cs
.\artifacts\CompatG2.exe artifacts\reference\HockeyOffice.exe new artifacts\old-231.xml
.\artifacts\CompatG2.exe artifacts\windows\HockeyOffice.exe artifacts\old-231.xml
.\artifacts\CompatG2.exe artifacts\windows\HockeyOffice.exe artifacts\old-231.xml artifacts\new-232.xml
.\artifacts\CompatG2.exe artifacts\reference\HockeyOffice.exe artifacts\new-232.xml
.\tools\SmokeCompact.ps1 .\artifacts\HockeyOffice-Windows-0.41.5-G21-IP3.zip .\artifacts\five\season.xml .\artifacts\old-231.xml .\artifacts\cleanG2
~~~

Протокол и порядок событий описаны в docs/G2/protocol.md. Результаты 0.41.5 приведены в docs/GOAL-STATUS.md. Исторический отчёт 0.41.4 сохранён в docs/G2/HockeyOffice-G2-0.41.4.md.
