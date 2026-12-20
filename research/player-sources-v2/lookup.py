"""Trace v5.1 and v2 from a canonical profile, an alias or a unique name fragment."""
from core import *
import argparse
def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('player')
    parser.add_argument('skill',nargs='?')
    parser.add_argument('--limit',type=int,default=5)
    opts=parser.parse_args()
    norm=lambda s:s.lower().replace('ё','е')
    rows1=list(read('Players'))
    ids={r['rating_id'] for r in rows1 if opts.player in r['aliases'].split('|')+[r['rating_id']]}
    matches=[r for r in rows1 if r['rating_id'] in ids] if ids else [r for r in rows1 if norm(opts.player) in norm(r['name'])]
    if len(matches)!=1:
        print('Совпадений',len(matches))
        for r in matches:print(r['rating_id'],r['name'],r['league'])
        return
    player=matches[0]
    rid=player['rating_id']
    print(enc(player))
    base={r['skill']:r for r in read('Baseline') if r['rating_id']==rid}
    if not opts.skill:
        for x in base.values():print(x['skill'],x['grade'],x['label'])
        return
    if opts.skill not in base:parser.error('Нет навыка для этого амплуа. Доступны '+', '.join(base))
    print('v5.1',enc(base[opts.skill]))
    print('Evidence v1',enc(next(r for r in read('Start') if r['rating_id']==rid)))
    by=Counter();examples=[]
    for r in read('FactIndex'):
        if r['rating_id']!=rid or r['skill']!=opts.skill:continue
        by[r['source_id'],r['kind'],r['stage'],r['observed_league']]+=1
        if len(examples)<opts.limit:examples.append(r)
    print('v2',sum(by.values()),dict(by))
    for r in examples:print(enc(r))
if __name__=='__main__':main()
