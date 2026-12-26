using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    // Pure projection calls for two local desks. Never start a transport,
    // enter a session, create a client or use an installed save.
    internal static class PrivacyDesk9Test
    {
        internal static void Require(bool ok,string name)
        {
            if(!ok)throw new InvalidDataException(name);
            Console.WriteLine("PASS "+name);
        }
        internal static bool ExactValues(CardInfo card)
        {
            return card.Skills.Count==Skills31.For(card.Position344=="Вратарь").Length &&
                card.Skills.Values.All(s=>int.TryParse(s,out int n) && n>=1 && n<=99);
        }
        internal static bool Exact(CardInfo card,Player p)
        {
            return ExactValues(card) && card.Skills.Count==p.Profile31.Keys.Length &&
                p.Profile31.Keys.All(d=>card.Skills[d.Key]==p.Profile31.Points[d.Index].ToString());
        }
        internal static bool Intervals(CardInfo card)
        {
            return card.Skills.Count==Skills31.For(card.Position344=="Вратарь").Length &&
                card.Skills.Values.All(s=>{var b=SkillGuideV2.Band(s);return b!=null && b[1]-b[0]>=4;});
        }
        internal static bool Clean(string json)
        {
            var forbidden=new[]{"Profile31","Press9","Sights9","Origin341","Scan31","Ceiling","Mature9","PeakAge",
                "Learn9","Adjusted1000","AiScouts36","RatingId","NaturalFitness","HockeySense",
                "Budget9","Hidden9","SkillGrowth9","LegacyRC6","Points9"}.Where(k=>json.Contains("\""+k+"\"")).ToArray();
            if(forbidden.Length!=0)Console.Error.WriteLine("Unexpected properties "+String.Join(",",forbidden));
            return forbidden.Length==0;
        }

        static void Desks(string home)
        {
            string file=Path.Combine(home,"local.hcoop");
            var registrations=CoopChecks.People(2);
            using(var pair=Session.Create(file,2,false,registrations,34513))
            {
                var c=pair.Model;
                var first=c.Room.Members.First();
                var second=c.Room.Members.Last();
                var x=c.Players.First(p=>p.Team==first.Club && !p.Relief && !p.Retired && !p.InSystem && p.Position=="Нападающий");
                var youth=c.Youth41.First(p=>p.Team==first.Club && c.Movement9(first.Club,p,true)==null);
                var ownCard=Projection.Card(c,first,youth.Id);
                var otherCard=Projection.Card(c,second,youth.Id);
                Require(ownCard.Youth9?.Blocks?.Length==7 && ownCard.Youth9.Blocks[5]==null &&
                    otherCard.Youth9?.Blocks?[5]!=null && ownCard.Youth9.Terms!=otherCard.Youth9.Terms &&
                    Clean(Wire.Json().Serialize(ownCard)) && Clean(Wire.Json().Serialize(otherCard)),
                    "youth actions depend on club, no source data");
                var assignment=new Report{PlayerId=x.Id,Author="Test",ReadyDay=c.Day,FinalTerms="private-marker"};
                c.Observe31(x,assignment);
                c.Reports.Add(assignment);
                c.Watchlist.Add(x.Id);
                var own=Projection.Card(c,first,x.Id);
                var rival=Projection.Card(c,second,x.Id);
                c.Finance65[first.Club].Control=new Control20{Phase=Phase20.Workout,Since=c.Day,Year=c.SeasonYear,Cause="case20-private"};
                var one=Projection.Personal(c,first,0);
                var two=Projection.Personal(c,second,0);
                var a=Wire.Json().Serialize(one);
                var b=Wire.Json().Serialize(two);
                Require(one.Leagues24.Recovery20 && !two.Leagues24.Recovery20 &&
                    a.Contains("case20-private") && !b.Contains("case20-private") &&
                    !Wire.Json().Serialize(one.League).Contains("case20-private"),"workout private to its own desk");
                var line=one.Sport.Own[x.Id].Squad28;
                Require(line.Rating==x.Overall && line.Peak==c.PeakBand28(x) && line.Pay==c.RosterPay14(x) &&
                    !two.Sport.Own.ContainsKey(x.Id) && one.Sport.Brief28.Length==3 &&
                    !Wire.Json().Serialize(one.League).Contains("Squad28") &&
                    !Wire.Json().Serialize(Projection.Public(c)).Contains("Brief28"),"private roster and office summaries");
                using(var desk=new CoopDesk(q=>throw new InvalidOperationException("unexpected transport"),true,true,null))
                    desk.CheckOffice28(one,home);
                var row=one.League.Players.Single(p=>p.Id==x.Id);
                var range=SkillGuideV2.Band(row.RatingText36);
                Require(Clean(a) && Clean(b) && Clean(Wire.Json().Serialize(own)) && Clean(Wire.Json().Serialize(rival)),
                    "four DTOs exclude private fields");
                Require(range!=null && range[0]==x.Overall && range[1]==x.Overall && row.Rating==x.Overall &&
                    two.League.Players.Single(p=>p.Id==x.Id).RatingText36.Contains("–") &&
                    Projection.Public(c).Players.All(p=>p.Rating==0) && Exact(own,x) && Intervals(rival) &&
                    own.Options36?.Length>0 && rival.Options36?.Length>0 && rival.Focus==null,"owner exact, rival intervals, safe sort key");
                Require(!pair.Lan && a.Contains("private-marker") && !b.Contains("private-marker") &&
                    own.Scout=="private-marker" && rival.Scout==null && one.Sport.Watched.Contains(x.Id) &&
                    !two.Sport.Watched.Contains(x.Id) && c.Club==first.Club,"strictly separated reports and watchlists");
                Require(one.Sport.Department9?.Options?.Length>0 && two.Sport.Department9?.Options?.Length>0 &&
                    one.Sport.Department9.Options.All(p=>new[]{"department9","trip9","delegate9"}.Contains(p.Kind)),
                    "department options on both local desks");
                assignment.Scan31.Migrated=true;
                Require(!Projection.ReportNote9(c,assignment).Contains("private-marker"),"legacy report text hidden");
                assignment.Scan31.Club=second.Club;
                Require(Projection.ReportNote9(c,assignment)==null,"reject misplaced report");
            }
        }

        [STAThread] static int Main()
        {
            try
            {
                var root=Directory.CreateDirectory("artifacts/qa-privacy9").FullName;
                var home=Directory.CreateDirectory(Path.Combine(root,Guid.NewGuid().ToString("N"))).FullName;
                Environment.SetEnvironmentVariable("HOCKEY_HOME",home);
                Application.EnableVisualStyles();
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                using(var window=new Office(i=>Path.Combine(home,"slot"+i+".xml")))window.ProbePrivacy9(root);
                Desks(home);
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }

    internal partial class Office
    {
        internal void ProbePrivacy9(string dir)
        {
            Action<bool,string> check=PrivacyDesk9Test.Require;
            var c=game=Career.New(0,5126,true);
            var active=c.Players.Where(x=>!x.Retired && !x.Relief && !x.InSystem && x.Profile31!=null);
            var p=active.First(x=>x.Team==c.Club && x.Position=="Нападающий");
            var goalie=active.First(x=>x.Team==c.Club && x.Position=="Вратарь");
            var other=active.First(x=>x.Team>=0 && x.Team!=c.Club && x.Position==p.Position);
            var group=new[]{p,goalie,other,c.Youth41.First(x=>x.Team==c.Club && !x.Retired && x.Profile31!=null),
                c.Farm.First(x=>x.Team==c.Club && !x.Retired && x.Profile31!=null)};
            bool Valid(Player x,CardInfo card)=>x.Team==c.Club?PrivacyDesk9Test.Exact(card,x):PrivacyDesk9Test.Intervals(card);
            check(group.All(x=>Valid(x,c.View31(x)) && Valid(x,Projection.Compare23(c,x)) &&
                (x.Team==c.Club?c.Rating36(x)==x.Overall.ToString():c.Rating36(x).Contains("–")) &&
                Projection.Actions82(c,x).HasFlag(PlayerOptions231.Scout)),
                "five roster types, exact own skills, rival ranges and scouting for all");
            var watch=Decision231.Local(c,Order.Local(c,"watch",p.Id).With(confirm:true));
            var watched=Projection.WatchColumns36(c,other);
            check(watch.Ok && watched.Any(col=>col.Card.Id==p.Id && PrivacyDesk9Test.Exact(col.Card,p)),
                "watch own player through common decision path");
            void Open(Form f)
            {
                f.ShowInTaskbar=false;
                f.StartPosition=FormStartPosition.Manual;
                f.Location=new Point(-2700,0);
                f.Show();Application.DoEvents();
            }
            using(var f=DetailWindow342(p,out var reload))
            {
                Open(f);reload();
                check(f.Scout.Visible && f.Scout.Enabled && f.ScoutClick!=null,"owner detail allows scouting");
                ScoutingV2Smoke.Capture(f,Path.Combine(dir,"detail.png"));
                f.Close();
            }
            using(var f=ScoutFormV2("Назначение скаута",57,35))
            {
                var refresh=MountScoutDesk36(f,f,p);
                Open(f);refresh();Application.DoEvents();
                var staff=(ListView)f.Controls.Find("SpecialistsV2",true).Single();
                check(staff.Items.Count==ScoutProfile.Market.Length && staff.SelectedItems.Count==1,"owner scout picker");
                ScoutingV2Smoke.Capture(f,Path.Combine(dir,"picker.png"));
                f.Close();
            }
            string[] Snapshot()
            {
                var card=Projection.PlayerCard231(c,p);
                var preview=Projection.Preview9(c,p.Team,c.Style,goalie,c.Club);
                var json=Wire.Json();
                return new[]{json.Serialize(Projection.Compare23(c,p)),json.Serialize(card),json.Serialize(Projection.WatchColumns36(c,other)),
                    c.Rating36(p),c.Mid36(p).ToString(),c.Scenario8(p,card.Skills.First().Key,card.Skills.First().Value,true),
                    preview.Attack.ToString("R"),preview.Defence.ToString("R"),preview.Goalie.ToString("R")};
            }
            var before=Snapshot();
            int real=p.Overall,cap=p.Ceiling;
            var attr=p.Attributes;var points=p.Profile31.Points;
            p.Overall=1;p.Ceiling=2;p.Attributes=attr.Select(v=>1).ToArray();
            p.Profile31.Points=points.Select(v=>(byte)1).ToArray();
            var after=Snapshot();
            p.Overall=real;p.Ceiling=cap;p.Attributes=attr;p.Profile31.Points=points;
            var changed=Enumerable.Range(0,before.Length).Where(i=>before[i]!=after[i]);
            check(new[]{0,1,2,3,4}.All(changed.Contains) && changed.All(i=>i<6),
                "own live skills and rating refresh without affecting pre-match estimates");
            var specialist=Array.FindIndex(ScoutProfile.Market,s=>c.AssignmentIssue(p,s,true)==null);
            check(specialist>=0,"own deep study offered");
            int radius=c.Radius27(p);
            var applied=Decision231.Local(c,Order.Local(c,"scoutDeep",p.Id).With(specialist));
            var pending=c.PendingV2(p);
            check(applied.Ok && pending!=null && c.Radius27(p)==radius,"queued study gives no advance knowledge");
            c.Day=pending.ReadyDay;c.ScoutMorning36();
            var done=Projection.PlayerCard231(c,p);
            check(done.Reports23?.Length>0 && PrivacyDesk9Test.Exact(done,p) && c.Radius27(p)<radius &&
                c.Rating36(p)==p.Overall.ToString() && c.Potential(p).Contains("–"),"completed study refines potential only");
        }
    }
}
