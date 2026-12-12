using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    public partial class MatchPlayer
    {
        public string Id,Name;
        public int Jersey;
        public int Side, ShotSkill, PassSkill, Discipline, Goals, Assists, Shots, Minutes, Against, Saves;
        public bool Goalie, Played, Defender, WinningShootout;
        public int Contact=45,Roughness=30,Support=55;
        public int Order,PowerSkill,KillSkill,IceSeconds,PowerSeconds,KillSeconds;
        public double AttackSkill,DefenceSkill;
        public double Release,PuckControl,Skating,Strength,Positioning,LaneReading;
        public static string Clock(int seconds){return string.Format("{0}:{1:00}",seconds/60,seconds%60);}
        public double KeeperRating;
    }
    public partial class PeriodGame
    {
        public int Away=-1;
        public int Stage;
        public bool Forfeit;
        public double TiedPace=1;
        public double[] ShotConversion={1,1};
        public int Visitors {get{return Away<0?Hockey.DefaultOpponent(Home):Away;}}
        public int TeamAt(int side){return side==0?Home:Visitors;}
        public bool MedicalReview;
        public int Day,Seed,Home,Period,PenaltyEnd,BenchVersion;
        public double[] SpecialFactor=new[]{1.0,1.0};
        public int[] PowerSeconds=new int[2];
        public string InBox;
        public double[] Rates=new double[2];
        public int[] Score=new int[2], PowerGoals=new int[2], ShortGoals=new int[2], Penalties=new int[2];
        public List<MatchPlayer> Squad=new List<MatchPlayer>();
        public List<string> Events=new List<string>();
        public static MatchPlayer Pick(Random random,MatchPlayer[] group,Func<MatchPlayer,int> weight)
        {
            int total=group.Sum(weight);
            if(total<=0)return null;
            int ticket=random.Next(total);
            foreach(var p in group){ticket-=weight(p);if(ticket<0)return p;}
            return null;
        }
        void Event(int second,string description)
        {
            Events.Add(string.Format("{0:00}:{1:00}   {2}",second/60,second%60,description));
        }
        string Club(int side){return Hockey.Clubs[TeamAt(side)];}
        public bool NextPeriod(){return Step(1200);}
        internal bool Step(int seconds,bool watchOvertime=false)
        {
            if(Period>=3 || seconds<5)return false;
            watchOvertime=watchOvertime && LiveModel;
            var random=new Random(unchecked(Seed+104729*Period));
            var skaters=new[]{Squad.Where(p=>p.Side==0&&!p.Goalie).ToArray(),Squad.Where(p=>p.Side==1&&!p.Goalie).ToArray()};
            var keepers=new[]{Squad.Where(p=>p.Side==0&&p.Goalie).ToArray(),Squad.Where(p=>p.Side==1&&p.Goalie).ToArray()};
            var current=keepers.Select(g=>g.Last(p=>p.Played)).ToArray();
            if(PlayingOvertime){
                Period=3;DecideResult(skaters,current,watchOvertime?seconds:int.MaxValue);return true;
            }
            var bench=BenchVersion==0?null:new[]{new ShiftRotation(skaters[0],LiveModel?BenchProfile[0]:Home,Systems[0],BenchSkill[0],Flexibility[0]),new ShiftRotation(skaters[1],LiveModel?BenchProfile[1]:Visitors,Systems[1],BenchSkill[1],Flexibility[1])};
            var active=new MatchPlayer[2][];
            int start=Period*1200;
            int from=LiveModel?Elapsed:start;
            int end=LiveModel?Math.Min(start+1200,from+5*(seconds/5)):start+1200;
            if(from==start){PeriodStart=(int[])Score.Clone();Events.Add("Период "+(Period+1));if(LiveModel)Possession(-1);}
            for(int t=from;t<end;t+=5){
                if(LiveModel)random=Interval(t);
                if(t>=PenaltyEnd)InBox=null;
                PenaltyVisit[][] serving=null;
                if(UnitMovement){
                    serving=new[]{Serving(0,t),Serving(1,t)};
                    if(random.NextDouble()<.022){
                        int side=random.Next(2);
                        var list=serving[side];
                        if(list.Length<2 && list.Length<skaters[side].Length-1){
                            var ice=bench[side].OnIce(t,Score[side]-Score[1-side],Math.Sign(serving[1-side].Length-list.Length),
                                Occupant(list,0),Occupant(list,1),list.Length,Systems[side]!=2);
                            int opp=1-side;var held=serving[opp];
                            var rivals=bench[opp].OnIce(t,Score[opp]-Score[side],Math.Sign(list.Length-held.Length),
                                Occupant(held,0),Occupant(held,1),held.Length,Systems[opp]!=2);
                            CheckContact(t,random,ice,side,rivals);serving[side]=Serving(side,t);
                        }
                    }
                }
                else if(InBox==null && random.NextDouble()<.011){
                    int side=random.Next(2);
                    var onIce=bench==null?skaters[side]:bench[side].OnIce(t,Score[side]-Score[1-side],0,null);
                    var penalized=Pick(random,onIce,p=>Math.Max(10,110-p.Discipline));
                    InBox=penalized.Id;PenaltyEnd=t+120;BoxVisits.Add(new PenaltyVisit{Player=penalized.Id,Side=side,Start=t,Released=t+120});Penalties[side]++;penalized.Minutes+=2;
                    if(LiveModel)Possession(-1);
                    Event(t,Club(side)+" · удаление на 2 минуты · "+penalized.Name);
                }
                int boxSide=InBox==null?-1:skaters[0].Any(p=>p.Id==InBox)?0:1;
                if(serving!=null)boxSide=serving[0].Length==serving[1].Length?-1:serving[0].Length>serving[1].Length?0:1;
                if(bench!=null){
                    for(int side=0;side<2;side++){
                        int strength=boxSide<0?0:boxSide==side?-1:1;
                        active[side]=serving==null?bench[side].OnIce(t,Score[side]-Score[1-side],strength,InBox):
                            bench[side].OnIce(t,Score[side]-Score[1-side],strength,Occupant(serving[side],0),Occupant(serving[side],1),serving[side].Length,Systems[side]!=2);
                        if(strength>0)PowerSeconds[side]+=5;
                        if(Spatial && t>=3300 && BenchSkill[side]>0)ExtraAttacker(side,t,strength,active,skaters[side],current[side]);
                        if(!EmptyNet[side]){
                            current[side].IceSeconds+=5;
                            if(strength>0)current[side].PowerSeconds+=5;
                            if(strength<0)current[side].KillSeconds+=5;
                        }
                        foreach(var p in active[side]){
                            p.Played=true;p.IceSeconds+=5;
                            if(strength>0)p.PowerSeconds+=5;
                            if(strength<0)p.KillSeconds+=5;
                        }
                    }
                }
                int attacking=-1;
                if(LiveModel){
                    if(Spatial)Arrange(active,current,t,random,boxSide);
                    attacking=Spatial?SpatialPossession(random,active,boxSide):MovePuck(random,active,boxSide);
                    UpdateUnits(active,current);
                    if(active[0].Length==5&&active[1].Length==5)
                        foreach(var group in active)foreach(var p in group)p.EvenSeconds+=5;
                }
                for(int side=0;side<2;side++){
                    if(LiveModel && attacking!=side)continue;
                    int opp=1-side;
                    bool pk=bench==null?InBox!=null && skaters[side].Any(p=>p.Id==InBox):boxSide==side;
                    bool pp=bench==null?InBox!=null && !pk:boxSide==opp;
                    double manpower=pp?1.65:pk?.40:1;
                    if(serving!=null && Math.Abs(serving[0].Length-serving[1].Length)==2)manpower*=pp?1.35:.75;
                    if(EmptyNet[side])manpower*=1.86;
                    if(EmptyNet[opp])manpower*=2.56;
                    if(t>=3000 && Score[0]==Score[1])manpower*=TiedPace;
                    if(bench!=null){
                        if(pp)manpower*=SpecialFactor[side];
                        manpower*=Math.Exp((bench[side].Attack-bench[side].AverageAttack
                            -.65*(bench[opp].Defence-bench[opp].AverageDefence))/60);
                    }
                    if(random.NextDouble()>=(LiveModel?.117:.040)*manpower*(Spatial?ShotOpportunity(side):1)*(DetailedActions?VolumeFactor(side):1))continue;
                    var eligible=bench==null?skaters[side].Where(p=>p.Id!=InBox).ToArray():active[side];
                    var shooter=LiveModel?eligible.FirstOrDefault(p=>p.Id==Carrier):Pick(random,eligible,p=>p.ShotSkill);
                    if(shooter==null)continue;
                    shooter.Shots++;
                    var keeper=current[opp];
                    double ratingChange=keepers[opp][0].KeeperRating-keeper.KeeperRating;
                    // Official schedules include sustained fatigue and defensive breakdowns missing from rested exhibitions.
                    double conversion=(Stage>0?.865:1)*ShotConversion[side]*Rates[side]/28.8*Math.Exp(.35*ratingChange/40);
                    if(bench!=null)conversion/=Career.ExpectedSpecialFactor(SpecialFactor[side]);
                    string location;
                    bool goal=ResolveShot(random,Spatial?t+5:t,side,shooter,keeper,conversion,out location,active[opp]);
                    if(Spatial && TrackLocations && active[0].Length==5 && active[1].Length==5)TrackEven(active,ShotLog.Last());
                    if(!goal){if(EmptyNet[opp]){shooter.Shots--;Drop(Forward(side,57),PuckY);continue;}keeper.Saves++;if(Spatial)AfterSpatialShot(random,side,false,keeper,t+5);else if(LiveModel)Possession(random.Next(2)==0?-1:opp);continue;}
                    Score[side]++;shooter.Goals++;if(EmptyNet[opp])EmptyNetGoals[side]++;else keeper.Against++;
                    string helpers="";
                    var passers=eligible.Where(p=>p!=shooter).ToArray();
                    if(LiveModel){helpers=CreditPasses(Spatial?skaters[side]:eligible,shooter);if(Spatial)AfterSpatialShot(random,side,true,keeper,t+5);else Possession(-1);}
                    else if(passers.Length>0 && random.NextDouble()<.84){
                        var first=Pick(random,passers,p=>p.PassSkill);first.Assists++;helpers=first.Name;
                        passers=passers.Where(p=>p!=first).ToArray();
                        if(passers.Length>0 && random.NextDouble()<.71){
                            var second=Pick(random,passers,p=>p.PassSkill);second.Assists++;helpers+=", "+second.Name;
                        }
                    }
                    if(pp){PowerGoals[side]++;ReleasePenalty(t+5,opp);}
                    if(pk)ShortGoals[side]++;
                    Event(Spatial?t+5:t,Score[0]+":"+Score[1]+"   "+Club(side)+" · "+shooter.Name+
                        (helpers==""?"":" ("+helpers+")")+location+(EmptyNet[opp]?" · в пустые ворота":EmptyNet[side]?" · с шестым полевым":pp?" · большинство":pk?" · меньшинство":" · равные составы"));
                    if(!EmptyNet[opp] && keeper==keepers[opp][0] && keepers[opp].Length>1 && ReplaceStarter(keeper,keepers[opp][1],t+5,Score[side]-Score[opp])){
                        current[opp]=keepers[opp][1];current[opp].Played=true;
                        if(Spatial)MoveSkater(current[opp],keeper.X,keeper.Y,t);
                        if(LiveModel){var sheet=opp==0?HomeIce:AwayIce;sheet[sheet.Length-1]=current[opp].Name+" (вр.)";
                            var ids=opp==0?HomeIceIds:AwayIceIds;ids[ids.Length-1]=current[opp].Id;}
                        Event(t+5,Club(opp)+" · замена вратаря · "+keeper.Name+" → "+current[opp].Name+" · пропущено "+keeper.Against+" после "+(keeper.Saves+keeper.Against)+" бросков");
                    }
                }
                RecordPositions(active,current);
                for(int s=0;s<2;s++)if(EmptyNet[s] && (t==3595 || Score[s]>=Score[1-s] || Score[1-s]-Score[s]>2 || Owner<0 && Forward(s,PuckX)<35)){
                    RestoreKeeper(s,t+5,current[s]);
                    active[s]=active[s].Take(5).ToArray();
                    UpdateUnits(active,current);
                }
            }
            if(LiveModel)Elapsed=end;
            if(end<start+1200)return true;
            Period++;
            Events.Add(string.Format("За период {0}:{1}   ·   после {2} мин {3}:{4}",Score[0]-PeriodStart[0],Score[1]-PeriodStart[1],Period*20,Score[0],Score[1]));
            if(Period<3 && LiveModel)for(int side=0;side<2;side++)Regroup(side,end);
            if(Period==3)DecideResult(skaters,current,watchOvertime?0:int.MaxValue);
            return true;
        }
    }
    public partial class Career
    {
        public bool HideTacticalBoard;
        [System.Xml.Serialization.XmlIgnore] public List<PeriodGame> Games=new List<PeriodGame>();
        [System.Xml.Serialization.XmlArray("Games")] public PeriodGame[] FriendlyGames{
            get{return Games.Where(m=>m.Stage==0).ToArray();}
            set{if(value!=null)Games.AddRange(value);}
        }
        public PeriodGame CreateMatch(int home,int[] styles,Player[] goalies,bool homeIce,int seed)
        {return CreateMatch(home,Hockey.DefaultOpponent(home),styles,goalies,homeIce,seed);}
        public bool CanPlay(int home,int away){return home!=away && EligibleOfficial(home) && EligibleOfficial(away);}
        public PeriodGame CreateMatch(int home,int away,int[] styles,Player[] goalies,bool homeIce,int seed)
        {
            if(!CanPlay(home,away))throw new InvalidOperationException("Для матча нужны разные команды, здоровый вратарь и два полевых у каждой.");
            var sides=new SideProfile[2];
            var match=new PeriodGame{Day=Day,Home=home,Away=away,MedicalReview=true,Seed=seed,BenchVersion=1,LiveModel=true};
            match.RouteModel=true;
            match.TravelLoad=new double[2];
            for(int i=0;i<2;i++){
                int team=match.TeamAt(i),style=styles[i];
                var selected=SelectSquad(team,style,goalies[i]);
                sides[i]=LineupProfile(team,style,home,selected);match.Systems[i]=style;match.BenchProfile[i]=HeadProfile(team);match.BenchSkill[i]=Judgement(team,style);match.Flexibility[i]=HeadFlex(team);
                var keepers=selected.Keepers;var skaters=selected.Skaters.ToArray();
                match.TravelLoad[i]=skaters.Select(p=>Math.Abs(p.GapAt(home))).DefaultIfEmpty(0).Average();
                if(keepers.Length==0 || skaters.Length<2)throw new InvalidOperationException("Для матча клубу нужны вратарь и как минимум два полевых игрока.");
                match.SpecialFactor[i]=Math.Exp((Staff[team].PowerPlay-Staff[match.TeamAt(1-i)].PenaltyKill)/100.0);
                int forward=0,defender=0;
                foreach(var p in skaters.Concat(keepers)){
                    p.PrepareDevelopment();
                    bool goalie=p.Position=="Вратарь";
                    double fit=p.ActionFit(home);
                    var body=p.Body;
                    match.Squad.Add(new MatchPlayer{Id=p.Id,Name=p.Name,Jersey=p.Jersey,Side=i,Goalie=goalie,Played=p==keepers[0],
                        Defender=p.Position=="Защитник",Order=p.Position=="Защитник"?defender++:forward++,
                        FaceoffRating=p.FaceoffRating,Release=fit*p.Attributes[1],PuckControl=fit*p.Attributes[3],Skating=fit*(p.Attributes[0]+body.Skating),
                        Strength=fit*(p.Attributes[5]+body.Strength),Positioning=fit*(p.Attributes[4]+body.Coverage),
                        ReachBonus=body.Reach,AccelerationBonus=body.Acceleration,
                        LaneReading=goalie?0:fit*(SeasonReview.LaneReading(p)+.35*(p.HockeySense-p.Attributes[4])),
                        AttackSkill=fit*(.55*p.Attributes[1]+.45*p.Attributes[2]),DefenceSkill=fit*(.75*p.Attributes[4]+.25*(p.Attributes[5]+body.Strength)),
                        PowerSkill=SpecialSkill(p,team,true),KillSkill=SpecialSkill(p,team,false),
                        ShotSkill=Math.Max(1,(int)Math.Round(fit*p.Attributes[1]))*(p.Position=="Защитник"?2:5),PassSkill=1+(int)Math.Round(fit*p.Attributes[2]),
                        Support=p.Teamwork,Contact=p.Contact,Roughness=p.Roughness,Discipline=p.Discipline,FoulRisk=p.FoulRisk,Temper=p.FightTendency,Wear=p.Fatigue,KeeperRating=goalie?PreparedKeeper(p,team,style,home):0});
                }
            }
            match.ReadPressure=true;match.PressureMovement=true;match.UnitMovement=true;match.DetailedActions=true;match.Spatial=true;match.TrackLocations=true;match.UseShotMatchups=true;
            // Calibrated against regulation draws with the spatial units and overlapping minors.
            match.TiedPace=Calibration.TiedPace*.65;
            match.Rates=new[]{Calibration.Goals(sides[0],sides[1],homeIce?1:0),Calibration.Goals(sides[1],sides[0],homeIce?-1:0)};
            SnapshotRelationships(match);
            match.BalanceShotOpportunities();
            return match;
        }
        public bool PlayPeriod(PeriodGame match){return PlaySlice(match,1200);}
        public bool PlaySlice(PeriodGame match,int seconds,bool watchOvertime=false)
        {
            if(match.Stage!=0||PendingFixtures)return false;
            var existing=Games.FirstOrDefault(g=>g.Day==match.Day && (g.Stage==0 || g.Home==match.Home || g.Visitors==match.Home || g.Home==match.Visitors || g.Visitors==match.Visitors));
            if(existing!=null && existing!=match)return false;
            if(existing==null){
                if(match.Day!=Day || MatchDays.Contains(Day) && !Games.Any(g=>g.Day==Day))return false;
                if(seconds<5)return false;
                Arrive(match);Games.Add(match);
            }
            if(!match.Step(seconds,watchOvertime))return false;
            if(match.Period==3){
                FinishPlayedMatch(match);
            }
            return true;
        }
        void FinishPlayedMatch(PeriodGame match){
                if((match.Home==Club||match.Visitors==Club) && !MatchDays.Contains(match.Day))MatchDays.Add(match.Day);
                foreach(var skater in match.Squad.Where(p=>p.Played)){
                    var player=Players.FirstOrDefault(p=>p.Id==skater.Id);
                    int team=match.TeamAt(skater.Side);
                    if(player!=null && player.Team==team && !player.AppearanceDays.Contains(match.Day))player.AppearanceDays.Add(match.Day);
                }
                RecordBench(match);
                if(match.BenchVersion>0){MatchMood(match);ReviewDressingRoom(match);MatchLoad(match);}
                if(match.MedicalReview)ReviewInjuries(match);
                AfterFight(match);
                Log((match.Stage==0?"Контрольный матч":match.Stage==1?"КХЛ":"Кубок Гагарина")+" · "+Hockey.Clubs[match.Home]+" "+match.Score[0]+":"+match.Score[1]+" "+Hockey.Clubs[match.Visitors]);
        }
    }
}
