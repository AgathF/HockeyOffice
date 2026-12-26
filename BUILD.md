# HockeyOffice 0.42.0-rc30-integration

Для игры распакуйте локальную Windows-сборку в отдельную папку и запустите Start-HockeyOffice.cmd. [Первые действия](First-5-minutes.txt) · [Перенос, замеры и проверки HM46](docs/Performance21.md).

Для воспроизведения используйте новый каталог исходников и отдельный каталог Windows владельца. Нужны PowerShell 7.2+, .NET Framework 4.8 и Roslyn C# 7.3. Сборка проверена компилятором VS 2019 Build Tools. Скрипт восстановления сверяет 12 основных ресурсов. Дополнительно он сверяет и восстанавливает Birth9.csv и Birth21.csv, если эти локальные справочники есть в архиве Windows. [Порядок импорта и проверки](docs/RC25.md). [Проверки задач, избранного и перехода с RC25](docs/RC26.md). [Проверки оценок игроков и перехода с RC26](docs/RC27.md). [Проверки офиса и состава](docs/RC28.md). [Проверки договоров и комплектования ВХЛ](docs/RC29.md). [Проверки договоров штаба](docs/RC30.md).

~~~powershell
$windows='D:\Games\RC30\windows'
.\tools\Restore-RC4.ps1 -WindowsDirectory $windows
.\build.ps1 -Package
.\tools\Cold9.ps1
~~~

Архив и распакованная версия создаются в artifacts. Cold9 использует отдельный пустой профиль и требует рабочего стола Windows. Для версии без дат возьмите другой чистый каталог Source и пропустите блок if. Проверки [объединённой версии](docs/RC19/README.md) включают обновление прежних слотов. История испытаний G9 сохранена в [отдельном отчёте](docs/G9-Acceptance.md). Не запускайте общий ключ -Test для этой приёмки, он охватывает в том числе отложенные сценарии.

## Архив · HockeyOffice 0.42.0-rc18-integration

Кандидат для независимой проверки одиночной карьеры Windows. [Изменения и проверка](docs/RC18-Integration.md) · [Финансы](docs/RC18-Finance.md) · [Составы](docs/RC18-Rosters.md) · [Штаб](docs/RC18-Staff.md) · [Первые шаги](First-5-minutes.txt).

Распакуйте Windows и Source в **разные пустые каталоги**. Для игры запустите Start-HockeyOffice.cmd в копии Windows. Новый профиль %LOCALAPPDATA%\HockeyOffice-042-RC18-Integration. Проверяйте старые слоты на копиях. Обратная совместимость новой записи со старым EXE не обещана. Каталоги неизменяемой передачи оставьте без изменений.

## Воспроизведение

Нужны Windows, PowerShell 7.2+, .NET Framework 4.8 и Roslyn с C# 7.3. Эталонный компилятор из VS 2019 Build Tools с библиотеками Framework64\v4.0.30319. В корне распакованного Source либо чистой копии Git выполните команды ниже. Укажите свою копию Windows того же кандидата. Для первичной сборки подходят также проверенные 12 входов Club AI v2. Ресурсы восстанавливаются по контрольным суммам, в публичный Git не входят.

~~~powershell
.\tools\Restore-RC4.ps1 -WindowsDirectory 'D:\Games\RC18\windows'
.\build.ps1 -Package
Get-FileHash .\artifacts\windows\HockeyOffice.exe -Algorithm SHA256
~~~

Сверьте результат со строкой windows/HockeyOffice.exe в SHA256-0.42.0-rc18-integration.txt. Для подготовки Source ZIP из индекса Git и проверки обоих архивов запустите .\tools\Verify-RC4.ps1 в проверенной рабочей копии после -Package. Тестовые программы Study собираются последовательно. Каждый запуск сборки с -Study заменяет artifacts\tests\Study.exe. Входы, сохранения и необработанные результаты остаются в artifacts.

## Адресные проверки

Для воспроизведения нужны локальный стенд RC17 с квитанциями, отчёт v1.8 на 5f5f3fbffe2af27a26381331b76122d38220a98b и сохранение Club AI v2 с планом версии 2. Получение такого сохранения описано в финансовом отчёте. В примере используются новые пути для копий и квитанции. Проверка Windows требует рабочего стола и запускает только одиночный режим в отдельных временных профилях.

~~~powershell
.\tools\Copy-Finance18.ps1 -Qa ..\RC17-QA-local -Report ..\Work-042-RC17-Acceptance -Out artifacts\cases18 -Integration
.\build.ps1 -Study HockeyOffice.Integration18
.\artifacts\tests\Study.exe artifacts\cases18 summer coach keeper cash nhl
.\build.ps1 -Study HockeyOffice.Staff18
.\artifacts\tests\Study.exe unit
.\artifacts\tests\Study.exe matrix artifacts\cases18
.\build.ps1 -Study HockeyOffice.Rosters18
.\artifacts\tests\Study.exe artifacts\cases18 cash refusal thin loans manual farm deadline closed
.\build.ps1 -Study HockeyOffice.ClubAiV2
.\artifacts\tests\Study.exe dates evidence plan
.\build.ps1 -Study HockeyOffice.AI17
.\artifacts\tests\Study.exe season
.\build.ps1 -Study HockeyOffice.Finance18
.\artifacts\tests\Study.exe calendar window artifacts\cases18\K3-455.xml D:\control\plan.xml
.\artifacts\tests\Study.exe artifacts\cases18 queue
.\build.ps1 -Study HockeyOffice.ClubControlV2
.\artifacts\tests\Study.exe artifacts\cases18\K1-0.xml 35
.\tools\Check-Integration18.ps1 -Slots ..\RC17-QA-local\stops -Receipt artifacts\checks18.json
~~~

Только чтение готовой поставки, с доступом к GitHub для сверки опубликованной ветки.

~~~powershell
.\tools\Verify-Integration18.ps1 -Manifest F:\KHL\RC18-Acceptance\READY.json
~~~

Сборщик New-Integration18.ps1 предназначен для интегратора после проверок и публикации. Он требует новый каталог назначения, проверенные SHA двух входов, исходную квитанцию RC17 и путь к квитанции Check-Integration18. Манифест появляется в конце, после чистой пересборки и проверки передачи. Следующий стенд следует создавать отдельно от Game. Профиль four и версия наблюдателя указаны в [отчёте](docs/RC18-Integration.md).

## Архив инструкций RC18 Finance

# HockeyOffice 0.42.0-rc18-finance

Промежуточная версия до объединения. [Расчёт, ограничения и контрольные случаи](docs/RC18-Finance.md). Для игры запустите Start-HockeyOffice.cmd в отдельной копии Windows. Профиль %LOCALAPPDATA%\HockeyOffice-042-RC18-Finance. Используйте копии старых слотов.

Windows, .NET Framework 4.8, Roslyn с C# 7.3 (эталон VS 2019 Build Tools и Framework64\v4.0.30319), PowerShell 7.2+. Распакуйте Source и Windows в разные пустые каталоги. В корне Source или чистого Git восстановите 12 входов из локальной поставки Windows, соберите игру и сверьте хеш EXE со строкой windows/HockeyOffice.exe в SHA256-0.42.0-rc18-finance.txt.

~~~powershell
.\tools\Restore-RC4.ps1 -WindowsDirectory 'D:\Games\RC18\windows'
.\build.ps1 -Package
Get-FileHash .\artifacts\windows\HockeyOffice.exe
.\build.ps1 -Study HockeyOffice.Finance18
.\artifacts\tests\Study.exe calendar window
~~~

Каждый запуск сборки Study заменяет предыдущий тестовый файл. Для Source ZIP и проверки двух архивов запустите .\tools\Verify-RC4.ps1 в Git с проверенным индексом после -Package. Закрытые входы и результаты в artifacts не добавляйте в Git.

## Архив инструкций Club AI v2

# HockeyOffice 0.42.0-rc17-club-ai-v2

Игровой эксперимент для одиночной карьеры Windows. [Решения и проверки](docs/ClubAI-v2.md) · [Исправление рынка](docs/MarketFixV2.md) · [Первые шаги](First-5-minutes.txt).

Распакуйте Windows и Source в разные пустые папки. В папке Windows запустите Start-HockeyOffice.cmd. Игра хранит профиль в %LOCALAPPDATA%\HockeyOffice-042-RC17-ClubAI-v2. Старые слоты проверяйте на копиях. Сохранение после перехода на новую версию плана предназначено для Club AI v2.

Для воспроизведения нужны Windows, .NET Framework 4.8, Roslyn с C# 7.3 и PowerShell 7.2+. Ниже команды для корня Source или рабочей копии Git. Путь к локальной Windows-сборке замените своим. Restore сверяет 12 исходных ресурсов по контрольным суммам. В Git они не входят.

~~~powershell
.\tools\Restore-RC4.ps1 -WindowsDirectory 'D:\Games\ClubAI-v2\windows'
.\build.ps1 -Package
Get-FileHash .\artifacts\windows\HockeyOffice.exe -Algorithm SHA256
.\tools\Check-Fund16.ps1 -Mode start
.\tools\Check-Fund16.ps1 -Mode starts
.\tools\Check-Fund16.ps1 -Mode ui
.\build.ps1 -Study HockeyOffice.ClubAiV2
.\artifacts\tests\Study.exe dates evidence plan plan staff
~~~

Сверьте EXE со строкой windows/HockeyOffice.exe в SHA256-0.42.0-rc17-club-ai-v2.txt. Эталонный инструмент сборки — Roslyn из VS 2019 Build Tools с библиотеками Framework64\v4.0.30319. Режимы start и ui требуют рабочего стола и используют временные профили. Каждый режим Study заменяет предыдущий исполняемый файл. Запускайте их последовательно. Продолжение слотов RC16 и RC17 описано в отчёте.

Для подготовки Source ZIP из индекса Git и проверки обоих архивов выполните .\tools\Verify-RC4.ps1 после сборки с -Package и сверки подготовленных изменений. Каталог artifacts содержит закрытые данные и локальные результаты. Манифест передачи RC17 относится к исходному кандидату.

## Архив инструкций RC17

# HockeyOffice 0.42.0-rc17-ai

Кандидат для проверки одиночной карьеры Windows. [Как устроены решения клубов, примеры и воспроизведение](docs/RC17-AI.md) · [Изменения](CHANGELOG.md) · [Первые шаги](First-5-minutes.txt).

## Запуск и воспроизведение RC17

Распакуйте Windows ZIP и Source ZIP в **разные пустые папки**. Для игры запустите Start-HockeyOffice.cmd в копии Windows. Профиль хранится в %LOCALAPPDATA%\HockeyOffice-042-RC17-AI. Не запускайте игру и сборку внутри неизменяемой передачи.

Для сборки нужны Windows, .NET Framework 4.8, Roslyn с C# 7.3 и PowerShell 7.2+. Ниже команды для корня распакованного Source или чистой рабочей копии Git. Укажите свою распакованную Windows RC17 или проверенную RC16 Integration. Скрипт проверит ровно 12 разрешённых входных ресурсов. Контрольная сборка выполнена Roslyn из VS 2019 Build Tools с эталонными библиотеками Framework64\v4.0.30319.

~~~powershell
.\tools\Restore-RC4.ps1 -WindowsDirectory 'D:\Games\HockeyOffice-RC17-AI'
.\build.ps1 -Package
Get-FileHash .\artifacts\windows\HockeyOffice.exe -Algorithm SHA256
.\tools\Check-Fund16.ps1 -Mode start
.\tools\Check-Fund16.ps1 -Mode starts
.\tools\Check-Fund16.ps1 -Mode ui
.\tools\Check-AI17.ps1 -Mode Cases
.\tools\Check-AI17.ps1 -Mode Opening -Workers 3
~~~

Сверьте EXE с SHA256-0.42.0-rc17-ai.txt из передачи. Запуски start, starts и ui распаковывают ZIP в отдельные каталоги. Для start и ui нужен рабочий стол. Сценарии Study используют один исполняемый файл, запускайте разные режимы последовательно. Продолжение слотов RC16 описано в отчёте. Восстановленные данные, профили, XML и трассы остаются локально.

Для подготовки Source ZIP и списка SHA-256 в рабочей копии Git после сборки и проверки индекса выполните первую команду. Вторая команда только читает готовый комплект и сверяет опубликованную ветку с GitHub.

~~~powershell
.\tools\Verify-RC4.ps1
& 'F:\KHL\RC17-Acceptance\Game\tools\Verify-AI17.ps1' -Manifest 'F:\KHL\RC17-Acceptance\READY.json'
~~~

## Архив инструкций RC16

# HockeyOffice 0.42.0-rc16-integration

[Интеграция и проверки](docs/RC16-Integration.md) · [Фонд](docs/RC16-Fund.md) · [НХЛ](docs/RC15-NHL.md) · [ВХЛ и КХЛ](docs/RC15-Rosters.md).

Распакуйте Windows и Source в разные чистые каталоги. Для игры запустите Start-HockeyOffice.cmd из Windows. Профиль хранится в %LOCALAPPDATA%\HockeyOffice-042-RC16-Integration. Для сборки нужны .NET Framework 4.8, Roslyn и PowerShell 7.2+. Windows RC16-Integration и RC14-Integration содержат одинаковые 12 исходных ресурсов.

~~~powershell
.\tools\Restore-RC4.ps1 -WindowsDirectory 'D:\Games\HockeyOffice-RC16-Integration'
.\build.ps1 -Package
~~~

Проверка старта через Start-HockeyOffice.cmd --check-rc16 использует отдельный пустой профиль с суффиксом -Check. При повторе назначьте новый временный LOCALAPPDATA в этом процессе. Для выпуска Source и SHA256 из рабочей копии Git подготовьте индекс и запустите .\tools\Verify-RC4.ps1.

## Архив инструкций RC14

# HockeyOffice 0.42.0-rc14-integration

[Результаты интеграции и повторение проверок](docs/RC14-Integration.md) · [НХЛ](docs/RC14-NHL.md) · [ВХЛ и финансы](docs/RC14-Finance.md) · [Окна](docs/RC14-Windows.md) · [Первые шаги](First-5-minutes.txt)

Windows и Source распакуйте в разные чистые каталоги. Для игры запустите Start-HockeyOffice.cmd из Windows. Профиль хранится в %LOCALAPPDATA%\HockeyOffice-042-RC14-Integration. Для воспроизведения из Source нужны .NET Framework 4.8, Roslyn и PowerShell 7.2+. Windows из этой поставки, RC14-Windows, RC14-NHL и RC14-Finance содержат одинаковые 12 входных ресурсов.

~~~powershell
.\tools\Restore-RC4.ps1 -WindowsDirectory 'D:\Games\HockeyOffice-RC14'
.\build.ps1 -Package
~~~

Проверка новой карьеры через Start-HockeyOffice.cmd --check-rc14 использует отдельный пустой профиль с суффиксом -Check. Для повторного запуска укажите новый временный LOCALAPPDATA в текущем процессе. С подготовленным индексом Git запустите .\tools\Verify-RC4.ps1 для Source и SHA256. Проверки окон проводят на отдельной распаковке, без общего запуска тестов.

## Архив инструкций RC13

# HockeyOffice 0.42.0-rc13-g43-save

Исправление [точности XML](docs/RC13-Save.md). Для новой серии используйте профиль HockeyOffice-042-RC13-G43-Save. Сборка, восстановление и проверка остаются такими же, как описано ниже.

Кандидат одиночной карьеры на Windows. [Изменения и проверка ведомостей](docs/RC13-G43.md).

Распакуйте Windows и Source отдельно. Для игры запустите Start-HockeyOffice.cmd из Windows. Для сборки из Source используйте PowerShell 7.2+, .NET Framework 4.8 и Roslyn из Visual Studio Build Tools.

~~~powershell
.\tools\Restore-RC4.ps1 -WindowsDirectory 'D:\Games\HockeyOffice-RC13'
.\build.ps1 -Package
~~~

Подходит прежняя Windows RC12 с теми же 12 входами. Из рабочего Git с подготовленным индексом выполните .\tools\Verify-RC4.ps1 для Source и SHA256. Проверка распакованного EXE в отдельном пустом профиле выполняется ключом --check-rc13 с новым путём HOCKEY_HOME. Запуск существующего слота для этой проверки запрещён. Сравнение архивных версий ниже относится к прежним сборкам.

## Архив инструкций RC12
# HockeyOffice 0.42.0-rc12-integration

Локальная сборка для одиночной карьеры на Windows. [Отчёт и параметры G4.3](docs/RC12-Integration.md) · [Маршрут на 10–15 минут](First-5-minutes.txt)

## Сборка из пары архивов владельца

Нужны PowerShell 7.2+, .NET Framework 4.8 и Roslyn из Visual Studio Build Tools. Распакуйте Source и Windows в разные новые каталоги. Из корня Source выполните следующие команды с путём к **распакованной Windows**.

~~~powershell
.\tools\Restore-RC4.ps1 -WindowsDirectory 'D:\Games\HockeyOffice-RC12'
.\build.ps1 -Package
~~~

Вместо Windows RC12 для восстановления подойдёт Windows RC11-Data с набором full + v2. Проверяются 12 входов, в том числе квитанция Snapshots11.json внутри EXE и рядом с ним. ClubFinance65.csv есть в исходниках. Упаковка проверяет версию, ресурсы и записывает в artifacts только Windows ZIP. Папка с релизом и профили владельца сборке не нужны. Публичный репозиторий не содержит закрытых входов. Заменять их произвольными файлами или пересчитывать данные не требуется.

Для сборки программы без упаковки достаточно .\build.ps1. В рабочей копии Git после подготовки индекса .\tools\Verify-RC4.ps1 создаёт Source по дереву индекса без локальных входов и проверяет состав и контрольные суммы двух архивов. Инструкции ниже раздела «Архив» относятся к прошлым версиям.

## Короткие проверки RC12

Каждая команда работает в отдельном каталоге artifacts и печатает его путь. Запускайте нужный раздел отдельно. Для сверки с готовыми таблицами нужны Python 3.12 и локальный корень с проверенными каталогами предшествующих версий и исследований. Исследования заново не строятся.

~~~powershell
$py = 'python'
$inputs = 'F:\KHL'
.\tools\Check-RC12.ps1 -Mode Zip -Python $py -Inputs $inputs
.\tools\Check-RC12.ps1 -Mode Inputs
.\tools\Check-RC12.ps1 -Mode Finance
~~~

Zip запускает Start-HockeyOffice.cmd с ключом --check-rc12. В закрытой проверке пустого профиля выбирается СКА с seed 4204. Отдельная проверка WinForms выбирает СКА, «Молот» и «Лос-Анджелес», открывает карточки, передаёт договоры отделу и читает сохранённый день. Inputs меняет только одноразовые копии ресурсов. Finance сопоставляет два варианта управления на одном K1 и проверяет долг, помощь, финансовую границу года и контрольный старт.

Для Integration передайте путь, напечатанный режимом Zip, и проверенный каталог тестовых слотов **RC11-Finance** с файлами delegated.xml, partial.xml и aid.xml. Тест использует также RC10 artifacts/qa/k1.xml, RC11-Data artifacts/qa11/full.xml и Review-RC11-Data. Исходные файлы только копируются. Пример для локальных путей после задания переменных $zipRun и $financeFixtures.

~~~powershell
.\tools\Check-RC12.ps1 -Mode Integration -Python $py -Inputs $inputs -ZipRun $zipRun -FinanceFixtures $financeFixtures
~~~

Результаты для владельца находятся в каталоге проверки. Compare-RC12.csv содержит строки по 84 клубам до и после дня. День 0 соответствует 1 августа 2026 года. Для НХЛ единица кассы равна 0,1 USD. Slots.csv содержит версии и отпечатки загрузки. Payroll.csv, Eight.csv, Transfers.csv и Depth.csv предназначены для сверки плательщиков, переходов и заявки. Не добавляйте контрольные слоты и индивидуальные выгрузки в Git.

## Архив · сборка RC10

# HockeyOffice 0.42 RC10 Integration

Для Windows нужны PowerShell 7.2+, .NET Framework 4.8 и Roslyn. Распакуйте Source и Windows именно RC10 в разные чистые каталоги. В корне Source выполните

~~~powershell
.\tools\Restore-RC4.ps1 -WindowsDirectory 'D:\Games\HockeyOffice-RC10'
.\build.ps1 -Package
.\tools\Check-RC7.ps1 -Startup
~~~

Проверяются девять входов. Восьмёрка RC7 осталась прежней. Дополнение OpeningRC8.dat содержит даты рождения и назначения, применяется без изменения формата карьеры. Закрытые входы предоставляются с Windows. Сборка из одного Guest невозможна. В рабочей копии Git команда .\tools\Verify-RC4.ps1 собирает Source по индексу и сверяет пакеты. Проверка запуска использует временные профили.

Для контрольных запусков см. [план RC10](docs/RC10-Integration.md). Исторические журналы и исследовательские входы в Source RC10 не включены. Восстановление из Windows RC10 не требует их наличия. При самостоятельной сборке сохраняйте структуру обеих папок. Не переносите в неё личные данные, приглашения и каталоги профилей.

## Архив · воспроизведение RC8 с локальными данными владельца

Вместо восстановления из RC8 можно восстановить восемь входов из Windows RC7 и построить только дополнение из проверенной ведомости Decisions8.csv, размещённой в artifacts. Нужен Python 3.12. Для исследования и готовых данных используются соседние рабочие папки.

~~~powershell
python -B tools\Pack-RC8.py ..\Research-PlayerSources-v3\research\sources3\local\tables\GrowthGrowth.jsonl artifacts\Decisions8.csv artifacts\OpeningRC8.dat
.\build.ps1 -Package
~~~

Проверка игровых сценариев запускается на тестовых копиях, оставляет новый каталог в artifacts и не открывает сетевых соединений. Используйте исходную фикстуру RC6 из Rc6Coverage и стартовую копию RC7. Параметр -WithoutResearch пропускает отдельную сверку с закрытыми таблицами. Если выгрузка players.csv уже есть, достаточно вызвать вторую команду с её каталогом, без повторного запуска игры.

~~~powershell
.\tools\Check-RC8.ps1 -Rc6Fixture 'D:\Fixtures\country.hcoop' -Rc7Fixture 'D:\Fixtures\opening.hcoop'
python -B tools\Audit-RC8.py 'D:\Source\artifacts\rc8-test'
~~~

Параметры --rc7, --growth, --v6 и --potential задают путь к загруженным строкам RC7, датам, каталогу таблиц и прежнему исследованию. Для отдельной утверждённой поправки НХЛ выпустите следующий кандидат из копии. Сверьте ключи и схему 24/17, соберите согласованный пакет штатным сборщиком соответствующей версии, обновите его контрольные суммы и ожидаемые итоги только после анализа отличий. Повторно используйте независимый слой ВХЛ при тех же ключах. В этой версии не подменяйте файлы или контрольные суммы.

[Изменения RC8 и ограничения](docs/RC8-Pretest.md)

## Архив · сборка RC7 из её собственной ветки

Нужны Windows, PowerShell 7.2+, .NET Framework 4.8 и Roslyn. Распакуйте Source и полный комплект Windows **RC7** в отдельные чистые каталоги. В корне Source выполните

~~~powershell
.\tools\Restore-RC4.ps1 -WindowsDirectory 'D:\Games\HockeyOffice-RC7'
.\build.ps1 -Package
~~~

Проверяются восемь входов по SHA-256. Восстанавливаются два ресурса EXE, история, НХЛ, драфт, обе версии профилей и исходный исполняемый файл RC6. Изменённые входы скрипт не заменяет. Закрытые наборы не входят в Source и Guest. В Git команда `.\tools\Verify-RC4.ps1` создаёт Source по индексу и сверяет три ZIP. Держите частные материалы в artifacts.

Для воспроизведения самой сборки базы вместо восстановления из Windows RC7 можно взять оригинальный Windows RC6 Staff. После восстановления семи входов запустите Python 3.12 с локальными кэшами обоих исследований. В каталоге v6 нужен также исходный ZIP с неизменённой контрольной суммой. Сжатие воспроизводится в исходной среде Python 3.12 с той же версией zlib.

~~~powershell
.\tools\Restore-RC4.ps1 -WindowsDirectory 'D:\Games\HockeyOffice-RC6'
python -B tools\Pack-RC7.py --v5 '..\Research-PlayerSkills-v5\research\skills5\local' --v6 '..\Research-PlayerSkills-v6\research\skills6'
.\build.ps1 -Package
~~~

## Только локальные проверки RC7

Проверка запуска из Windows ZIP открывает исходное меню RC6, затем создаёт отдельную одиночную карьеру ВХЛ в тестовом каталоге. У второй команды входом служит стартовый country.hcoop из проверки Rc6Coverage, сгенерированный исходной сборкой RC6. Используйте именно тестовый файл. Рабочие слоты не требуются.

~~~powershell
.\tools\Check-RC7.ps1 -Startup
.\tools\Check-RC7.ps1 -Rc6Fixture 'D:\Fixtures\RC6\country.hcoop' -Python 'python'
~~~

Один игровой проход сохраняет в новом каталоге artifacts два PNG и закрытую выгрузку loaded.tsv. Без соседних исследований используйте `-WithoutResearch`. Для независимой сверки уже полученной выгрузки служит `tools/Audit-RC7.py` с путём каталога проверки и параметрами --v6 (папка local/tables), --potential (Potential51.jsonl), --pairs (список 276 пар). Анализ не запускает игру. Сверка файла владельца выполняется только при его наличии. Старые массовые сценарии и команды сетевых испытаний ниже относятся к предыдущим этапам.

[Сравнение, ограничения и версии](docs/RC7-Skills.md)

## Архив инструкций RC6

### HockeyOffice 0.42 RC6 · 0.42.0-rc6-staff

На Windows с PowerShell 7.2+, Roslyn и .NET Framework 4.8 распакуйте Source и полный Windows ZIP в разные новые каталоги. В корне Source выполните команды ниже. Первая проверяет шесть входов по SHA-256 и восстанавливает только отсутствующие. Сборка из одного Guest невозможна.

~~~powershell
.\tools\Restore-RC4.ps1 -WindowsDirectory 'D:\Games\HockeyOffice-RC6'
.\build.ps1 -Package
~~~

Полученные комплекты Windows и Guest лежат в artifacts. Для короткой офлайн-проверки выполните в этом же корне следующие команды. В них задействованы только подготовленные состояния, локальные формы и сессия в памяти.

~~~powershell
.\tools\Check-RC6.ps1 -Case Staff,Coaches,Finance,Importance,Quota,Coverage
~~~

[Отчёт, воспроизведение сравнения с RC5 и ограничения](docs/RC6-Staff.md). В рабочей копии Git команда .\tools\Verify-RC4.ps1 берёт исходники из индекса и сверяет структуру архивов, содержимое и контрольные суммы. Windows содержит закрытые базы. В публичный репозиторий не добавляйте их, каталог artifacts и тестовые профили.

## Архив инструкций RC5 · 0.42.0-rc5-leagues

В корне распакованного Source выполните в PowerShell 7.2+ на Windows с Roslyn и .NET Framework 4.8 две команды. Укажите папку распакованного Windows из RC4 Pretest, RC4 Review или RC5 Leagues. [Проверка совета тренера](docs/RC4-Review.md).

```powershell
.\tools\Restore-RC4.ps1 -WindowsDirectory 'D:\Games\HockeyOffice-RC4'
.\build.ps1 -Package
```

[Входные файлы, ручное восстановление и адресные проверки](docs/RC4-Pretest.md). Не включайте закрытые входы в Git. Комплект Guest не содержит необходимых игровых баз. Старые инструкции ниже относятся к предыдущим версиям.

## HockeyOffice 0.42 RC3 · сборка кандидата G3.4.2

В закрытом комплекте исходников достаточно выполнить `.\build.ps1 -Package` в PowerShell 7 на Windows с .NET Framework 4.8 и Roslyn. Windows ZIP нужен хозяину игры, Guest ZIP — подключающимся участникам. Старые команды запуска с другими именами профилей использовать для этого кандидата не следует.

Для сборки из публичной ветки подготовьте локально PublicPositions32.csv, artifacts/OpeningSides32.dat, artifacts/Skills342.gz и artifacts/History51.gz. При обычной компиляции без данных новой карьеры создать нельзя. [Подготовка набора, воспроизведение и точечные проверки](docs/G342.md). Глобальный запуск -Test включает отдельные сетевые испытания.

## Инструкции G4.2

Соберите Windows ZIP командой `.\build.ps1 -Package`. Для проверок G4.2 используйте [отдельные точки входа](docs/G42.md#воспроизведение). Общий набор `-Test` включает сетевые испытания и в G4.2 не запускался. Ниже сохранены сведения о предыдущих сборках и необходимых входных файлах.

Windows x64, PowerShell 7, .NET Framework 4.8, Roslyn, C# 7.3. Используйте core.autocrlf=false. [Результаты](docs/GOAL-STATUS.md).

Для полной сборки нужны два файла. Они уже в частном архиве исходников. При сборке из Git добавьте их локально. Не включайте их в коммит. Не меняйте окончания строк.

| Файл относительно корня | SHA-256 |
|---|---|
| PublicPositions32.csv | 27CC6FC799FD2846EE1E6963ABF0DD12926C8FB2C4AE27DE7E483730D0E233BA |
| artifacts\OpeningSides32.dat | D84F99AB595B38D54359E75DEAE5177BE934B4EC2F2B45E47897E1EA12F83443 |

Для восстановления P1 используйте инструкцию ниже для 0.41.6. Если нет второго файла, VerifyOpeningV2 получает его из проверенного локального пакета в ходе подготовки. [Описание исследования](docs/OpeningV2/README.md) относится к исходному эксперименту. Без обоих входов стандартный выпуск с -Package запрещён. Разработка через -Study и пробные EXE допускают отсутствие таблиц. Перечень игровых CSV общий для Roslyn и проекта SDK. Справочники встраиваются в EXE, отдельно в Windows ZIP их нет.

## Проверки 0.41.9

Сборка сверяет хеши трёх ресурсов в EXE, включая RatesG41.csv. Для локальной приёмки достаточно команд ниже. Общий прогон с -Test включает отдельные сетевые сценарии и в эту проверку не входит.

~~~powershell
$env:TEMP=$env:TMP=$env:HOCKEY_HOME=[IO.Directory]::CreateDirectory("$PWD\artifacts\run-"+[guid]::NewGuid().ToString("N")).FullName
$env:HOCKEY_OPENING31=$null
.\build.ps1 -Package
.\build.ps1 -Study HockeyOffice.CheckEconomy41
.\artifacts\tests\Study.exe $env:TEMP
.\build.ps1 -Study HockeyOffice.Integration419
.\artifacts\tests\Study.exe "$env:TEMP\main"
.\artifacts\tests\Study.exe "$env:TEMP\window" window
.\build.ps1 -Study HockeyOffice.Compare419
.\artifacts\tests\Study.exe check
~~~

Для переноса тестового слота скомпилируйте tools/Smoke419.cs отдельным csc.exe из Roslyn с параметрами /r:System.Windows.Forms.dll /r:System.Drawing.dll /out:Smoke419.exe. В той же изолированной среде запустите Smoke419.exe два раза. Первым аргументом задайте путь к HockeyOffice.exe из 0.41.8, затем из распакованной 0.41.9. Второй аргумент один и тот же, например "$env:TEMP\slot418.xml". Укажите новый файл. Отдельная папка создаётся автоматически. Личные слоты не нужны.

## Архив проверок 0.41.8

~~~powershell
$env:TEMP=$env:TMP=$env:HOCKEY_HOME=[IO.Directory]::CreateDirectory("$PWD\artifacts\run-"+[guid]::NewGuid().ToString("N")).FullName
$env:HOCKEY_OPENING31=$null
.\build.ps1 -Package
.\build.ps1 -Study Integration418
.\artifacts\tests\Study.exe "$env:TEMP\check"
.\artifacts\tests\Study.exe "$env:TEMP\check" diagnose
.\artifacts\tests\Study.exe "$env:TEMP\check" window
~~~

Проверка окон требует рабочего стола. Для проверки входа соберите tools/Smoke418.cs через csc.exe с System.Windows.Forms и System.Drawing. Сначала передайте программе путь к EXE 0.41.7 и новый путь для синтетического слота. Затем передайте распакованный EXE 0.41.8 и тот же слот. Старые инструкции и числовые эталоны относятся к указанным в них версиям.

## Архив инструкций 0.41.7

# HockeyOffice 0.41.7 · одиночный кандидат

Windows x64, PowerShell 7, .NET Framework 4.8, Roslyn из Visual Studio Build Tools с C# 7.3. Используйте отдельную рабочую копию, для Git задайте core.autocrlf=false. [Результаты](docs/GOAL-STATUS.md) · [Что изменилось в игре](README.md) · [Автономные тесты](tools/Offline417.md).

## Локальные входы

Для полной сборки нужны два файла. Они уже в частном архиве исходников. При сборке из Git добавьте их локально. Не включайте их в коммит. Не меняйте окончания строк.

| Файл относительно корня | SHA-256 |
|---|---|
| PublicPositions32.csv | 27CC6FC799FD2846EE1E6963ABF0DD12926C8FB2C4AE27DE7E483730D0E233BA |
| artifacts\OpeningSides32.dat | D84F99AB595B38D54359E75DEAE5177BE934B4EC2F2B45E47897E1EA12F83443 |

Для восстановления P1 используйте инструкцию ниже для 0.41.6. Если нет второго файла, VerifyOpeningV2 получает его из проверенного локального пакета в ходе подготовки. [Описание исследования](docs/OpeningV2/README.md) относится к исходному эксперименту. Без обоих входов стандартный выпуск с -Package запрещён. Разработка через -Study и пробные EXE допускают отсутствие таблиц. Перечень игровых CSV общий для Roslyn и проекта SDK. Справочники встраиваются в EXE, отдельно в Windows ZIP их нет.

## Повторение приёмки

Выполняйте последовательно из корня. Каждый запуск получает отдельные файлы. Сценарии с игровым окном требуют интерактивного рабочего стола. Не используйте личные слоты. Команда -Test включает совместную игру, для этой офлайн-проверки она не подходит.

~~~powershell
$local = New-Item -ItemType Directory ("artifacts/run-" + [guid]::NewGuid().ToString("N")) -Force
$env:TEMP = $env:TMP = $env:HOCKEY_HOME = $local.FullName
$env:HOCKEY_OPENING31 = $null
.\build.ps1 -Package
.\tools\VerifyResources417.ps1
.\tools\VerifyG321.ps1
.\build.ps1 -Study Run
Push-Location artifacts\tests
try {
    .\Study.exe Tests41 TestCoaches TestLines TestTables TestPlayoff TestYouth GuiVhl RegressionG1 CompactChecks RollingChecks ProfilesCheck31 ContractCheck31
    if ($LASTEXITCODE) { throw 'Regression' }
} finally { Pop-Location }
~~~

Для полной сверки нужны Python 3.12 со стандартным SQLite, репозиторий с 77569e10, исходный ZIP 0.41.6, старые срезы и закрытый G31-start-v2.zip. В примере пути заданы для локальной рабочей папки. Укажите доступный Python. VerifyOpeningV2 выполняет VerifyG321 без ключей на обеих версиях и заново упаковывает игру. Используйте полученный ZIP для следующих шагов. Вариант -Legacy принимает синтетический XML от 0.41.3.

~~~powershell
$base = 'F:\KHL\Work-0416'
$old = "$base\artifacts\opening"
.\tools\VerifyOpeningV2.ps1 -GameRepo $base -DataZip F:\KHL\Data-G31-v2\artifacts\G31-start-v2.zip -Legacy $old -Python python
$run = Get-ChildItem artifacts\ov2-* -Directory | Sort-Object CreationTime -Descending | Select-Object -First 1
.\tools\VerifyMotion.ps1 -Reference "$base\artifacts\HockeyOffice-Windows-0.41.6.zip" -Candidate artifacts\HockeyOffice-Windows-0.41.7.zip -Legacy "$base\artifacts\compat\old413.xml"
.\tools\Pack417.ps1 -OpeningRun $run.FullName -Legacy $old -OldExe "$base\artifacts\compat\Old.exe"
Expand-Archive artifacts\HockeyOffice-Tests-0.41.7.zip "$local\kit"
& "$local\kit\Test-417.cmd"
if ($LASTEXITCODE) { throw 'Kit failed' }
# Сводки за две регулярки, старый повтор, кнопка следующего дня и перезапуск
.\build.ps1 -Study Season41
.\artifacts\tests\Study.exe 2 42191 "$local\two" 0 true true
.\tools\SmokeCompact.ps1 -Zip artifacts\HockeyOffice-Windows-0.41.7.zip -Slot "$local\two\season.xml" -CurrentSlot "$base\artifacts\compat\old413.xml" -Output "$local\ui"
# Только в Git-копии, после фиксации версии
.\tools\Source417.ps1
~~~

Сценарий Pack417 создаёт локальный архив с готовыми программами, нужными входами и контрольными суммами. Изолированные процессы создают слоты версий 0.41.3 и 0.41.6 заново. Проверка сезона в Season417.cs ссылается на EXE соответствующей версии, повторяет 365 дней и сравнивает журнал переходов, статистику, тренеров и архив. Source417 создаёт частный архив из дерева Git с двумя дополнительными файлами. Он пересобирает игру после распаковки и сравнивает каждый файл Windows ZIP. Метки времени самих ZIP могут различаться.

Не публикуйте содержимое artifacts. Файлы реализации, инструкции и агрегаты хранятся в Git. Старые сетевые команды ниже относятся к прежним версиям и не входят в приёмку 0.41.7.

<details>
<summary>Архив сборки 0.41.6 и более ранних версий</summary>

# HockeyOffice 0.41.6 · сборка кандидата

Используйте Windows x64, .NET Framework 4.8, Roslyn и PowerShell. Команды выполняются по очереди из корня новой рабочей копии. Для Git задайте core.autocrlf=false. Не запускайте проверки на пользовательских слотах. Перед каждой серией укажите временные TEMP, TMP и HOCKEY_HOME. Полный порядок и результаты приведены в [журнале](docs/GOAL-STATUS.md).

## Справочник P1

В частном ZIP исходников PublicPositions32.csv находится в корне. В Git этого файла нет. Для сборки из Git поместите в корень копию из P1 с SHA-256 27CC6FC799FD2846EE1E6963ABF0DD12926C8FB2C4AE27DE7E483730D0E233BA. Для восстановления из локальных входов v1 можно выполнить `python tools\PublicPositions32.py ..\Data-G31\build-final1\evidence.sqlite ..\Research-G3\position-fit.csv`. Справочник встраивается в EXE. Выпуск с -Package требует этот файл и проверяет его хеш. Для самостоятельных сетевых тестов из Git разрешена сборка -Study без справочника. LanSeries использует фиксированную карту для проверки видимости.

~~~powershell
$local = New-Item -ItemType Directory ("artifacts/run-" + [guid]::NewGuid().ToString("N"))
$env:TEMP = $env:TMP = $env:HOCKEY_HOME = $local.FullName
$env:HOCKEY_OPENING31 = $null
.\build.ps1 -Test -Package
.\tools\VerifyG321.ps1
.\tools\VerifyG321.ps1 -Full
.\tools\SmokeIp.ps1 -Zip .\artifacts\HockeyOffice-Windows-0.41.6.zip
.\tools\PackFriends416.ps1
.\tools\PackG21Tests.ps1
Expand-Archive .\artifacts\HockeyOffice-Tests-0.41.6.zip "$local\kit"
& "$local\kit\Test-G21.ps1" -Transport both
~~~

Для раздельных запусков используйте pipe или tcp. Полный VerifyG321 включает сборку -Test -Package, распаковку, WinForms, G2, сезон и экраны. Для PositionChecks и Clubs31 нужны команды из журнала. Для дополнительной сборки Host понадобятся два проверенных opening.ho31 из комплекта хоста 0.41.5. Разместите их под artifacts/opening/strict и artifacts/opening/archive и выполните `.\tools\PackageHost31.ps1`. При использовании нового комплекта Host те же срезы лежат в его папке Host. Данные v2 не используются.

[Сетевая приёмка на двух ПК](Two-PC.md) · [Правила матча](docs/G321/rules.md) · [Подключение по IP](G21-Guide.md)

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

После сборки запустите artifacts/windows/HockeyOffice.exe. Для переноса используйте полный архив artifacts/HockeyOffice-Windows-0.41.6.zip. В него попадают игра и файлы из перечня GameFiles без дублирующего PublicPositions32.csv в проекте, включая шесть эффектов. Личные слоты, исполняемые файлы проверок, снимки тестов и дополнительные треки в поставку не входят.

## Профили 0.41.5

[Порядок проверок, импорт и ограничения](docs/G31/checks.md) · [Ключи и веса](docs/G31/skills.md). В стандартную проверку включены ProfilesCheck31, ContractCheck31 и ViewerCheck31. Проверки с предыдущей версией выполняются на отдельных копиях.

## Проверки и стенд

Параметр -Test собирает и выполняет семь штатных групп 0.41 и пять групп G1, G1.1, G1.2, CoopChecks, LinkChecks, три группы G3.1 и RulesCheck321 в интерактивной сессии Windows. Временные слоты создаются отдельно. Снимки окон Tests41 остаются в artifacts/tests. Ошибка компиляции или теста останавливает выполнение до упаковки.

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

Вариант с -Release повторяет проверку 16 групп, распаковывает новый Windows ZIP и вызывает точку входа с --coop в реальном цикле WinForms. Без этого ключа выполняются только проверки G2. В обоих вариантах запускается LanSeries с отдельными процессами через защищённые каналы Windows. Ключ -Tcp дополнительно запускает LinkChecks и LanSeries на 127.0.0.1. В изолированной среде подключение может блокироваться с ошибкой Windows 10013. На обычном ПК для проверки TCP можно запустить Test-G2-TCP.cmd из каталога проверки в распакованном архиве испытаний. Будут созданы tcp.csv и tcp.log рядом с программой. Ключ -Screen включает тесты окон, а -Season — календарный год четырёх менеджеров со сверкой полных протоколов.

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
.\tools\SmokeCompact.ps1 .\artifacts\HockeyOffice-Windows-0.41.6.zip .\artifacts\five\season.xml .\artifacts\old-231.xml .\artifacts\cleanG2
~~~

Протокол и порядок событий описаны в docs/G2/protocol.md. Результаты 0.41.6 приведены в docs/GOAL-STATUS.md. Исторический отчёт 0.41.4 сохранён в docs/G2/HockeyOffice-G2-0.41.4.md.

</details>
