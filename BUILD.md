# HockeyOffice 0.41.2 G1.1 · сборка и проверки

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

После сборки запустите artifacts/windows/HockeyOffice.exe. Для переноса используйте полный архив artifacts/HockeyOffice-Windows-0.41.2.zip. В него попадают только игра и файлы из перечня GameFiles в проекте, включая шесть эффектов. Личные слоты, исполняемые файлы проверок, снимки тестов и дополнительные треки в поставку не входят.

## Проверки и стенд

Параметр -Test собирает и выполняет семь штатных групп 0.41 и две группы G1 и G1.1 в интерактивной сессии Windows. Временные слоты создаются отдельно. Снимки окон Tests41 остаются в artifacts/tests. Ошибка компиляции или теста останавливает выполнение до упаковки.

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

## Контроль компактного формата 0.41.2

Стенд запускает стандартный Career.Advance. Из PowerShell в корне 0.41.2, при наличии исходников 0.41.1 в соседней папке HockeyOffice-G1. Используйте новые каталоги результатов.

~~~powershell
.\build.ps1 -Test -Package

# Подготовка двух версий одной карьеры
.\tools\MeasureG1.ps1 -Source ..\HockeyOffice-G1 -Output ..\full10 -Seasons 10 -Seed 42191 -Club 0
.\tools\MeasureG1.ps1 -Output ..\compact10 -Seasons 10 -Seed 42191 -Club 0
.\tools\CompareCompact.ps1 ..\full10 ..\compact10 -CheckTiming

# Сверка готовых замеров, прилагаемых к исходникам
.\tools\CompareCompact.ps1 .\docs\G1\final10 .\docs\Compact\final10 -CheckTiming

# Сравнение итогов, полных повторов, подбора состава, продолжения и перезапуска
.\tools\VerifyCompact.ps1 -Slot ..\full10\season.xml -NewSlot ..\compact10\season.xml -Output ..\verify10
# Уберите -NewSlot и его значение, чтобы проверить преобразование одного и того же старого слота

# Новый формат и отказоустойчивость. Работа только со временными копиями
.\build.ps1 -Study CompactChecks
.\artifacts\tests\Study.exe ..\compact10\season.xml
.\artifacts\tests\Study.exe --migrate ..\full10\season.xml

# Основные окна, календарь и повторы в распакованной сборке
.\tools\SmokeCompact.ps1 .\artifacts\HockeyOffice-Windows-0.41.2.zip ..\compact10\season.xml ..\verify10\0.41.2\continued.xml ..\ui-check
~~~

CompareG1.ps1, SmokeWindowsG1.ps1 и проверки полных десятилетних архивов из 0.41.1 предназначены для прежнего формата, в котором сохранялись все повторы. Для сравнения версий с разной политикой хранения используйте CompareCompact.ps1 и VerifyCompact.ps1. В файле loads.csv столбец Matches охватывает все официальные матчи, Frames — только сохранившиеся кадры, IndexBytes — размер раздела результатов. Сам игровой движок не хранит количества удалённых кадров. Для оценки времени отдельно учитывайте один раз выполняемую миграцию старого слота.
