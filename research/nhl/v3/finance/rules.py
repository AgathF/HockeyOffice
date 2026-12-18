"""2026/27 accounting windows. Dates denote applicability to this snapshot."""
from datetime import date

DAY,READ_DATE,SEASON='2026-08-01','2026-12-18','20262027'
PREV_DAYS=192
DAYS=(date(2027,4,10)-date(2026,9,29)).days+1
FLOOR,MID,LIMIT=76_900_000,90_400_000,104_000_000
SUMMER=LIMIT*110//100
CUSHION=LIMIT*75//1000
BURIED=850000+375000
ALS=3973228
CBA='https://media.nhl.com/site/asset/public/ext/CBA.pdf'
M20='https://cdn.sanity.io/files/zkpnl5e1/production/a6080e5c038a06fa1e68e377c4f7bcf76ff8b084.pdf'
M25='https://media.nhl.com/site/vasset/public/attachments/2025/07/19116/NHLPA-NHL-MOU-June-27-2025.pdf'
MYERS='https://www.nhl.com/canucks/news/canucks-acquire-2nd-and-4th-round-picks-from-dallas'
QO='https://puckpedia.com/news/nhl-provides-update-key-dates-and-figures-2026-27'
OFF='https://puckpedia.com/news/26overage'
LTIR='https://www.prohockeyrumors.com/2026/07/golden-knights-place-alex-pietrangelo-on-ltir-for-2026-27.html'
def rules():
    def put(rule,stage,article,start,end,formula,url,pub='',amount=None):
        return dict(rule_id=rule,season=SEASON,stage=stage,valid_from=start,valid_through=end,
                    reference=article,amount_usd=amount,formula_ru=formula,source_url=url,
                    published_at=pub,retrieved_at=READ_DATE)
    start='2026-07-01'
    reg='2026-09-29'
    finish='2027-04-10'
    end='2027-06-30'
    camp='2026-09-28'
    yield put('prior_cba','august','MOU 2020 §1',start,'2026-09-15',
              'CBA 2013 с поправками 2020 и досрочными нормами 2025.',M20)
    yield put('new_cba','transition','MOU 2025','2026-09-16',end,
              'Новая редакция действует до 15.09.2030. Окно таблицы ограничено текущим финансовым годом.','https://www.nhlpa.com/cba/')
    yield put('early_changes','transition','MOU 2025 Att. 25-A/B',start,end,
              'Изменения LTIR и плей-офф применяются уже с 2025/26.',
              'https://www.nhl.com/news/nhl-to-have-salary-cap-for-playoffs-starting-this-season','2025-09-03')
    for name,val in [('lower',FLOOR),('midpoint',MID),('upper',LIMIT)]:
        yield put(name,'annual','NHL/NHLPA 2026/27',start,end,
                  'Официальный диапазон. Середина опубликована отдельно.',
                  'https://www.nhl.com/news/nhl-nhlpa-announce-team-payroll-range-for-2026-27-season','2026-05-06',val)
    yield put('summer_limit','offseason','CBA 50.5(c)(ii)(B)',start,camp,
              '110% верхнего предела по последний день лагеря включительно. Пол до начала регулярки не проверяется.',CBA+'#page=281','',SUMMER)
    yield put('summer_spc','offseason','CBA 50.5(d)(i)(A)',start,camp,
              'Односторонние полностью, двусторонние по дням в НХЛ, включая IR/INR/NR, за 2025/26. Добавить действующие предложения, выкупы, удержания, отсрочки, возврат выгоды и решения по спорам без дублей.',CBA+'#page=282')
    yield put('previous_end','offseason','NHL calendar 2025/26',start,camp,
              'Регулярный сезон 07.10.2025–16.04.2026. Только для первого ELC после окончания сезона прежнее участие по этому договору невозможно.',
              'https://www.nhl.com/news/topic/catching-up-with/nhl-releases-full-2025-26-schedule')
    yield put('previous_days','offseason','2025/26',start,camp,
              '192 дня регулярного сезона в знаменателе. Матчи не заменяют дни заявки.','https://puckpedia.com/salary-cap/3-cap-hits-and-cap-space')
    yield put('qualifying_offer','offseason','CBA 10.2(a)(v), 50.5(d)(i)(A)(4)',start,camp,
              'Обычное истечение 15 июля в 17:00 Нью-Йорка, если срок письменно не продлён. Проверить листы предложений и заключение договора.',QO,'2026-05-19')
    yield put('averaging','annual','CBA 50.5(d)(ii), (g)',start,end,
              'Гарантии по полному сроку SPC делятся на годы. Подписание входит один раз. Для slide и отсрочек нужна отдельная проверка.',CBA+'#page=285')
    yield put('minimum','annual','MOU 2025 §11.12',start,end,
              'Минимум базовой ставки НХЛ. Старая средняя не заменяет нагрузку сезона после повышения минимума.',M25+'#page=5','',850000)
    yield put('minimum_review','annual','2026/27',start,end,
              'Проверять изменение базы действующих контрактов и брать годовую строку вместо заголовка.', 'https://puckpedia.com/news/nhls-new-minimum-salary-raising-cap-hits-hundreds-players','2026-05-12')
    yield put('carryover','annual','CBA 50.5(h)(iii)',start,end,
              'Фактическое превышение за 2025/26 снижает доступный верхний лимит. При сравнении с общим потолком добавлено к расходам ровно один раз.',CBA+'#page=301')
    yield put('bonus_cushion','annual','CBA 50.5(h), MOU 2020 §62',start,end,
              '7,5% потолка для допустимых премий. В сезон считать только избыток над подушкой, не включать в пол. Снимать недостижимое.',CBA+'#page=301','',CUSHION)
    yield put('roster','submission','CBA 16.4 / 50.5(d)(i)(B)',camp,camp,
              'Плановая подача на следующий день игры, максимум 23, включить IR/INR/NR и действующие обязательства. Прогноз не доказывает регистрацию.',
              'https://puckpedia.com/news/players-who-must-clear-waivers-first-time-2026-27','2026-09-16')
    yield put('minimum_floor','regular','CBA 50.5(c)(i)',reg,finish,
              'Проверка пола без премий за результат и без вычета прошлогоднего превышения из пола.',CBA+'#page=280','',FLOOR)
    yield put('loan','regular','CBA 50.5(d)(i)(B)(6–7)',reg,end,
              'За день аренды учитывать превышение над минимумом + 375000. Для двустороннего SPC база равна большей из ставки низшей лиги и гарантии плюс применимые премии.',CBA+'#page=284','',BURIED)
    yield put('35plus','regular','CBA 50.5(d)(i)(B)(5), MOU 2020 §64',reg,end,
              '35+ на 30 июня перед первым годом, начиная со второго года. Проверить убывание оплаты и бонус после первого года. При применимости в низшей лиге освобождаются только 100000.',M20+'#page=25')
    yield put('daily','regular','CBA 50.5(d)(i)',reg,finish,
              '194 дня. Суммировать годовые ставки каждого дня / 194. Прогноз равен накопленному плюс дневная ставка × оставшиеся дни. LTIR не накапливать.',
              'https://www.nhl.com/news/nhl-announces-2026-27-regular-season-schedule','2026-07-16')
    yield put('next_year','regular','MOU 2020 §61',reg,end,
              'Отдельно проверять обязательства следующего года по летнему правилу и прогнозу дней текущего сезона против 110% текущего предела.',M20+'#page=24')
    yield put('ltir','medical','CBA 50.10(d)',start,end,
              'Прогноз не менее 24 календарных дней и 10 игр регулярного сезона совместно. Статус IR не даёт исключения.',CBA+'#page=310')
    yield put('ltir_als','medical','MOU 2025 Att. 25-A',start,end,
              'Потенциальная оплата замен ограничена исходной суммой и средней по лиге за предыдущий сезон. Выше средней требуется совместное одобрение и запрет возвращения включая плей-офф.',M25+'#page=128')
    yield put('als','medical','2025/26 ALS',start,end,
              'Средняя зарплата 2025/26 для возвращающегося игрока. Не фактический доступный пул.',QO,'2026-05-19',ALS)
    yield put('playoff','playoff','MOU 2025 Att. 25-B','2027-04-11',end,
              'Отдельно для каждого матча 18+2. Полные годовые доли без результативных и матчевых премий плюс сезонные начисления B(3,5,6,8,9,10), сравнить с индивидуальным потолком клуба. Начало окна условное, после регулярки.',M25+'#page=129')
