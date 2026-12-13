-- SQLite. Выполнять на копии HockeyOffice-G3.sqlite в режиме чтения.
-- Опорные данные и исходное написание ID.
SELECT league, club, name, player_id, birth_source_raw, game_position, source_profile,
       LW, C, RW, LD, RD, G, shoots, catches, usual_line, line_sample, ovr, import_status
FROM roster WHERE player_id IN ('aim','sim100168','mhl1073868196','sim100351');

-- Все версии хвата Бондаря с источниками.
SELECT field, value, kind, observation, observed_on, checked_on, confidence, url, basis
FROM evidence WHERE player_id='sim100168' AND field='shoots';

-- Роли при одинаковом общем рейтинге.
SELECT * FROM coach_review WHERE player_id IN ('sim100095','sim100440');

-- Отдельная оценка. Поля группы, объёма наблюдений и источника.
SELECT e.player_id, s.name, e.value, e.method, e.confidence, e.observed, e.exposure,
       e.group_rate, e.prior, e.raw, e.source
FROM estimate e JOIN skill s USING(key)
WHERE e.player_id='aim' AND e.key IN ('faceoff','finishing','passing','speed');

-- Пробелы защитников по клубам.
SELECT league, club, COUNT(*) AS defenders,
       SUM(CASE WHEN LD IS NULL AND RD IS NULL THEN 1 ELSE 0 END) AS unknown_side
FROM roster WHERE game_position='D' AND league <> 'FA'
GROUP BY league,club ORDER BY unknown_side DESC,league,club;

-- Проверка сезонной реконструкции и более строгого датированного варианта.
SELECT a.player_id, a.as_of, a.C AS archive_c, d.C AS dated_c, a.shoots
FROM opening_fit a INNER JOIN opening_dated d USING(player_id,season,as_of)
WHERE a.player_id='abrosimov';

-- Первичные свидетельства старта, при строго датированном отборе оставить precision='day'.
SELECT * FROM opening_evidence WHERE player_id='abrosimov' ORDER BY precision,observed_on;

-- Неразрешённые совпадения личности.
SELECT name, birth, club, player_id, possible_same_player FROM identity_link ORDER BY birth, name;
