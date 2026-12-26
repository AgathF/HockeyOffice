using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;
using System.Web.Script.Serialization;

namespace HockeyOffice
{
    // One season of sufficient statistics, split when the actual job changes.
    public sealed class ProSpell9
    {
        [XmlAttribute] public int Club,Role,Games,Wins,Absent,Seconds,Goals,Shots;
        [XmlAttribute] public double Expected,Residual,Units;
    }

    public sealed class ProBench9
    {
        [XmlAttribute] public string Key;
        [XmlAttribute] public int LastDay=-1,Year,Reputation;
        public int[] Skills=new int[6];
        [XmlElement("Job")] public List<ProSpell9> Jobs=new List<ProSpell9>();
    }

    public partial class Career
    {
        [ScriptIgnore,XmlArrayItem("Pro")] public List<ProBench9> Bench9=new List<ProBench9>();
        public bool ShouldSerializeBench9()=>Bench9.Count>0;
        static string BenchKey9(StaffCandidate p)=>string.IsNullOrEmpty(p.FromId)?"coach/"+p.Name:"player/"+p.FromId;
        static int BenchBound9(int n)=>Math.Max(1,Math.Min(99,n));
        static int BenchPrior9(StaffCandidate p)=>p.FromId!=null?40:p.Origin=="НХЛ"?60:p.Origin=="ВХЛ"?50:55;

        int InitialBench9(StaffCandidate p,int index)
        {
            var card=CoachCard.Find(p.Name);
            int basis=card?.Overall??p.Skill;
            switch(index)
            {
                case 0:basis=card?.Styles.Max()??basis;break;
                case 2:basis=card?.Communication??(p.Communicate9>0?(basis+p.Communicate9)/2:basis);break;
                case 3:basis=card?.Youth??(p.Teach9>0?(basis+p.Teach9)/2:basis);break;
                case 4:basis=card?.Dialogue??basis;break;
                case 5:basis=card?.Flex??(basis-5);break;
            }
            return BenchBound9(basis+ChangeOf(p.Name));
        }

        // Reading a grade, advice or staff profile never creates career data.
        internal int ReputationBench9(StaffCandidate p)
        {
            string key=BenchKey9(p);
            return Bench9.Find(x=>x.Key==key)?.Reputation??BenchPrior9(p);
        }

        internal int BenchSkill9(StaffCandidate p,int index)
        {
            string key=BenchKey9(p);
            return Bench9.Find(x=>x.Key==key)?.Skills[index]??InitialBench9(p,index);
        }

        ProBench9 GetBench9(StaffCandidate p)
        {
            string key=BenchKey9(p);
            var row=Bench9.Find(x=>x.Key==key);
            if(row!=null)return row;
            row=new ProBench9{Key=key,Reputation=BenchPrior9(p)};
            for(int i=0;i<6;i++)row.Skills[i]=InitialBench9(p,i);
            Bench9.Add(row);
            return row;
        }

        internal void TrainBench9(StaffCandidate p,int index,int delta,int reputation=0)
        {
            var row=GetBench9(p);
            int before=row.Skills[index];
            int ceiling=p.CoachCap9>0?Math.Max(before,p.CoachCap9):99;
            row.Skills[index]=Math.Min(ceiling,BenchBound9(before+delta));
            row.Reputation=BenchBound9(row.Reputation+reputation);
        }

        // Match context is frozen at the final whistle, not reconstructed from
        // next year's roster. The two sides face one another in the same league.
        double BenchContext9(PeriodGame m,int side,out int absent)
        {
            int t=m.TeamAt(side);
            var roster=Lower7(t)?LowerRoster7(Registry7.VId(t)):
                Players.Where(x=>x.Team==t && !x.Retired && !x.InSystem);
            var used=new HashSet<string>(m.Squad.Where(s=>s.Side==side && s.IceSeconds>0).Select(s=>s.Id));
            absent=0;
            double total=0,payroll=0;
            int n=0;
            foreach(var p in roster)
            {
                if(p.ReturnDay>m.Day)absent++;
                payroll+=Math.Max(0,p.Wage);
                if(!used.Contains(p.Id))continue;
                total+=MarketRating36(t,p);
                n++;
            }
            double talent=n==0?Development33.Anchor(Nhl82.Is(t)?League33.Nhl:Lower7(t)?League33.Vhl:League33.Khl):total/n;
            return talent+1.4*Math.Log(1+payroll)-.38*Math.Min(6,absent);
        }

        void RecordProBench9(PeriodGame m)
        {
            double home=BenchContext9(m,0,out int missingHome);
            double away=BenchContext9(m,1,out int missingAway);
            double win=Measurements.Bound(.53+.034*(home-away),.15,.85);
            foreach(var d in StaffDeals)
            {
                if(d.Role<0 || d.Role>4 || d.Until<=m.Day || d.Club!=m.Home && d.Club!=m.Visitors)continue;
                int side=d.Club==m.Home?0:1,other=1-side;
                if(d.Role==0 && m.MatchCoaches?.Length==2 && !string.IsNullOrEmpty(m.MatchCoaches[side]) &&
                   m.MatchCoaches[side]!=d.Name)continue;
                var p=StaffAtPostV2(d);
                if(p==null)continue;
                var bench=GetBench9(p);
                if(bench.LastDay>=m.Day)continue;
                if(bench.Year!=SeasonYear){bench.Jobs.Clear();bench.Year=SeasonYear;}
                bench.LastDay=m.Day;
                var job=bench.Jobs.LastOrDefault();
                if(job==null || job.Club!=d.Club || job.Role!=d.Role)
                    bench.Jobs.Add(job=new ProSpell9{Club=d.Club,Role=d.Role});
                var r=StaffRecords.Find(x=>x.Name==p.Name);
                if(r==null)StaffRecords.Add(r=new StaffRecord{Name=p.Name,Joined=SeasonYear});
                r.Team=d.Club;
                r.Games++;
                job.Games++;
                bool won=m.Score[side]>m.Score[other];
                if(won)job.Wins++;
                double expected=side==0?win:1-win;
                job.Expected+=expected;
                job.Absent+=side==0?missingHome:missingAway;
                double result=(won?1:0)-expected;
                if(d.Role==1 || d.Role==2)
                {
                    bool power=d.Role==1;
                    int attack=power?side:other;
                    int seconds=m.PowerSeconds[attack];
                    int goals=m.PowerGoals[attack];
                    job.Seconds+=seconds;
                    job.Goals+=goals;
                    // Exposure is standardized to 120 seconds, not guessed penalties.
                    double units=seconds/120.0;
                    job.Units+=units;
                    double baseline=.23+(power?1:-1)*.11*(expected-.5);
                    job.Residual+=(power?1:-1)*(goals-baseline*units);
                }
                else if(d.Role==3)
                {
                    var g=m.Squad.Where(s=>s.Side==side && s.Goalie && s.IceSeconds>0);
                    int allowed=g.Sum(s=>s.Against),shots=g.Sum(s=>s.Saves+s.Against);
                    job.Shots+=shots;
                    job.Goals+=allowed;
                    job.Units+=shots/30.0;
                    double fraction=(Nhl82.Is(d.Club)?.111:.093)-.023*(expected-.5);
                    job.Residual+=fraction*shots-allowed;
                }
                else
                {
                    job.Units++;
                    if(d.Role==4)
                    {
                        double close=Math.Abs(m.Score[side]-m.Score[other])<=1?result:0;
                        job.Residual+=.5*close+.11*Measurements.Bound(m.Penalties[other]-m.Penalties[side],-4,4);
                    }
                    else job.Residual+=result;
                }
            }
        }

        // Specialty first, then a secondary skill. Indices correspond to tactics,
        // preparation, communication, instruction, motivation and adaptation.
        static readonly int[][] BenchAxes9={
            new[]{0,5,2},new[]{1,0,3},new[]{0,1,2},new[]{3,1,5},new[]{4,2,5}
        };

        static double BenchSignal9(ProSpell9 job)
        {
            double scale=job.Role==3?2.2:job.Role==1 || job.Role==2?7:8;
            return Measurements.Bound(scale*job.Residual/(job.Units+18),-3,3);
        }

        static string BenchLine9(ProSpell9 job)
        {
            string detail=job.Role==1 || job.Role==2 ? job.Goals+" гол. за "+job.Seconds/60+" мин":
                job.Role==3 ? job.Goals+" проп. / "+job.Shots+" брос.":
                job.Role==4 ? "дисциплина и равные концовки":
                job.Wins+" побед при ожидании "+job.Expected.ToString("F1");
            return Hockey.Clubs[job.Club]+" · "+StaffCandidate.Roles[job.Role]+" · "+job.Games+" игр · "+detail;
        }

        void EvaluateProBench9()
        {
            foreach(var p in PeopleMarket.Where(x=>x.Role>=0 && x.Role<5))
            {
                var r=StaffRecords.Find(x=>x.Name==p.Name);
                if(r==null || r.LastYear==SeasonYear || r.Games==0)continue;
                var bench=GetBench9(p);
                var jobs=bench.Jobs.Where(j=>bench.Year==SeasonYear && j.Games>0).ToArray();
                int count=jobs.Sum(j=>j.Games),old=Grade(p),change=0,rep=0;
                r.Idle=0;
                r.LastYear=SeasonYear;
                // Older saves have a count but no role evidence. Preserve service
                // without attributing unobserved results to a replacement coach.
                if(r.Games>=12)r.Years++;
                r.LastReview=jobs.Length==0?"До обновления · "+r.Games+" игр без детализации":
                    string.Join(" / ",jobs.Select(BenchLine9));
                if(count>=12 && jobs.Sum(x=>x.Units)>=6)
                {
                    double weighted=0;
                    foreach(var j in jobs)
                    {
                        if(j.Units<=0)continue;
                        double fraction=(double)j.Games/count;
                        double practice=Math.Min(1,j.Games/40.0)*Math.Min(1,j.Units/20);
                        double signal=BenchSignal9(j);
                        int[] axes=BenchAxes9[j.Role];
                        int gain=(int)Math.Round((signal+.78*practice)*Math.Sqrt(fraction));
                        TrainBench9(p,axes[0],gain);
                        TrainBench9(p,axes[1],(int)Math.Round(.65*gain));
                        TrainBench9(p,axes[2],(int)Math.Round(.7*practice));
                        weighted+=fraction*(signal+practice*(r.Years<=3?.86:.40));
                    }
                    change=(int)Math.Round(weighted);
                    if(change>0 && p.CoachCap9>0)change=Math.Min(change,Math.Max(0,p.CoachCap9-old));
                    // Visibility reacts to wins and public results. A specialist
                    // can gain public standing during an individually poor season.
                    rep=(int)Math.Round(6*(jobs.Sum(j=>j.Wins)-.5*count)/(count+12)+.35*weighted);
                    bench.Reputation=BenchBound9(bench.Reputation+rep);
                    r.Delta=Math.Min(30,Math.Max(-18,r.Delta+change));
                }
                else if(count>0)r.LastReview+=" · мало практики для оценки";
                r.LastReview+=" · репутация "+bench.Reputation;
                r.LastChange=Grade(p)-old;
                r.Games=0;
                var current=StaffDeals.FirstOrDefault(x=>x.Name==p.Name && x.Until>Day);
                if(current==null)continue;
                SetStaffValue(current.Role,current.Club,Grade(p));
                if(Managed(current.Club))
                    MailTo(current.Club,"Правление","Итоги работы штаба",p.Name+" · "+Evaluation(p)+". Рейтинг "+Grade(p)+".",Day);
            }
        }
    }
}
