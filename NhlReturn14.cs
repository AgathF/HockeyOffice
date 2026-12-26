using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        // Count82 prices both the projected and the actual roster, including
        // carry and the recalculated uncovered part of an emergency call.
        NhlTotals82 PlanRelief14(int t,int y,int day,List<Player> active,List<Player> reserve,List<string> relief)
        {
            NhlTotals82 Quote()=>Count82(t,y,active,reserve,asOf:day,proposed:relief);
            var v=Quote();
            if(v.Used<=v.Limit(y))return v;
            var office=Book82(t);
            foreach(var p in active.Where(p=>p.ReturnDay>day && !office.Exempt.Contains(p.Id) &&
                !relief.Contains(p.Id) && CanExempt82(t,p) && Rate82(p,y).Net>0)
                .OrderByDescending(p=>p.ReturnDay).ThenByDescending(p=>Rate82(p,y).Net)
                .ThenBy(p=>p.Id,StringComparer.Ordinal))
            {
                relief.Add(p.Id);
                v=Quote();
                if(v.Used<=v.Limit(y))break;
            }
            return v;
        }

        // Do not count somebody on waivers or a future recovery as cover
        // for an assignment made today.
        IEnumerable<Player> Down14(int t,List<Player> active,int day)
        {
            return active.Where(p=>p.Team==t && CanSend82(p) && !OnCall88(p) && p.ListedUntil42<=Day &&
                active.Count(q=>q.Position==p.Position && q.WaiverUntil==0 && q.ReturnDay<=Day)>RoleSlots(p.Position) &&
                NorthWindow87(p)==null && (!Managed(t) || Exempt87(p,out _) || day>Day));
        }

        // At the floor, another recall can require a free slot first. Each
        // exchange must strictly increase the counted amount. No new contract.
        bool FloorSwap14(int t,List<Player> active,List<Player> reserve)
        {
            int y=CapYear82;
            long Gain(Player p)=>Rate82(p,y).Net-Rate82(p,y).Charge(true);
            var up=reserve.Where(Ready88).OrderByDescending(Gain).ThenByDescending(p=>Estimate9(t,p)).FirstOrDefault();
            if(up==null)return false;
            var down=Down14(t,active,Day).Where(p=>Gain(p)<Gain(up) && Exempt87(p,out _))
                .OrderBy(Gain).ThenBy(p=>Estimate9(t,p)).FirstOrDefault();
            if(down==null)return false;
            active.Remove(down);reserve.Remove(up);
            active.Add(up);reserve.Add(down);
            return true;
        }

        void ReturnNotice14(int t,string subject,string text)
        {
            if(!Managed(t))return;
            var mail=t==Club?Inbox:Desk(t).Mail;
            var existing=mail.FirstOrDefault(m=>m.Day==Day && m.Subject==subject);
            if(existing==null)Notice88(t,subject,text);
            else existing.Body=text;
        }

        string ReturnHelp14(int t)
        {
            int y=CapYear82;
            var b=Book82(t);
            var v=Count82(t,y);
            if(v.Used>v.Limit(y))
            {
                var q=Main82(t).Where(p=>!b.Exempt.Contains(p.Id) && CanExempt82(t,p))
                    .OrderByDescending(p=>p.ReturnDay).FirstOrDefault();
                if(q!=null)return "Заявка НХЛ → "+q.Name+" → Заявить LTIR → повторить подачу сегодня.";
            }
            if(v.Floor<NhlRules82.Lower(y))
                return "Проверьте резерв, места и договоры ("+(Main82(t).Count()+Subs82(t).Count())+"/50).";
            return "Проверьте перевод в резерв. Отказы занимают 24 ч. После исправления подайте заявку повторно.";
        }

        // Evaluate each known return separately without moving the clock,
        // consuming randomness or assuming the outcome of an outside deal.
        NhlTotals82 ReturnTotals14(NhlOffice82 b,int day,out List<Player> active,out List<Player> reserve,
            out int pending,out int closed)
        {
            active=Main82(b.Team).ToList();
            reserve=Subs82(b.Team).ToList();
            var waived=active.Where(p=>p.WaiverUntil>0 && p.WaiverUntil<=day).ToArray();
            foreach(var p in waived){active.Remove(p);reserve.Add(p);}
            var calls=EndCalls14(b.Emergency88,active,day,false).ToArray();
            reserve.AddRange(calls);
            pending=waived.Length;closed=calls.Length;
            return Count82(b.Team,b.Year,active,reserve,asOf:day);
        }

        string Forecast14(NhlOffice82 b,int day)
        {
            int t=b.Team,y=b.Year;
            var v=ReturnTotals14(b,day,out var active,out var reserve,out int pending,out int closed);
            int max=MaxActive82(y,day);
            long excess=v.Used-v.Limit(y);
            // Show commitments separately. Unsettled bids can lose. Never count
            // an unapproved departure as space or spend relief on a speculative bid.
            var bids=AgentOffers.Where(o=>o.Club==t && o.Due>=Day && o.Due<=day).ToArray();
            var deals=InternationalBids85.Where(o=>o.Buyer==t && o.Approved && !o.Rights && o.Due>=Day && o.Due<=day).ToArray();
            var claims=Managed(t)?WaiverPool87(t).Where(p=>p.Team!=t && p.WaiverUntil<=day &&
                p.Claims.Contains(t)).ToArray():Array.Empty<Player>();
            long promised=(bids.Sum(o=>(long)o.Wage)+deals.Sum(o=>(long)o.Wage))*100000+
                claims.Sum(p=>Rate82(p,y).Net);
            int extra=bids.Length+deals.Length+claims.Length;
            if(excess+promised<=0 && v.Active+extra<=max && v.Floor>=NhlRules82.Lower(y) &&
                active.Count+reserve.Count+extra<=50)return null;
            var depth=string.Join("/",CapPositions82.Select(role=>active.Count(p=>p.Position==role &&
                p.ReturnDay<=day && p.WaiverUntil==0 && !Reserved85(p.Id))));
            var relief=new List<string>();
            var next=PlanRelief14(t,y,day,active,reserve,relief);
            var steps=new List<string>();
            foreach(string id in relief)steps.Add("Заявить LTIR · "+active.Find(p=>p.Id==id).Name);
            var waivers=new List<Player>();
            while(next.Active>max || next.Used>next.Limit(y))
            {
                var down=Down14(t,active,day)
                    .Where(p=>next.Active>max || Rate82(p,y).Net>Rate82(p,y).Charge(true))
                    .OrderByDescending(p=>Exempt87(p,out _)).ThenBy(p=>Estimate9(t,p))
                    .ThenBy(p=>p.Id,StringComparer.Ordinal).FirstOrDefault();
                if(down==null)break;
                bool direct=Exempt87(down,out _);
                steps.Add(down.Name+(direct?" → В резерв":" → отказы, 24 ч, риск потери договора"));
                if(!direct)waivers.Add(down);
                active.Remove(down);reserve.Add(down);
                next=Count82(t,y,active,reserve,asOf:day,proposed:relief);
            }
            // Only AI may initiate waivers. Other decisions are revalidated
            // after actual recoveries, before a game, by Balance82.
            if(!Managed(t) && day==Day+1 && pending==0 && waivers.Count>0 &&
                next.Exception<=v.Exception &&
                next.Active<=max && next.Used<=next.Limit(y) && next.Floor>=NhlRules82.Lower(y) &&
                waivers.All(p=>Main82(t).Count(q=>q.Position==p.Position && Ready88(q) && !waivers.Contains(q))>=RoleSlots(p.Position)))
                foreach(var p in waivers)Start87(p);
            if(next.Used>next.Limit(y) || next.Active>max)
                steps.Add("Полного плана нет. Проверьте запреты NMC, сроки отказов, глубину и рынок.");
            if(next.Floor<NhlRules82.Lower(y))steps.Add("До пола "+NhlRules82.Usd(NhlRules82.Lower(y)-next.Floor)+". Проверьте резерв.");
            if(steps.Count==0)steps.Add("Проверьте ожидаемые решения и оставшиеся места");
            return "На "+DateOf(day)+" после возврата и завершения вызовов ("+closed+") зачёт "+
                NhlRules82.Usd(v.Used)+" из "+NhlRules82.Usd(v.Limit(y))+", превышение "+NhlRules82.Usd(Math.Max(0,excess))+
                ", мест "+v.Active+", доступны В/З/Н "+depth+", договоров "+(active.Count+reserve.Count)+"/50."+
                (extra>0?" Если поступят все заявки, дополнительно "+extra+" мест и до "+NhlRules82.Usd(promised)+".":"")+
                (pending>0?" Отказы посчитаны с переводом в резерв. После решения проверьте пол.":"")+
                " Заявка НХЛ → "+string.Join(". ",steps)+". После изменений повторите подачу в тот же день.";
        }

        void PlanReturns14(NhlOffice82 b)
        {
            var e=b.Emergency88;
            if(e.Ir.Count==0 && b.Exempt.Count==0)return;
            int horizon=Managed(b.Team)?7:1;
            foreach(int day in Main82(b.Team).Where(p=>p.ReturnDay>Day && p.ReturnDay<=Day+horizon &&
                (e.Ir.Contains(p.Id) || b.Exempt.Contains(p.Id))).Select(p=>p.ReturnDay).Distinct().OrderBy(x=>x))
            {
                if(Fixture.Start.AddDays(day)>new DateTime(b.Year+1,4,10))continue;
                string message=Forecast14(b,day);
                if(message==null || !Managed(b.Team))continue;
                string subject="Возврат из IR / LTIR · "+DateOf(day);
                var mail=b.Team==Club?Inbox:Desk(b.Team).Mail;
                if(day==Day+1 || !mail.Any(m=>m.Subject==subject && m.Day>=Day-7))
                    ReturnNotice14(b.Team,subject,message);
            }
        }
    }
}
