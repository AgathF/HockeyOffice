# HockeyOffice · PlayerSkills v6.1

Промежуточный этап сверки блоков. Рейтинги игры не изменены. Приватные файлы в local и outputs в репозиторий не входят.

Из 909 различий PS-A05 с MoneyPuck.com при совпавших ID и GP протоколы и события подтверждают 908 исправлений. В 906 случаях итог совпадает с MoneyPuck.com. Для расчёта используется только полный итог матчей НХЛ по идентификатору блокирующего. Сверены 94 424 строки полевых в 2 624 матчах. В рамках модели общего пропуска для двух команд восстановлено 178 и 260 матчей с пропущенными блоками. По одному блоку в каждом сезоне эта модель не объясняет.

Источники для локального воспроизведения — [IceAnalytics](https://github.com/andrewderango/IceAnalytics/tree/93c67707f02952adbb2e09bbf83564b539b7ac3c), [протоколы и события НХЛ](https://github.com/justinjjlee/NHL-Analytics/tree/284cd9b7beace4c5a2a9ad4c6231d06f4bac2fad/latest), [арены](https://github.com/Eric-DuBose/fineprintsports/tree/81d6b9503aaa62951945556da28a04b41f3adbec/nhl/game/data), [Real Time](https://github.com/owenmcfadden2/nhl-player-style/blob/b09557f64b8e1328d59ccd010b589af0362620bc/data/player_seasons.csv), сверка по [MoneyPuck.com](https://moneypuck.com/data.htm). Только локальное некоммерческое исследование.

После подготовки приватных входов запустить из этого каталога с Python 3.12, pandas и NumPy по порядку `events/protocol.py`, `events/audit.py`, `origin/diagnose.py`, `decide.py`. Данные плей-офф отделены. Итоговые решения сохраняются в local/corrections.csv. Результат этого этапа не предназначен для загрузки в игру.
