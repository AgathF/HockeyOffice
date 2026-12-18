"""Individually linked historical facts. Playoff observations cannot replace regular-season features."""
CAPS='https://media.nhl.com/site/asset/public/ext/nhl%20stats/2025-26%20Regular%20Season/Captains_Entering_2025-26.pdf#page=1'
NEWS='https://www.nhl.com/news/nhl-edge-stats-'
FINAL=NEWS+'leaders-for-2025-2026-season'
GAME=NEWS+'carolina-hurricanes-vegas-golden-knights-2026-stanley-cup-final'
MARNER=NEWS+'mitch-marner-breakout-stanley-cup-playoffs-2026'
CAPTAINS=(8471214,8471675,8471685,8473422,8473533,8473994,8474150,8474586,8474600,8474716,
          8475167,8475170,8475314,8475462,8475913,8476392,8476432,8476455,8476461,8476468,
          8477493,8477946,8478402,8479318,8479343,8480002,8480018,8480801,8480839)


def additional():
    for pid in CAPTAINS:
        yield dict(id='nhl'+str(pid),season=2025,metric='captain',value=1,unit='appointment',
                   source=CAPS,observed='2025-12-17',published=None,retrieved='2026-12-18',n=1,stage='RS')
    # A named subset of high-speed efforts, not season maxima. Preserve distinct metric names.
    for pid,mph in [(8476925,22.41),(8480830,22.20),(8479353,22.13),(8482809,22.12),(8482702,21.55)]:
        yield dict(id='nhl'+str(pid),season=2025,metric='po_game3_speed_kmh',value=round(mph*1.609344,5),
                   unit='km/h',source=GAME,observed='2026-06-06',published='2026-06-07',
                   retrieved='2026-12-18',n=1,stage='PO')
    for pid,metric,value,unit,n in [(8473533,'final_high_sog',14,'count',6),
                                    (8478403,'final_bursts_20plus',34,'count',6),
                                    (8480762,'final_speed_kmh',round(23.53*1.609344,5),'km/h',1),
                                    (8482100,'final_shot_kmh',round(95.12*1.609344,5),'km/h',1),
                                    (8483548,'final_high_sv',0.90,'fraction',4)]:
        yield dict(id='nhl'+str(pid),season=2025,metric=metric,value=value,unit=unit,source=FINAL,
                   observed='2026 SCF',published='2026-06-16',retrieved='2026-12-18',n=n,stage='PO')
    yield dict(id='nhl8478483',season=2025,metric='po_speed_kmh',value=round(21.70*1.609344,5),
               unit='km/h',source=MARNER,observed='2026 playoffs',published='2026-06-19',
               retrieved='2026-12-18',n=22,stage='PO')
