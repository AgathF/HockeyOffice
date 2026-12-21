using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    // One observer at a time. Public estimates (-1) and other clubs never inherit the user's reports.
    public partial class Career
    {
        internal void Project419(SportingSnapshot418 s,Player p,int observer)
        {
            bool owner=observer>=0 && p.Team==observer;
            s.Age=p.AgeIn(FinanceYear41);
            s.Observed=new Dictionary<string,string>();
            s.Positions="??????";
            s.VisiblePotential="Неизвестен";
            if(!owner)
            {
                s.Rhythm=50; s.Fatigue=s.Acute=0;
                s.SecondsV=s.SecondsM=s.SecondsK=s.Games=s.Power=s.Kill=0;
            }
            if(observer==Club)
            {
                s.VisiblePotential=Potential(p);
                if(owner || p.Known || LeadingV2(p,true)!=null)
                {
                    var card=View31(p);
                    foreach(var skill in card.Skills) s.Observed[skill.Key]=skill.Value;
                    s.Positions=string.Concat(Skills31.Slots.Select(slot=>card.Positions[slot]));
                }
                return;
            }
            if(!owner && !Observed62(p,observer))return;
            // A completed observation may contribute its interval, never
            // the actual ceiling. A public or unassigned view has no forecast.
            if(p.Profile31==null)return;
            var view=Observation62(p,observer);
            if(view==null)return;
            if(view.FutureLow>0)s.VisiblePotential=FutureTextV2(view.FutureLow,view.FutureWidth);
            foreach(var d in p.Profile31.Keys) s.Observed[d.Key]=Range(view.Min[d.Index],view.Max[d.Index]);
            if(owner)s.Positions=PublicPositions32.Recommend(p,PublicPositions32.Recorded(this,p));
        }
        internal int DeskStyle419(int observer) { return ClubStyle(observer); }
    }

    internal sealed class SportingFactors419 : IEconomicFactors41
    {
        internal static double Mid(string text,double fallback)
        {
            if(string.IsNullOrEmpty(text) || !char.IsDigit(text[0]))return fallback;
            int lo=0,hi=0; bool right=false;
            foreach(char ch in text)
            {
                if(ch=='–'){right=true;continue;}
                if(ch<'0'||ch>'9')break;
                if(right)hi=10*hi+ch-'0';else lo=10*lo+ch-'0';
            }
            return right?(lo+hi)*.5:lo;
        }
        public EconomicFactors41 Observe(Career c,Player p,int observer,int games,int seconds)
        {
            var s=c.Sporting418(p,observer);
            bool own=observer>=0 && p.Team==observer, goalie=p.Position=="Вратарь";
            int k=goalie ? 2 : p.Position=="Защитник" ? 1 : 0;
            double confidence=observer<0 ? .4 : Math.Min(.96,c.ScoutConfidence(observer,p)/100.0);
            double fit=s.Overall, role=fit, stable=.5;
            if(s.Observed.Count>0)
            {
                var keys=Skills31.For(goalie);
                var pts=new byte[keys.Length];
                foreach(var d in keys)
                {
                    string value;
                    s.Observed.TryGetValue(d.Key,out value);
                    pts[d.Index]=(byte)Skills341.Round(Mid(value,s.Overall));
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
            double room=Math.Max(0,Mid(s.VisiblePotential,s.Overall+prior)-s.Overall);
            double youth=Measurements.Bound(((goalie?28:26)-s.Age)/6.0,0,1);
            return new EconomicFactors41 {
                Age=s.Age, Rating=s.Overall, Confidence=confidence, Games=games, Seconds=seconds,
                LoggedK=s.SecondsK, Vhl=s.SecondsV, Mhl=s.SecondsM, Practice=practice, Cups=s.Cups,
                Load=s.Fatigue, Form=s.Rhythm, Acute=s.Acute, Stability=stable, Map=s.Positions,
                RoleScore=role, Fit=fit,
                ExpectedGain=Outlook8.Estimate(p,observer,c.SeasonYear,
                    youth*Math.Min(14,(room*confidence+prior*(1-confidence))*(1+.15*practice)))
            };
        }
    }
}
