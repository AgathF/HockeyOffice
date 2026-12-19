using System;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal static class NhlStats82Checks
    {
        static void Check(bool ok,string reason)
        {
            if(!ok)throw new InvalidOperationException("G8.3 · "+reason);
        }

        // Two synthetic scores on the same day. No additional day simulation or network.
        [STAThread] static void Main()
        {
            var c=Career.New(0,8219,true);
            Check(c.HasNhl82,"Nhl82.dat is required");
            var youth=c.JuniorCalendar41(2026,1).OrderBy(g=>g.Day).First();
            c.Day=youth.Day;
            c.YouthDay41();
            var school=c.JuniorGames41.First(g=>g.Home==1 || g.Away==1);
            var key=Projection.Year(c,2026).Divisions[2].Calendar.Single(g=>g.Day==c.Day && g.Home==school.Home && g.Away==school.Away).Key;
            var sheet=Projection.Replay(c,key);
            Check(sheet.Squad.Length>=30 && !sheet.Game.Replay && sheet.Squad.All(p=>{
                var line=c.JuniorStats41.Single(x=>x.Id==p.Id);
                return line.Goals==p.Goals && line.Assists==p.Assists && line.Minutes*60==p.Ice &&
                    (!p.Goalie || p.Saves==line.Shots-line.Against && p.Against==line.Against);
            }),"MHL box score and totals");
            using(var report=new CoopReplay(sheet))report.CreateControl();
            var f=c.NhlSchedule82(2026).First();
            c.Day=f.Day;
            void Fixture82(int home,int away,int goals)
            {
                var game=new PeriodGame{Home=home,Away=away,Stage=1,Day=c.Day,Period=3,Score=new[]{goals,0},MatchPoints=new[]{2,0}};
                for(int s=0;s<2;s++)
                {
                    var members=c.Players.Where(p=>p.Team==(s==0?home:away) && !p.InSystem);
                    var skater=members.First(p=>p.Position=="Защитник");
                    var goalie=members.First(p=>p.Position=="Вратарь");
                    game.Squad.Add(new MatchPlayer{Side=s,Name=skater.Name,Id=skater.Id,Played=true,Defender=true,Shots=30,
                        Goals=s==0?goals:0,IceSeconds=1100});
                    game.Squad.Add(new MatchPlayer{Side=s,Name=goalie.Name,Id=goalie.Id,Played=true,Goalie=true,
                        Saves=s==0?30:30-goals,Against=s==0?0:goals,IceSeconds=3600});
                }
                c.Games.Add(game);
            }
            Fixture82(0,1,1);
            Fixture82(f.Home,f.Away,3);
            var json=Wire.Json();
            var serialized=json.Serialize(Projection.Year(c,2026));
            var stats=json.Deserialize<SeasonData>(serialized);
            int bytes=Encoding.UTF8.GetByteCount(serialized);
            Check(bytes<Wire.Limit && !serialized.Contains("NhlModel82") && !serialized.Contains("NhlPrior") &&
                !serialized.Contains("Ceiling") && !serialized.Contains("Profile31") && !serialized.Contains("NhlPay"),"public fields");
            Check(stats.Divisions.Select(d=>d.League).SequenceEqual(new[]{"КХЛ","ВХЛ","МХЛ","НХЛ"}),"league tabs");
            var khl=stats.Divisions[0];
            var nhl=stats.Divisions[3];
            Check(nhl.Table.Length==32 && nhl.Table.Sum(t=>t.Played)==2 && nhl.Table.Sum(t=>t.Goals)==3,"NHL scores");
            Check(khl.Table.Sum(t=>t.Played)==2 && khl.Table.Sum(t=>t.Goals)==1,"KHL scores");
            Check(nhl.Calendar.Count(g=>g.Home==f.Home && g.Away==f.Away && g.Day==f.Day)==1 &&
                nhl.Players.Sum(x=>x.Goals)==3 && khl.Players.Sum(x=>x.Goals)==1 &&
                nhl.Players.Where(x=>x.Keeper).Sum(x=>x.Against)==3 && nhl.Players.Count(x=>x.Defender)==2,"player and team totals");
            Check(nhl.Groups.Count(x=>x.Seed=="Уайлд-кард")==4 && nhl.Groups.Count(x=>x.Seed=="Топ-3")==12,"playoff positions");
            Check(stats.Divisions[2].Youth.Length>0 && stats.Divisions[2].Calendar.Any(),"MHL data");
            var pool=c.PublicPool24().Select(p=>new PlayerRow{Team=p.Team,Id=p.Id,Position=p.Position,Name=p.Name}).ToArray();
            using(var view=CoopDesk.SeasonWindow24(stats,0,pool,gameKey=>{},(p,kind)=>{}))
            {
                view.CreateControl();
                var picker=(ComboBox)view.Controls.Find("League82",true).Single();
                foreach(int i in new[]{3,1,2,0,3})picker.SelectedIndex=i;
                var pages=view.Controls.OfType<TabControl>().Single();
                Check(pages.TabPages[0].Controls.OfType<ListView>().Single().Items.Count==32,"switch tables");
                Check(pages.TabPages[3].Controls.OfType<ListView>().Single().Items.Count==2,"switch leaders");
            }
            var series=new CupSeries{Home=f.Home,Away=f.Away,Stage=5,FirstDay=c.Day};
            series.Winners.AddRange(Enumerable.Repeat(f.Home,4));
            var book=new SeasonBook{Year=2026};
            book.Series.Add(series);c.NhlCups82.Add(book);
            c.CloseNhlStats82();c.CloseNhlStats82();
            Check(c.Seasons5.Count(s=>s.League==History5.N)==1 && c.Closed5(2026)==null &&
                c.Closed5(2026,History5.N).Prizes.Any(p=>p.Code=="ross" && p.Team==f.Home),"once-only awards");
            Check(Projection.Year(c,2026).Divisions[3].Bracket.Single().Winner==f.Home,"playoff bracket");
            Console.WriteLine("OK G8.3 · 4 leagues, 2 synthetic games, MHL sheet "+sheet.Squad.Length+" rows, 4 tabs, private fields, once-only awards; snapshot "+bytes+" bytes.");
        }
    }
}
