using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    // One observer at a time. Public estimates (-1) and other clubs never inherit the user's reports.
    public partial class Career
    {
        internal void Project419(SportingSnapshot418 s,Player p,int observer,bool forPricing=false)
        {
            bool owner=observer>=0 && p.Team==observer;
            s.Age=p.AgeIn(FinanceYear41);
            if(!forPricing)s.Observed=new Dictionary<string,string>();
            s.Positions="??????";
            s.VisiblePotential="Неизвестен";
            if(!owner)
            {
                s.Rhythm=50; s.Fatigue=s.Acute=0;
                s.SecondsV=s.SecondsM=s.SecondsK=s.Games=s.Power=s.Kill=0;
            }
            if(p.Profile31==null)return;
            var view=Observation62(p,observer);
            if(view==null)return;
            s.Positions=view.Map??"??????";
            // Valuation consumes the same numeric intervals without formatting
            // and then parsing a dictionary for each bid and depth comparison.
            if(forPricing){s.Intervals9=view;return;}
            if(view.FutureLow>0 && view.FutureWidth>0)
                s.VisiblePotential=Range(view.FutureLow,Math.Min(99,view.FutureLow+view.FutureWidth-1));
            foreach(var d in p.Profile31.Keys) s.Observed[d.Key]=Range(view.Min[d.Index],view.Max[d.Index]);
        }
        internal int DeskStyle419(int observer) { return ClubStyle(observer); }
    }

    internal sealed class SportingFactors419 : IEconomicFactors41
    {
        public EconomicFactors41 Observe(Career c,Player p,int observer,int games,int seconds)
        {
            var s=c.Sporting418(p,observer,forPricing:true);
            var view=s.Intervals9;
            bool goalie=p.Position=="Вратарь";
            int k=goalie ? 2 : p.Position=="Защитник" ? 1 : 0;
            double confidence=observer<0 ? .4 : Math.Min(.96,c.ScoutConfidence(observer,p)/100.0);
            double fit=s.Overall, role=fit, stable=.5;
            if(view!=null)
            {
                var keys=Skills31.For(goalie);
                var pts=new byte[keys.Length];
                foreach(var d in keys)
                {
                    pts[d.Index]=(byte)Skills341.Round((view.Min[d.Index]+view.Max[d.Index])*.5);
                    if(d.Key==(goalie?"g_concentration":"concentration")) stable=Measurements.Bound((pts[d.Index]-55)/40.0,0,1);
                }
                role=Skills31.Roles[k].Score(pts)/100.0;
                if(observer>=0)
                {
                    var visible=Skills341.Channels(goalie,pts);
                    fit=Hockey.Weighted(visible,Hockey.Priorities(p.Position,c.DeskStyle419(observer)));
                }
            }
            // Missing logs are neutral. Official KHL ice comes from final sheets, never from SecondsK.
            double exposure=seconds+.56*s.SecondsV+.30*s.SecondsM;
            double practice=exposure/(exposure+60*Development33.NormalMinutes(p.Position)*20);
            double prior=Measurements.Bound((87-s.Overall)*.43,1,8);
            double room=view!=null && view.FutureLow>0 && view.FutureWidth>0
                ? Math.Max(0,view.FutureLow+.5*(view.FutureWidth-1)-s.Overall) : prior;
            double youth=Measurements.Bound(((goalie?28:26)-s.Age)/6.0,0,1);
            return new EconomicFactors41 {
                Age=s.Age, Rating=s.Overall, Confidence=confidence, Games=games, Seconds=seconds,
                LoggedK=s.SecondsK, Vhl=s.SecondsV, Mhl=s.SecondsM, Practice=practice, Cups=s.Cups,
                Load=s.Fatigue, Form=s.Rhythm, Acute=s.Acute, Stability=stable, Map=s.Positions,
                RoleScore=role, Fit=fit,
                ExpectedGain=youth*Math.Min(14,(room*confidence+prior*(1-confidence))*(1+.15*practice))
            };
        }
    }
}
