using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // One season, employer, job and match model. No dependency on the replay cache.
    public sealed class CoachSpan18
    {
        [XmlAttribute] public int Year,Team,Role,League,LastDay;
        [XmlAttribute] public bool Fast;
        [XmlAttribute] public int Games,Points,Expected,Short,Playoff,Wins,Attempts,Goals;

        internal bool Valid(int year,int day)
        {
            return Year==year && Team>=0 && Team<Hockey.Clubs.Length && Role>=0 && Role<=4 &&
                League>=0 && League<=2 && (!Fast || League==1) && LastDay>=0 && LastDay<=day &&
                Games>=0 && Games<=365 && Playoff>=0 && Playoff<=365 && Games+Playoff>0 &&
                Points>=0 && Points<=2*Games && Expected>=0 && Expected<=1000*Games &&
                Short>=0 && Short<=Games && Wins>=0 && Wins<=Playoff &&
                Attempts>=0 && Attempts<=Games*500 && Goals>=0 && Goals<=Attempts &&
                (Attempts==0 || Role==3 || !Fast && (Role==1 || Role==2));
        }
    }

    public sealed partial class StaffRecord
    {
        public List<CoachSpan18> Work18=new List<CoachSpan18>();
        public bool ShouldSerializeWork18()=>Work18.Count>0;
        // Fractional learning is carried forward, never applied twice.
        [XmlAttribute] public int Remainder18;
        public bool ShouldSerializeRemainder18()=>Remainder18!=0;
        public List<string> Trend18=new List<string>();
        public bool ShouldSerializeTrend18()=>Trend18.Count>0;
    }

    public partial class Career
    {
        void ValidateStaffYear18()
        {
            foreach(var r in StaffRecords)
            {
                if(r==null || r.Work18==null || r.Trend18==null || r.Trend18.Count>4 ||
                   r.Remainder18< -500 || r.Remainder18>500 ||
                   r.Work18.Any(x=>x==null || !x.Valid(SeasonYear,Day)) ||
                   r.Work18.GroupBy(x=>new{x.Team,x.Role,x.Fast}).Any(g=>g.Count()>1) ||
                   r.Work18.Sum(x=>x.Games)>r.Games)
                    throw new InvalidDataException("Проверьте сезонную статистику тренерского штаба.");
            }
        }

        int CoachLeague18(int t)=>Nhl82.Is(t)?2:Lower7(t)?1:0;

        // Only our own availability and the rival's public preseason target enter
        // this forecast. No postgame roster, standings or final playoff result.
        int ExpectStaff18(int t,int opponent,bool home,out bool shortage)
        {
            int league=CoachLeague18(t);
            int plan=Offices62.Find(o=>o.Team==t)?.Board17?.Target??ProfileFor(t).Target;
            double prior=league==0?.57:.55;
            double goal=Measurements.Bound(.006*(ProfileFor(opponent).Target-plan),-.10,.10);
            double strength=0,loss=0;
            if(slateV2.TryGetValue(t,out var pre) && pre.Day==Day)
            {
                strength=Measurements.Bound(.012*pre.Relative18,-.075,.075);
                loss=Math.Min(.10,.016*Math.Max(pre.Missing+(pre.StarOut?.5:0),Math.Max(pre.Vacant,pre.Deficit-1)));
            }
            shortage=loss>0;
            return (int)Math.Round(1000*Measurements.Bound(prior+goal+strength-loss+(home?.032:-.032),.25,.80));
        }

        internal void RecordBench(PeriodGame m)
        {
            if(m.Stage<1 || m.Forfeit || m.Period!=3 || m.Day!=Day || m.MatchPoints==null)return;
            for(int i=0;i<2;i++)
            {
                var goalies=m.Squad.Where(x=>x.Side==i && x.Goalie).ToArray();
                CaptureCoach18(m.TeamAt(i),m.TeamAt(1-i),i==0,m.Stage>1,m.MatchPoints[i],
                    m.Score[i]>m.Score[1-i],m,goalies.Sum(x=>x.Saves),goalies.Sum(x=>x.Against));
            }
        }

        // Full VHL fixtures already go through FinishPlayedMatch. The abbreviated
        // simulator supplies actual goalie totals but no power-play observations.
        void FastBench18(VhlGame m,List<PublicSkater> rows)
        {
            if(!World73 || m.Full24 || m.Forfeit24 || m.Day!=Day || m.Year!=SeasonYear)return;
            for(int i=0;i<2;i++)
            {
                int id=i==0?m.Home:m.Away;
                var goalies=rows.Where(x=>x.Side==i && x.Goalie).ToArray();
                CaptureCoach18(Registry7.VSlot(id),Registry7.VSlot(i==0?m.Away:m.Home),i==0,m.Stage>0,
                    m.Winner==id?2:m.Extra?1:0,m.Winner==id,null,
                    goalies.Sum(x=>x.Saves),goalies.Sum(x=>x.Against));
            }
        }

        void CaptureCoach18(int t,int opponent,bool home,bool cup,int points,bool won,PeriodGame m,int saves,int against)
        {
            int forecast=ExpectStaff18(t,opponent,home,out var shortHanded);
            foreach(var d in StaffDeals.Where(d=>d.Club==t && d.Role>=0 && d.Role<5 && d.Until>Day))
            {
                var r=StaffRecords.Find(x=>x.Name==d.Name);
                if(r==null)
                {
                    r=new StaffRecord{Name=d.Name,Joined=SeasonYear};
                    StaffRecords.Add(r);
                }
                if(r.LastYear==SeasonYear || r.Work18.Any(x=>x.LastDay>=Day))continue;
                var span=r.Work18.Find(x=>x.Team==t && x.Role==d.Role && x.Fast==(m==null));
                if(span==null)
                {
                    span=new CoachSpan18{Year=SeasonYear,Team=t,League=CoachLeague18(t),Role=d.Role,Fast=m==null};
                    r.Work18.Add(span);
                }
                span.LastDay=Day;
                if(cup)
                {
                    span.Playoff++;
                    if(won)span.Wins++;
                    continue;
                }
                r.Team=t;
                r.Games++;
                span.Games++;
                span.Points+=points;
                span.Expected+=forecast;
                if(shortHanded)span.Short++;
                if(d.Role==3)
                {
                    span.Attempts+=saves+against;
                    span.Goals+=against;
                }
                else if(m!=null && (d.Role==1 || d.Role==2))
                {
                    int side=(d.Role==1)==home?0:1;
                    int chances=m.Chances41(side);
                    if(chances>0 && m.PowerGoals[side]<=chances)
                    {
                        span.Attempts+=chances;
                        span.Goals+=m.PowerGoals[side];
                    }
                }
            }
        }

        static string Detail18(CoachSpan18 x)
        {
            if(x.Attempts==0)return x.Role==1 || x.Role==2 || x.Role==3?" · нет профильной статистики":"";
            if(x.Role==3)return " · отражено "+(x.Attempts-x.Goals)+"/"+x.Attempts;
            return (x.Role==1?" · реализовано ":" · пропущено ")+x.Goals+"/"+x.Attempts;
        }

        static string SummaryWork18(StaffRecord r)
        {
            var list=r.Work18.OrderBy(x=>x.LastDay).Select(x=>{
                string team=Hockey.Clubs[x.Team]+" · "+StaffCandidate.Roles[x.Role];
                string results=x.Games>0?" · "+x.Points+" очк. за "+x.Games+" игр":"";
                string cup=x.Playoff>0?" · плей-офф "+x.Wins+" побед из "+x.Playoff:"";
                return team+results+Detail18(x)+cup;
            });
            return string.Join(" / ",list);
        }

        // Only a private staff page may display the forecast and roster absences.
        internal string Development18(string name,int team)
        {
            var r=StaffRecords.Find(s=>s.Name==name);
            if(r==null)return "";
            string work=r.Work18.Count==0?"":"Сейчас · "+SummaryWork18(r);
            int games=r.Work18.Sum(x=>x.Games);
            if(work.Length>0 && games<12)work+=". До годовой оценки нужно ещё матчей регулярки — "+(12-games)+".";
            return string.Join("\r\n",new[]{work,ForecastNote18(r,team),r.Trend18.Count==0?"":
                "Рейтинг по сезонам · "+string.Join(" → ",r.Trend18)}.Where(x=>x.Length>0));
        }

        static string ForecastNote18(StaffRecord r,int team)
        {
            var here=r.Work18.Where(x=>x.Team==team).ToArray();
            int matches=here.Sum(x=>x.Games);
            if(matches==0)return "";
            return "В нашем клубе за "+matches+" игр набрано "+here.Sum(x=>x.Points)+
                " очк. при прогнозе "+(here.Sum(x=>x.Expected)/500m).ToString("F1")+
                ". Игр с потерями состава — "+here.Sum(x=>x.Short)+".";
        }

        // Exclude the club being rated. Compare the same job, league and match
        // model. Shrink a limited sample toward its peer rate.
        static double SpecialtyYear18(CoachSpan18 x,CoachSpan18[] samples,out bool reliable)
        {
            reliable=false;
            int minimum=x.Role==3?400:36;
            if(x.Role<1 || x.Role>3 || x.Attempts<minimum)return 0;
            int count=0,goals=0;
            foreach(var y in samples)
            {
                if(y.League!=x.League || y.Fast!=x.Fast || y.Role!=x.Role || y.Team==x.Team)continue;
                count+=y.Attempts;goals+=y.Goals;
            }
            if(count<minimum*2)return 0;
            reliable=true;
            double gap=(x.Goals-x.Attempts*(goals/(double)count))/(x.Attempts+(x.Role==3?600.0:48.0));
            return Measurements.Bound(gap*(x.Role==1?20:x.Role==2?-20:-72),-2.5,2.5);
        }

        int AssessYear18(StaffRecord r,CoachSpan18[] samples)
        {
            int games=0,profiled=0;
            double weighted=0;
            foreach(var x in r.Work18.Where(x=>x.Games>0))
            {
                games+=x.Games;
                double result=13*(x.Points*.5-x.Expected/1000.0)/x.Games;
                // Limited playoff evidence attaches only to the same job.
                if(x.Playoff>0 && x.Role==0)
                    result+=Measurements.Bound((x.Wins-.5*x.Playoff)*.13,-.65,.65);
                double specialty=SpecialtyYear18(x,samples,out var reliable);
                if(reliable)profiled+=x.Games;
                double effect=x.Role==0?result:reliable?.25*result+specialty:
                    Measurements.Bound(.40*result,-1,1);
                // No automatic decline from seniority. Experience can help only
                // with evidence of a productive season.
                if(effect>0)effect+=Math.Min(.40,effect*.25)*(r.Years<3?1:r.Years<7?.5:0);
                weighted+=effect*x.Games;
            }
            r.Idle=0;
            r.LastReview=SummaryWork18(r);
            int older=r.Games-games;
            if(older>0)r.LastReview+=" · ещё "+older+" игр из старого слота без разбивки";
            if(games<12)
            {
                r.LastReview+=" · менее 12 наблюдений, рейтинг сохранён";
                return 0;
            }
            r.Years++;
            if(r.Work18.Any(x=>x.Role>=1 && x.Role<=3))
                r.LastReview+=profiled>0?" · сравнение с лигой за "+profiled+" игр":" · ограниченная оценка по команде";
            double impact=weighted/Math.Max(48,games);
            int limit=r.Work18.Where(x=>x.Role==0).Sum(x=>x.Games)>=12?3:profiled>0?2:1;
            int accumulated=(int)Math.Round(1000*Measurements.Bound(impact,-limit,limit))+r.Remainder18;
            int change=Math.Max(-limit,Math.Min(limit,(int)Math.Round(accumulated/1000.0,MidpointRounding.AwayFromZero)));
            // A rounded half must not undo the rating on a neutral next year.
            r.Remainder18=Math.Max(-499,Math.Min(499,accumulated-1000*change));
            return change;
        }

        int AnnualChange18(StaffRecord r,StaffCandidate p,StaffContract job,CoachSpan18[] samples)
        {
            if(r.Work18.Count>0)return AssessYear18(r,samples);
            if(r.Games>0)
            {
                // A legacy save contains no per-role goals, opponents or pregame
                // state. Leave the old aggregate visible without inventing them.
                r.Idle=0;
                r.LastReview="Старое сохранение · "+r.Games+" игр без разбивки по должностям";
                if(r.Games>=12)r.Years++;
                return 0;
            }
            if(job!=null || p.Origin!=null && MarketOrigin(p)!="Свободен" && MarketOrigin(p)!=StaffPool18.Break)
            {
                r.Idle=0;
                r.LastReview="Договор действует, нет наблюдений за матчами";
                return 0;
            }
            if(p.FromId!=null && p.Role>0 && r.Years<3)
            {
                r.Years++;
                r.Idle=0;
                r.LastReview="Практика в школе · "+StaffCandidate.Roles[p.Role];
                int risk=Health.Risk(p.FromId+"school"+SeasonYear);
                return Grade(p)>=79?0:risk<25?1:risk<75?2:3;
            }
            r.Idle++;
            r.LastReview="Без практики в игровых лигах · сезонов подряд "+r.Idle;
            return r.Idle>=2?-1:0;
        }

        void ClearWork18()
        {
            // Department labels are not candidates and never enter EvaluateStaff.
            foreach(var r in StaffRecords)
            {
                r.Games=0;
                r.Work18.Clear();
            }
        }
    }
}
