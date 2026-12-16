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
            string health=p.ReturnDay>Day?"Вне заявки до "+DateOf(p.ReturnDay):p.Retired?"Завершил карьеру":"Допущен к игре";
            return health+(p.Team==Club?"   ·   Форма  "+FormNames[p.FormTier()]+"   ·   Усталость  "+p.Fatigue.ToString("0")+"/100":
                "   ·   Форма и усталость неизвестны");
        }
        internal string ClubNameV2(Player p)
        {
            if(p.Retired)return "Завершил карьеру";
            return p.InSystem?Affiliate.NameOf(p.AffiliateId):ClubUi.Team(p.Team);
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
            var peers=candidates.Where(x=>primary.Length==0?x.Position==p.Position:
                primary.Any(i=>ManagerPositions31.From(View31(x))[i]>PositionFit.Unavailable))
                .OrderByDescending(x=>x.Overall).ThenBy(x=>x.Name).ToArray();
            int need=primary.Length==0?RoleSlots(p.Position):primary.Sum(i=>i==5?2:i>=3?3:4);
            int ahead=peers.Count(x=>x.Overall>=p.Overall);
            bool shortHanded=peers.Length<need;
            bool reliable=scan!=null && !scan.Migrated && !stale && report.Span<=6 && scan.Sample>=8;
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
            if(p.ReturnDay>Day)risks.Add("Недоступен до "+DateOf(p.ReturnDay)+".");
            if(primary.Length==0)risks.Add("Точная позиция не подтверждена. Сравнение по амплуа.");
            if(ahead>=need)risks.Add("За место придётся конкурировать с полной группой игроков.");
            if(risks.Count==0)risks.Add("По открытым данным явных ограничений нет.");
            string verdict=owner?"Игрок уже в составе. Сравните с партнёрами по позиции.":
                !reliable?"Пока недостаточно данных для решения о переходе.":
                p.Retired?"Игрок завершил карьеру.":p.ReturnDay>Day?"Вернуться к вопросу после допуска к игре.":
                ahead>=need?"Не приоритет. На позиции достаточно сопоставимых или более сильных игроков.":
                shortHanded?"Стоит обсудить переход. Игрок закроет дефицит на позиции.":
                ahead==0?"Стоит начать переговоры. По рейтингу опережает конкурентов.":
                "Вариант для ротации. Сравните зарплату с ближайшим конкурентом.";
            yield return new Section("Рекомендация",verdict,ClubUi.Mint);
            yield return new Section("Общая оценка   /   "+p.Overall,ClubNameV2(p)+"  ·  "+AgeText(p.AgeIn(SeasonYear))+"  ·  "+p.Position+"\r\n"+PositionStats.Current(this,p));
            yield return new Section("Сильные стороны",Edge(c,goalie,true),ClubUi.Mint);
            yield return new Section("Слабые стороны",Edge(c,goalie,false),System.Drawing.Color.Sienna);
            yield return new Section("Игровые специализации",Leaders(c,goalie));
            yield return new Section("Подходящие позиции",Positions(c)+"   ·   "+Visible31.Hand(c,goalie));
            yield return new Section("Конкуренция в составе", (shortHanded?"Дефицит":"Есть конкуренция")+"   ·   мест "+need+"   ·   кандидатов "+peers.Length+
                "\r\n"+(peers.Length==0?"Нет прямых конкурентов.":ahead==0?"Все уступают по рейтингу.":("С таким же рейтингом или выше — "+ahead+"."))+"\r\n"+
                string.Join(", ",peers.Take(3).Select(x=>x.Name+" "+x.Overall).DefaultIfEmpty("")));
            yield return new Section("Предполагаемая роль",(!reliable?"Требуется уточнение":ahead==0?(goalie?"Кандидат на место первого вратаря":p.Position=="Защитник"?"Кандидат в первую пару":"Кандидат в первое звено"):ahead<need?"Глубина основного состава":"Резерв")+
                ". Оценка по общему рейтингу, без контрактных обещаний.");
            yield return new Section("Перспективы развития",Potential(p)+"\r\nОриентир на перспективу. Реальный рост зависит от возраста и практики.");
            yield return new Section("Возможные риски",string.Join(" ",risks),System.Drawing.Color.Sienna);
            yield return new Section("Зарплата и запрос клуба за переход",(report.FinalTerms??"Финансовых сведений нет.")+
                "\r\nУсловия на дату отчёта. Перед сделкой проверьте текущий запрос.");
            var last=Reports.Where(x=>LocalReportV2(x,p)).Max(x=>x.ReadyDay);
            yield return new Section("Достоверность   ·   "+(stale?"устарело":reliable?"достаточная":"ограниченная"),
                report.Author+"  ·  "+DateOf(report.ReadyDay)+"  ·  интервал до "+report.Span+" значений на дату отчёта."+
                (scan?.League==null?"":"\r\nМатчей в выборке "+scan.Sample+"  ·  уровень "+scan.League)+
                "\r\nПоследнее наблюдение  "+DateOf(last)+(owner?"  ·  навыки обновлены штабом":"")+
                (scan?.Migrated==true?"  ·  перенесено из старого слота":""));
        }
    }
}
