-- Additive extension to the pinned G31.1 evidence DB. Existing trial views remain authoritative.
PRAGMA user_version=2;
CREATE TABLE side_audit(
 player_id TEXT PRIMARY KEY REFERENCES id_map,
 field TEXT NOT NULL CHECK(field IN ('shoots','catches')),
 group_code TEXT NOT NULL CHECK(group_code IN ('DEFER','PAIR','CLASS','SIDE','DOB')),
 directory TEXT CHECK(directory IN ('L','R')),
 decision TEXT NOT NULL CHECK(decision IN ('deferred','ordinary','pair_hold','class_hold','conflict')),
 side TEXT CHECK(side IN ('L','R')), confidence TEXT NOT NULL CHECK(confidence IN ('high','medium','low')),
 reason TEXT NOT NULL, CHECK((side IS NOT NULL)=(decision IN ('deferred','ordinary')))
) STRICT;
CREATE TRIGGER side_guard BEFORE INSERT ON side_audit WHEN
 NOT EXISTS(SELECT 1 FROM id_map i WHERE i.player_id=NEW.player_id
 AND (i.game_position='G')=(NEW.field='catches')
 AND (i.action='DEFER')=(NEW.decision='deferred')
 AND (i.action='PAIR_REVIEW')=(NEW.decision='pair_hold')
 AND (i.action='HOLD')=(NEW.decision='class_hold'))
 OR (NEW.side IS NOT NULL AND NEW.side IS NOT NEW.directory)
 BEGIN SELECT RAISE(ABORT,'illegal public side'); END;
CREATE TRIGGER side_immutable BEFORE UPDATE ON side_audit
 BEGIN SELECT RAISE(ABORT,'rebuild from reviewed sources'); END;
CREATE TABLE proposed_people(
 person_key TEXT PRIMARY KEY, official_id TEXT UNIQUE NOT NULL, registration TEXT NOT NULL CHECK(registration='unresolved'),
 permits_merge INTEGER NOT NULL CHECK(permits_merge=0)
) STRICT;
CREATE TABLE proposed_alias(
 player_id TEXT PRIMARY KEY REFERENCES identity, person_key TEXT NOT NULL REFERENCES proposed_people,
 create_career INTEGER NOT NULL CHECK(create_career=0)
) STRICT;
CREATE TABLE role_review(
 player_id TEXT NOT NULL REFERENCES id_map, slot TEXT NOT NULL CHECK(slot IN ('LW','C','RW','LD','RD')),
 kind TEXT NOT NULL CHECK(kind IN ('profile','list','sheet','reject','roster','statement')),
 source_season TEXT NOT NULL CHECK(source_season<'2026/27'),
 event TEXT CHECK(event<'2026-08-01'), published TEXT CHECK(published<'2026-08-01'),
 reference TEXT NOT NULL, locator TEXT NOT NULL, dated_by TEXT,
 PRIMARY KEY(player_id,slot,reference)
) STRICT;
CREATE TABLE role_delta(
 mode TEXT, player_id TEXT, field TEXT, source_id TEXT,
 PRIMARY KEY(mode,player_id,field,source_id),
 FOREIGN KEY(mode,player_id,field,source_id) REFERENCES position_proof,
 FOREIGN KEY(mode,source_id) REFERENCES sources
) STRICT;
CREATE VIEW deferred_reference AS
 SELECT a.player_id,i.game_position AS kind,i.start_day,a.side FROM side_audit a JOIN id_map i USING(player_id)
 WHERE a.decision='deferred' AND i.action='DEFER' AND i.start_day IN (32,68);
CREATE VIEW ordinary_overrides AS
 SELECT a.player_id,i.game_position AS kind,a.field,a.side FROM side_audit a JOIN id_map i USING(player_id)
 WHERE a.decision='ordinary' AND i.action='REVIEW' AND i.start_day=0;
