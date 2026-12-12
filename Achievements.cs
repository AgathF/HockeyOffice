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
        public bool Razin;
        public List<int> HomeWinDays=new List<int>();
        public List<int> DealTypes=new List<int>();
        public List<string> BonusSignings=new List<string>();
    }
    public partial class Career
    {
        public TrophyBook Badges=new TrophyBook();
        internal static readonly string[][] Awards=LeagueData.ReadRows("Honours.csv");
        [System.Xml.Serialization.XmlIgnore] public Action<int> NotifyAward,NewAward;
        internal void Unlock(int id){
            if(Badges.Earned.Contains(id)){if(NotifyAward!=null)NotifyAward(id);return;}
            Badges.Earned.Add(id);
            Log("Достижение • "+Awards[id-1][1]);
            if(NewAward!=null)NewAward(id);
            if(NotifyAward!=null)NotifyAward(id);
        }
        internal void ResetAwards(){
            Badges=new TrophyBook{Key=Badges.Key,Since=Day,LastGame=Day,Season=SeasonYear,Razin=Club==0&&HeadName(Club)=="Андрей Разин"};
            TrackDevelopment();
        }
        internal void TrackDevelopment(){
            var team=Players.Where(p=>p.Team==Club).ToArray();
            Badges.BonusSignings.RemoveAll(id=>!team.Any(p=>p.Id==id));
            Badges.Seeds.RemoveAll(id=>!team.Any(p=>p.Id==id));
            foreach(var p in team){
                if(p.Overall<=76 && !Badges.Seeds.Contains(p.Id))Badges.Seeds.Add(p.Id);
                if(p.Overall>=90 && Badges.Seeds.Contains(p.Id))Unlock(31);
            }
        }
        internal void TrackOffice(){
            if(Badges.Since<0){Badges.Since=Day;Badges.Season=SeasonYear;TrackDevelopment();}
            if(Badges.Season!=SeasonYear){
                Badges.Season=SeasonYear;Badges.Won=Badges.Full=0;
                Badges.Added.Clear();Badges.DealTypes.Clear();Badges.HomeWinDays.Clear();Badges.BonusSignings.Clear();
            }
            bool razin=Club==0 && HeadName(Club)=="Андрей Разин";
            if(razin&&!Badges.Razin)Unlock(30);Badges.Razin=razin;
        }
        internal void Acquisition(Player p,int mode,int bonus=0){
            ArenaAudio.Effect("sign");TrackOffice();Unlock(mode);Badges.Transfers++;
            if(p.Overall>=88)Unlock(37);
            if(!Badges.Added.Contains(p.Id))Badges.Added.Add(p.Id);
            if(!Badges.DealTypes.Contains(mode))Badges.DealTypes.Add(mode);
            if(Badges.DealTypes.Count==3)Unlock(38);
            Badges.BonusSignings.Remove(p.Id);
            if(bonus>0)Badges.BonusSignings.Add(p.Id);
            TrackDevelopment();
        }
        internal void PlayedForAwards(PeriodGame m){
            if(m.Stage<=0 || m.Period!=3 || m.Forfeit || m.Score[0]==m.Score[1] || (m.Home!=Club&&m.Visitors!=Club)||m.Day<=Badges.LastGame)return;
            TrackOffice();Badges.LastGame=m.Day;
            int side=m.Home==Club?0:1,us=m.Score[side],them=m.Score[1-side];
            bool win=us>them;
            // A shootout changes the final score, but is not a goal in open play.
            int goals=us-(win&&m.Shootout?1:0);
            int against=them-(!win&&m.Shootout?1:0);
            var scoring=m.ShotLog.Where(x=>x.Goal).ToArray();
            var squad=m.Squad.Where(s=>s.Side==side).ToArray();
            Badges.Won=win?Badges.Won+1:0;
            if(win){
                Unlock(1);
                if(side==0)Unlock(2);
                else if(scoring.Length>0&&scoring[0].Side!=side)Unlock(3);
                if(them==0)Unlock(4);if(us-them>=5)Unlock(5);
                if(m.OvertimeSeconds>0&&m.OvertimeSeconds<=60&&!m.Shootout)Unlock(7);
                if(m.Shootout)Unlock(8);
                if(m.Penalties[side]==0)Unlock(14);
                if(Badges.Won>=5)Unlock(15);if(Badges.Won>=10)Unlock(16);
                if(Derby(m.Home,m.Visitors))Unlock(17);
            }
            if(goals>=7)Unlock(6);
            if(squad.Any(s=>s.Goals>=3))Unlock(9);
            if(squad.Any(s=>s.Assists>=4))Unlock(10);
            if(win&&squad.Any(s=>s.Goalie&&s.Saves>=40))Unlock(11);
            if(m.ShortGoals[side]>0)Unlock(12);if(m.PowerGoals[side]>=3)Unlock(13);
            if(side==0){
                var gate=Accounts[Club].Journal.LastOrDefault(x=>x.Day==m.Day&&x.Capacity>0);
                Badges.Full=gate!=null&&gate.Crowd==gate.Capacity?Badges.Full+1:0;
                if(Badges.Full>0){Unlock(39);if(Derby(m.Home,m.Visitors))Unlock(63);}
                if(Badges.Full>=3)Unlock(43);
                if(Accounts[Club].Loyalty>=85)Unlock(45);
            }
            MemeGame(m,side,goals,against,win,squad,scoring);
        }
        void MemeGame(PeriodGame m,int s,int goals,int against,bool win,MatchPlayer[] players,LocatedShot[] scoring){
            int o=1-s;
            bool overtime=m.OvertimeSeconds>0&&!m.Shootout;
            if(goals>=5&&against>=5)Unlock(52);
            if(players.Any(x=>x.Goals>=4))Unlock(57);
            if(HeldThreeOnFive(m,s,scoring))Unlock(59);
            if(m.Shootout&&goals==0&&against==0)Unlock(61);
            if(players.Any(p=>!p.Goalie&&p.Goals==2&&p.Shots==2&&
                scoring.Count(x=>x.Side==s&&x.Shooter==p.Id&&!x.AfterPass)==2))Unlock(68);
            if(!win)return;

            if(players.Any(x=>x.Goals>=3&&x.Assists>=1))Unlock(51);
            if(s==1&&goals==1&&against==0&&!m.Shootout)Unlock(53);
            // The series is updated only after OfficialMatch returns.
            if(m.Stage>=2&&overtime&&Series.Any(x=>x.Stage==m.Stage&&x.Winners.Count==6&&x.NextDay()==m.Day&&
                (x.Home==m.Home&&x.Away==m.Visitors||x.Home==m.Visitors&&x.Away==m.Home)))Unlock(54);
            if(players.Sum(x=>x.Shots)<=20&&m.Squad.Where(x=>x.Side==o).Sum(x=>x.Shots)>=35)Unlock(55);
            if(m.PeriodStart[s]==0&&m.PeriodStart[o]==3)Unlock(56);
            if(!m.Shootout&&against==0&&players.Any(x=>x.Goalie&&x.Saves>=35))Unlock(58);
            if(s==1&&(Club==0&&m.Home==20||Club==20&&m.Home==0))Unlock(60);
            if(m.ShortGoals[s]>0&&m.PowerSeconds[s]>0&&m.PowerGoals[s]==0)Unlock(62);

            var seventh=scoring.Where(x=>x.Side==s).Skip(6).FirstOrDefault();
            if(seventh!=null&&seventh.Zone==0)Unlock(66);
            if(goals>=2&&!m.Shootout&&players.Any(x=>!x.Goalie&&x.Goals==goals))Unlock(67);
            if(s==0){
                Badges.HomeWinDays.RemoveAll(d=>d<m.Day-6);
                Badges.HomeWinDays.Add(m.Day);
                if(Accounts[Club].Journal.Any(e=>e.Investment>0&&e.Day>=Math.Max(Badges.Since,m.Day-7)
                    &&e.Day<m.Day&&Badges.HomeWinDays.Count(d=>d>e.Day)>=2))Unlock(69);
            }
            if(overtime){
                var equalizer=scoring.LastOrDefault(x=>x.Second<=3600);
                if(equalizer!=null&&equalizer.Side==s&&equalizer.Second>3540)Unlock(70);
                if(m.Stage>=2&&m.OvertimeSeconds>1200)Unlock(71);
            }
            if(s==1&&players.Any(p=>p.Goals>0&&Badges.BonusSignings.Contains(p.Id)))Unlock(72);
        }
        static bool HeldThreeOnFive(PeriodGame m,int side,LocatedShot[] scoring){
            var penalties=m.BoxVisits;
            if(penalties.Count(v=>v.Side==side)<2)return false;
            int end=3600+m.OvertimeSeconds;
            // Strength changes only at the start or end of a penalty. A goal at the
            // release timestamp belongs to the interval that has just ended.
            int held=0;
            var times=penalties.SelectMany(v=>new[]{v.Start,v.Released}).Where(t=>t<end)
                .Concat(new[]{end}).Distinct().OrderBy(t=>t).ToArray();
            for(int i=1;i<times.Length;i++){
                int start=times[i-1],stop=times[i];
                if(m.Serving(side,start).Select(v=>v.Player).Distinct().Count()!=2||m.Serving(1-side,start).Length!=0){
                    held=0;continue;
                }
                foreach(var goal in scoring.Where(x=>x.Side!=side&&x.Second>start&&x.Second<=stop)){
                    if(held+goal.Second-start>60)return true;
                    held=0;start=goal.Second;
                }
                held+=stop-start;
                if(held>=60)return true;
            }
            return false;
        }
        internal void CheckSeasonAwards(){
            if(Date.AddDays(1).Month!=Date.Month&&Accounts[Club].Debt==0&&Money(Club)>=500*Million)Unlock(40);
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
                    if(SeasonMatches(SeasonYear).Count(x=>x.Stage>=2&&x.Period==3&&!x.Forfeit&&(x.Home==Club||x.Visitors==Club))>=24)Unlock(64);
                    var sets=Series.Where(s=>s.Home==Club||s.Away==Club).ToArray();
                    if(sets.Length==4&&sets.All(s=>s.Champion()==Club&&s.Winners.Count==4)&&
                        SeasonMatches(SeasonYear).Count(m=>m.Stage>=2&&m.Period==3&&!m.Forfeit&&(m.Home==Club||m.Visitors==Club))==16){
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
        internal bool Contains(Career c,int id){return rows.Contains(c.Badges.Key+"|"+c.Club+"|"+id);}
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
            if(id==48)return wins.Any(p=>p[1]=="0"&&wins.Any(x=>x[0]!=p[0]&&new[]{"10","17","20"}.Contains(x[1])));
            if(id==49)return log.Where(x=>x[2]=="26").Select(x=>x[1]).Distinct().Count()>=2;
            if(id==50)return Enumerable.Range(1,Career.Awards.Length).Count(i=>(i<46||i>50)&&log.Any(x=>x[2]==i.ToString()))>=35;
            return log.Any(x=>x[2]==id.ToString());
        }
    }
}
