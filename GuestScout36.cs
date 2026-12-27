using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    // Private to the authenticated desk. These contain prices and public staff
    // profiles, never another club's contract, observations or player objects.
    internal sealed class GuestStaff36
    {
        public int Index, Until, Count, Experience, Accuracy, Youth, Potential, Days;
        public string Name, Price, Grade, Specialty, HireIssue, RenewIssue, FireIssue;
        public bool Hired;
    }

    internal sealed class GuestPlan36
    {
        public int Index, Start, Due, Score, Width, FutureWidth, Games;
        public bool Deep;
        public string Cost, Issue, HireIssue, Reason, League;
    }

    internal static partial class Projection
    {
        // Viewing a junior or a reserve does not make him eligible for a trade.
        // Transfer commands keep their own, narrower Visible23 lookup.
        internal static Player Inspectable36(Career c,int team,string id)
        {
            if(String.IsNullOrEmpty(id))return null;
            var p=c.ScoutTarget36(id)??Visible23(c,team,id);
            return p==null || p.Retired || p.Relief?null:p;
        }

        internal static void Ratings36(Career c,Player p,PlayerRow row)
        {
            c.RatingBand36(p,out int lo,out int hi);
            row.RatingText36=lo==hi?lo.ToString():lo+"–"+hi;
            row.Rating=(lo+hi)/2; // Sort/filter the disclosed range, never the source value.
        }

        static PlayerRow ExtraRow36(Career c,Player p,string group)
        {
            var row=new PlayerRow{Id=p.Id,Name=p.Name,Position=p.Position,Age=p.DisplayAge344(c.Date),
                Team=p.Team,Group36=group,Extra36=true,Reserve86=Nhl82.Is(p.Team) && c.Reserve82.Contains(p),International36=c.OnInternationalMarket85(p,c.Club),Actions=Actions82(c,p),Jersey=p.Jersey,Back=p.ReturnDay,
                Wage=p.Team==c.Club?p.Wage:0};
            Ratings36(c,p,row);
            if(row.International36)row.Pay422=c.MarketPay14(p);
            return row;
        }

        internal static PlayerRow[] Additional36(Career c,IEnumerable<string> listed)
        {
            var seen=new HashSet<string>(listed,StringComparer.Ordinal);
            var rows=new List<PlayerRow>();
            foreach(var p in c.Youth41.Concat(c.Independent41).Concat(c.Farm).Concat(c.Reserve82)
                .Where(x=>!x.Retired && !x.Relief && seen.Add(x.Id)))
                rows.Add(ExtraRow36(c,p,c.ClubNameV2(p)));
            return rows.ToArray();
        }

        static GuestStaff36[] Staff36(Career c)
        {
            return ScoutProfile.Market.Select((s,i)=>{
                int until=c.EmployedThrough(s);
                return new GuestStaff36{
                    Index=i,Name=s.Name,Experience=s.Experience,Accuracy=s.Accuracy,Youth=s.Youth,Potential=s.Potential,
                    Specialty=s.Specialty36,Grade=ScoutPlanV2.Grade(s),Days=s.Days,
                    Count=c.Queued36(s),Until=until,Hired=until>c.Day,Price=c.ScoutMoney36(s.Price),
                    HireIssue=c.HireIssue36(s),RenewIssue=c.RenewIssue36(s),FireIssue=c.FireIssue36(s)};
            }).ToArray();
        }

        static GuestPlan36[] Plans36(Career c,Player p)
        {
            // Evaluate each option using the same single-player sample and
            // eligibility check that will run again when the host commits.
            var result=new List<GuestPlan36>();
            for(int i=0;i<ScoutProfile.Market.Length;i++)
            {
                var s=ScoutProfile.Market[i];
                foreach(bool deep in new[]{false,true})
                {
                    var plan=c.PlanV2(p,s,deep);
                    result.Add(new GuestPlan36{Index=i,Deep=deep,Start=plan.StartDay,Due=plan.ReadyDay,
                        Score=plan.Score36,Width=plan.Width,FutureWidth=plan.FutureWidth,Reason=plan.Reason36,
                        Games=plan.Games,League=plan.League,Cost=plan.Cost==0?"в окладе":c.ScoutMoney36(plan.Cost),
                        Issue=c.AssignmentIssue36(p,s,plan),HireIssue=c.EmployedThrough(s)>c.Day?null:c.AssignmentIssue36(p,s,plan,true)});
                }
            }
            return result.ToArray();
        }
    }
}
