"""Produce minimal private input files from the exact read-only G3 and P1 sources."""
import csv, shutil, hashlib, sys
from pathlib import Path
from build import read, write, index, digest, check, V1, P1

def capture(parent, runtime, online, output):
    output.mkdir(parents=True,exist_ok=False)
    hashes=[]
    def take(path, sha=None):
        value=digest(path)
        if sha: check(value==sha, path.name)
        hashes.append(dict(source=path.name,sha256=value))
        return path
    g=parent/'Research-G3'
    game=parent/'Work-G32-View'
    z=take(parent/'Data-G31/artifacts/G31-start-v1.zip',V1)
    shutil.copyfile(z,output/'G31-start-v1.zip')
    shutil.copyfile(take(game/'PublicPositions32.csv',P1),output/'PublicPositions32.csv')
    shutil.copyfile(take(runtime/'observed.psv'),output/'observed.psv')
    people=index(read(take(g/'players.csv')))
    obs=index(read(runtime/'observed.psv','|'))
    target={k for k,r in obs.items() if r['staff']=='1'}
    review={line.split('|')[0] for line in (game/'PublicPositions32.csv').read_text().splitlines() if line[-1] not in 'LR'}
    check(len(target)==152 and len(review)==34,'P1')
    def trimmed(rows,cols):
        return [{k:r[k] for k in cols.split()} for r in rows]
    write(output/'people.csv',trimmed(people.values(),'player_id name club club_id league birth_source_raw birth_year_game game_position start_day'))
    ref=read(take(g/'position-fit.csv','42832aecf42d04ef7f8b18bcfb562ba3e4f4eabddf7c7552e94dfabe596c948b'))
    check(all(r['season']=='2026/27' and r['as_of']=='2026-12-13' for r in ref),'directory date')
    write(output/'sides.csv',trimmed(ref,'player_id shoots catches'))
    evidence=[r for r in read(take(g/'position-evidence.csv')) if r['player_id'] in review and r['field'] in ('shoots','catches')]
    write(output/'attribution.csv',trimmed(evidence,'player_id field value url'))
    pool=read(take(game/'AgentPool.csv'),';')
    write(output/'pool.csv',trimmed(pool,'id name birth position day profile'))
    for src,key in [('YouthFull','mhl'),('VhlReserve','vhl'),('LeaguePlayers','club')]:
        for r in read(take(game/(src+'.csv')),';'):
            if r['id'] in review:
                check(people[r['id']]['club_id']==r[key],r['id'])
    contracts=read(take(g/'inputs/extra-FA.csv'))
    write(output/'fa-source.csv',trimmed([r for r in contracts if r['field'] in ('shoots','catches')],'player_id field value url'))
    extra=read(take(parent/'G3-Addendum/package/case-evidence.csv'))
    write(output/'late-checks.csv',trimmed([r for r in extra if r['precision'].startswith('later') and r['case_id'] in ('M','S','P1','P2','P3','P4','B')],'case_id date_basis reported_value observed_on precision url'))
    slots=[]
    def slot(r,day,season,why):
        slots.append(dict(player_id=r['player_id'],slot=r['slot'],kind='sheet',season=season,event=day,published='',reference=r['url'],locator=why,dated_by=''))
    for f in ('archive-slots','archive-review'):
        for r in read(take(g/('lines/'+f+'.csv'))):
            if r['player_id'] in target:
                slot(r,r['date'],r['season'],f+' / '+r['club']+' № '+r['jersey']+' / '+r['line'])
    for r in read(take(parent/'G3-Addendum/package/defender-slots.csv')):
        if r['player_id'] in target:
            check(r['printed_birth']==people[r['player_id']]['birth_source_raw'],r)
            slot(r,r['observed_on'],r['source_season'],r['evidence_id']+' / '+r['team']+' № '+r['jersey']+' / '+r['line'])
    for r in read(take(g/'inputs/defense-KHL.csv')):
        if r['player_id'] in target:
            year=int(r['date'][:4])-1
            slot(r,r['date'],f'{year}/{(year+1)%100:02d}','Swehockey / Player Summary')
    write(output/'slots.csv',slots)
    for name in ['roles','sides','pairs','identities','agents','archive']:
        shutil.copyfile(take(online/(name+'.psv')),output/(name+'.psv'))
    write(output/'provenance.csv',hashes)
    (output/'SHA256.txt').write_bytes(''.join(f'{digest(f)}  {f.name}\n' for f in sorted(output.iterdir())).encode())

if __name__=='__main__': capture(*map(Path,sys.argv[1:]))
