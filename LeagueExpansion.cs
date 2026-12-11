using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;

namespace HockeyOffice
{
    internal static class LeagueExpansion
    {
        static readonly string[][] Players=ReadRows();
        static string[][] ReadRows()
        {
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("LeaguePlayers.csv"))
            using(var reader=stream==null?File.OpenText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"LeaguePlayers.csv")):new StreamReader(stream)){
                return reader.ReadToEnd().Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries)
                    .Skip(1).Select(row=>row.Split(';')).ToArray();
            }
        }
        internal static int OriginalNumber(string id,int club)
        {
            var row=Players.FirstOrDefault(r=>r[0]==id && r[1]==club.ToString());
            return row==null?0:int.Parse(row[4]);
        }
        static Player NewPlayer(string[] row)
        {
            int club=int.Parse(row[1]),salary=int.Parse(row[5]);
            string id=row[0];
            var random=new Random(int.Parse(id.Substring(3)));
            int level=72+(int)Math.Round(Math.Min(90,salary)*.15);
            var attributes=Enumerable.Range(0,6).Select(i=>level+random.Next(-5,6)).ToArray();
            int overall=People.Rating(row[3],attributes);
            return new Player{Id=id,Name=row[2],Team=club,Position=row[3],Attributes=attributes,Overall=overall,
                Ceiling=Math.Min(99,overall+random.Next(3,9)),Wage=salary,Leadership=50,Discipline=50,Teamwork=50,
                FightTendency=50,ClubEntryDay=0,Source="Июльский список клуба. Навыки, потенциал и оклад заданы для игры."};
        }
        public static void Prepare(Career c)
        {
            if(c.ExpandedLeague)return;
            Array.Resize(ref c.OtherPayroll,Hockey.Clubs.Length);
            Array.Resize(ref c.Cash,Hockey.Clubs.Length);
            c.Cash[2]=250;c.Cash[3]=300;
            Array.Resize(ref c.Staff,Hockey.Clubs.Length);
            c.Staff[2]=new ClubStaff{PowerPlay=80,PenaltyKill=88,Goalkeeping=85,Psychology=80};
            c.Staff[3]=new ClubStaff{PowerPlay=86,PenaltyKill=81,Goalkeeping=83,Psychology=78};
            foreach(var r in Players){
                int startingClub=int.Parse(r[1]);
                var p=c.Players.Find(x=>x.Id==r[0]);
                if(p==null && startingClub>=2){p=NewPlayer(r);c.Players.Add(p);}
                if(p!=null && p.Team==startingClub)p.Jersey=int.Parse(r[4]);
            }
            foreach(var p in c.Players){
                p.InjuryRisk=Health.Risk(p.Id);
                if(p.Team>=0 && p.Jersey==0)c.AssignJersey(p,p.Team);
            }
            c.ExpandedLeague=true;
        }
    }
    public partial class Career
    {
        public bool ExpandedLeague;
        internal void RepairNumbers()
        {
            foreach(var p in Players.Where(x=>x.Team>=0&&x.Jersey==0)){
                p.Jersey=LeagueExpansion.OriginalNumber(p.Id,p.Team);AssignJersey(p,p.Team);
            }
            foreach(var g in Games)
                foreach(var sk in g.Squad.Where(s=>s.Jersey==0)){
                    int team=g.TeamAt(sk.Side);
                    sk.Jersey=LeagueExpansion.OriginalNumber(sk.Id,team);
                    if(sk.Jersey==0){
                        var p=Players.Find(x=>x.Id==sk.Id&&x.Team==team);
                        if(p!=null)sk.Jersey=p.Jersey;
                    }
                }
        }
        internal string ChangeNumber(Player p,int number)
        {
            if(p==null||p.Team!=Club||number<1||number>99)return "Выберите игрока своего клуба и номер от 1 до 99.";
            if(Players.Any(x=>x!=p&&x.Team==Club&&x.Jersey==number))return "Этот номер занят другим игроком клуба.";
            p.Jersey=number;return "Номер изменён.";
        }
        internal void AssignJersey(Player p,int club)
        {
            var used=new HashSet<int>(Players.Where(q=>q!=p && q.Team==club).Select(q=>q.Jersey));
            if(p.Jersey<1 || used.Contains(p.Jersey))
                p.Jersey=Enumerable.Range(1,99).FirstOrDefault(n=>!used.Contains(n));
        }
        internal void MovePlayer(Player p,int club)
        {
            if(p.LocationClub<0)p.LocationClub=p.Team;
            AssignJersey(p,club);p.Team=club;
        }
    }
}