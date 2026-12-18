CREATE INDEX by_team ON team_splits(club,season,game_type);
CREATE INDEX by_stage ON stats(season,game_type);
CREATE INDEX by_org ON roster_evidence(organization);
CREATE INDEX by_last ON players(last_name,birth_date);
CREATE INDEX by_name_ru ON players(name_ru);
CREATE INDEX by_draft ON draft(nhl_id,year);
CREATE INDEX by_staff_role ON staff(club,role);
CREATE VIEW club_book AS
 SELECT c.club,c.org_id,c.name_ru,c.name_en,c.conference,c.division,a.arena,a.hockey_capacity,
        h.name_ru head_coach,g.name_ru gm,g.status gm_status,f.ahl,f.echl,m.reported_org,m.age_sample,
        m.mean_age_reported_org,m.mean_age_last_cohort,m.competitive_index,m.strategy
 FROM clubs c JOIN arenas a USING(club) JOIN affiliations f USING(club)
 JOIN staff h ON c.club=h.club AND h.role='head_coach'
 JOIN staff g ON c.club=g.club AND g.role='general_manager'
 JOIN club_assessment m ON m.club=c.club ORDER BY c.club;
CREATE VIEW player_book AS
 SELECT p.nhl_id,p.person_id,p.name_ru,p.first_name,p.last_name,p.birth_date,p.age,p.position,
 p.shoots_catches,p.height_cm,p.weight_kg,p.draft_year,p.draft_pick,p.draft_club,p.identity_status,
 r.organization,r.contract_status,r.actual_team,r.assignment,r.availability,r.auto_import,
 s.clubs last_regular_clubs,s.gp,s.goals,s.assists,s.points,s.save_pct,
 e.overall,e.potential,e.method,e.confidence
 FROM players p JOIN roster_evidence r USING(nhl_id) LEFT JOIN profiles e USING(nhl_id)
 LEFT JOIN stats s ON s.nhl_id=p.nhl_id AND s.season=20252026 AND s.game_type=2;
CREATE VIEW pending AS
 SELECT p.nhl_id,p.person_id,p.name_ru,r.contract_status,d.club proposed_club,d.flags,
 d.source_url,p.identity_status FROM players p JOIN roster_evidence r USING(nhl_id)
 LEFT JOIN deals d USING(nhl_id) WHERE r.review_required=1;
CREATE VIEW missing_fields AS
 SELECT history_evidence,count(*) people,count(*)-count(birth_date) missing_birth,
 count(*)-count(height_cm) missing_height,count(*)-count(weight_kg) missing_weight,
 count(*)-count(shoots_catches) missing_hand,count(*)-count(birth_city) missing_birth_city,
 count(*)-count(position) missing_position,count(*)-count(organization) no_reported_org
 FROM players JOIN roster_evidence USING(nhl_id) GROUP BY history_evidence;
