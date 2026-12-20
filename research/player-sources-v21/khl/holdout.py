"""Compare repeatability to a flat rate without using ratings, identities or labels for target season fit."""
from pathlib import Path
from collections import Counter
import json
folder=Path(__file__).resolve().parents[1]
table=folder/'local/khl'/'facts.jsonl'
def read(p):
    with p.open(encoding='utf-8-sig') as f:
        for line in f:yield json.loads(line)
# Seven already linked attempts belong only to the 2025/26 sample. Their outcomes include no misses.
older=folder.parents[2]/'Research-PlayerSources-v2/research/player-sources-v2/local/tables/EventFacts.jsonl'
data=[f for f in read(table) if f['source_id']=='PS-G11' and f['unit']=='binary']
data.extend(f for f in read(older) if f['source']=='G11')
assert len(data)==1878 and len({(f['source_row'] if 'source_row' in f else str(f['row']),f['skill']) for f in data})==1878
for skill in ['shootout','g_shootout']:
    train=[f for f in data if f['skill']==skill and f['season']==2024]
    games=Counter(x['rating_id'] for x in train)
    successes=Counter(x['rating_id'] for x in train if x['value']==1)
    prior=sum(successes.values())/len(train)
    test=[f for f in data if f['skill']==skill and f['season']==2025 and f['rating_id'] in games]
    # One common shrinkage constant fixed before scoring. No tuning on 2025/26.
    def score(p,x):return (p-x['value'])**2
    def predict(i):return (successes[i]+10*prior)/(games[i]+10)
    flat=sum(score(prior,x) for x in test)/len(test)
    individual=sum(score(predict(x['rating_id']),x) for x in test)/len(test)
    print(skill,'train',len(train),round(prior,4),'test',len(test),len({x['rating_id'] for x in test}),
          'Brier flat',round(flat,5),'individual',round(individual,5),'delta',round(individual-flat,5))
