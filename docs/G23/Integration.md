# G2.3 · граница модулей

Основа — RC2 c317ecb и VPN 86799ea, включая 9229604. Сборка включает все файлы *.cs и tests/*.cs. Отдельная ветка experiment/v0.42-g23-club может подключить свои файлы через следующие partial-классы пространства имён HockeyOffice.

- В static partial class Rules23 предусмотрен static partial void RegisterClub23(). В реализации регистрируется каждая команда отдельно через Add("имя", o => ...), где предикат проверяет поля Order. Параметры сверх обычных полей — Arg, Ref23 (строки до 128 знаков), Take, Give (массивы коротких ID). Неподдерживаемые параметры требуется отклонять. Все команды проходят общий разбор и проверку полномочий.
- В sealed partial class Session предусмотрен partial void ClubAction23(Manager m, Order o, ref Answer answer). Выполняется уже внутри game.AsManager(m.Club), под блокировкой. Не вызывать Persist, не менять квитанции. Отказ не должен изменять модель.
- В static partial class Projection предусмотрен static partial void ClubView23(Career c, Manager m, Overview v) в персональном контексте. В sealed partial class Overview разрешены поля DTO. Полные объекты карьеры не передавать.
- В sealed partial class CoopDesk предусмотрены partial void ClubPages23() и partial void ClubRender23(Overview v). Для отправки доступны Act, Order.Make и Fetch. Обновление личной панели привязано к ответу хоста.
- Сохранения остаются на хосте. Перед интеграцией сверяются поля ManagerDesk, смена контекста в Capture/Apply и обработка устаревших команд. Транспорт, версия протокола и повтор квитанций принадлежат спортивной ветке. Версия игры, документация и состав пакета согласуются при слиянии.
