"""Audit pre-snapshot reference rates against the pinned input files."""
from math import fsum
from inputs import LOCAL, check, read
from .ratings import POSITIONS, RATES

COLUMNS = dict(goals='Goals',assists='Total Assists',shots='Shots',blocks='Shots Blocked',
               hits='Hits',pim='PIM',ixg='ixG',primary_assists='First Assists',
               high_danger_chances='iHDCF',rush_attempts='Rush Attempts',
               takeaways='Takeaways',giveaways='Giveaways',minor_penalties='Minor')


def audit():
    check()
    skaters, goalies = [], []
    for year in (2023,2024):
        skaters.extend(read(LOCAL / f'{year}-{year+1}_skater_data.csv'))
        goalies.extend(read(LOCAL / f'{year}-{year+1}_goalie_data.csv'))
    for i,pos in enumerate(('F','D')):
        group = [r for r in skaters if r['GP'] and POSITIONS.get(r['Position'])==pos]
        for k,column in COLUMNS.items():
            n = fsum(float(r['TOI']) for r in group if r[column])
            rate = round(60*fsum(float(r[column]) for r in group if r[column])/n,2)
            if rate != RATES[k][i]:
                raise ValueError(f'{pos} {k} {rate} differs from the frozen reference')
        print(pos,len(group),'player-seasons,',len(COLUMNS),'rates checked')
    rate = (fsum(float(r['HD Saves']) for r in goalies) /
            fsum(float(r['HD Shots Against']) for r in goalies))
    if round(rate,3) != .808:
        raise ValueError(f'goalie rate {rate} differs from the frozen reference')
    rate = (fsum(float(r['Rebound Attempts Against']) for r in goalies) /
            fsum(float(r['Shots Against']) for r in goalies))
    if round(rate,3) != .187:
        raise ValueError(f'rebound rate {rate} differs from the frozen reference')
    print('G',len(goalies),'player-seasons, high-danger and rebound priors checked')


if __name__ == '__main__':
    audit()
