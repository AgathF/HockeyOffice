PRAGMA foreign_keys=ON;
PRAGMA user_version=1;
CREATE TABLE "player" (
  "player_id" TEXT NOT NULL,
  "season" TEXT NOT NULL,
  "as_of" TEXT NOT NULL,
  "league" TEXT,
  "club" TEXT,
  "club_id" INTEGER,
  "name" TEXT,
  "birth_year_game" INTEGER,
  "birth_source_raw" TEXT,
  "birth_url" TEXT,
  "game_position" TEXT,
  "import_status" TEXT,
  "primary_profile" TEXT,
  "other_profile" TEXT,
  "source_profile" TEXT,
  "usual_line" INTEGER,
  "line_sample" INTEGER,
  "line_counts" TEXT,
  "source_ref" TEXT,
  "profile_url" TEXT,
  "start_day" INTEGER,
  PRIMARY KEY("player_id","season","as_of")
) STRICT;
CREATE TABLE "position_fit" (
  "player_id" TEXT NOT NULL,
  "season" TEXT NOT NULL,
  "as_of" TEXT NOT NULL,
  "LW" INTEGER,
  "C" INTEGER,
  "RW" INTEGER,
  "LD" INTEGER,
  "RD" INTEGER,
  "G" INTEGER,
  "shoots" TEXT,
  "catches" TEXT,
  PRIMARY KEY("player_id","season","as_of"),
  FOREIGN KEY("player_id","season","as_of") REFERENCES player("player_id","season","as_of"),
  CHECK ("LW" BETWEEN 0 AND 3),
  CHECK ("C" BETWEEN 0 AND 3),
  CHECK ("RW" BETWEEN 0 AND 3),
  CHECK ("LD" BETWEEN 0 AND 3),
  CHECK ("RD" BETWEEN 0 AND 3),
  CHECK ("G" BETWEEN 0 AND 3),
  CHECK(shoots IN ('L','R')),
  CHECK(catches IN ('L','R')),
  CHECK(shoots IS NULL OR catches IS NULL)
) STRICT;
CREATE TABLE "evidence" (
  "player_id" TEXT NOT NULL,
  "season" TEXT NOT NULL,
  "as_of" TEXT NOT NULL,
  "field" TEXT NOT NULL,
  "value" TEXT,
  "kind" TEXT,
  "observation" TEXT,
  "observed_on" TEXT,
  "checked_on" TEXT,
  "source_season" TEXT,
  "url" TEXT NOT NULL,
  "confidence" TEXT NOT NULL,
  "basis" TEXT NOT NULL,
  FOREIGN KEY("player_id","season","as_of") REFERENCES player("player_id","season","as_of"),
  CHECK(kind IN ('fact','estimate','game'))
) STRICT;
CREATE TABLE "opening_fit" (
  "player_id" TEXT NOT NULL,
  "season" TEXT NOT NULL,
  "as_of" TEXT NOT NULL,
  "LW" INTEGER,
  "C" INTEGER,
  "RW" INTEGER,
  "LD" INTEGER,
  "RD" INTEGER,
  "G" INTEGER,
  "shoots" TEXT,
  "catches" TEXT,
  PRIMARY KEY("player_id","season","as_of")
) STRICT;
CREATE TABLE "opening_dated" (
  "player_id" TEXT NOT NULL,
  "season" TEXT NOT NULL,
  "as_of" TEXT NOT NULL,
  "LW" INTEGER,
  "C" INTEGER,
  "RW" INTEGER,
  "LD" INTEGER,
  "RD" INTEGER,
  "G" INTEGER,
  "shoots" TEXT,
  "catches" TEXT,
  PRIMARY KEY("player_id","season","as_of")
) STRICT;
CREATE TABLE "opening_evidence" (
  "player_id" TEXT NOT NULL,
  "season" TEXT NOT NULL,
  "as_of" TEXT NOT NULL,
  "field" TEXT NOT NULL,
  "value" TEXT,
  "kind" TEXT,
  "observation" TEXT,
  "observed_on" TEXT,
  "checked_on" TEXT,
  "source_season" TEXT,
  "url" TEXT NOT NULL,
  "confidence" TEXT NOT NULL,
  "basis" TEXT NOT NULL,
  "precision" TEXT,
  FOREIGN KEY("player_id","season","as_of") REFERENCES opening_fit("player_id","season","as_of")
) STRICT;
CREATE TABLE "opening_coverage" (
  "league" TEXT,
  "keys" TEXT,
  "available_in_game" TEXT,
  "archive_profile" TEXT,
  "dated_fit" TEXT,
  "fit_any" TEXT,
  "LW" TEXT,
  "C" TEXT,
  "RW" TEXT,
  "LD" TEXT,
  "RD" TEXT,
  "G" TEXT,
  "shoots" TEXT,
  "catches" TEXT
) STRICT;
CREATE TABLE "height_review" (
  "player_id" TEXT,
  "season" TEXT,
  "as_of" TEXT,
  "league" TEXT,
  "name" TEXT,
  "game_cm" INTEGER,
  "ep_cm" INTEGER,
  "url" TEXT,
  "reason" TEXT,
  FOREIGN KEY("player_id","season","as_of") REFERENCES player("player_id","season","as_of")
) STRICT;
CREATE TABLE "skill" (
  "key" TEXT,
  "name" TEXT,
  "group" TEXT,
  "meaning" TEXT,
  "decision" TEXT,
  "execution" TEXT,
  "interaction" TEXT,
  "market" TEXT,
  "observable" TEXT,
  "estimation" TEXT,
  "scouting" TEXT,
  "validation" TEXT,
  "context" TEXT,
  "metric" TEXT,
  "stage" TEXT,
  "direction" INTEGER,
  "beta" REAL,
  PRIMARY KEY(key),
  CHECK(direction IN (-1,1))
) STRICT;
CREATE TABLE "estimate" (
  "player_id" TEXT NOT NULL,
  "season" TEXT NOT NULL,
  "as_of" TEXT NOT NULL,
  "key" TEXT NOT NULL,
  "value" INTEGER NOT NULL,
  "method" TEXT,
  "confidence" TEXT,
  "group" TEXT,
  "source_season" TEXT,
  "source" TEXT,
  "observed" REAL,
  "exposure" REAL,
  "group_rate" REAL,
  "weight" REAL,
  "prior" REAL,
  "legacy_projection" REAL,
  "raw" REAL,
  PRIMARY KEY(player_id,season,as_of,key),
  FOREIGN KEY("player_id","season","as_of") REFERENCES player("player_id","season","as_of"),
  FOREIGN KEY(key) REFERENCES skill(key),
  CHECK(value BETWEEN 1 AND 99)
) STRICT;
CREATE TABLE "rating" (
  "player_id" TEXT NOT NULL,
  "season" TEXT NOT NULL,
  "as_of" TEXT NOT NULL,
  "league" TEXT,
  "name" TEXT,
  "position" TEXT,
  "legacy_ovr" INTEGER,
  "ovr" INTEGER,
  "delta" INTEGER,
  "F" REAL,
  "D" REAL,
  "C" REAL,
  "wing" REAL,
  "PP" REAL,
  "PK" REAL,
  "shutdown" REAL,
  "finisher" REAL,
  "transition" REAL,
  "point" REAL,
  "shootout" REAL,
  "captain" REAL,
  "load" REAL,
  "forecheck" REAL,
  "G" REAL,
  "G_PK" REAL,
  "G_solo" REAL,
  "G_load" REAL,
  PRIMARY KEY("player_id","season","as_of"),
  FOREIGN KEY("player_id","season","as_of") REFERENCES player("player_id","season","as_of")
) STRICT;
CREATE TABLE "role_weight" (
  "role" TEXT,
  "key" TEXT,
  "weight" REAL,
  "total" REAL,
  PRIMARY KEY(role,key),
  FOREIGN KEY(key) REFERENCES skill(key)
) STRICT;
CREATE TABLE "parameter" (
  "key" TEXT,
  "legacy_features" TEXT,
  "metric" TEXT,
  "exposure" TEXT,
  "k" REAL,
  "slope" REAL,
  "unit" TEXT,
  PRIMARY KEY(key),
  FOREIGN KEY(key) REFERENCES skill(key)
) STRICT;
CREATE TABLE "faceoff_sample" (
  "player_id" TEXT,
  "date" TEXT,
  "club" TEXT,
  "line" INTEGER,
  "faceoffs" INTEGER,
  "won" INTEGER,
  "url" TEXT,
  "competition" TEXT,
  PRIMARY KEY(competition,player_id,date),
  CHECK(won IS NULL OR won BETWEEN 0 AND faceoffs)
) STRICT;
CREATE TABLE "issue" (
  "player_id" TEXT,
  "season" TEXT,
  "as_of" TEXT,
  "league" TEXT,
  "name" TEXT,
  "field" TEXT,
  "reason" TEXT,
  "detail" TEXT,
  FOREIGN KEY("player_id","season","as_of") REFERENCES player("player_id","season","as_of")
) STRICT;
CREATE TABLE "source" (
  "url" TEXT,
  "host" TEXT,
  "checked_on" TEXT,
  "fields" TEXT,
  "observations" INTEGER,
  "players" INTEGER,
  PRIMARY KEY(url)
) STRICT;
CREATE TABLE "coverage" (
  "league" TEXT,
  "n" INTEGER,
  "skaters" INTEGER,
  "goalies" INTEGER,
  "shoots" INTEGER,
  "catches" INTEGER,
  "source_profile" INTEGER,
  "additional_exact" INTEGER,
  "fit_any" INTEGER,
  "forward" INTEGER,
  "defense" INTEGER,
  "LW" INTEGER,
  "C" INTEGER,
  "RW" INTEGER,
  "LD" INTEGER,
  "RD" INTEGER,
  "G" INTEGER,
  "line_sample" INTEGER,
  "usual_line" INTEGER,
  "conflicts" INTEGER
) STRICT;
CREATE TABLE "club_coverage" (
  "league" TEXT,
  "club_id" TEXT,
  "club" TEXT,
  "n" TEXT,
  "skaters" TEXT,
  "goalies" TEXT,
  "shoots" TEXT,
  "catches" TEXT,
  "fit_any" TEXT,
  "ld_rd" TEXT,
  "observed_line" TEXT,
  "usual_line" TEXT
) STRICT;
CREATE TABLE "sample" (
  "league" TEXT,
  "games" TEXT,
  "clubs" TEXT,
  "first" TEXT,
  "last" TEXT,
  "observations" TEXT,
  "players" TEXT
) STRICT;
CREATE TABLE "identity_link" (
  "player_id" TEXT,
  "season" TEXT,
  "as_of" TEXT,
  "name" TEXT,
  "birth" TEXT,
  "club" TEXT,
  "possible_same_player" TEXT,
  FOREIGN KEY("player_id","season","as_of") REFERENCES player("player_id","season","as_of")
) STRICT;
CREATE TABLE "id_audit" (
  "source_table" TEXT,
  "source_id" TEXT,
  "source_club" TEXT,
  "source_name" TEXT,
  "source_birth" TEXT,
  "reason" TEXT,
  "game_id" TEXT,
  "league" TEXT,
  "club" TEXT,
  "game_name" TEXT,
  "game_year" TEXT
) STRICT;
CREATE TABLE "paired_skill" (
  "key" TEXT,
  "stage" TEXT,
  "context" TEXT,
  "metric" TEXT,
  "seed" TEXT,
  "n" TEXT,
  "p70" TEXT,
  "p80" TEXT,
  "sim70" TEXT,
  "sim80" TEXT,
  "delta_pp" TEXT,
  "unrelated_delta" TEXT
) STRICT;
CREATE TABLE "paired_geometry" (
  "scenario" TEXT,
  "metric" TEXT,
  "seed" TEXT,
  "n" TEXT,
  "expected" TEXT,
  "sample" TEXT
) STRICT;
CREATE TABLE "line_experiment" (
  "scenario" TEXT,
  "change" TEXT,
  "lambda" TEXT,
  "LW" TEXT,
  "C" TEXT,
  "RW" TEXT,
  "LD" TEXT,
  "RD" TEXT,
  "draw_taker" TEXT,
  "clean_exit" TEXT,
  "board_loss" TEXT,
  "one_timer" TEXT,
  "danger_xg" TEXT,
  "control_after_draw" TEXT,
  "score" TEXT,
  "fixed" TEXT,
  "rank" TEXT
) STRICT;
CREATE TABLE "checks" (
  "metric" TEXT,
  "value" INTEGER,
  PRIMARY KEY(metric)
) STRICT;
CREATE INDEX evidence_lookup ON evidence(player_id,field,observed_on);
CREATE INDEX issue_lookup ON issue(player_id,reason);
CREATE INDEX player_search ON player(league,club,name);
CREATE VIEW roster AS SELECT p.*, f.LW,f.C,f.RW,f.LD,f.RD,f.G,f.shoots,f.catches,r.ovr FROM player p JOIN position_fit f USING(player_id,season,as_of) LEFT JOIN rating r USING(player_id,season,as_of);
CREATE VIEW coach_review AS SELECT p.league,p.name,p.club,p.player_id,r.ovr,r.PP,r.PK,r.shutdown,r.finisher,r.G_PK,r.G_solo FROM player p JOIN rating r USING(player_id,season,as_of);
