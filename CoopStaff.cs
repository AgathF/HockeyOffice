using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    // Host save only. Offered salary is never included in the selling club's projection.
    public sealed class StaffBid23
    {
        public string Id,Name,Previous;
        public int Team,Day,Role,Salary,Fee,Seller,Until;
        public bool Accepted;
    }

    public partial class Career
    {
        public List<StaffBid23> StaffBids23=new List<StaffBid23>();
        public bool ShouldSerializeStaffBids23()=>Room!=null && StaffBids23.Count>0;
        internal StaffContract Post23(int team,int role)=>StaffDeals.FirstOrDefault(x=>x.Club==team && x.Role==role);
        internal int Exit23(StaffContract contract)=>Severance62(contract);
        internal int Request23(StaffCandidate p,StaffContract deal)=>
            Math.Max(1,deal==null && p.Origin!=null?RequestedStaffSalary(p):p.Price);
        internal int Fee23(StaffCandidate p,StaffContract deal)=>
            deal!=null?AskFee(p,deal):p.Origin==null?0:OutsideFee(p);

        internal Answer Contract23(StaffContract d,bool renew)
        {
            if(Room==null || !MaySpend23(Club) || d.Club!=Club || !StaffDeals.Contains(d) || d.Until<=Day)
                return Answer.No("Договор уже не действует.");
            var p=NamedStaff41(d.Name);
            int cost=renew?Math.Max(1,Math.Max(d.Salary,p?.Price??0)):Severance62(d);
            if(renew && d.Until>Day+365)return Answer.No("Продление доступно в последний год.");
            if(cost>0 && cost*Million41>Money(Club)) return Answer.No("На счёте недостаточно денег.");
            if(renew)
            {
                d.Until+=365; d.Salary=cost;
            }
            else RemoveStaff23(d);
            string note=(renew?"Продление до "+DateOf(d.Until):"Расторжение")+" · "+d.Name;
            if(cost>0)Post(Club,new ClubEntry{Day=Day,StaffCost=cost*Million41,Description=note});
            return Answer.Yes(note+" · оплачено "+cost+" млн ₽.");
        }

        void RemoveStaff23(StaffContract d)
        {
            EndStaffContract(d);
            SetStaffValue(d.Role,d.Club,d.Previous);
            if(d.Role==0 && d.Club==Club)
                foreach(var m in Inbox.Where(x=>IsRequest62(x) && x.CoachAtIssue==d.Name && string.IsNullOrEmpty(x.Resolution)))
                    Resolve(m,"Главный тренер сменился.");
            Changed62(d.Club,true);
        }

        internal Answer Bid23(StaffCandidate p,StaffContract source,int salary,int fee)
        {
            if(Room==null || !MaySpend23(Club) || source?.Club==Club || salary<Request23(p,source) ||
                source==null && p.Origin!=null && !CanApproach(p))return Answer.No("Специалист недоступен на этих условиях.");
            int ask=Fee23(p,source);
            if(source==null && fee!=ask || source!=null && !Managed(source.Club) && fee<Math.Ceiling(.84*ask))
                return Answer.No("Компенсация недостаточна. Ориентир клуба "+ask+" млн ₽.");
            if(StaffBids23.Any(x=>x.Team==Club && x.Role==p.Role))
                return Answer.No("Отзовите прежнюю заявку на эту должность в разделе «Штаб».");
            var old=Post23(Club,p.Role);
            int total=salary+fee+Severance62(old);
            if(Money(Club)<total*Million41)return Answer.No("На договор, компенсации и замену нужно "+total+" млн ₽.");
            StaffBids23.Add(new StaffBid23{Id=Wire.NewId(),Team=Club,Day=Day,Name=p.Name,Role=p.Role,
                Previous=old?.Name,Salary=salary,Fee=fee,Seller=source?.Club??-1,Until=source?.Until??-1});
            if(source!=null && Managed(source.Club))
                MailTo(source.Club,"Кадровая служба","Запрос на переход специалиста",
                    Hockey.Clubs[Club]+" предлагает "+fee+" млн ₽ за "+p.Name+". До перехода дня откройте «Мой клуб» → «Штаб». Без согласия перехода не будет.",Day);
            return Answer.Yes(p.Name+" · заявка до конца дня. При успехе будет списано "+total+" млн ₽.");
        }

        bool SettleBid23(StaffBid23 bid,StaffCandidate p)
        {
            if(bid.Day!=Day || p==null || p.Role!=bid.Role || bid.Team!=Club || bid.Seller==Club) return false;
            var old=Post23(Club,p.Role);
            var source=StaffDeals.FirstOrDefault(x=>x.Name==p.Name);
            if((source?.Club??-1)!=bid.Seller || (source?.Until??-1)!=bid.Until ||
                old?.Name!=bid.Previous || bid.Salary<Request23(p,source) ||
                Money(Club)<(bid.Salary+bid.Fee+Severance62(old))*Million41) return false;
            if(source==null)
            {
                if(bid.Fee!=Fee23(p,null) || p.Origin!=null && !CanApproach(p))return false;
            }
            else
            {
                if(source.Until<=Day || source.Role!=p.Role)return false;
                if(Managed(source.Club))
                {
                    if(!bid.Accepted)return false;
                    AsManager(source.Club,()=>RemoveStaff23(source));
                }
                else
                {
                    if(bid.Fee<Math.Ceiling(.84*AskFee(p,source)))return false;
                    RemoveStaff23(source);
                }
                if(bid.Fee>0)Post(source.Club,new ClubEntry{Day=Day,Other=bid.Fee*Million41,Description="Компенсация за "+p.Name});
                MailTo(source.Club,"Кадровая служба","Переход согласован",
                    p.Name+" · "+Hockey.Clubs[Club]+" · получено "+bid.Fee+" млн ₽.",Day);
            }
            if(bid.Fee>0)Post(Club,new ClubEntry{Day=Day,StaffCost=bid.Fee*Million41,Description="Компенсация за "+p.Name});
            ChangeStaff62(SnapshotFor62(Club,Standings()),old,p,bid.Salary);
            return true;
        }

        internal void DeclineStaff23(StaffBid23 b)
        {
            StaffBids23.Remove(b);
            MailTo(b.Team,"Кадровая служба","Переход отклонён",b.Name+" остаётся в клубе.",Day);
        }

        // Resolve once, inside the same host transaction as the date. No client clocks or arrival priority.
        internal void ResolveStaff23()
        {
            foreach(var group in StaffBids23.GroupBy(x=>x.Name).OrderBy(g=>g.Key,StringComparer.Ordinal))
            {
                var p=PeopleMarket.FirstOrDefault(x=>x.Name==group.Key);
                bool taken=false;
                foreach(var b in group.OrderByDescending(x=>x.Salary)
                    .ThenByDescending(x=>p!=null && p.Role==0?p.StyleRating(SystemFor(x.Team)):0)
                    .ThenBy(x=>Health.Risk(BargainingSeed+"/"+Day+"/"+x.Name+"/"+x.Team)).ThenBy(x=>x.Team))
                {
                    bool ok=false;
                    AsManager(b.Team,()=>{if(!taken)ok=SettleBid23(b,p);});
                    MailTo(b.Team,"Кадровая служба",ok?"Назначение в штабе":"Заявка не прошла",b.Name+
                        (ok?" · оклад за год "+b.Salary+" млн ₽. Договор заключён до "+DateOf(Day+365)+".":
                        taken?" · выбран другой клуб. Средства не списаны.":" · нет согласия, изменился состав штаба или не хватает средств. Списаний нет."),Day);
                    taken|=ok;
                }
            }
            StaffBids23.Clear();
        }
    }

    internal sealed partial class ClubBoard23
    {
        void Staff()
        {
            Title(c.HeadName(t)+"   ·   "+Hockey.Styles[c.Style]+"   ·   рынок закрывается при переходе дня",
                "Должность / заявка|Специалист|До|Оклад, млн ₽|Статус");
            Row(c.StaffRoles41(),"Вклад штаба","Сводка");
            int dialogue=c.Offices62.Where(x=>x.Team==t && x.Coach==c.HeadName(t)).Select(x=>x.Dialogue).FirstOrDefault();
            Row("Обращения тренера и конфликты доступны в разделе «Письма и ответы».","Взаимопонимание",c.HeadName(t),"","",(50+dialogue)+"/100");
            foreach(var b in c.StaffBids23.Where(x=>x.Team==t || x.Seller==t).ToArray())
            {
                bool mine=b.Team==t;
                var r=Row("Клуб "+Hockey.Clubs[b.Team]+" · компенсация "+b.Fee+" млн ₽. Без согласия владельца переход невозможен.",
                    mine?"Моя заявка":"Запрос · "+Hockey.Clubs[b.Team],b.Name,Date(c.Day),mine?b.Salary.ToString():"—",
                    b.Accepted?"Согласовано":"Ожидание");
                if(mine)Offer(r,"cancel-"+b.Id,"Отозвать заявку",v=>{
                    c.StaffBids23.Remove(b);return Ok("Заявка отозвана · "+b.Name);
                });
                else Offer(r,"answer-"+b.Id,"Ответить",v=>{
                    b.Accepted=v[0]==1;
                    if(!b.Accepted)
                    {
                        c.DeclineStaff23(b);
                    }
                    return Ok(b.Name+(b.Accepted?" · переход разрешён.":" · отказ."));
                },Choice("Решение",b.Accepted?1:0,"Отклонить","Разрешить переход"));
            }
            for(int i=0;i<StaffCandidate.Roles.Length;i++)
            {
                var d=c.Post23(t,i);
                if(d==null){Row("Откройте рынок штаба для назначения.",StaffCandidate.Roles[i],"Вакансия");continue;}
                var p=c.PeopleMarket.FirstOrDefault(x=>x.Name==d.Name);
                int price=Math.Max(1,Math.Max(d.Salary,p?.Price??0));
                var r=Row(Join(p==null?"":c.Evaluation(p),p==null?"":Career.SpecialtyNote41(p),
                    "Компенсация при увольнении "+c.Exit23(d)+" млн ₽. Продление на год за "+price+" млн ₽ доступно в последний год.",
                    "Годовой договор оплачивается при подписании. Средства не входят в лимиты игроков."),
                    StaffCandidate.Roles[i],d.Name,Date(d.Until),d.Salary>0?d.Salary.ToString():"Стартовый",p==null?"":c.Grade(p)+"/100");
                if(d.Until<=c.Day)continue;
                Offer(r,"contract-"+Id(d.Name+"|"+d.Until),"Подтвердить",v=>c.Contract23(d,v[0]==1),
                    Choice("Договор",d.Until<=c.Day+365?1:0,d.Until<=c.Day+365?
                        new[]{"Уволить · "+c.Exit23(d)+" млн ₽","Продлить · "+price+" млн ₽"}:new[]{"Уволить · "+c.Exit23(d)+" млн ₽"}));
            }
        }

        void Market()
        {
            Title("Одна заявка на должность. При равном окладе важен стиль главного, затем жребий. Скауты — в составе.",
                "Специалист|Направление|Рейтинг|Клуб|Просит, млн|Выкуп, млн");
            foreach(var p in c.PeopleMarket.GroupBy(x=>x.Name).Select(g=>g.First())
                .OrderBy(x=>x.Role).ThenByDescending(x=>c.Grade(x)))
            {
                var d=c.StaffDeals.FirstOrDefault(x=>x.Name==p.Name);
                if(d?.Club==t)continue;
                int ask=c.Request23(p,d),fee=c.Fee23(p,d);
                var old=c.Post23(t,p.Role);
                bool outside=d==null && p.Origin!=null;
                var r=Row(Join("Оклад за 365 дней оплачивается сразу. Условия перепроверяются перед списанием.",
                    old==null?"Должность свободна.":"Заменит "+old.Name+" · дополнительная компенсация "+c.Exit23(old)+" млн ₽.",
                    p.Role==0?"Совместимость со стилем "+p.StyleRating(c.Style)+"/100":Career.SpecialtyNote41(p),
                    outside?c.ExternalTerms(p):d!=null && c.Managed(d.Club)?"Переход требует согласия менеджера нынешнего клуба.":"",
                    c.Evaluation(p)),p.Name,StaffCandidate.Roles[p.Role],c.Grade(p),
                    d!=null?Hockey.Clubs[d.Club]:outside?c.MarketOrigin(p):"Свободен",ask,fee);
                if(outside && !c.CanApproach(p) || d!=null && d.Until<=c.Day)continue;
                Offer(r,"bid-"+Id(p.Name+"|"+p.Role+"|"+d?.Club+"|"+d?.Until+"|"+old?.Name+"|"+c.Exit23(old)),
                    "Подать заявку",v=>c.Bid23(p,d,v[0],v[1]),Num("Оклад, млн ₽",ask,ask,Math.Max(ask,500)),
                    Num("Выкуп, млн ₽",fee,d==null?fee:0,d==null?fee:2000));
            }
        }

        void Mail()
        {
            Title("Запросы тренера и обращения игроков   ·   сделки остаются во «Входящих»",
                "Дата|От кого|Тема|Статус");
            foreach(var pair in c.Inbox.Select((m,i)=>new{m,i}).Reverse())
            {
                var m=pair.m;
                string[] options=c.IsRequest62(m)?Career.Answers62:
                    m.Subject=="Разговор о работе с тренером"?new[]{"Согласовать пробу на три матча","Поддержать решение штаба","Отстранить главного тренера"}:
                    m.Subject=="Взаимопонимание в звене"?new[]{"Совместная тренировка"}:
                    m.Subject=="Обещанная роль"?new[]{"Обсудить с тренером","Поддержать выбор тренера"}:null;
                bool pending=string.IsNullOrEmpty(m.Resolution);
                var r=Row(Join(m.Body,m.Resolution),Date(m.Day),m.Sender,m.Subject,
                    pending && options!=null?"Нужен ответ":m.Seen?"Прочитано":"Новое");
                if(options!=null && pending)
                    Offer(r,"reply-"+pair.i+"-"+Id(m.Subject+m.Day+m.PlayerId+m.CoachAtIssue),"Ответить",v=>{
                        string msg=c.Respond(m,options[v[0]]);
                        if(string.IsNullOrEmpty(msg))return No("Ответ уже недоступен.");
                        m.Seen=true;return Ok(msg);
                    },Choice("Решение",0,options));
                else if(!m.Seen)Offer(r,"seen-"+pair.i,"Отметить прочитанным",v=>{m.Seen=true;return Ok("Прочитано · "+m.Subject);});
            }
        }
    }
}
