# HockeyOffice · Клубный офис КХЛ

Настольный менеджер хоккейного клуба для Windows. Выберите клуб КХЛ, наймите штаб, соберите состав под потолок зарплат и проведите его через регулярный чемпионат и плей-офф. Карьеру можно продолжить в следующем сезоне. Базовая дата карьеры — 1 августа 2026 года. Оценки выпуска 0.28 ретроспективно учитывают часть сезона 2026/27.

## Запуск готовой игры

Скачайте архив Windows со страницы Releases приватного репозитория, распакуйте в отдельную папку и запустите `HockeyOffice.exe`. Портреты и справочники поставляются вместе с игрой. Интернета для игры не требуется. Карьеры хранятся в профиле Windows, в `%LOCALAPPDATA%\HockeyOfficePrototype`. Для проверки старого сохранения можно предварительно скопировать эту папку.

## Сборка из исходников

Нужны Windows с .NET Framework 4.8 (или 4.8.1), входящим в него C#-компилятором и Windows PowerShell 5.1. Используется обычный WinForms без загрузки пакетов NuGet. Для клонирования нужен Git и доступ к приватному репозиторию.

```powershell
git clone https://github.com/AgathF/HockeyOffice.git
cd HockeyOffice
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Test -Package
.\build\HockeyOffice\HockeyOffice.exe
```

Команда без ключей собирает игру. Ключ `-Test` запускает проверки симуляции, сохранений, переговоров и окон WinForms. Ключ `-Package` создаёт архив в `build`. Номер берётся из файла `VERSION`.

## Архитектура

| Часть игры | Где искать код |
|---|---|
| Карьера, игроки, сохранения и миграции | Hockey.cs, LeagueExpansion.cs, CareerSeasons.cs |
| Календарь, симуляция дня, плей-офф | SeasonCalendar.cs, OfficialDesk.cs |
| Быстрый прогноз и подробная модель | MatchModel.cs, PeriodMatch.cs, SpatialPlay.cs, HockeyActions.cs |
| Координаты, тактика и повтор | TacticalMovement.cs, SpatialReplay.cs, RinkReplayDesk.cs |
| Оценка, развитие и здоровье | LeagueAssessment.cs, SeasonReview.cs, PlayerDevelopment.cs, Health.cs |
| Взаимоотношения и работа штаба | CoachBook.cs, CoachImpact.cs, DressingRoom.cs |
| Интерфейс и итоговые награды | Desktop.cs, SeasonDesk.cs, SeasonHonours.cs |
| Регрессии и эксперименты | Check.cs, файлы *Check.cs, TrackingReview.js |

Модель хранит параметры и состав участников матча в протоколе. Интерфейс читает тот же протокол для матча, сводки и повтора. Таблицы CSV используют внутренний ID игрока. Перед внешним сравнением проверяйте сезон, позицию и время на льду.

## Для команды

[Изменения версий](CHANGELOG.md) · [Совместная разработка](CONTRIBUTING.md) · [План](ROADMAP.md) · [Источники и лицензии](THIRD_PARTY_NOTICES.md) · [Проверка модели](docs/Validation.md) · [Подробная история до 0.27](docs/History.md)
