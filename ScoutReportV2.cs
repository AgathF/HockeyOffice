using System;
using System.Collections.Generic;
using System.Linq;
using static HockeyOffice.SkillGuideV2;
using Section=HockeyOffice.ProfileSheetV2.Section;

namespace HockeyOffice
{
    public partial class Career
    {
        internal string ConditionV2(Player p)
        {
            string health=p.ReturnDay>Day?"Вне заявки до "+Return63(p):p.Retired?"Завершил карьеру":"Допущен к игре";
            return health+(p.Team==Club?"   ·   Форма  "+FormNames[p.FormTier()]+"   ·   Усталость  "+p.Fatigue.ToString("0")+"/100":
                "   ·   Форма и усталость неизвестны");
        }
        internal string ClubNameV2(Player p)
        {
            if(p.Retired)return "Завершил карьеру";
            if(p.JuniorClub41>0 && p.AffiliateId==1000+p.JuniorClub41 &&
                JuniorData41.Clubs.TryGetValue(p.JuniorClub41,out var youth))
                return youth[1]+" · МХЛ";
            if(p.AffiliateId>0)return Affiliate.NameOf(p.AffiliateId)+" · ВХЛ";
            if(p.Team<0)return NhlMarket82(p)?"Свободный агент · НХЛ":"Свободный агент";
            return ClubUi.Team(p.Team)+" · "+LeagueName7(p.Team)+
                (p.AffiliateId<0 || Nhl82.Is(p.Team) && Reserve82.Contains(p)?" · резерв":"");
        }

        // Game summaries cover the main competition. The two lower competitions
        // keep separate public rows, with stage zero for the regular season.
        internal string CurrentStats36(Player p)
        {
            var lines=new List<string>();
            void Add(string label,int games,int goals,int assists,int shots,int against)
            {
                if(games==0)return;
                string result=p.Position=="Вратарь"
                    ? shots>0 ? (shots-against)+" сейв. из "+shots : "нет данных о бросках"
                    : goals+" Г + "+assists+" П = "+(goals+assists)+" О";
                lines.Add(label+" · "+games+" игр · "+result);
            }
            foreach(var group in VhlStats.Where(x=>x.Year==SeasonYear && x.Stage==0 && x.Id==p.Id).GroupBy(x=>x.Team))
                Add("ВХЛ · "+Affiliate.NameOf(group.Key),group.Sum(x=>x.Games),group.Sum(x=>x.Goals),
                    group.Sum(x=>x.Assists),group.Sum(x=>x.Shots),group.Sum(x=>x.Against));
            foreach(var group in JuniorStats41.Where(x=>x.Year==SeasonYear && x.Stage==0 && x.Id==p.Id).GroupBy(x=>x.Team))
                Add("МХЛ · "+History5.School(group.Key),group.Sum(x=>x.Games),group.Sum(x=>x.Goals),
                    group.Sum(x=>x.Assists),group.Sum(x=>x.Shots),group.Sum(x=>x.Against));
            // The market maintains regular-season totals incrementally. A card
            // must not unpark every match sheet just to read one stat line.
            // Fall back to the public game log if a sheet is still pending.
            if(lines.Count==0 || !p.InSystem)
            {
                if(countedSheets!=Games.Count || string.IsNullOrEmpty(p.Id))
                    lines.Insert(0,PositionStats.Current(this,p));
                else
                {
                    if(!regular41.TryGetValue(p.Id,out var stats))stats=new Production41();
                    string text=stats.Goals+" Г + "+stats.Assists+" П = "+stats.Points+" О";
                    if(p.Position=="Вратарь")
                    {
                        var rates=PositionStats.Keeper(stats.Saves+stats.Against,stats.Saves,stats.Against,stats.Ice);
                        text=stats.Saves+" сейв. из "+rates[0]+" · %ОБ "+rates[3]+" · КН "+rates[4];
                    }
                    lines.Insert(0,"Регулярный чемпионат · "+stats.Games+" игр · "+text);
                }
            }
            return string.Join("\r\n",lines);
        }

        // Snapshot of the viewing club's current alternatives, counting a player
        // once even when both flanks tie. Never inspect a candidate's hidden map.
        internal IEnumerable<Section> ReportSectionsV2(Player p,Report report)
        {
            if(report==null || !Reports.Contains(report) || !LocalReportV2(report,p))yield break;
            var c=View31(p);
            bool goalie=p.Position=="Вратарь",owner=p.Team==Club;
            var scan=report.Scan31;
            bool stale=AgePenaltyV2(report)>0;
            var slots=ManagerPositions31.From(c);
            var places=Enumerable.Range(0,6).Where(i=>slots[i]>PositionFit.Unavailable).ToArray();
            int[] primary=places.Where(i=>slots[i]==places.Max(j=>slots[j])).ToArray();
            var candidates=Players.Where(x=>x!=p && x.Team==Club && !x.Retired && !x.InSystem && x.ReturnDay<=Day &&
                (goalie==(x.Position=="Вратарь"))).ToArray();
            var peers=candidates.Where(x=>{
                if(primary.Length==0)return x.Position==p.Position;
                var fit=ManagerPositions31.From(View31(x));
                return primary.Any(i=>fit[i]>PositionFit.Unavailable);
            })
                .OrderByDescending(x=>Mid36(x)).ThenBy(x=>x.Name).ToArray();
            int need=primary.Length==0?RoleSlots(p.Position):primary.Sum(i=>i==5?2:i>=3?3:4);
            RatingBand36(p,out int lo,out int hi);
            int ahead=peers.Count(x=>{RatingBand36(x,out int a,out int b);return a>hi;});
            int overlap=peers.Count(x=>{RatingBand36(x,out int a,out int b);return a<=hi && b>=lo;});
            int possible=ahead+overlap;
            bool shortHanded=peers.Length<need;
            bool reliable=scan?.Intel9==true && !scan.Migrated && !stale && hi-lo<=10 && scan.Sample>=8;
            var risks=new List<string>();
            if(stale)risks.Add("Отчёт устарел. Обновите оценку перед переговорами.");
            if(scan==null || scan.League==null)risks.Add("В старом отчёте нет сведений о выборке.");
            else
            {
                if(scan.Sample<24)risks.Add("Мало матчей для устойчивой оценки.");
                if(scan.League=="МХЛ" || scan.League=="ВХЛ")risks.Add("Требуется проверка на уровне КХЛ.");
            }
            if(goalie)risks.Add("У вратарей короткая серия хуже отражает устойчивый уровень.");
            if(p.AgeIn(SeasonYear)<22)risks.Add("Темп роста молодого игрока может измениться.");
            if(p.ReturnDay>Day)risks.Add("Недоступен до "+Return63(p)+".");
            if(primary.Length==0)risks.Add("Точная позиция не подтверждена. Сравнение по амплуа.");
            if(ahead>=need)risks.Add("За место придётся конкурировать с полной группой игроков.");
            if(!owner && overlap>0)risks.Add("Оценка пересекается с уровнем конкурентов. Уточните её перед выбором роли.");
            if(risks.Count==0)risks.Add("По открытым данным явных ограничений нет.");
            string verdict=owner?"Игрок уже в составе. Сравните с партнёрами по позиции.":
                !reliable?"Пока недостаточно данных для решения о переходе.":
                p.Retired?"Игрок завершил карьеру.":p.ReturnDay>Day?"Вернуться к вопросу после допуска к игре.":
                ahead>=need?"Не приоритет. На позиции достаточно сопоставимых или более сильных игроков.":
                shortHanded?"Стоит обсудить переход. Игрок закроет дефицит на позиции.":
                possible==0?"Стоит начать переговоры. По рейтингу опережает конкурентов.":
                "Вариант для ротации. Сравните зарплату с ближайшим конкурентом.";
            yield return new Section("Рекомендация",verdict,ClubUi.Mint);
            yield return new Section("Общая оценка   /   "+Rating36(p),ClubNameV2(p)+"  ·  "+c.AgeText344+"  ·  "+p.Position+"\r\n"+CurrentStats36(p));
            yield return new Section("Сильные стороны",Edge(c,goalie,true),ClubUi.Mint);
            yield return new Section("Слабые стороны",Edge(c,goalie,false),System.Drawing.Color.Sienna);
            yield return new Section("Игровые специализации",Leaders(c,goalie));
            yield return new Section("Подходящие позиции",Positions(c)+"   ·   "+Visible31.Hand(c,goalie));
            yield return new Section("Конкуренция в составе", (shortHanded?"Дефицит":"Есть конкуренция")+"   ·   мест "+need+"   ·   кандидатов "+peers.Length+
                "\r\n"+(peers.Length==0?"Нет прямых конкурентов.":possible==0?"Все уступают по рейтингу.":("Рейтинг выше у "+ahead+" игроков. "+(owner?"Такой же рейтинг у ":"В пределах оценки — ")+overlap+"."))+"\r\n"+
                string.Join(", ",peers.Take(3).Select(x=>x.Name+" "+Rating36(x)).DefaultIfEmpty("")));
            yield return new Section("Предполагаемая роль",(!reliable?"Требуется уточнение":possible==0?(goalie?"Кандидат на место первого вратаря":p.Position=="Защитник"?"Кандидат в первую пару":"Кандидат в первое звено"):possible<need?"Глубина основного состава":ahead<need?"Граница состава и резерва":"Резерв")+
                ". Оценка по общему рейтингу, без контрактных обещаний.");
            string projection=Potential(p);
            if(owner && scan?.Intel9==true && !scan.Migrated && scan.FutureLow>0)
                projection+="\r\nНа два сезона по отчёту от "+DateOf(report.ReadyDay)+" · "+
                    Range(scan.FutureLow,Math.Min(99,scan.FutureLow+scan.FutureWidth-1));
            yield return new Section("Перспективы развития",projection+"\r\nРеальный рост зависит от возраста и практики.");
            yield return new Section("Возможные риски",string.Join(" ",risks),System.Drawing.Color.Sienna);
            yield return new Section("Зарплата и запрос клуба за переход",(report.FinalTerms??"Финансовых сведений нет.")+
                "\r\nУсловия на дату отчёта. Перед сделкой проверьте текущий запрос.");
            var last=Reports.Where(x=>LocalReportV2(x,p)).Max(x=>x.ReadyDay);
            yield return new Section("Достоверность   ·   "+(stale?"устарело":reliable?"достаточная":"ограниченная"),
                report.Author+"  ·  "+DateOf(report.ReadyDay)+(owner?"  ·  "+IntelNote9(Club,p):"  ·  ширина оценки "+report.Span+" на дату отчёта. "+IntelNote9(Club,p))+
                (scan?.League==null?"":"\r\nМатчей в выборке "+scan.Sample+"  ·  уровень "+scan.League)+
                "\r\nПоследнее наблюдение  "+DateOf(last)+
                (scan?.Migrated==true?"  ·  перенесено из старого слота":""));
        }
    }
}
