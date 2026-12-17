# 0.42.0-rc1-g211.2 · возврат в клуб после изменения сети

Ветка [experiment/g211-virtual-lan](https://github.com/AgathF/HockeyOffice/tree/experiment/g211-virtual-lan). База [g211.1](https://github.com/AgathF/HockeyOffice/commit/1d2202e4c452c3ea492909960c61768d71f9b8a1). Для [RC2 LAN](https://github.com/AgathF/HockeyOffice/commit/c317ecbf8ab9900cfad9c76ebe148ebb14d59731) выделен [сетевой коммит 9229604](https://github.com/AgathF/HockeyOffice/commit/92296047596b8d4c560ea8b89bed28be5a794a31). Все девять файлов исправления прошли git apply --check на отдельной копии RC2 LAN. Ветка интеграции не менялась.

| Критерий | До | После | Проверка |
|---|---|---|---|
| Новый IPv4 или индекс у гостя | Нужно закрыть кабинет | Подтверждение маршрута на паузе | [Окно возврата](Recovery.png), Lan211Checks.Recovery |
| Новый адрес или порт хоста | Нужен вход через меню | Можно вставить новый HO2 прежнего места, чужой отпечаток и секрет отклоняются | CoopLanRecovery, LanPeer.Rebind |
| Ответ потерян и адрес сменился | При выходе из кабинета терялась ожидающая команда | Сохраняется её номер и ID. Хост возвращает квитанцию | [Пауза](Pause.png), Lan211Checks.LostReply |
| Одинаковый IPv4 у VPN и физического устройства | Второй адрес мог не попасть в выборку LAN | Проверяются также интерфейсы вне списка LAN | CoopLanRoutes, Lan211Checks.Routes |
| Отключение устройства | В меню мог остаться активным запуск | Кнопки и подсказки обновляются при исчезновении привязки | CoopLanWindows, CoopNetworkLobby, CoopIpLobby |

Roslyn, .NET Framework 4.8, 92 локальные проверки. В первом снимке паузы при ручной обработке событий WinForms кнопки не прорисовались. Для действий выделена отдельная строка. В стандартном цикле Application.Run проверены видимость, границы кнопок и возврат после потери ответа. В тесте хост сохраняет готовность одного гостя, ответ отбрасывается, тот же запрос принимается как повтор. Игра продолжает использовать прежнее место и одну квитанцию. Матчи и сетевые подключения не запускались.

~~~powershell
.\build.ps1 -Toolchain Roslyn -Study Lan211Checks
.\artifacts\tests\Study.exe .\artifacts\G211ScreensFinal
.\build.ps1 -Toolchain Roslyn -Package
~~~

Пакеты в `artifacts` — `HockeyOffice-Windows-0.42.0-rc1-g211.2.zip` и `HockeyOffice-Source-0.42.0-rc1-g211.2.zip`. [Как начать](../../G211.txt) · [Что проверит пользователь на двух ПК](Network.md) · [Как передать отчёт](Diagnostics.md) · [Сравнение с RC2](Audit.md).
