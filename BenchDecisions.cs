using System;
using System.Linq;

namespace HockeyOffice
{
    public partial class MatchPlayer
    {
        public double EvenFor,EvenAgainst;
        public int EvenGoalsAgainst,EvenSeconds;
    }
    public partial class PeriodGame
    {
        static readonly System.Collections.Generic.Dictionary<string,double> Benchmarks=LeagueData.ReadRows("HockeyBenchmarks.csv").ToDictionary(r=>r[0],r=>LeagueData.Number(r[3]));
        public int[] BenchSkill=new int[2],Flexibility=new int[2],ExtraSeconds=new int[2],PullAt=new int[2],Regrouped=new int[2];
        public bool[] EmptyNet=new bool[2];
        public int[] EmptyNetGoals=new int[2];
        internal bool ReplaceStarter(MatchPlayer starter,MatchPlayer backup,int t,int deficit){
            if(starter.Against<3 || deficit<2 || t>=3060 || backup.Played)return false;
            var faced=ShotLog.Where(s=>s.Keeper==starter.Id).ToArray();
            double expected=faced.Length>0?faced.Sum(s=>s.Chance):.091*(starter.Against+starter.Saves);
            int burst=faced.Count(s=>s.Goal&&s.Second>=t-360);
            int side=starter.Side;
            double poor=starter.Against-expected;
            double urgency=KeeperUrgency(side,poor,starter.Against,burst,backup.KeeperRating-starter.KeeperRating,deficit,t);
            // Do not change at 3-1 on three ordinary goals late in a close game.
            if(starter.Against==3 && (t>1550 || poor<1.85))return false;
            return urgency>1.29+.003*(Health.Risk(starter.Id)-50);
        }
        void Regroup(int side,int time){
            if(Regrouped[side]>0 || Score[side]>=Score[1-side] || BenchSkill[side]==0)return;
            var lines=Squad.Where(p=>p.Side==side&&!p.Defender&&!p.Goalie&&!p.Dismissed&&p.EvenSeconds>=120)
                .GroupBy(p=>p.Order/3).Where(x=>x.Count()==3)
                .Select(g=>new{Number=g.Key,Players=g.ToArray(),Result=g.Average(p=>p.EvenFor-p.EvenAgainst-.18*p.EvenGoalsAgainst)})
                .OrderBy(x=>x.Result).ToArray();
            if(lines.Length<2)return;
            var weak=lines.FirstOrDefault(x=>x.Number<2);
            if(weak==null)return;
            var strong=lines.LastOrDefault(x=>x.Number>weak.Number);
            if(strong==null)return;
            double patience=(time==1200?.97:.66)-.003*(Flexibility[side]-75)-.004*(Mastery(side)-75)
                +(Systems[side]==2?-.08:Systems[side]==3?.08:0)+.004*ErrorAtBench(side,time/1200+1);
            if(weak.Result>-.29 || strong.Result-weak.Result<patience || time==1200&&Score[1-side]-Score[side]<2)return;
            // Keep the pivot of each trio in place. Swap one wing, leaving specialist units intact.
            Func<MatchPlayer,double> impact=p=>.28*p.Shots+.52*p.Assists+.55*p.Goals+.026*TacticalChoice(side,p)-.08*p.Minutes;
            var a=weak.Players.Where(p=>p.Order%3!=1).OrderBy(impact).First();
            var b=strong.Players.Where(p=>p.Order%3!=1).OrderByDescending(impact).First();
            int order=a.Order;a.Order=b.Order;b.Order=order;Regrouped[side]=time;
            Event(time,Club(side)+" · перестановка в тройках "+(weak.Number+1)+" и "+(strong.Number+1)+" · "+a.Name+" ↔ "+b.Name+" · уступаем по качеству моментов");
        }
        void ExtraAttacker(int side,int time,int strength,MatchPlayer[][] active,MatchPlayer[] pool,MatchPlayer goalie){
            int deficit=Score[1-side]-Score[side];
            bool pulled=EmptyNet[side];
            // Allow time to establish possession before the observed median departure.
            int threshold=PullWindow(side,deficit);
            bool available=deficit>=1 && deficit<=2 && strength>=0 && active[side].Length==5 && time>=3600-threshold;
            double zone=Forward(side,PuckX);
            bool safe=Owner==side && zone>=(Systems[side]==2?18:Systems[side]==3?26:22)
                || Owner<0 && zone>=39 && Mastery(side)<82;
            if(available && (pulled || safe || time>=3570 && Owner!=1-side && zone>0)){
                var extra=pool.Where(p=>!p.Dismissed&&p.FightUntil<=time&&!active[side].Contains(p))
                    .OrderByDescending(p=>pulled && time%45!=0 && p.Id==ExtraId[side])
                    .ThenByDescending(p=>TacticalChoice(side,p)).FirstOrDefault();
                if(extra!=null){
                    active[side]=active[side].Concat(new[]{extra}).ToArray();
                    ExtraId[side]=extra.Id;EmptyNet[side]=true;ExtraSeconds[side]+=5;
                    if(!pulled){
                        if(PullAt[side]==0)PullAt[side]=time;
                        Event(time,Club(side)+" · "+goalie.Name+" на скамейке, шестой полевой · "+extra.Name+" · "+Hockey.Styles[Systems[side]]+" · "+Score[0]+":"+Score[1]);
                    }
                    return;
                }
            }
            if(pulled)RestoreKeeper(side,time,goalie);
        }
        void RestoreKeeper(int side,int time,MatchPlayer keeper){
            EmptyNet[side]=false;ExtraId[side]=null;
            Event(time,Club(side)+" · "+keeper.Name+" возвращается в ворота");
        }
        void UpdateUnits(MatchPlayer[][] active,MatchPlayer[] current){
            for(int i=0;i<2;i++){
                var ice=EmptyNet[i]?active[i]:active[i].Concat(new[]{current[i]}).ToArray();
                var ids=ice.Select(p=>p.Id).ToArray();
                var names=ice.Select(p=>p.Name+(p.Goalie?" (вр.)":"")).ToArray();
                if(i==0){HomeIceIds=ids;HomeIce=names;}else{AwayIceIds=ids;AwayIce=names;}
            }
        }
        void TrackEven(MatchPlayer[][] active,LocatedShot shot){
            foreach(var p in active[shot.Side])p.EvenFor+=shot.Chance;
            foreach(var p in active[1-shot.Side]){
                p.EvenAgainst+=shot.Chance;
                if(shot.Goal)p.EvenGoalsAgainst++;
            }
        }
    }
}
