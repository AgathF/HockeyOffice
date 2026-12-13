PRAGMA foreign_keys=ON;
PRAGMA user_version=1;
CREATE TABLE id_map(
 player_id TEXT PRIMARY KEY COLLATE BINARY, league TEXT NOT NULL CHECK(league IN('KHL','VHL','MHL','FA')),
 club_id INTEGER, game_position TEXT NOT NULL CHECK(game_position IN('F','D','G')),origin TEXT NOT NULL,
 start_day INTEGER NOT NULL,action TEXT NOT NULL CHECK(action IN('REVIEW','PAIR_REVIEW','DEFER','HOLD')),case_id TEXT,
 age_ref INTEGER CHECK(age_ref BETWEEN 14 AND 55),age_status TEXT,birth_reference TEXT,flags TEXT,
 CHECK((start_day>0)=(action='DEFER')),CHECK((player_id='mhl1073868196')=(action='HOLD'))
) STRICT;
CREATE TABLE dictionary(key TEXT PRIMARY KEY,class TEXT CHECK(class IN('S','G')),name TEXT,observable TEXT) STRICT;
CREATE TABLE identity(case_id TEXT,player_id TEXT PRIMARY KEY REFERENCES id_map,other_id TEXT REFERENCES id_map,
 official_id TEXT,identity TEXT,rights TEXT,registration_at_cut TEXT,"merge" TEXT CHECK("merge"='forbidden'),dates TEXT,reference TEXT) STRICT;
CREATE TABLE events(
 event TEXT PRIMARY KEY,canonical TEXT NOT NULL REFERENCES events(event) DEFERRABLE INITIALLY DEFERRED,
 league TEXT NOT NULL, observed_on TEXT NOT NULL CHECK(observed_on<'2026-08-01'),
 fixture TEXT NOT NULL,reference TEXT NOT NULL,usage TEXT CHECK(usage IN ('single_box','goalies_only')),
 CHECK((event=canonical)=(usage='single_box')),UNIQUE(fixture,usage)
) STRICT;
CREATE TABLE observations(
 rec_id TEXT PRIMARY KEY,feed TEXT NOT NULL,league TEXT NOT NULL,event TEXT NOT NULL,source_season TEXT NOT NULL,
 observed_on TEXT,precision TEXT NOT NULL,reference TEXT NOT NULL,team TEXT,jersey TEXT,role TEXT,player_id TEXT REFERENCES id_map,
 id_ref TEXT,match_rule TEXT,games INTEGER,seconds REAL,goals INTEGER,assists INTEGER,shots INTEGER,saves INTEGER,minor INTEGER,
 blocks INTEGER,hits INTEGER,draws INTEGER,wins INTEGER,takeaways INTEGER,intercepts INTEGER,attempts INTEGER,successful INTEGER,misses INTEGER,penalized INTEGER,
 CHECK((precision='day' AND observed_on IS NOT NULL AND observed_on<'2026-08-01') OR
 (precision='season' AND observed_on IS NULL AND source_season<'2026/27')),
 CHECK(wins BETWEEN 0 AND draws),CHECK(successful BETWEEN 0 AND attempts),CHECK(saves BETWEEN 0 AND shots)
) STRICT;
CREATE UNIQUE INDEX one_appearance ON observations(player_id,observed_on) WHERE feed IN ('protocol','club');
CREATE TRIGGER event_gate BEFORE INSERT ON observations
 WHEN NEW.feed IN ('club','protocol','series') AND NOT EXISTS (
  SELECT 1 FROM events e WHERE e.event=NEW.event AND e.observed_on=NEW.observed_on AND e.league=NEW.league
  AND e.reference=NEW.reference AND (e.usage='single_box' OR (NEW.feed='club' AND NEW.role='G')))
 BEGIN SELECT RAISE(ABORT,'event mismatch'); END;
CREATE TABLE parameters(key TEXT REFERENCES dictionary,num TEXT,den TEXT,sign INTEGER,basis TEXT,unit TEXT,min INTEGER,k INTEGER,
 scale INTEGER,centre INTEGER,"limit" INTEGER,origin TEXT,available_through TEXT CHECK(available_through<'2026-08-01'),PRIMARY KEY(key,unit)) STRICT;
CREATE TABLE positions(
 mode TEXT CHECK(mode IN('strict','archive')),player_id TEXT REFERENCES id_map,season TEXT CHECK(season='2026/27'),as_of TEXT CHECK(as_of='2026-08-01'),
 LW INTEGER CHECK(LW BETWEEN 0 AND 3),C INTEGER CHECK(C BETWEEN 0 AND 3),RW INTEGER CHECK(RW BETWEEN 0 AND 3),
 LD INTEGER CHECK(LD BETWEEN 0 AND 3),RD INTEGER CHECK(RD BETWEEN 0 AND 3),G INTEGER CHECK(G BETWEEN 0 AND 3),
 shoots TEXT CHECK(shoots IN ('L','R')),catches TEXT CHECK(catches IN ('L','R')),
 CHECK(shoots IS NULL OR catches IS NULL),CHECK(player_id!='sim100168' OR shoots IS NULL),
 PRIMARY KEY(mode,player_id,season,as_of),UNIQUE(mode,player_id)
) STRICT;
CREATE TABLE sources(
 mode TEXT CHECK(mode IN('strict','archive')),source_id TEXT,source_season TEXT NOT NULL,observed_on TEXT,precision TEXT NOT NULL,
 reference TEXT NOT NULL,basis TEXT NOT NULL,PRIMARY KEY(mode,source_id),
 CHECK((precision='day' AND observed_on IS NOT NULL AND observed_on<'2026-08-01') OR
 (mode='archive' AND precision='season' AND observed_on IS NULL AND source_season<'2026/27'))
) STRICT;
CREATE TABLE position_proof(
 mode TEXT,player_id TEXT,field TEXT NOT NULL,value TEXT NOT NULL,origin TEXT NOT NULL,confidence TEXT NOT NULL,
 source_id TEXT,dated_by TEXT, PRIMARY KEY(mode,player_id,field,source_id),
 FOREIGN KEY(mode,player_id) REFERENCES positions(mode,player_id), FOREIGN KEY(mode,source_id) REFERENCES sources
) STRICT;
CREATE INDEX proof_source ON position_proof(mode,source_id);
CREATE TABLE cohorts(
 mode TEXT,group_id TEXT,league TEXT,key TEXT,unit TEXT,num TEXT,feed TEXT,group_y REAL,group_n REAL,last_day TEXT,
 reference TEXT,method TEXT,rows INTEGER,PRIMARY KEY(mode,group_id),FOREIGN KEY(key,unit) REFERENCES parameters
) STRICT;
CREATE TABLE cohort_inputs(mode TEXT,group_id TEXT,rec_id TEXT REFERENCES observations,
 PRIMARY KEY(mode,group_id,rec_id),FOREIGN KEY(mode,group_id) REFERENCES cohorts) STRICT, WITHOUT ROWID;
CREATE TABLE skills(
 mode TEXT,player_id TEXT,season TEXT,as_of TEXT,key TEXT REFERENCES dictionary,value INTEGER NOT NULL CHECK(value BETWEEN 1 AND 99),
 method TEXT NOT NULL CHECK(method IN('observed','estimated','prior')),
 confidence TEXT NOT NULL CHECK(confidence IN('high','medium','low')),source_id TEXT NOT NULL,
 PRIMARY KEY(mode,player_id,season,as_of,key), UNIQUE(mode,source_id),UNIQUE(mode,player_id,key),
 FOREIGN KEY(mode,player_id,season,as_of) REFERENCES positions, FOREIGN KEY(mode,source_id) REFERENCES sources
) STRICT;
CREATE TRIGGER class_gate BEFORE INSERT ON skills WHEN
 (SELECT class FROM dictionary WHERE key=NEW.key) != (SELECT CASE game_position WHEN 'G' THEN 'G' ELSE 'S' END FROM id_map WHERE player_id=NEW.player_id)
 OR (SELECT action FROM id_map WHERE player_id=NEW.player_id)!='REVIEW'
 BEGIN SELECT RAISE(ABORT,'wrong class or excluded ID'); END;
CREATE TABLE calculations(
 mode TEXT,source_id TEXT,player_id TEXT,key TEXT,value INTEGER,method TEXT,confidence TEXT,group_id TEXT,league TEXT,feed TEXT,
 unit TEXT,games INTEGER,seconds REAL,y REAL,n REAL,reference_y REAL,reference_n REAL,mean REAL,k REAL,weight REAL,
 rate REAL,score REAL,personal_last TEXT,observed_on TEXT,precision TEXT,records TEXT,basis TEXT,
 PRIMARY KEY(mode,source_id),FOREIGN KEY(mode,player_id,key) REFERENCES skills(mode,player_id,key),
 FOREIGN KEY(mode,source_id) REFERENCES skills(mode,source_id),FOREIGN KEY(mode,group_id) REFERENCES cohorts,
 FOREIGN KEY(key,unit) REFERENCES parameters
) STRICT;
CREATE TABLE personal_inputs(mode TEXT,source_id TEXT,rec_id TEXT REFERENCES observations,
 PRIMARY KEY(mode,source_id,rec_id),FOREIGN KEY(mode,source_id) REFERENCES calculations) STRICT, WITHOUT ROWID;
CREATE VIEW lineage AS SELECT c.mode,c.player_id,c.key,c.value,c.n,c.weight,c.group_id,o.rec_id,o.event,o.observed_on,o.reference
 FROM calculations c JOIN personal_inputs i USING(mode,source_id) JOIN observations o USING(rec_id);
CREATE VIEW position_history AS SELECT p.mode,p.player_id,p.field,p.value,p.origin,p.confidence,s.precision,s.observed_on,s.reference,s.basis
 FROM position_proof p JOIN sources s USING(mode,source_id);
CREATE TABLE field_holds(
 mode TEXT,player_id TEXT,field TEXT NOT NULL CHECK(field IN ('shoots','catches')),
 reason TEXT NOT NULL,detail TEXT NOT NULL,baseline TEXT CHECK(baseline IN ('L','R')),
 import_action TEXT NOT NULL CHECK(import_action='skip_field'),
 PRIMARY KEY(mode,player_id,field),FOREIGN KEY(mode,player_id) REFERENCES positions(mode,player_id)
) STRICT;
-- Read-only preview. NULL in a preview never authorizes clearing a destination field.
CREATE VIEW trial_positions AS
 SELECT p.mode,p.player_id,p.season,p.as_of,p.LW,p.C,p.RW,p.LD,p.RD,p.G,
 CASE WHEN s.field IS NULL THEN p.shoots END AS shoots,
 CASE WHEN c.field IS NULL THEN p.catches END AS catches
 FROM positions p JOIN id_map i USING(player_id)
 LEFT JOIN field_holds s ON (s.mode=p.mode AND s.player_id=p.player_id AND s.field='shoots')
 LEFT JOIN field_holds c ON (c.mode=p.mode AND c.player_id=p.player_id AND c.field='catches')
 WHERE i.action='REVIEW' AND i.start_day=0;
CREATE VIEW trial_skills AS
 SELECT s.mode,s.player_id,s.season,s.as_of,s.key,s.value,s.method,s.confidence,s.source_id
 FROM skills s JOIN trial_positions p USING(mode,player_id,season,as_of);
