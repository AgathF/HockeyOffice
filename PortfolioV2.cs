using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // One active search brief, not an offer, a hold on a player or a ledger entry.
    public sealed class AlternativeV2
    {
        [XmlAttribute] public string Lost;
        [XmlAttribute] public int Slot, Until, Limit, Style;
    }

    public sealed partial class Mandate17
    {
        public AlternativeV2 Alternative;
    }

    public partial class Career
    {
        AlternativeV2 BriefV2(int t)
        {
            var b=Office62(t).Board17?.Alternative;
            return b!=null && b.Until>=Day && b.Slot>=0 && b.Slot<7 && b.Style==ClubStyle(t)?b:null;
        }

        bool CoversV2(int t,Player p,int slot)
        {
            if(slot<0 || slot>6 || p.Position!=Need62.Position(slot))return false;
            if(Keeper42(p))return slot==6 || MarketRating36(t,p)>=77;
            return OutOfRole419(Map419(p,t),slot)<3;
        }

        void CoverAlternativeV2(int t,Player p)
        {
            var brief=Office62(t).Board17?.Alternative;
            if(brief!=null && (brief.Until<Day || brief.Style!=ClubStyle(t) ||
                brief.Lost==p.Id || CoversV2(t,p,brief.Slot)))Office62(t).Board17.Alternative=null;
        }

        void AlternativeAfterV2(int t,Player lost,int slot,int limit,bool renewal)
        {
            if(Managed(t) || Nhl82.Is(t) || Suspended16(t) || slot<0 || slot>6 || limit<=0)return;
            var a=Office62(t);
            if(a.Board17==null || a.Board17.Crisis || BriefV2(t)!=null ||
                a.History17.Any(x=>x.Trigger=="запасной вариант" && x.Action==lost.Id && Day-x.Day<60))return;
            // A failed renewal after the deadline can only be acted on in June.
            int first=RegistrationWindow42(t,Date)?Day:(new DateTime(Date.Year,6,1)-Fixture.Start).Days;
            a.Board17.Alternative=new AlternativeV2{Lost=lost.Id,Slot=slot,Style=ClubStyle(t),Until=first+28,Limit=limit};
            a.Urgent=true;
            Record17(t,"запасной вариант",(renewal?"отказ от продления":"не выиграли торги")+
                " · селекция · "+Need62.Names[slot]+" · до "+limit+" млн за первый год · проверить до "+DateOf(first+28),lost.Id);
        }

        // Retiring an incumbent creates a succession need. A position already
        // assigned in the lineup is more informative than a generic roster label.
        void RefusedLeaderV2(Snapshot62 s)
        {
            int t=s.Team;
            if(BriefV2(t)!=null || Office62(t).Board17==null)return;
            var lost=s.Needs.Slot.Where(x=>x.Key.ContractEnd41==SeasonYear+1 && x.Key.NextTerm41==0 &&
                Refuses42(x.Key) && (Estimate9(t,x.Key)>=78 || Promised42(x.Key)>=1))
                .OrderByDescending(x=>Estimate9(t,x.Key)).ThenBy(x=>x.Key.Id,StringComparer.Ordinal).FirstOrDefault();
            if(lost.Key!=null)AlternativeAfterV2(t,lost.Key,lost.Value,Math.Max(3,lost.Key.Wage),true);
        }

        int VacancyV2(Snapshot62 s,Player p)
        {
            int t=s.Team;
            if(s.Needs.Slot.TryGetValue(p,out int own))return own;
            int focus=FocusSlotV2(t);
            if(CoversV2(t,p,focus))return focus;
            var brief=BriefV2(t);
            if(brief!=null && CoversV2(t,p,brief.Slot))return brief.Slot;
            if(Keeper42(p))return MarketRating36(t,p)>=77 && s.Needs.Gap[5]>=s.Needs.Gap[6]?5:6;
            var map=Map419(p,t);
            return Enumerable.Range(0,5).Where(i=>Need62.Position(i)==p.Position)
                .OrderByDescending(i=>s.Needs.Gap[i]-2*OutOfRole419(map,i)).ThenBy(i=>i).First();
        }

        sealed class LegV2
        {
            internal Move62 Move;
            internal int Slot, Current, Fee;
            internal double Score, Payroll;
            internal readonly double[] Cap=new double[3];
            internal readonly int[] Fill=new int[3], Leave=new int[3];
            internal bool Renew=>Move.Kind=="продление";
            internal int YearOne=>Current+Fee;
        }

        // Scope: estimates in millions, three payroll years as in Budget62.
        // Club terms and statutory registration are checked independently by Issue41.
        LegV2 PriceV2(Snapshot62 s,Move62 move)
        {
            int t=s.Team;
            var p=move.Add;var q=move.Give;
            var leg=new LegV2{Move=move,Slot=VacancyV2(s,p),Fee=Math.Max(0,move.Fee),Score=move.Value};
            bool junior=move.Kind=="выпуск" || move.Kind=="вызов" && p.JuniorRights;
            int wage=move.Kind=="выпуск"?3:move.Wage>0?move.Wage:p.Wage;
            leg.Current=move.Kind=="вызов" && !junior?0:wage;
            if(!leg.Renew)
            {
                var after=Limits41(t,p,p.Team==t?p:q,junior?wage:move.Wage,registered:true);
                leg.Cap[0]=after.Cap/1e6-s.Horizon[0].Cap;
                leg.Payroll=Math.Max(0,after.Payroll/1e6-s.Horizon[0].Payroll);
                if(move.Kind=="вызов" && !junior)leg.Current=(int)Math.Ceiling(leg.Payroll);
                leg.Fill[0]=1;
                if(q!=null)leg.Leave[0]=1;
            }
            int start=leg.Renew?p.ContractEnd41:s.Year;
            int end=move.Years>0?start+move.Years:junior?s.Year+2:p.ContractEnd41+p.NextTerm41;
            for(int i=1;i<3;i++)
            {
                int year=s.Year+i;
                if(year>=start && year<end)
                {
                    leg.Fill[i]=1;
                    if(move.Wage>0 || junior)
                    {
                        if(Lower7(t) || p.AgeIn(year)>20)
                            leg.Cap[i]=Reentry42(t,p,year,wage*Million41)/1e6;
                    }
                    else if(p.Team!=t)leg.Cap[i]=Lower7(t)?WageAt41(p,year):Committed42(t,p,year)/1e6;
                }
                if(q!=null && q.ContractEnd41+q.NextTerm41>year)
                {
                    leg.Leave[i]=1;
                    leg.Cap[i]-=Lower7(t)?WageAt41(q,year):Committed42(t,q,year)/1e6;
                }
            }
            int focus=FocusSlotV2(t);
            var brief=BriefV2(t);
            if(leg.Slot==focus && CoversV2(t,p,focus))leg.Score+=2.4;
            else if(brief!=null && brief.Slot==leg.Slot && p.Id!=brief.Lost &&
                CoversV2(t,p,brief.Slot) && leg.YearOne<=brief.Limit)leg.Score+=1.8;
            return leg;
        }

        sealed class EnvelopeV2
        {
            // Reserve minimum contracts by position, once for the combined plan.
            internal readonly int[,] Missing=new int[3,3];
            internal readonly double[] Room=new double[3];
            internal double Cash, Wages35;
            internal Func<LegV2,LegV2,bool> JointRoom;
            internal static int Side(string pos)=>pos=="Вратарь"?0:pos=="Защитник"?1:2;

            internal bool Fits(LegV2 a,LegV2 b=null)
            {
                if(b!=null && (a.Slot==b.Slot || a.Move.Add.Id==b.Move.Add.Id ||
                    a.Move.Give!=null && (a.Move.Give.Id==b.Move.Give?.Id || a.Move.Give.Id==b.Move.Add.Id) ||
                    b.Move.Give?.Id==a.Move.Add.Id))return false;
                if(a.Fee+(b?.Fee??0)+(a.Payroll+(b?.Payroll??0))*Wages35>Cash+1e-6)return false;
                if(b!=null && JointRoom!=null && !JointRoom(a,b))return false;
                for(int i=0;i<3;i++)
                {
                    double use=a.Cap[i]+(b?.Cap[i]??0);
                    double currentReserve=0;
                    for(int j=0;j<3;j++)
                    {
                        int n=Missing[i,j];
                        currentReserve+=3*Math.Max(0,n);
                        if(Side(a.Move.Add.Position)==j)n-=a.Fill[i];
                        if(a.Move.Give!=null && Side(a.Move.Give.Position)==j)n+=a.Leave[i];
                        if(b!=null)
                        {
                            if(Side(b.Move.Add.Position)==j)n-=b.Fill[i];
                            if(b.Move.Give!=null && Side(b.Move.Give.Position)==j)n+=b.Leave[i];
                        }
                        use+=3*Math.Max(0,n);
                    }
                    // Even a salary-neutral trade can leave an uncovered position.
                    if(use>Math.Max(Room[i],currentReserve)+1e-6)return false;
                }
                return true;
            }
        }

        EnvelopeV2 EnvelopeForV2(Snapshot62 s)
        {
            int t=s.Team;
            var e=new EnvelopeV2{Cash=Math.Max(0,(s.Cash17.Low-s.Cash17.Buffer)/1e6),
                Wages35=35.0/PayrollDays86(t,s.Year)*(Active65?1+Terms65.All[t].Bps/10000.0:1.14)};
            if(s.Cash17.Calendar!=null)e.JointRoom=(a,b)=>PairRoom18(t,s.Cash17.Calendar,a,b);
            for(int i=0;i<3;i++)
            {
                int year=s.Year+i;
                var h=s.Horizon[i];
                e.Room[i]=Lower7(t) && i>0?Math.Min(h.Ceiling,AiLimit41(t))-h.Payroll:
                    (i==0?AiLimit41(t):h.Ceiling)-h.Cap;
                foreach(string pos in FarmRoles)
                    e.Missing[i,EnvelopeV2.Side(pos)]=MinimumSide15(pos)-s.Roster.Count(p=>p.Position==pos &&
                        (i==0?p.ReturnDay<=Day:p.ContractEnd41+p.NextTerm41>year));
            }
            return e;
        }

        bool PairRosterV2(Snapshot62 s,LegV2 a,LegV2 b)
        {
            // Each seller has approved only one exchange against today's roster.
            var x=a.Move;var y=b.Move;
            if(a.Renew || b.Renew)return true;
            if(x.Add.Team>=0 && x.Add.Team!=s.Team && x.Add.Team==y.Add.Team)return false;
            if(x.Add.Position==y.Add.Position)
            {
                string pos=x.Add.Position;
                int max=Keeper42(x.Add)?3:pos=="Защитник"?9:16;
                if(s.Roster.Count(q=>q.Position==pos && q!=x.Give && q!=y.Give)+2>max ||
                    Keeper42(x.Add) && CountsAt64(s.Team,x.Add) && CountsAt64(s.Team,y.Add))return false;
            }
            if(!World73 || !Lower7(s.Team))return true;
            var existing=LowerRoster7(Registry7.VId(s.Team)).Where(p=>
                p!=x.Add && p!=y.Add && p!=x.Give && p!=y.Give && (!p.JuniorRights || p.Relief)).ToArray();
            return RosterLimits24(s.Team,existing,new[]{x.Add,y.Add})==null;
        }

        // Two starts of an adaptive plan: the second is a feasible comparison,
        // never a promise. All options are repriced from the new roster after each event.
        void JointV2(Snapshot62 s,List<Move62> choices,IEnumerable<Move62> extensions=null)
        {
            int t=s.Team;
            if(Managed(t) || Nhl82.Is(t) || !choices.Any(x=>x.Add!=null))return;
            double hold=choices.Where(x=>x.Add==null).Select(x=>x.Value).DefaultIfEmpty(0).Max();
            var e=EnvelopeForV2(s);
            var brief=BriefV2(t);
            var bids=choices.Where(m=>m.Add!=null).Select(m=>PriceV2(s,m)).ToArray();
            if(!bids.Any(x=>x.Score>=hold && e.Fits(x)))
            {
                choices.RemoveAll(m=>m.Add!=null);
                return;
            }
            var all=bids.Concat((extensions??Enumerable.Empty<Move62>()).Select(m=>PriceV2(s,m)))
                .Where(x=>x.Score>=hold &&
                    (brief==null || x.Slot!=brief.Slot || x.Move.Add.Id==brief.Lost ||
                        !CoversV2(t,x.Move.Add,brief.Slot) || x.YearOne<=brief.Limit) &&
                    e.Fits(x)).OrderByDescending(x=>x.Score).ThenBy(x=>MoveId17(x.Move),StringComparer.Ordinal).ToList();
            var allowed=new HashSet<Move62>(all.Select(x=>x.Move));
            choices.RemoveAll(m=>m.Add!=null && !allowed.Contains(m));
            PairChoicesV2(s,choices,all,e,hold);
        }

        void PairChoicesV2(Snapshot62 s,List<Move62> choices,List<LegV2> all,EnvelopeV2 e,double hold)
        {
            int t=s.Team;
            var brief=BriefV2(t);
            // Best and cheapest viable second step per role. At most 14 comparisons per move.
            var next=all.OrderByDescending(x=>x.Score).ThenBy(x=>MoveId17(x.Move),StringComparer.Ordinal)
                .GroupBy(x=>x.Slot).SelectMany(g=>new[]{g.First(),g.OrderBy(x=>x.YearOne).First()})
                .Distinct().OrderByDescending(x=>x.Score).ThenBy(x=>MoveId17(x.Move),StringComparer.Ordinal).ToArray();
            foreach(var first in all.Where(x=>choices.Contains(x.Move)))
            {
                var m=first.Move;
                m.Value=first.Score;
                var other=next.FirstOrDefault(x=>x.Score>hold && e.Fits(first,x) && PairRosterV2(s,first,x));
                if(other!=null)
                {
                    // Discount the second leg: neither an agent nor another club has committed.
                    m.Value+=.65*Math.Min(10,other.Score-hold);
                    m.NextV2=other.Move;
                    m.Reason+=", резерв на "+Need62.Names[other.Slot]+" "+other.YearOne+" млн";
                }
                if(brief!=null && first.Slot==brief.Slot && CoversV2(t,m.Add,first.Slot))
                    m.Reason+=", запасной вариант до "+brief.Limit+" млн";
            }
        }

        void NotePlanV2(int t,Move62 move)
        {
            var next=move.NextV2;
            if(next==null && BriefV2(t)==null && FocusSlotV2(t)<0)return;
            Record17(t,"план комплектования","генменеджер · "+move.Kind+" · "+move.Reason+
                (next==null?"":" · после ответа проверить "+next.Kind+" "+next.Add.Id),move.Add.Id);
        }
    }
}
