using System;
using System.Linq;

namespace HockeyOffice
{
    public partial class PeriodGame
    {
        public int[] Regulation, MatchPoints;
        public int OvertimeSeconds;
        public bool Shootout;
        public string DecidingShooter;
        public string Outcome()
        {
            if(Forfeit)return "Технический результат";
            if(Regulation==null)return "Архивный матч";
            return Shootout?"Победа по буллитам":OvertimeSeconds>0?"Победа в овертайме":"Победа в основное время";
        }
        internal bool PlayingOvertime {get{return Period==2 && Regulation!=null && Elapsed==3600 && MatchPoints==null;}}
        void DecideResult(MatchPlayer[][] skaters,MatchPlayer[] keepers,int seconds)
        {
            bool starting=Regulation==null;
            if(starting)Regulation=(int[])Score.Clone();
            if(Score[0]==Score[1]){
                bool playoffs=Stage>=2;
                if(starting){Events.Add(playoffs?"Овертайм плей-офф · по 20 минут до первой шайбы":"Овертайм · до первой шайбы, максимум 5 минут");
                Possession(-1);}
                int from=3600+OvertimeSeconds;
                for(int t=from;(playoffs||t<3900) && Score[0]==Score[1];t+=5){
                    if(t-from>=seconds){Period=2;return;}
                    if(playoffs && t>3600 && (t-3600)%1200==0)Events.Add("Овертайм "+(1+(t-3600)/1200)+" · до первой шайбы");
                    var rng=Interval(t);OvertimeSeconds+=5;
                    if(t>=PenaltyEnd)InBox=null;
                    int box=InBox==null?-1:skaters[0].Any(p=>p.Id==InBox)?0:1;
                    PenaltyVisit[][] serving=null;
                    if(UnitMovement){
                        serving=new[]{Serving(0,t),Serving(1,t)};
                        if(rng.NextDouble()<.014){
                            int side=rng.Next(2);
                            var held=serving[side];
                            if(held.Length<2 && held.Length<skaters[side].Length-1){
                                var eligible=skaters[side].Where(p=>!p.Dismissed&&p.FightUntil<=t&&!held.Any(v=>v.Player==p.Id)).ToArray();
                                if(t>3600 && HomeIceIds!=null && AwayIceIds!=null){
                                    var previous=side==0?HomeIceIds:AwayIceIds;
                                    var onIce=eligible.Where(p=>previous.Contains(p.Id)).ToArray();
                                    if(onIce.Length>0)eligible=onIce;
                                }
                                var rivalIds=side==0?AwayIceIds:HomeIceIds;
                                var rivals=skaters[1-side].Where(p=>!p.Dismissed&&p.FightUntil<=t&& !serving[1-side].Any(v=>v.Player==p.Id)
                                    && rivalIds!=null && rivalIds.Contains(p.Id)).ToArray();
                                if(t>3600)CheckContact(t,rng,eligible,side,rivals);serving[side]=Serving(side,t);
                            }
                        }
                        box=serving[0].Length==serving[1].Length?-1:serving[0].Length>serving[1].Length?0:1;
                    }
                    var units=new MatchPlayer[2][];
                    for(int side=0;side<2;side++){
                        var available=skaters[side].Where(p=>!p.Dismissed&&p.FightUntil<=t&&(serving==null?p.Id!=InBox:!serving[side].Any(v=>v.Player==p.Id))).ToArray();
                        int shift=(t-3600)/40;
                        int count=playoffs?(box==side?4:5):(box==1-side?4:3);
                        var forwards=available.Where(p=>!p.Defender).ToArray();
                        var defenders=available.Where(p=>p.Defender).ToArray();
                        if(serving!=null)count=playoffs?5-serving[side].Length:3+Math.Max(0,serving[1-side].Length-serving[side].Length);
                        int backs=playoffs && !(UnitMovement && box==1-side && Systems[side]!=2)?2:1;
                        var chosen=Rotate(forwards,shift*(count-backs)).Take(count-backs).Concat(Rotate(defenders,shift).Take(backs));
                        units[side]=chosen.Concat(available).Distinct().Take(count).ToArray();
                        foreach(var p in units[side].Concat(new[]{keepers[side]})){
                            p.Played=true;p.IceSeconds+=5;
                            if(box==side)p.KillSeconds+=5;
                            if(box==1-side)p.PowerSeconds+=5;
                        }
                        if(box==1-side)PowerSeconds[side]+=5;
                    }
                    HomeIceIds=units[0].Concat(new[]{keepers[0]}).Select(p=>p.Id).ToArray();
                    AwayIceIds=units[1].Concat(new[]{keepers[1]}).Select(p=>p.Id).ToArray();
                    HomeIce=units[0].Select(p=>p.Name).Concat(new[]{keepers[0].Name+" (вр.)"}).ToArray();
                    AwayIce=units[1].Select(p=>p.Name).Concat(new[]{keepers[1].Name+" (вр.)"}).ToArray();
                    if(Spatial)Arrange(units,keepers,t,rng,box);
                    int sideOnPuck=Spatial?SpatialPossession(rng,units,box):MovePuck(rng,units,box);
                    if(sideOnPuck<0||rng.NextDouble()>=.15*(box==1-sideOnPuck?1.5:1)*(Spatial?ShotOpportunity(sideOnPuck):1)){RecordPositions(units,keepers);continue;}
                    var shooter=units[sideOnPuck].FirstOrDefault(p=>p.Id==Carrier);
                    if(shooter==null){RecordPositions(units,keepers);continue;}
                    shooter.Shots++;
                    var goalie=keepers[1-sideOnPuck];
                    string location;
                    if(ResolveShot(rng,t+5,sideOnPuck,shooter,goalie,Math.Min(.60,Rates[sideOnPuck]/20),out location,units[1-sideOnPuck])){
                        shooter.Goals++;goalie.Against++;Score[sideOnPuck]++;
                        var helpers=CreditPasses(Spatial?skaters[sideOnPuck]:units[sideOnPuck],shooter);
                        if(box==1-sideOnPuck){PowerGoals[sideOnPuck]++;ReleasePenalty(t+5,1-sideOnPuck);}
                        if(box==sideOnPuck)ShortGoals[sideOnPuck]++;
                        Event(t+5,Club(sideOnPuck)+" · решающая шайба · "+shooter.Name+(helpers.Length>0?" ("+helpers+")":"")+location);
                        if(Spatial)AfterSpatialShot(rng,sideOnPuck,true,goalie,t+5);
                    }else{goalie.Saves++;if(Spatial)AfterSpatialShot(rng,sideOnPuck,false,goalie,t+5);else Possession(-1);}
                    RecordPositions(units,keepers);
                }
                if(Score[0]==Score[1])ResolveShootout(skaters,keepers);
            }
            int winner=Score[0]>Score[1]?0:1;
            MatchPoints=new int[2];MatchPoints[winner]=2;MatchPoints[1-winner]=OvertimeSeconds>0?1:0;
            Events.Add(Outcome()+" · "+Club(winner)+" · итог "+Score[0]+":"+Score[1]+
                (Stage>=2?". Матч плей-офф.":". Очки по правилам регулярного чемпионата "+MatchPoints[0]+":"+MatchPoints[1]+(Stage==0?" (контрольный матч).":".")));
        }
        static MatchPlayer[] Rotate(MatchPlayer[] players,int offset)
        {
            if(players.Length==0)return players;
            int start=offset%players.Length;
            return players.Skip(start).Concat(players.Take(start)).ToArray();
        }
        void ResolveShootout(MatchPlayer[][] skaters,MatchPlayer[] goalies)
        {
            Shootout=true;Events.Add("Буллиты · по три попытки, затем до разницы после пары");
            var rng=Interval(3900);
            int first=rng.Next(2);
            var scorers=new[]{new System.Collections.Generic.List<MatchPlayer>(),new System.Collections.Generic.List<MatchPlayer>()};
            int[] goals={0,0},attempts={0,0};
            var order=skaters.Select((group,side)=>group.Where(p=>!p.Dismissed&&p.FightUntil<=3900).Where(p=>UnitMovement?!Serving(side,3900).Any(v=>v.Player==p.Id):p.Id!=InBox||PenaltyEnd<=3900)
                .OrderByDescending(p=>p.AttackSkill).ThenBy(p=>p.Id).ToArray()).ToArray();
            for(int round=0;;round++){
                for(int turn=0;turn<2;turn++){
                    int side=(first+turn+(round>=3?1:0))%2;
                    var p=order[side][round<3?round%order[side].Length:0];attempts[side]++;
                    double chance=Math.Max(.12,Math.Min(.65,.32+(p.AttackSkill-goalies[1-side].KeeperRating)*.008));
                    bool goal=rng.NextDouble()<chance;
                    if(goal){goals[side]++;scorers[side].Add(p);}
                    Events.Add("Б"+(round+1)+" · "+Club(side)+" · "+p.Name+" — "+(goal?"гол":"мимо или сейв")+" ("+goals[0]+":"+goals[1]+")");
                    if(round<3 && (goals[0]>goals[1]+3-attempts[1]||goals[1]>goals[0]+3-attempts[0]))break;
                }
                if(round>=2?goals[0]!=goals[1]:goals[0]>goals[1]+3-attempts[1]||goals[1]>goals[0]+3-attempts[0])break;
            }
            int winner=goals[0]>goals[1]?0:1;
            var deciding=scorers[winner][goals[1-winner]];
            deciding.WinningShootout=true;DecidingShooter=deciding.Id;Score[winner]++;Events.Add("Решающий буллит · "+deciding.Name);
        }
    }
}
