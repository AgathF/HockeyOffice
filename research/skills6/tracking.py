from core import *
def run():
    roster=idx(read('Profiles51'));seasons={(x['rating_id'],x['season']):x for x in read('NHLSeasons',T)}
    src=N.parents[2]/'exports/csv/TrackingStats.csv'
    out={}
    for i,x in enumerate(csv.DictReader(src.open(encoding='utf-8-sig'),delimiter=';'),2):
        r='nhl'+x['nhl_id'];y=int(x['season'][:4]);k=x['metric']
        if x['game_type']!='2' or r not in roster or k not in ('max_speed','bursts_20plus','max_shot','point_sog','point_goals','crease_sog','crease_goals','oz_start','dz_start'):continue
        assert y<=2025
        a=seasons.get((r,y),{})
        row=out.setdefault((r,y),dict(rating_id=r,season=y,observed_league='NHL',games=a.get('games'),seconds=a.get('seconds')))
        assert k not in row
        row[k]=float(x['value']);row[k+'_unit']=x['unit'];row[k+'_row']=i
        if k=='max_speed':
            assert x['unit']=='mph'
            row['peak_kmh']=row[k]*1.609344;row['url']=x['source_url']
            row['source_id']='PS-A02' if 'dynasty-puck' in row['url'] else 'PS-A03'
        if k=='bursts_20plus' and a.get('seconds'):row['bursts60']=row[k]*3600/a['seconds']
    save('NHLEdge',out.values())
    print('EDGE',len(out),len(set(r for r,y in out)),sum(x.get('peak_kmh')!=None and x.get('bursts60')!=None for x in out.values()))
    checkpoint('edge')
if __name__=='__main__':run()
