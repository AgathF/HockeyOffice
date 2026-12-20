using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    public partial class Player
    {
        // The open procedure uses the original WaiverUntil, WaiverRanks and Claims.
        // Old slots have no prior clearance, therefore cannot bypass the first request.
        [XmlAttribute,DefaultValue(0)] public int ClearedYear87, ActiveDays87, GamesAtClear87, LastCount87, ClaimedYear87;
    }

    public partial class Career
    {
        // NHL/NHLPA CBA 13.2, 13.4. A one-way salary alone says nothing about exemption.
        static readonly int[] GoalieYears87={6,5,4,4,4,3,2,1}, SkaterYears87={5,4,3,3,3,3,2,1};
        static readonly int[] GoalieGames87={80,80,80,60,60,60,60,int.MaxValue},
            SkaterGames87={160,160,160,80,70,60,60,int.MaxValue};
        static readonly int[] GoalieFees87={90000,75000,67500,63750}, SkaterFees87={67500,56250,41250,26250};
        static readonly int[] VeteranFees87={15000,13125,11250,7500,3375};

        // Use the last published leagueSequence at the opening snapshot only.
        // Later seasons use this career's own results, never a remote feed.
        const string PriorNorth87="COL CAR DAL BUF TBL MTL MIN BOS OTT PIT PHI WSH VGK EDM UTA DET CBJ ANA NYI LAK NJD STL NSH SJS FLA WPG SEA TOR CGY NYR CHI VAN";
        // Stable registry keys, not indices into league arrays. Kaluga is a new entrant.
        static readonly int[] PriorV87={89,105,91,102,88,95,93,80,90,104,94,86,81,78,103,97,98,84,85,82,96,92,77,101,87,106,79,83,100};

        internal int[] Priority87(bool nhl)
        {
            if(nhl)
            {
                var schedule=NhlSchedule82(SeasonYear);
                bool prior=Day<schedule[0].Day || Day>schedule.Last().Day ||
                    Date.AddDays(1)<new DateTime(SeasonYear,11,1);
                if(prior && SeasonYear==2026)return PriorNorth87.Split(' ').Select(NhlRules82.Team).Reverse().ToArray();
                var table=NhlStandings82(SeasonYear-(prior?1:0));
                return table.Reverse().OrderBy(r=>(decimal)r.Points/(2*Math.Max(1,r.Played))).Select(r=>r.Club).ToArray();
            }
            bool old=Date<new DateTime(SeasonYear+1,1,15);
            var active=Vhl7();
            var ranking=old && SeasonYear==2026?PriorV87.Select(Registry7.VSlot):
                VhlTable(SeasonYear-(old?1:0)).Select(row=>Registry7.VSlot(row.Id));
            // New entrants not present in the ranking are prioritised at settlement
            // in the actual order of their claims.
            return ranking.Where(active.Contains).Reverse().ToArray();
        }

        // The first SPC is not always identified in opening data. Approximate
        // using the earliest known contract or season, and mark the UI accordingly.
        int Service87(Player p,out int gp,out int eleven)
        {
            int first=CapYear82;
            int current=Known82(p,CapYear82)?.Start??p.ContractStartSeason;
            if(current>=1990 && current<first)first=current;
            var draft=Draft84?.Find(p.Id);
            if(draft!=null && draft.Entry>0)first=Math.Min(first,draft.Entry);
            var archive=Archive51.For(p.Id,Keeper42(p)).Where(r=>r.League==History5.N && !r.Total);
            int total=0;
            eleven=int.MaxValue;
            foreach(var g in archive.GroupBy(x=>x.Year))
            {
                int n=g.Sum(x=>x.Games);
                total+=n;
                first=Math.Min(first,g.Key);
                if(n>=11)eleven=Math.Min(eleven,g.Key);
            }
            gp=Math.Max(total,p.NhlPriorGames82);
            if(p.NhlPriorGames82>0)first=Math.Min(first,2026-Math.Max(1,p.NhlPriorSixYears82));
            foreach(int y in Years5())
            {
                int n=Stats5(y).Rows.Where(x=>x.Id==p.Id && x.League==History5.N && x.Stage>0).Sum(x=>x.Games);
                if(n>0)first=Math.Min(first,y);
                if(n>=11)eleven=Math.Min(eleven,y);
                gp+=n;
            }
            return first;
        }
        long WaiverFee87(Player p)
        {
            int years=CapYear82-Service87(p,out _,out _);
            return years<6?(Keeper42(p)?GoalieFees87:SkaterFees87)[Math.Max(0,years-2)]:
                VeteranFees87[Math.Min(4,years-6)];
        }
        internal bool Exempt87(Player p,out string text)
        {
            int first=Service87(p,out int gp,out int eleven),age=Math.Max(18,p.AgeIn(first));
            int k=Math.Min(7,age-18);
            bool keeper=Keeper42(p);
            int end=first+(keeper?GoalieYears87:SkaterYears87)[k];
            int limit=(keeper?GoalieGames87:SkaterGames87)[k];
            if(age<20 && eleven<=CapYear82)end=Math.Min(end,eleven+(keeper?4:3));
            bool cleared=p.ClearedYear87==CapYear82 && gp>=p.GamesAtClear87 &&
                gp-p.GamesAtClear87<10 && p.ActiveDays87<30;
            if(cleared)
            {
                text="Повторные отказы не нужны. После прохождения "+(gp-p.GamesAtClear87)+
                    " из 10 матчей и "+p.ActiveDays87+" из 30 дней в заявке.";
                return true;
            }
            bool exempt=CapYear82<end && gp<limit;
            text=(exempt?"Действует исключение. ":"Срок или лимит исключения исчерпан. ")+
                "Первый договор ≈ "+first+" г., возраст ≈ "+age+", льгота до сезона "+SeasonName(end)+
                (limit==int.MaxValue?".":", матчей НХЛ ≈ "+gp+" из "+limit+".");
            return exempt;
        }

        bool Freeze87=>TransferFreeze87(Date);
        string NorthWindow87(Player p)
        {
            if(Freeze87)return "С 20 по 27 декабря действует пауза НХЛ. Повторите 28 декабря.";
            if(Date>NhlRules82.Deadline(CapYear82))return "После дедлайна обычный перевод в резерв закрыт.";
            if(Exempt87(p,out _))return null;
            int opens=NhlSchedule82(CapYear82)[0].Day-12;
            if(Day<opens)return "Нужны отказы. Подайте запрос с "+DateOf(opens)+" за 12 дней до первого матча лиги.";
            if(Date.AddDays(1)>NhlRules82.Deadline(CapYear82))return "До дедлайна нет 24 часов для прохождения отказов.";
            if(Date.Month==12 && Date.Day==19)return "Расчёт придётся на паузу НХЛ. Повторите 28 декабря.";
            return null;
        }
        internal string WaiverText87(Player p)
        {
            if(p.WaiverUntil>0)return "Идёт процедура до "+DateOf(p.WaiverUntil)+". Снять игрока нельзя.";
            if(Nhl82.Is(p.Team))
            {
                string reason=ReserveIssue36(p,false);
                if(reason!=null)return reason;
                var terms=Rate82(p,CapYear82);
                string down=" В резерве нагрузка "+NhlRules82.Usd(terms.Charge(true))+", выплаты "+NhlRules82.Usd(terms.Cost(true))+" в год.";
                if(Exempt87(p,out string basis))return basis+" Прямой перевод с сохранением договора."+down;
                return basis+"\r\nСписок отказов НХЛ до "+DateOf(Day+1)+" (24 ч). Отзыва нет. Другой клуб может забрать договор целиком. Тариф ≈ "+
                    NhlRules82.Usd(WaiverFee87(p))+". Если заявок нет, игрок перейдёт в резерв."+down;
            }
            if(p.CanGoDirect)return "Двусторонний договор или права. Список отказов не применяется.";
            return "Односторонний договор. До "+DateOf(Day+2)+" (48 ч) без отзыва и без матчей. При выборе договор переходит на тех же условиях без компенсации. Если заявок нет, "+
                (Lower7(p.Team)?"игрок остаётся в клубе.":"игрок отправится в выбранный фарм, оклад останется у вас.");
        }

        internal string VhlIssue87(Player p,int owner)
        {
            if(!World73 || !Lower7(owner) || p==null || p.Team!=owner || !Players.Contains(p) ||
                p.Retired || p.Relief || p.InSystem || p.JuniorRights || p.ContractEnd41<=FinanceYear41)
                return "Только собственный действующий договор ВХЛ. Командированным распоряжается головной клуб.";
            if(p.TwoWay)return "ВХЛ допускает только односторонние договоры.";
            if(p.WaiverUntil>0)return "Уже в списке отказов.";
            if(Date<new DateTime(SeasonYear,8,1) || Date>new DateTime(SeasonYear+1,1,29))
                return "Окно отказов ВХЛ закрывается 29 января.";
            if(p.ListedUntil42>Day || Reserved85(p.Id))return "Сначала снимите объявление или отмените согласованное освобождение.";
            if(p.ReturnDay>Day || p.LastFarmGame==Day)return "Проверьте травму или уже сыгранный сегодня матч.";
            if(Eligible73(owner).Count(q=>q!=p && q.Position==p.Position && q.ReturnDay<=Day)<RoleSlots(p.Position))
                return "ВХЛ · прежде обеспечьте глубину этой позиции. Во время отказов игрок недоступен для матча.";
            return null;
        }

        internal IEnumerable<Player> WaiverPool87(int team)
        {
            if(Nhl82.Is(team))return Players.Where(p=>Nhl82.Is(p.Team) && p.WaiverUntil>Day);
            if(Lower7(team))return Players.Where(p=>Lower7(p.Team) && p.WaiverUntil>Day);
            return Farm.Where(p=>p.WaiverUntil>Day && !Lower7(p.Team) && !Nhl82.Is(p.Team));
        }

        internal string ClaimIssue87(Player p,int team)
        {
            if(p==null || p.Team==team || p.WaiverUntil<=0 || p.Retired || p.InSystem || p.Relief ||
                !Players.Contains(p) || p.ReturnDay>Day || p.JuniorRights || Reserved85(p.Id))
                return "Договор недоступен для перехода.";
            if(!Nhl82.Is(p.Team))
            {
                if(!World73 || !Lower7(p.Team) || !Lower7(team) || p.TwoWay)
                    return "Процедура открыта только участникам ВХЛ.";
                if(Accounts[team].Unpaid73>0)return "Сначала погасите долг по зарплатам.";
                return Registration73(team,p)??Issue41(team,p)??(Issue41(p.Team,null,p)==null?null:"Регистратор не разрешил выбытие.");
            }
            if(!Nhl82.Is(team) || Book82(team)==null)return "Заявки принимаются только от клубов НХЛ.";
            int y=CapYear82;
            if(p.ContractEnd41<=y || (Rate82(p,y).Clause??"").Contains("NMC"))
                return "Нет действующего договора или действует запрет NMC.";
            if(Money(team)<10L*WaiverFee87(p) || Accounts[team].Unpaid73>0)return "Недостаточно денег на тариф или есть долг по зарплатам.";
            if(Main82(team).Count()+Subs82(team).Count()>=50)return "В НХЛ заняты 50 договоров. Освободите место в организации.";
            var v=Count82(team,y,Main82(team).Concat(new[]{p}));
            if(v.Active>MaxActive82(y))return "Нет места в заявке НХЛ. Переведите другого игрока в резерв.";
            if(v.Used>v.Limit(y))return "Не хватает "+NhlRules82.Usd(v.Used-v.Limit(y))+" под потолком НХЛ.";
            if(Date<NhlRules82.Filing(y) && v.Low>11*NhlRules82.Upper(y)/10+v.Relief)return "Нарушен летний предел НХЛ.";
            for(int next=y+1;next<p.ContractEnd41+p.NextTerm41;next++)
                if(Projection82(team,next,p,null,0,0)>10*NhlRules82.Upper(next))
                    return "Не хватает места под потолком на сезон "+SeasonName(next)+".";
            var left=Count82(p.Team,y,Main82(p.Team).Where(q=>q!=p));
            if(left.Floor<NhlRules82.Lower(y) && Date>=NhlRules82.Filing(y))
                return "Регистратор не разрешил выбытие. Дождитесь пересмотра заявки.";
            return null;
        }
    }
}
