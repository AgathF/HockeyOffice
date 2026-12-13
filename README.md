# HockeyOffice · хоккейный менеджер КХЛ

Возглавьте клуб КХЛ и проведите его от предсезонки до плей-офф. Подбирайте тренерский штаб, договаривайтесь с агентами и решайте, кому дать место в составе под потолком зарплат. Карьера начинается **1 августа 2026 года** и продолжается из сезона в сезон.

**[Скачать игру для Windows · 0.32](https://github.com/AgathF/HockeyOffice/releases/download/v0.32/HockeyOffice-Windows-0.32.zip)** · [Исходники 0.41.4](https://github.com/AgathF/HockeyOffice/tree/archive/v0.41.4) · [Как играть вместе](https://github.com/AgathF/HockeyOffice/blob/archive/v0.41.4/G2-Guide.md)

| Цель | Версия | Как начать |
|---|---|---|
| Сразу сыграть одному | [0.32 · готовый релиз](https://github.com/AgathF/HockeyOffice/releases/tag/v0.32) | Распакуйте ZIP целиком в отдельную папку и запустите `HockeyOffice.exe`. |
| Играть одному или с друзьями | [0.41.4 · исходники](https://github.com/AgathF/HockeyOffice/tree/archive/v0.41.4) | Соберите игру по инструкции ниже. Доступны фарм-клубы ВХЛ, молодёжные команды и совместная карьера для 2–4 менеджеров. |

В `main` и [Releases](https://github.com/AgathF/HockeyOffice/releases) сейчас **0.32**. Исходники **0.41.4** находятся в отдельной ветке `archive/v0.41.4`.

## Первый день в клубе

В примере ниже у СКА в кассе 340 млн ₽, а зарплатная ведомость уже занимает 933 из 950 млн ₽. До потолка остаётся **17 млн ₽**. Если новичок займёт под потолком 20 млн ₽, придётся освободить ещё 3 млн ₽ или поискать усиление в резерве.

![Кабинет менеджера СКА в HockeyOffice 0.41.4. Состав, условия контракта и бюджет на старте совместной карьеры.](https://raw.githubusercontent.com/AgathF/HockeyOffice/99f476aed20aa9a4bee7fbff5c0e63c13358d65e/docs/G2/screens/office.png)

В одиночной карьере 0.41.4 попробуйте три решения перед первым матчем.

- **Удержать лидера.** В «Моём составе» откройте карточку игрока и выберите «Продлить». Сравните запрос агента, роль в команде и сумму, которая останется под потолком.
- **Дать шанс воспитаннику.** В «Академии» переведите подходящего игрока от 18 лет в фарм-клуб. Чтобы вызвать его в основу, откройте «ВХЛ и резерв» → «Резерв».
- **Проверить сочетания.** В «Звеньях» предложите тренеру тройку или пару защитников. После нескольких игр сравните их совместное время и результативность в формате 5 на 5.

<details>
<summary><b>Матч-центр 0.41.4 · как посмотреть повтор матча</b></summary>

![Повтор матча СКА и «Лады» с расположением игроков, перемоткой по периодам и статистикой.](https://raw.githubusercontent.com/AgathF/HockeyOffice/99f476aed20aa9a4bee7fbff5c0e63c13358d65e/docs/G2/screens/replay.png)

В календаре дважды нажмите на сыгранный матч. В совместной карьере откройте «Матчи» → «Протокол и повтор». Можно менять скорость и переходить к нужному периоду.

Игра хранит подробные записи пяти последних завершённых матчей каждого клуба. Встречу можно пересмотреть, пока она входит в пятёрку хотя бы одного из соперников. После этого остаются итоги и статистика. Чтобы сохранить любимый повтор, создайте отдельное сохранение, пока запись доступна.

</details>

## Сборка 0.41.4 для Windows

Понадобятся Git, PowerShell, .NET Framework 4.8 или 4.8.1 и один из двух наборов инструментов.

- **Visual Studio Build Tools** с компилятором Roslyn и поддержкой C# 7.3.
- **.NET SDK 8** и **.NET Framework 4.8 Developer Pack**.

Откройте PowerShell в папке, где хотите разместить проект.

```powershell
git clone --branch archive/v0.41.4 --single-branch https://github.com/AgathF/HockeyOffice.git HockeyOffice-0.41.4
Set-Location .\HockeyOffice-0.41.4
.\build.ps1 -Test -Package
```

После успешной сборки запустите `artifacts\windows\HockeyOffice.exe`. Чтобы сыграть с друзьями, передайте им весь архив `artifacts\HockeyOffice-Windows-0.41.4.zip`. Каждому участнику нужна одна и та же сборка.

[Варианты сборки и проверок](https://github.com/AgathF/HockeyOffice/blob/archive/v0.41.4/BUILD.md) · [Изменения версий](https://github.com/AgathF/HockeyOffice/blob/archive/v0.41.4/CHANGELOG.md) · [Результаты испытаний](https://github.com/AgathF/HockeyOffice/blob/archive/v0.41.4/docs/G2/HockeyOffice-G2-0.41.4.md)

## Совместная карьера в 0.41.4

Запустите `Start-Coop.cmd` из распакованной игры или выберите **«Карьера» → «Совместная игра»**. Создайте новую партию на 2–4 человек, включая хоста. Остальными клубами управляет ИИ.

- **За одним компьютером** выберите «Один ПК», укажите разные клубы и личные коды. Завершив ход, нажмите «Готов» и «Передать управление».
- **По локальной сети** хост выбирает «Создать по сети» → LAN и отправляет каждому гостю личное приглашение. Гость вставляет его на вкладке «Подключиться».

Когда все нажмут **«Готов»**, хост рассчитает один игровой день. В совместной карьере менеджер может выбрать стартового вратаря перед матчем. Тренер формирует звенья и принимает решения по ходу встречи.

Сетевой режим проверяли в отдельных процессах на одном компьютере. Игра между двумя физическими ПК пока не проверена. [Подключение, восстановление партии и ограничения](https://github.com/AgathF/HockeyOffice/blob/archive/v0.41.4/G2-Guide.md)

## Сохранения

Перед обновлением закройте игру и скопируйте папку `%LOCALAPPDATA%\HockeyOfficePrototype`. Этот путь можно вставить в адресную строку Проводника.

- Одиночную карьеру 0.41.3 можно продолжить в 0.41.4. Для возврата к старой версии сохраните исходный файл.
- Совместная карьера хранится у хоста в подпапке `G2`. Не публикуйте файлы `.hcoop`, резервные копии и приглашения в открытых обсуждениях.

## Исходники и данные

Часть зарплат, сроков контрактов и показателей игроков рассчитана по модели. Стартовая база 0.41.4 также учитывает сведения, опубликованные после 1 августа 2026 года. Отдельные исследования и прототипы ниже не входят в эту сборку.

| Раздел | Где смотреть |
|---|---|
| Карьера, матчи и повторы | [Код симуляции](https://github.com/AgathF/HockeyOffice/tree/archive/v0.41.4/HockeyOffice) · [Архив матчей](https://github.com/AgathF/HockeyOffice/blob/archive/v0.41.4/RollingArchive.cs) · [Проверки](https://github.com/AgathF/HockeyOffice/tree/archive/v0.41.4/tests) |
| Совместная игра | [Управление партией](https://github.com/AgathF/HockeyOffice/blob/archive/v0.41.4/CoopSession.cs) · [Протокол обмена](https://github.com/AgathF/HockeyOffice/blob/archive/v0.41.4/docs/G2/protocol.md) |
| Игроки | [Позиции, хват и навыки](https://github.com/AgathF/HockeyOffice/blob/research/g3/Research-G3/G3-report.md) · [Данные на начало карьеры](https://github.com/AgathF/HockeyOffice/blob/research/g3/G3-Addendum/package/G3-addendum.md) |
| Контракты | [Исследование зарплат](https://github.com/AgathF/HockeyOffice/blob/research/g4-pay/Research-G4-Pay/G4-Pay.md) · [Перепроверка 142 записей](https://github.com/AgathF/HockeyOffice/blob/research/g4-pay/Research-G4-Pay/Recheck/Pay-142/G4-Pay-Recheck.md) |
| Прототипы | [Плавное движение на льду](https://github.com/AgathF/HockeyOffice/tree/experiment/v0.41.2-V1) · [Схема позиций в карточке](https://github.com/AgathF/HockeyOffice/tree/experiment/v0.41.3-Positions) |

<details>
<summary><b>Версия 0.32 и предыдущие выпуски</b></summary>

Для сборки из `main` нужны Windows, .NET Framework 4.8 или 4.8.1 и Windows PowerShell 5.1. Используется встроенный компилятор .NET Framework.

```powershell
git clone --branch main --single-branch https://github.com/AgathF/HockeyOffice.git HockeyOffice-main
Set-Location .\HockeyOffice-main
.\build.ps1 -Test -Package
.\build\HockeyOffice\HockeyOffice.exe
```

[Изменения 0.32](changes/0.32.md) · [Офис и календарь](docs/Office-0.32.md) · [Сезон 0.31](docs/Season-0.31.md) · [Экономика 0.30](docs/Economy-0.30.md) · [Проверка 0.29](docs/Validation-0.29.md) · [История до 0.27](docs/History.md)

</details>

[Сообщить об ошибке](https://github.com/AgathF/HockeyOffice/issues/new/choose) · [Как участвовать в разработке](CONTRIBUTING.md) · [План](https://github.com/AgathF/HockeyOffice/blob/archive/v0.41.4/ROADMAP.md) · [Источники и лицензии](https://github.com/AgathF/HockeyOffice/blob/archive/v0.41.4/THIRD_PARTY_NOTICES.md)
