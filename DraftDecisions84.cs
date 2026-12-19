using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    internal static partial class Rules23
    {
        static void RegisterDraft84()
        {
            bool Year(Order o)=>Nhl82.Is(o.Club) && o.Years>=2027 && o.Years<=9999;
            Add("pick84",o=>Year(o) && Only(o,"toy") && o.Option>=1 && o.Option<=224,d=>d.Draft84(),Impact231.Public);
            Add("auto84",o=>Year(o) && Only(o,"oy") && (o.Option==0 || o.Option==1),d=>d.Draft84(),Impact231.Public);
            Add("elc84",o=>Year(o) && Only(o,"toy") && (o.Option==0 || o.Option==1),d=>d.Draft84(),Impact231.Roster);
        }
    }
    internal sealed partial class Decision231
    {
        internal Answer Draft84()=>game.DraftDecision84(o);
    }
    internal sealed partial class Overview { public DraftView84 Draft84; }

    public partial class Career
    {
        [XmlAttribute] public bool AutoDraft84;
        public bool ShouldSerializeAutoDraft84()=>AutoDraft84;

        bool Delegate84(int owner)=>!Managed(owner) || (owner==Club?AutoDraft84:Desk(owner).AutoDraft84);
        internal string PauseDraft84()
        {
            var turn=Draft84?.Turn;
            return turn==null?null:"Драфт НХЛ · № "+turn.Number+" · "+Hockey.Clubs[turn.Owner]+
                ". Откройте «Драфт и права НХЛ» и выберите игрока или поручите выбор штабу.";
        }

        // Stable observation error depends on the desk, not on request order.
        // No ceiling, development budget or future evidence enters this estimate.
        int ScoutSpan84(int team)
        {
            if(!Managed(team))return 4+Health.Risk("office84"+team)%3;
            var scouts=team==Club?Scouts:Desk(team).Scouts;
            return (from s in scouts where s.ThroughDay>=Day
                    join profile in ScoutProfile.Market on s.Name equals profile.Name
                    select profile.Span).DefaultIfEmpty(7).Min();
        }

        internal int Estimate84(Player p,int team,int span)
        {
            int error=Health.Risk("draft/"+team+"/"+p.Id+"/"+Draft84.Year)%(2*span+1)-span;
            return Math.Max(1,Math.Min(99,p.Overall+error));
        }

        internal int Risk84(Player p,int age,int span)
        {
            int score=(p.Position=="Вратарь"?2:0)+(age<=18?1:0)+(span>=6?1:0)+(p.InjuryRisk>70?1:0);
            return score>=3?2:score>=1?1:0;
        }
        internal static int Wait84(Player p,int age,int estimate)=>
            Math.Min(5,Math.Max(0,(79-estimate+3)/4+(p.Position=="Вратарь"?1:0)+(age==18?1:0)));

        // Decide from the same uncertain scouting picture as the manager. Need is
        // evaluated against signed players plus recent picks, never an exact quota.
        Player Choose84(int team,Dictionary<string,Player> people)
        {
            var b=Draft84;
            int span=ScoutSpan84(team);
            int temperament=Health.Risk("style84"+team);
            var depth=people.Values.Where(p=>!p.Retired && (p.Team==team || b.Find(p.Id)?.Owner==team))
                .GroupBy(p=>p.Position).ToDictionary(g=>g.Key,g=>g.Sum(p=>p.Team==team?(p.AgeIn(b.Year)<32?1.0:.5):.35));
            double Grade(Player p)
            {
                var r=b.Find(p.Id);
                int age=r.Age(b.Year),value=Estimate84(p,team,span);
                int risk=Risk84(p,age,span),wait=Wait84(p,age,value);
                int target=p.Position=="Вратарь"?4:p.Position=="Защитник"?11:19;
                depth.TryGetValue(p.Position,out var filled);
                double shortage=Math.Max(-2,Math.Min(3,5*(target-filled)/target));
                double projection=(20-age)*(temperament<50?1.05:1.75);
                // No imported cross-league conversion factor for unsigned teenagers.
                // The price of waiting on an existing contract reflects access only.
                double delay=p.Team>=0?Math.Min(3,Math.Max(1,p.Years))*.75:0;
                return value+projection+shortage-delay-risk*(1.1-.008*temperament)-wait*(1.0-.006*temperament);
            }
            return b.Pool.Where(people.ContainsKey).Select(id=>people[id])
                .Where(p=>CanDraft84(p,b.Find(p.Id),b.Year)).OrderByDescending(Grade)
                .ThenBy(p=>StringSeed(p.Id)).FirstOrDefault();
        }

        void Take84(Pick84 pick,Player p,string method)
        {
            var b=Draft84;var r=b.Find(p.Id);
            if(!CanDraft84(p,r,b.Year) || !b.Pool.Remove(p.Id) || pick.PlayerId!=null)
                throw new InvalidOperationException("Недоступный выбор драфта.");
            pick.PlayerId=p.Id;pick.Name=p.Name;pick.Method=method;
            r.Owner=pick.Owner;r.Year=b.Year;r.Pick=pick.Number;r.Attempts++;
            r.End=b.Year+(r.Age(b.Year)==18?4:3);
            r.Basis="draft";r.Review=false;r.Passed=0;
            if(p.Team>=0 && Managed(p.Team))
                MailTo(p.Team,"Драфт НХЛ",p.Name+" выбран под № "+pick.Number,
                    Hockey.Clubs[pick.Owner]+" получил права переговоров до 01.06."+r.End+
                    ". Действующий договор и команда игрока сохраняются.",Day);
            // The pick changes negotiation rights only. Signing is a separate action.
        }

        void Continue84()
        {
            var b=Draft84;
            var people=People84().ToDictionary(p=>p.Id);
            Pick84 turn;
            while((turn=b.Turn)!=null && Delegate84(turn.Owner))
            {
                var p=Choose84(turn.Owner,people);
                if(p==null)throw new InvalidOperationException("Не осталось доступных кандидатов.");
                Take84(turn,p,Managed(turn.Owner)?"Штаб":"ИИ");
            }
            if(turn!=null)
                MailTo(turn.Owner,"Драфт НХЛ","Ваш выбор № "+turn.Number,PauseDraft84(),Day);
            else
            {
                Log("Драфт НХЛ "+b.Year+" завершён. Первый выбор — "+b.Picks.First(x=>x.Year==b.Year).Name+".");
                ForManagers(()=>{
                    if(Nhl82.Is(Club))Receive("Спортивный отдел","Итоги драфта НХЛ",
                        string.Join("\r\n",b.Picks.Where(x=>x.Year==b.Year && x.Owner==Club).Select(x=>"№ "+x.Number+" · "+x.Name))+
                        "\r\nНовые контракты доступны с 1 июля. Игроки из других лиг остаются в своих командах.",Day);
                });
            }
        }

        internal Answer DraftDecision84(Order o)
        {
            var b=Draft84;
            if(!HasNhl82 || b==null || !Managed(Club) || o.Club!=Club || !Nhl82.Is(Club) ||
               b.Year!=o.Years || Day!=o.Day)return Answer.No("Обновите страницу драфта.");
            if(o.Kind=="auto84")
            {
                AutoDraft84=o.Option==1;
                if(AutoDraft84 && b.Turn?.Owner==Club)Continue84();
                return Answer.Yes(AutoDraft84?"Дальнейшие выборы поручены штабу.":"Выбор снова за вами.");
            }
            var r=b.Find(o.Target);
            if(o.Kind=="elc84")
            {
                if(r==null || !r.Held || r.Owner!=Club || r.Basis=="qualifying_offer")return Answer.No("Нет права на первый контракт.");
                if(o.Option==0)
                {
                    if(!b.Unsigned.Any(x=>x.Id==r.Id))return Answer.No("Действующий договор игрока сохраняется.");
                    if(r.Passed!=0)return Answer.No("Предложение уже отложено.");
                    r.Passed=b.Year;
                    return Answer.Yes("Предложение отложено. До 1 июня "+r.End+" включительно можно передумать.");
                }
                var rookie=b.Unsigned.Find(x=>x.Id==r.Id);
                string issue=EntryIssue84(r,rookie,Club);
                if(issue!=null)return Answer.No(issue);
                Sign84(r,rookie);
                return Answer.Yes(rookie.Name+" подписал первый договор и зачислен в резерв. Проверьте заявку.");
            }
            var turn=b.Turn;
            if(turn==null || turn.Owner!=Club || turn.Number!=o.Option || AutoDraft84 ||
               r==null || !b.Pool.Contains(r.Id))return Answer.No("Очередь уже изменилась. Обновите список.");
            var p=People84().FirstOrDefault(x=>x.Id==r.Id);
            if(!CanDraft84(p,r,b.Year))return Answer.No("Игрок уже недоступен.");
            Take84(turn,p,"Менеджер");
            Continue84();
            return Answer.Yes("№ "+turn.Number+" · "+p.Name+". Право переговоров до 01.06."+r.End+".");
        }

        internal void DraftDay84()
        {
            var b=Draft84;
            if(b==null)return;
            if(Date.Month==6 && Date.Day==2)ExpireRights84();
            if(Date.Month==6 && Date.Day==27 && Date.Year==b.Year && !b.Picks.Any(x=>x.Year==b.Year))
            {
                // Recheck the live pool after the academy and market windows.
                var people=People84().ToDictionary(x=>x.Id);
                b.Pool.RemoveAll(id=>!people.TryGetValue(id,out var p) || !CanDraft84(p,b.Find(id),b.Year));
                b.Picks.AddRange(OrderDraft84(b.Year));
                Log("Драфт НХЛ · "+LotterySummary84(b.Year));
                Continue84();
            }
            if(Date.Month==7 && Date.Day==1 && b.LastRenewal<Date.Year)
            {
                RenewNhl82();
                b.LastRenewal=Date.Year;
                ComputerContracts84();
            }
        }
    }
}
