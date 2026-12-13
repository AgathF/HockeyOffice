# HockeyOffice 0.41.1 G1 · сборка и проверки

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

После сборки запустите artifacts/windows/HockeyOffice.exe. Для переноса используйте полный архив artifacts/HockeyOffice-Windows-0.41.1.zip. В него попадают только игра и файлы из перечня GameFiles в проекте, включая шесть эффектов. Личные слоты, исполняемые файлы проверок, снимки тестов и дополнительные треки в поставку не входят.

## Проверки и стенд

Параметр -Test собирает и выполняет семь штатных групп 0.41 и проверки G1 в интерактивной сессии Windows. Временные слоты создаются отдельно. Снимки окон Tests41 остаются в artifacts/tests. Ошибка компиляции или теста останавливает выполнение до упаковки.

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

## Повторение G1

Из корня 0.41.1 в PowerShell. Нужен Roslyn. Распакуйте исходный архив 0.41 в соседнюю папку G1-041. Для новых замеров выбирайте незанятые имена выходных каталогов. Каждый вызов MeasureG1 компилирует указанный движок с одним и тем же тестом, сохраняет все летние слоты и запускает чтение каждого в отдельном процессе. Для десяти лет предусмотрите около 2 ГБ свободного места на каждый прогон.

~~~powershell
.\tools\MeasureG1.ps1 -Source ..\G1-041 -Output ..\before1 -Seasons 5 -Seed 42191 -Club 0
.\tools\MeasureG1.ps1 -Output ..\after1 -Seasons 5 -Seed 42191 -Club 0
.\tools\CompareG1.ps1 ..\before1 ..\after1 -Acceptance
.\tools\MeasureG1.ps1 -Output ..\long1 -Seasons 10 -Seed 42191 -Club 0

# Дополнительная пара за Северсталь
.\tools\MeasureG1.ps1 -Source ..\G1-041 -Output ..\other0 -Seasons 2 -Seed 31013 -Club 1 -DelegateDepth $false
.\tools\MeasureG1.ps1 -Output ..\other1 -Seasons 2 -Seed 31013 -Club 1 -DelegateDepth $false
.\tools\CompareG1.ps1 ..\other0 ..\other1

# Подробный профиль на изолированной копии исходников
.\tools\MeasureG1.ps1 -Source ..\G1-041 -Output ..\profile0 -Seasons 5 -Profile
.\tools\MeasureG1.ps1 -Output ..\profile1 -Seasons 5 -Profile

# Архив в произвольной отдельной папке и интерфейс из чистого ZIP
.\build.ps1 -Study ArchiveCheckG1
.\artifacts\tests\Study.exe ..\after1\season.xml
.\tools\SmokeWindowsG1.ps1 .\artifacts\HockeyOffice-Windows-0.41.1.zip ..\after1\season.xml ..\smoke1

# Сверка готовых результатов из этого архива без повторной симуляции
.\tools\CompareG1.ps1 docs\G1\baseA docs\G1\newA -Acceptance
.\tools\CompareG1.ps1 docs\G1\decade docs\G1\final10
~~~

Повторите первую пару три раза с разными именами каталогов. Сравнивайте медианы времени. Включение профиля добавляет накладные расходы. Показатели методов включают вложенные вызовы, поэтому их нельзя суммировать. Измерение дня охватывает Career.Advance, запись и загрузка измерены отдельно. Сведения о миграции и тесте блокировки файла есть в [CompatibilityG1.md](docs/CompatibilityG1.md).
