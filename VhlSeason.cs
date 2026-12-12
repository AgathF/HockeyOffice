using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    public sealed class VhlStat {
        [XmlAttribute] public string Id,Name,Position;
        [XmlAttribute] public int Year,Team,Games,Minutes,Goals,Assists,Shots,Against,Stage;
        public string SaveRate {get{return Shots==0?"—":(100-100.0*Against/Shots).ToString("F1")+"%";}}
    }
    public sealed class VhlGame {
        [XmlAttribute] public int Day,Year,Home,Away,A,B,Stage;
        [XmlAttribute] public bool Extra;
        public int Winner {get{return A>B?Home:Away;}}
    }
    public sealed class VhlLine {
        public int Id,Games,Points,For,Against,Wins;
    }
    public partial class Career
    {
        public List<VhlGame> VhlGames=new List<VhlGame>();
        public List<VhlStat> VhlStats=new List<VhlStat>();
        public int VhlStartDay;
        internal VhlLine[] VhlTable(int year){
            var rows=Affiliate.All.ToDictionary(x=>x.Id,x=>new VhlLine{Id=x.Id});
            foreach(var m in VhlGames.Where(g=>g.Year==year&&g.Stage==0)){
                var h=rows[m.Home];var a=rows[m.Away];h.Games++;a.Games++;
                h.For+=m.A;h.Against+=m.B;a.For+=m.B;a.Against+=m.A;
                var w=rows[m.Winner];w.Wins++;w.Points+=2;
                if(m.Extra)rows[m.Winner==m.Home?m.Away:m.Home].Points++;
            }
            return rows.Values.OrderByDescending(r=>r.Points).ThenByDescending(r=>r.Wins)
                .ThenByDescending(r=>r.For-r.Against).ThenByDescending(r=>r.For).ToArray();
        }
        // Double round robin. Day 0 is 1 August. Generated dates never replay days before a legacy save.
        internal static int RoundDay(int index){return 33+(index*195)/57;}
        void FarmEvening(){
            int day=Day-August(SeasonYear);
            foreach(var p in Farm){
                if(p.RehabDays>0)p.RehabDays--;
                p.Fatigue=Math.Max(0,p.Fatigue-9);
                p.ConditionBody(false,p.ReturnDay>Day,p.WaiverUntil>0?0:2);
                if(p.WaiverUntil==0&&p.ReturnDay<=Day)p.Rhythm+=(48-p.Rhythm)*.04;
            }
            if(day<33||day>302)return;
            if(day<=228){
                int round=Enumerable.Range(0,58).FirstOrDefault(i=>RoundDay(i)==day);
                if(RoundDay(round)!=day)return;
                for(int i=0;i<15;i++){
                    int left=i==0?29:(round+i)%29,right=(round+29-i)%29;
                    bool reverse=((round%29+i)%2==0)^(round>=29);
                    FarmGame(Affiliate.All[reverse?right:left].Id,Affiliate.All[reverse?left:right].Id,0);
                }
            }else if(day>=232&&(day-232)%2==0&&VhlStartDay<=August(SeasonYear)+33){
                int stage=1+(day-232)/16,leg=(day-232)%16/2;
                if(stage>4||leg==7)return;
                var prev=VhlGames.Where(m=>m.Year==SeasonYear&&m.Stage==stage-1).ToArray();
                var seeds=VhlTable(SeasonYear).Take(16).Select(r=>r.Id)
                    .Where(t=>stage==1||prev.Count(m=>m.Winner==t)==4).ToArray();
                for(int i=0;i<seeds.Length/2;i++){
                    int a=seeds[i],b=seeds[seeds.Length-1-i];
                    var games=VhlGames.Where(m=>m.Year==SeasonYear&&m.Stage==stage&&(m.Home==a||m.Away==a)).ToArray();
                    if(games.Count(m=>m.Winner==a)>=4||games.Count(m=>m.Winner==b)>=4)continue;
                    bool away=leg==2||leg==3||leg==5;
                    FarmGame(away?b:a,away?a:b,stage);
                }
            }
        }
        static int GoalsVhl(Random random,double lambda){
            int k=0;double prob=Math.Exp(-lambda);
            double x=random.NextDouble();while(x>prob&&k<12){x-=prob;k++;prob*=lambda/k;}return k;
        }
        void FarmGame(int a,int b,int stage){
            var rnd=new Random(unchecked(BargainingSeed+Day*13007+a*173+b));
            int[] clubs={a,b};
            var rosters=new Player[2][];
            var power=new double[2];
            for(int i=0;i<2;i++){
                int id=clubs[i];
                var pool=Farm.Where(p=>p.AffiliateId==id&&p.ReturnDay<=Day&&p.WaiverUntil==0&&p.AssignedDay<Day&&p.LastFarmGame!=Day).ToArray();
                rosters[i]=FarmRoles.SelectMany(pos=>pool.Where(p=>p.Position==pos)
                    .OrderByDescending(p=>p.Overall*p.Efficiency()+rnd.NextDouble()*(pos=="Вратарь"?14:7))
                    .Take(pos=="Вратарь"?1:RoleSlots(pos))).ToArray();
                // Untracked shifts use an anonymous league-average unit with a persistent club tendency.
                power[i]=69+(Health.Risk("vhl-"+id)-50)*.066+
                    rosters[i].Sum(p=>(p.Overall-69)*(p.Position=="Вратарь"?.14:.05));
            }
            double edge=Math.Max(-.32,Math.Min(.32,.048*(power[0]-power[1])));
            int[] goals={GoalsVhl(rnd,2.65*Math.Exp(edge)),GoalsVhl(rnd,2.4*Math.Exp(-edge))};
            bool extra=goals[0]==goals[1];if(extra)goals[rnd.Next(2)]++;
            VhlGames.Add(new VhlGame{Day=Day,Year=SeasonYear,Home=a,Away=b,A=goals[0],B=goals[1],Extra=extra,Stage=stage});
            for(int i=0;i<2;i++){
                var skaters=new List<VhlStat>();
                foreach(var p in rosters[i]){
                    var stat=VhlStats.LastOrDefault(s=>s.Id==p.Id&&s.Year==SeasonYear&&s.Team==clubs[i]&&s.Stage==Math.Min(stage,1));
                    if(stat==null){
                        stat=new VhlStat{Id=p.Id,Name=p.Name,Position=p.Position,Team=clubs[i],Year=SeasonYear,Stage=Math.Min(stage,1)};
                        VhlStats.Add(stat);
                    }
                    bool g=p.Position=="Вратарь";
                    int minutes=g?60:Math.Max(7,Math.Min(24,(p.Position=="Защитник"?17:14)+(p.Overall-68)/2+rnd.Next(-3,4)));
                    stat.Games++;stat.Minutes+=minutes;
                    if(g){stat.Against+=goals[1-i];stat.Shots+=Math.Max(goals[1-i],rnd.Next(22,39));}
                    else skaters.Add(stat);
                    p.LastFarmGame=Day;p.Rhythm=Math.Min(94,p.Rhythm+6);p.Fatigue=Math.Min(100,p.Fatigue+minutes*(g?.38:1.04)*p.Body.Load);
                    FarmGrowth(p,minutes,g);
                }
                for(int goal=0;goal<goals[i];goal++){
                    // One scorer and at most two distinct helpers; the other slots belong to untracked skaters.
                    var picks=Enumerable.Range(0,18).OrderBy(_=>rnd.Next()).Take(3).ToArray();
                    if(picks[0]<skaters.Count)skaters[picks[0]].Goals++;
                    for(int h=1;h<=2;h++)if(picks[h]<skaters.Count&&rnd.NextDouble()<(h==1?.88:.52))skaters[picks[h]].Assists++;
                }
            }
        }
        internal void FarmGrowth(Player p,int minutes,bool goalie){
            if(minutes<=0||p.AgeIn(SeasonYear)>26||p.Overall>=p.Ceiling)return;
            double fit=CoachDevelopment(p.Team,p);
            double challenge=Measurements.Bound(1-(p.Overall-72)*.052,.32,1.08);
            p.MinutesCredit+=minutes*(goalie?.42:1)*challenge*Measurements.Bound(.96+(fit-74)*.021,.52,1.5);
            if(p.MinutesCredit<105)return;
            p.MinutesCredit-=105;
            int first=p.TrainingFocus>=0&&Day%3==0?p.TrainingFocus:Health.Risk(p.Id+Day)%6;
            for(int i=0;i<6;i++){
                int k=(first+i)%6;
                if(p.Attributes[k]>=Math.Min(99,p.Ceiling+3)||!p.CanTrainSkill(SeasonYear,k))continue;
                p.Attributes[k]++;p.Overall=People.Rating(p.Position,p.Attributes);break;
            }
        }
        void FarmYear(){
            var used=VhlStats.Where(s=>s.Year==SeasonYear-1).ToLookup(x=>x.Id);
            foreach(var p in Farm.ToArray()){
                p.LastSeasonGames=used[p.Id].Sum(s=>s.Games);
                if(p.JuniorRights&&p.AgeIn(SeasonYear)>26){
                    Farm.Remove(p);
                    if(p.Id.StartsWith("vhl")&&p.Overall>=72){
                        p.JuniorRights=false;p.AffiliateId=0;p.Team=-1;p.Years=0;p.ClubEntryDay=-1;
                        Players.Add(p);Log(p.Name+" · вышел на рынок из ВХЛ.");
                    }else{
                        p.AffiliateId=0;p.Team=-1;Players.Add(p);
                        if(p.AgeIn(SeasonYear)>=35)RetirePro(p);
                        else p.Retired=true;
                    }
                    continue;
                }
                p.Attributes=NextSkills(p,SeasonYear,p.Attributes);p.Overall=People.Rating(p.Position,p.Attributes);
                if(!p.JuniorRights&&p.Signed&&p.ContractStartSeason<SeasonYear&&--p.Years<=0){
                    if(p.Team!=Club&&p.Overall>=73)p.Years=1;
                    else{
                        int former=p.Team;Farm.Remove(p);Players.Add(p);p.Signed=false;p.Team=-1;p.AffiliateId=0;p.ClubEntryDay=-1;
                        p.AppearanceDays.Clear();p.Role=null;p.ReviewFrom=-1;ContinueGenerated(p,former);
                    }
                }
                if(p.Team>=0&&!p.JuniorRights&&p.AgeIn(SeasonYear)>=39){Farm.Remove(p);Players.Add(p);RetirePro(p);}
            }
            foreach(var t in Hockey.Teams)AddClass(t);
        }
    }
}
