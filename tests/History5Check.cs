using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal static class CheckHistory5
    {
        static int count;
        internal static void Test(bool ok,string name)
        {
            if(!ok)throw new Exception("FAIL "+name);
            Console.WriteLine("OK "+(++count)+" "+name);
        }
        [STAThread] public static int Main(string[] args)
        {
            try
            {
                string dir=Directory.CreateDirectory(Path.GetFullPath(args[0])).FullName;
                Environment.SetEnvironmentVariable("HOCKEY_HOME",dir);
                Application.EnableVisualStyles();
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                if(args.Length>1)
                {
                    var legacy=Saves.Read(args[1]);
                    int n=legacy.Transactions41.Count;
                    Test(n>0 && legacy.HistoryStart5<0 && legacy.Seasons5.Count==0 && legacy.Transactions41.All(x=>x.Public5==null),"G4.1 old slot without invented snapshots");
                    var migrated=Reload(legacy,dir,"import");
                    Test(migrated.Transactions41.Count==n && History5.Moves(migrated).Count()==n+migrated.VhlMoves41.Count &&
                        migrated.Seasons5.Count==0 && migrated.HistoryStart5<0,"old journal retained after migration");
                }
                var c=Career.New(0,42191);
                string id=c.HistoryCases5();
                var before=Reload(c,dir,"before");
                Test(before.Closed5(2026)==null && before.Series.Last().Champion()<0,"before the deciding result");
                before.LastFixture5();
                var after=Reload(before,dir,"after");
                after.Close5();
                var copy=Reload(after,dir,"copy");
                copy.Verify5(id);
                using(var f=new Office(i=>Path.Combine(dir,"case-"+i+".xml")))
                {
                    f.Show();Application.DoEvents();f.ShowCase5(copy,dir,id);f.Close();
                }
                copy.Day=(new DateTime(2027,5,29)-Fixture.Start).Days;
                copy.Remind5();copy.Remind5();
                Test(copy.Inbox.Count(x=>x.Subject.StartsWith("Новые лимиты"))==1,"one reminder on 29 May");
                copy.RetirePro(copy.FindPro(id));
                copy.Day=Career.August(2027);
                copy.OpenNewSeason(false);
                var next=Reload(copy,dir,"next");
                Test(next.SeasonYear==2027 && next.FindPro(id).Retired && next.Closed5(2026).Prizes.Count==after.Closed5(2026).Prizes.Count,"retired player and laureates after rollover");
                Test(next.Stats5(2026).Totals.Single(x=>x.Id==id && x.Stage==1).Games==26 && next.Games.Count(x=>!x.SummaryOnly)==5,"closed compact year and five replays");
                Test(next.Stats5(2026).Totals.Single(x=>x.Id==id && x.Stage==1).PM!="—" && next.Seasons5.Count==1 &&
                    next.Closed5(2026).Clubs.Single(x=>x.Team==0).Owner==next.Badges.Key,"balance and manager snapshot restored");
                Test(next.Stats5(2027).Rows.Count==0 && History5.Moves(next,2026).Count()==copy.Transactions41.Count,"independent season selector");
                var probe=Career.New(1,111);
                probe.CheckOfficial5();
                var extra=Reload(probe,dir,"leagues");
                Test(extra.Stats5(2026).Rows.Count(x=>x.League!="КХЛ" && x.Goalie && x.GoalieGames==x.Games)==4 &&
                    extra.Stats5(2026).Rows.Where(x=>x.Goalie && x.League!="КХЛ").Sum(x=>x.Wins)==2,"VHL and MHL keeper decisions persist");
                Test(extra.MinorClub5("ВХЛ",96,2026).Games==1 && extra.MinorClub5("МХЛ",1,2026).Games==1,"minor club cards use actual standings");
                Test(extra.Seasons5.Count==1 && extra.Series.Last().Champion()==extra.Seasons5[0].Champion,"actual final closes once");
                var oldYears=Career.New(0,141);
                oldYears.SeasonYear=2035;
                oldYears.Day=Career.August(2035);
                for(int y=2026;y<2035;y++)oldYears.PastSeasons.Add(new SeasonBook{Year=y});
                oldYears.Route5(oldYears.Players.First(),"вызов",0,0,"Резерв",Hockey.Clubs[0],"ВХЛ","КХЛ");
                using(var f=new HistoryDesk5(oldYears,SystemFonts.MessageBoxFont,0,-1,null,2035,Color.Navy,Color.SteelBlue))
                {
                    f.Show();f.Sync();Application.DoEvents();
                    Test(((ListView)f.Controls.Find("HistoryMoves",true).Single()).Items.Count==1 && oldYears.Games.Count==0,"tenth year journal without replays");
                    f.Close();
                }
                Console.WriteLine("PASS G5 "+count);
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
        static Career Reload(Career c,string dir,string name)
        {
            string path=Path.Combine(dir,name+".xml");
            Saves.Write(c,path);var result=Saves.Read(path);
            Console.WriteLine(name+" bytes="+new FileInfo(path).Length+", games="+result.Games.Count+", deals="+result.Transactions41.Count);
            return result;
        }
    }

    public partial class Career
    {
        internal void CheckOfficial5()
        {
            Day=Schedule(SeasonYear)[0].Day;
            var game=OfficialMatch(1,0,1,null).GetAwaiter().GetResult();
            var lines=Stats5(SeasonYear).Rows;
            CheckHistory5.Test(game.Period==3 && !game.Forfeit && lines.Count>0 && lines.Where(x=>!x.Goalie).All(x=>x.Tracked==1),"one real match and balance observation");
            CheckHistory5.Test(lines.Sum(x=>x.Goals)==game.Score.Sum()-(game.Shootout?1:0) && lines.Sum(x=>x.Starts)==2 && lines.Sum(x=>x.Wins)==1,"protocol goals and goalie decisions");
            Day++;
            FarmGame(96,101,0);JuniorMatch41(Youth41.ToLookup(p=>p.AffiliateId),1,2,0);
            var departing=Players.First(p=>p.Team==Club && !p.InSystem);
            CheckHistory5.Test(!ConfirmRelease5("release-5",departing,Club,"менеджер"),"active contract not a termination");
            departing.Team=-1;departing.Signed=false;departing.Years=departing.ContractEnd41=0;
            CheckHistory5.Test(ConfirmRelease5("release-5",departing,Club,"менеджер") && !ConfirmRelease5("release-5",departing,Club,"менеджер") &&
                History5.Moves(this).Single(x=>x.Kind=="расторжение").Seller==Club,"one confirmed release receipt");
            Day=292;
            Series.Add(new CupSeries{Stage=5,Home=0,Away=1,FirstDay=Day-12,Winners=new List<int>{0,1,0,1,0,1}});
            PlayLeagueDay(null).GetAwaiter().GetResult();
            CheckHistory5.Test(Closed5(2026)!=null && Closed5(2026).Score=="4:3" && !Closed5(2026).Prizes.Any(x=>x.Code=="mvp" || x.Code=="playoff"),"deciding game via production path, insufficient sample");
        }
        internal string HistoryCases5()
        {
            var free=Players.Where(p=>p.Team<0 && !p.Retired && p.Position=="Нападающий").OrderByDescending(p=>p.Overall).First();
            foreach(int t in Hockey.Teams.Where(t=>t!=Club))
            {
                int value=Demand41(free,t,2,1,false)+16;
                SubmitFreeAgentOffer(free,t,value,2,1,automatic:true);
                if(AgentOffers.Any(o=>o.PlayerId==free.Id))break;
            }
            CheckHistory5.Test(AgentOffers.Any() && !History5.Moves(this).Any(),"pending offers invisible");
            Day=2;ResolveAgents();
            CheckHistory5.Test(free.Team>=0 && Transactions41.Single().Actor=="ИИ","confirmed AI signing");
            var school=Youth41.First(p=>p.Team==Club && p.AgeIn(SeasonYear)>=18);
            Graduate41(school);
            CheckHistory5.Test(History5.Moves(this).Any(x=>x.HasPlayer(school.Id) && x.FromLeague=="МХЛ" && x.ToLeague=="ВХЛ"),"real graduation");
            CheckHistory5.Test(History5.Moves(this).Single(x=>x.HasPlayer(school.Id)).FromClub==school.JuniorClub41,"MHL identity on graduation");
            var p1=Players.Where(x=>x.Team==Club && x.Position=="Нападающий").OrderBy(x=>x.Wage).First(x=>x.CanGoDirect);
            Day=4;SendDown(p1,ReserveClub(Club));Day=5;Recall(p1);
            CheckHistory5.Test(History5.Moves(this).Count(x=>x.HasPlayer(p1.Id) && x.FromLeague!=x.ToLeague)==2,"send down and recall");
            var own=Players.Where(p=>p.Team==Club && p.Position=="Нападающий").OrderByDescending(x=>x.Overall).First();
            Day=6;int ask=RenewalAsk41(own,2,1);
            Renew41(own,2,ask-1,1);
            CheckHistory5.Test(!Transactions41.Any(x=>x.Kind=="продление"),"rejected terms not public");
            Renew41(own,2,ask,1);
            CheckHistory5.Test(Transactions41.Count(x=>x.Kind=="продление")==1,"accepted renewal");
            Day=7;
            var schoolPlayer=ProspectClass().First();
            PickRookie(schoolPlayer.Id);
            CheckHistory5.Test(DraftPick==schoolPlayer.Id,"entry player");
            var buyer=Players.First(x=>x.Team==3 && x.Position=="Нападающий" && x!=free);
            Day=10;
            var trade=Begin41("переход",buyer,2,15,automatic:true);
            PayFee41(trade);MovePlayer(buyer,2);Finish41(trade,buyer);
            var team=Players.Where(p=>p.Team==0 && p.Position=="Нападающий" && p!=own && p.Id!=DraftPick).OrderByDescending(p=>p.Overall).ToArray();
            var other=Players.Where(p=>p.Team==4 && p.Position=="Нападающий" && p!=free).OrderByDescending(p=>p.Overall).ToArray();
            for(int i=0;i<12;i++)Fixture5(50+i*3,1,i%4!=3,other[0].Id);
            Day=90;
            // Local fixture emulates the approved batch, without adding a way
            // to bypass negotiations in the playable build.
            var package=Begin41("обмен",other[0],Club,12,other:team[0]);
            PackageAssets5(package,new Asset5{Kind="игрок",Player=team[1].Id,Name=team[1].Name,Reverse=true});
            long cash=Money(Club);PayFee41(package);
            MovePlayer(other[0],Club);MovePlayer(team[0],4);MovePlayer(team[1],4);
            Finish41(package,other[0]);Finish41(package,other[0]);
            var row=History5.Moves(this).Single(x=>x.Id==package.Id);
            CheckHistory5.Test(row.Kind=="пакетный обмен" && row.Assets.Count(a=>a.Reverse)==2 && row.Fee==12 && Money(Club)==cash-12000000 &&
                Transactions41.Count(x=>x.Id==row.Id)==1,"2 for 1 with one cash settlement and idempotent finish");
            CheckHistory5.Test(row.IsMatch("КХЛ",Hockey.Clubs[4],team[1].Name,"пакетный обмен",row.Actor,12,12,90,90) &&
                !row.IsMatch("КХЛ",null,"",null,null,0,11,0,90),"combined filters and return player");
            CheckHistory5.Test(!row.Detail.Contains("потол") && !row.Detail.Contains("зарплат") && !row.Detail.Contains("запрос"),"public projection");
            for(int i=0;i<14;i++)Fixture5(94+i*4,1,i%3!=0,other[0].Id);
            Series.Add(new CupSeries{Stage=5,Home=0,Away=4,FirstDay=282,Winners=new List<int>{0,4,0,4,0}});
            for(int i=0;i<5;i++)Fixture5(282+i*2,5,i%2==0,other[0].Id);
            return other[0].Id;
        }
        internal void LastFixture5()
        {
            string id=Transactions41.Last(x=>x.Kind=="обмен").Player;
            Fixture5(292,5,true,id);
            Series.Last().Winners.Add(0);
            Close5();Close5();
        }
        void Fixture5(int day,int stage,bool win,string moved)
        {
            Day=day;
            int[] score=win?new[]{3,1}:new[]{1,2};
            var m=new PeriodGame{Day=day,Home=0,Away=4,Stage=stage,Period=3,Seed=day+17,Score=score,Regulation=(int[])score.Clone(),
                MatchPoints=win?new[]{2,0}:new[]{0,2},MatchCoaches=new[]{HeadName(0),HeadName(4)}};
            for(int side=0;side<2;side++)
            {
                int t=m.TeamAt(side);
                var roster=Players.Where(p=>p.Team==t && !p.Retired).OrderByDescending(p=>p.Overall).ToArray();
                var line=roster.Where(x=>x.Position=="Нападающий").OrderByDescending(x=>x.Id==moved).ThenByDescending(x=>x.Id==DraftPick).Take(3)
                    .Concat(roster.Where(x=>x.Position=="Защитник").Take(2)).ToArray();
                for(int i=0;i<line.Length;i++)
                {
                    var p=line[i];
                    m.Squad.Add(new MatchPlayer{Id=p.Id,Name=p.Name,Side=side,Played=true,Defender=i>=3,IceSeconds=1060+i*50,
                        Shots=i==0?7:5,Goals=i==0?score[side]-1:i==1?1:0,Assists=i==2?score[side]-1:i==3?1:0,
                        Minutes=i==4?2:0,BodyChecks=i,Takeaways=i%3,PowerSeconds=130,KillSeconds=i>=3?174:34});
                }
                var g=roster.First(x=>x.Position=="Вратарь");
                m.Squad.Add(new MatchPlayer{Id=g.Id,Name=g.Name,Goalie=true,Side=side,Played=true,IceSeconds=3600,Saves=27-score[1-side],Against=score[1-side]});
            }
            var onIce=new[]{m.Squad.Where(x=>x.Side==0).ToArray(),m.Squad.Where(x=>x.Side==1).ToArray()};
            for(int s=0;s<2;s++)for(int j=0;j<score[s];j++)PeriodGame.Goal5(s,onIce,false);
            PeriodGame.Goal5(0,onIce,true);
            m.ArchivedSheet=Saves.PackOfficial41(m);OfficialSheets.Add(m.ArchivedSheet);Games.Add(m);
            RecordGame5(m);RecordGame5(m);TrackCompleted();
        }
        internal void Verify5(string id)
        {
            var stats=Stats5(2026);
            var regular=stats.Rows.Where(x=>x.Id==id && x.Stage==1).ToArray();
            var total=stats.Totals.Single(x=>x.Id==id && x.Stage==1);
            CheckHistory5.Test(regular.Length==2 && regular.Sum(x=>x.Games)==26 && total.Games==26 &&
                total.Points==regular.Sum(r=>r.Points) && total.Tracked==26 && total.Plus== -15+13,"stints, plus/minus, no totals counted twice");
            CheckHistory5.Test(stats.Totals.Single(x=>x.Id==id && x.Stage==2).Games==6 && stats.Coaches.Count==2,"playoffs split and head coaches");
            var s=Seasons5.Single();
            CheckHistory5.Test(s.Score=="4:2" && s.Champion==0 && s.Runner==4 && s.First==0 && s.Clubs.Count==Hockey.Clubs.Length,"final and standings");
            CheckHistory5.Test(new[]{"gagarin","continent","points","goals","assists","mvp","rookie","goalie","defence","forward","playoff","coach"}
                .All(code=>s.Prizes.Count(x=>x.Code==code)==1) && s.Prizes.Count(x=>x.Code=="star")==6,"award categories and six stars");
            CheckHistory5.Test(Achievements5(id,2026).Contains("cup-player") && !Achievements5(id,2027).Any(),"read-only achievement export");
            CheckHistory5.Test(Inbox.Count(m=>m.Subject.StartsWith("Итоги сезона"))==1 && News.Count(m=>m.Text.StartsWith("Итоги 2026/27"))==1 &&
                Inbox.Last().Body.Contains("01.06.2027") && Inbox.Last().Body.Contains("525 → 600"),"single summary, news and cap/floor change");
            CheckHistory5.Test(History5.Moves(this).Count()==Transactions41.Count && History5.Moves(this).Single(x=>x.Kind=="пакетный обмен").Assets.Length==3,"restored batch");
            CheckHistory5.Test(!Awards5.Qualified(new Line5{Stage=1,Role="Вратарь",Seconds=900*60,Saves=1}),"small sample excluded");
            var records=Records5.Book(this,0).ToArray();
            CheckHistory5.Test(records.Any(x=>x.Category=="Карьера") && records.Any(x=>x.Category=="Серия") &&
                records.Any(x=>x.Title=="Кубки тренера") && records.Single(x=>x.Category=="Рынок").Value==15,"records and transfers");
            CheckHistory5.Test(Games.Count(x=>!x.SummaryOnly)==5 && OfficialSheets.Count==5,"rolling replay window");
        }
    }

    internal partial class Office
    {
        internal void ShowCase5(Career copy,string dir,string id)
        {
            game=copy;
            using(var f=HistoryWindow5())
            {
                f.Text+="   ·   Тестовый сценарий";
                f.ClientSize=new Size(1190,720);
                string[] files={"Transfers","Season","Player","Club","Records","Manager"};
                string[] grids={"HistoryMoves","HistoryHonours","HistoryPlayer","ClubSeasons","HistoryRecords","ManagerSeasons"};
                for(int i=0;i<6;i++)
                {
                    f.Navigate(i,i<2?2026:0,team:i==3?0:-1,id:i==2?id:null);
                    Application.DoEvents();f.Refresh();
                    var grid=(ListView)f.Controls.Find(grids[i],true).Single();
                    CheckHistory5.Test(grid.Visible && grid.Items.Count>0 && grid.ClientSize.Height>70,files[i]+" view "+grid.Items.Count);
                    if(i==2)CheckHistory5.Test(grid.Items.Count==4,"two stints, total and playoff");
                    if(i==0)
                    {
                        var filter=(TextBox)f.Controls.Find("HistorySearch",true).Single();
                        filter.Text=id;Application.DoEvents();
                        CheckHistory5.Test(grid.Items.Count==1,"player search in UI");
                        filter.Text="";Application.DoEvents();
                    }
                    if(i==1)CheckHistory5.Test(f.Controls.Find("HistoryLetter",true)[0].Text==copy.Inbox.Last().Body,"season panel matches inbox");
                    if(i==3 || i==5)continue;
                    using(var bmp=new Bitmap(f.Width,f.Height))
                    {
                        f.DrawToBitmap(bmp,new Rectangle(Point.Empty,f.Size));
                        bmp.Save(Path.Combine(dir,files[i]+".png"));
                    }
                }
                f.Close();
            }
        }
    }
}
