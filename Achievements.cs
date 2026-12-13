using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

namespace HockeyOffice
{
    public sealed class TrophyBook
    {
        public string Key=Guid.NewGuid().ToString("N");
        public List<int> Earned=new List<int>();
        public List<string> Seeds=new List<string>(),Added=new List<string>();
        public int Since=-1,Won,Full,Season,LastGame=-1,Transfers;
        public bool Razin,Rich,Faithful;
        public List<int> HomeWinDays=new List<int>();
        public int ExtraWins;
    }
    public partial class Career
    {
        public TrophyBook Badges=new TrophyBook();
        internal static readonly string[][] Awards=LeagueData.ReadRows("Honours.csv");
        [System.Xml.Serialization.XmlIgnore] public Action<int> NotifyAward;
        internal void Unlock(int id){
            if(Badges.Earned.Contains(id)){if(NotifyAward!=null && (id==1||id==26))NotifyAward(id);return;}
            Badges.Earned.Add(id);
            Log("Достижение • "+Awards[id-1][1]);
            if(NotifyAward!=null)NotifyAward(id);
        }
        internal void ResetAwards(){
            Badges=new TrophyBook{Key=Badges.Key,Since=Day,LastGame=Day,Season=SeasonYear,Razin=HeadName(Club).Contains("Разин"),Rich=Accounts[Club].Debt==0&&Money(Club)>=500*Million,Faithful=Accounts[Club].Loyalty>=85};
            TrackDevelopment();
        }
        internal void TrackDevelopment(){
            var team=Players.Where(p=>p.Team==Club).ToArray();
            Badges.Seeds.RemoveAll(id=>!team.Any(p=>p.Id==id));
            foreach(var p in team){
                if(p.Overall<=76 && !Badges.Seeds.Contains(p.Id))Badges.Seeds.Add(p.Id);
                if(p.Overall>=90 && Badges.Seeds.Contains(p.Id))Unlock(31);
            }
        }
        internal void TrackOffice(){
            if(Badges.Since<0){Badges.Since=Day;Badges.Season=SeasonYear;TrackDevelopment();}
            if(Badges.Season!=SeasonYear){Badges.Season=SeasonYear;Badges.Won=Badges.Full=0;Badges.Added.Clear();}
            bool razin=Club==0 && HeadName(Club).Contains("Разин");
            if(razin&&!Badges.Razin)Unlock(30);Badges.Razin=razin;
            bool rich=Accounts[Club].Debt==0&&Money(Club)>=500*Million,faithful=Accounts[Club].Loyalty>=85;
            if(rich&&!Badges.Rich)Unlock(40);Badges.Rich=rich;
            if(faithful&&!Badges.Faithful)Unlock(45);Badges.Faithful=faithful;
        }
        internal void Acquisition(Player p,int mode){
            ArenaAudio.Effect("sign");TrackOffice();Unlock(mode);Badges.Transfers++;
            if(p.Overall>=88)Unlock(37);
            if(!Badges.Added.Contains(p.Id))Badges.Added.Add(p.Id);
            if(Badges.Added.Count>=3)Unlock(38);
            TrackDevelopment();
        }
        internal void PlayedForAwards(PeriodGame m){
            if(m.Stage<=0 || m.Period!=3 || m.Forfeit || (m.Home!=Club&&m.Visitors!=Club)||m.Day<=Badges.LastGame)return;
            Badges.LastGame=m.Day;MemeGame(m);
            int side=m.Home==Club?0:1,us=m.Score[side],them=m.Score[1-side];
            bool win=us>them;
            var squad=m.Squad.Where(s=>s.Side==side).ToArray();
            Badges.Won=win?Badges.Won+1:0;
            if(win){
                Unlock(1);Unlock(side==0?2:3);
                if(them==0)Unlock(4);if(us-them>=5)Unlock(5);
                if(m.OvertimeSeconds>0&&!m.Shootout)Unlock(7);if(m.Shootout)Unlock(8);
                if(m.Penalties[side]==0)Unlock(14);
                if(Badges.Won>=5)Unlock(15);if(Badges.Won>=10)Unlock(16);
                if(Derby(m.Home,m.Visitors))Unlock(17);
            }
            if(us>=7)Unlock(6);
            if(squad.Any(s=>s.Goals>=3))Unlock(9);
            if(squad.Any(s=>s.Assists>=4))Unlock(10);
            if(squad.Any(s=>s.Goalie&&s.Saves>=40))Unlock(11);
            if(m.ShortGoals[side]>0)Unlock(12);if(m.PowerGoals[side]>=3)Unlock(13);
            if(side==0){
                var gate=Accounts[Club].Journal.LastOrDefault(x=>x.Day==m.Day&&x.Capacity>0);
                Badges.Full=gate!=null&&gate.Crowd==gate.Capacity?Badges.Full+1:0;
                if(Badges.Full>0)Unlock(39);if(Badges.Full>=3)Unlock(43);
            }
        }
        internal void MemeGame(PeriodGame m){
            int s=m.Home==Club?0:1,o=1-s,a=m.Score[s],b=m.Score[o];
            var players=m.Squad.Where(x=>x.Side==s).ToArray();
            if(a>b){
                if(a==7&&b==1)Unlock(66);
                if(a>=2&&!m.Shootout&&players.Any(x=>!x.Goalie&&x.Goals==a))Unlock(67);
                if(s==0){
                    Badges.HomeWinDays.RemoveAll(d=>d<m.Day-6);
                    Badges.HomeWinDays.Add(m.Day);
                    if(Badges.HomeWinDays.Count>=3)Unlock(69);
                }
                if(m.PeriodStart[s]<m.PeriodStart[o]&&m.OvertimeSeconds>0&&!m.Shootout)Unlock(70);
                if(s==1&&b==0&&players.Any(x=>x.Goalie&&x.Saves>=30))Unlock(72);
                if(players.Any(x=>x.Goals>=3&&x.Assists>=1))Unlock(51);
                if(s==1&&a==1&&b==0)Unlock(53);
                if(m.Stage>=2&&m.OvertimeSeconds>0&&Series.Any(x=>x.Stage==m.Stage&&x.Winners.Count==6&&(x.Home==Club||x.Away==Club)))Unlock(54);
                if(players.Sum(x=>x.Shots)<=20&&m.Squad.Where(x=>x.Side==o).Sum(x=>x.Shots)>=35)Unlock(55);
                if(m.PeriodStart[s]==0&&m.PeriodStart[o]==3)Unlock(56);
                if(s==1&&(Club==0&&m.Home==20||Club==20&&m.Home==0))Unlock(60);
                if(m.ShortGoals[s]>0&&m.PowerGoals[s]==0)Unlock(62);
            }
            if(players.Any(x=>x.Goals==3&&x.Shots==3))Unlock(68);
            Badges.ExtraWins=a>b&&(m.Shootout||m.OvertimeSeconds>0)?Badges.ExtraWins+1:0;
            if(Badges.ExtraWins>=3)Unlock(71);
            if(a>=5&&b>=5)Unlock(52);
            if(players.Any(x=>x.Goals>=4))Unlock(57);
            if(b==0&&players.Any(x=>x.Goalie&&x.Saves>=35))Unlock(58);
            if(m.BoxVisits.Any(x=>x.Side==s&&m.Serving(s,x.Start).Length>=2))Unlock(59);
            if(m.Shootout&&a+b==1)Unlock(61);
            if(s==0&&Derby(m.Home,m.Visitors)&&Accounts[Club].Journal.Any(x=>x.Day==m.Day&&x.Capacity>0&&x.Crowd==x.Capacity))Unlock(63);
        }
        internal void CheckSeasonAwards(){
            var dates=Schedule(SeasonYear);
            if(Day==dates.Last().Day){
                var table=Standings();
                if(table.First(x=>x.Club==Club).Points>=100)Unlock(18);
                if(table.First(x=>Fixture.West.Contains(x.Club)==Fixture.West.Contains(Club)).Club==Club)Unlock(19);
                if(table[0].Club==Club)Unlock(20);
                if(Series.Any(x=>x.Home==Club||x.Away==Club))Unlock(21);
                if(PerfectRegular())Unlock(28);
            }
            foreach(var series in Series.Where(s=>s.Champion()==Club && s.FirstDay+2*(s.Winners.Count-1)==Day)){
                if(series.Winners.Count==4)Unlock(22);
                if(series.Winners.Count==7)Unlock(23);
                if(series.Winners.Take(3).All(t=>t!=Club))Unlock(24);
                if(series.Stage==4)Unlock(25);
                if(series.Stage==5){
                    Unlock(26);
                    if(SeasonMatches(SeasonYear).Count(x=>x.Stage>=2&&!x.Forfeit&&(x.Home==Club||x.Visitors==Club))>=24)Unlock(64);
                    var sets=Series.Where(s=>s.Home==Club||s.Away==Club).ToArray();
                    if(sets.Length==4&&sets.All(s=>s.Champion()==Club&&s.Winners.Count==4)&&
                        SeasonMatches(SeasonYear).Count(m=>m.Stage>=2&&!m.Forfeit&&(m.Home==Club||m.Visitors==Club))==16){
                        Unlock(27);if(PerfectRegular())Unlock(29);
                    }
                }
            }
            if(Day==August(SeasonYear+1)-1 && Badges.Since<=August(SeasonYear)){
                Reconcile(Club);
                if(Series.Any(x=>x.Stage==5&&x.Champion()==Club)&&Accounts[Club].Debt==0&&Money(Club)>=300*Million)Unlock(65);
                if(Accounts[Club].Journal.Where(x=>x.Day>=August(SeasonYear)).Sum(x=>x.Net-x.DebtFlow)>0)Unlock(44);
            }
        }
        bool PerfectRegular(){
            var games=SeasonMatches(SeasonYear).Where(m=>m.Stage==1&&(m.Home==Club||m.Visitors==Club)).ToArray();
            return games.Length==68 && games.All(m=>!m.Forfeit&&m.Period==3&&m.Score[m.Home==Club?0:1]>m.Score[m.Home==Club?1:0]);
        }
    }

    // Only the interactive office writes profile data. Simulation and test matches cannot affect it.
    internal sealed class MedalProfile
    {
        readonly string file;
        readonly HashSet<string> rows=new HashSet<string>();
        internal MedalProfile(string path){
            file=path;
            if(File.Exists(path))foreach(var line in File.ReadAllLines(path))rows.Add(line);
        }
        internal void Add(Career c,int id){
            if(!rows.Add(c.Badges.Key+"|"+c.Club+"|"+id))return;
            Save();
        }
        internal void Reset(){rows.Clear();Save();}
        void Save(){
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            string temp=file+".tmp";File.WriteAllLines(temp,rows);
            if(File.Exists(file))File.Replace(temp,file,null);else File.Move(temp,file);
        }
        internal bool Has(int id){
            var log=rows.Select(line=>line.Split('|')).Where(x=>x.Length==3).ToArray();
            var wins=log.Where(x=>x[2]=="1").ToArray();
            if(id==46)return wins.Select(x=>x[0]).Distinct().Count()>=2;
            if(id==47)return wins.Select(x=>x[1]).Distinct().Count()>=3;
            if(id==48)return wins.Any(x=>x[1]=="0")&&wins.Any(x=>new[]{"10","17","20"}.Contains(x[1]));
            if(id==49)return log.Where(x=>x[2]=="26").Select(x=>x[1]).Distinct().Count()>=2;
            if(id==50)return log.Select(x=>x[2]).Distinct().Count()>=35;
            return log.Any(x=>x[2]==id.ToString());
        }
    }
}
