using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Drawing;
using static OpeningTrial;

namespace HockeyOffice
{
    public partial class Career
    {
        // Exercise the real offer, club restrictions, acceptance and contract paths.
        internal void SignForCheck(Player p)
        {
            foreach(int team in Hockey.Teams.OrderBy(i=>Payroll(i)))
            {
                Club=team;
                int ask=Quote(p,team,false,2,1,2).Accept;
                SubmitFreeAgentOffer(p,team,ask,2,1);
                var offer=AgentOffers.FirstOrDefault(x=>x.PlayerId==p.Id);
                if(offer==null) continue;
                Day=offer.Due;
                ResolveAgents();
                Require(p.Signed && p.Team==team && p.Years==2 && p.Wage==ask,"contract "+p.Id);
                return;
            }
            throw new InvalidDataException("no offer "+p.Id);
        }
    }

    internal static class OpeningCards
    {
        static readonly string[] Histories={Career.Dated31,Career.Archive31,Career.StrictV2,Career.ArchiveV2,"unexpected",""};
        static string[][] direct,agents;
        static string[] pending;
        static string result;
        static void Gate(Career c,Player p,string[] row)
        {
            Require(p.Profile31!=null && OpeningControl.Kind(p)==row[1],"kind");
            var v=p.Profile31;
            string expected=row[3];
            string note;
            var card=new ManagerPositions31(c).CardFor(p,out note);
            Require(card.Hand==expected && note.Contains(row[2]=="0"?"средняя уверенность":"высокая уверенность"),"grant "+p.Id);
            Require(Visible31.Hand(card,v.Goalie).StartsWith(v.Goalie?"Ловушка":"Хват"),"label");
            foreach(string hash in Histories)
            {
                c.OpeningHash31=hash;
                Require(PublicPositions32.Hand(c,p)=="?","mode leak");
            }
            c.OpeningHash31=null;
            if(v.Goalie) v.Catches=expected; else v.Shoots=expected;
            Require(PublicPositions32.Hand(c,p,out note)==expected && note==null,"saved agreement");
            string known=expected=="R"?"L":"R";
            if(v.Goalie) v.Catches=known; else v.Shoots=known;
            var conflict=new ManagerPositions31(c).CardFor(p,out note);
            Require(conflict.Hand==known && note.Contains("расхождение"),"priority");
            if(v.Goalie) v.Catches=null; else v.Shoots=null;
            string kind=v.Kind,position=p.Position;
            v.Kind=kind=="G"?"S":"G";
            Require(PublicPositions32.Hand(c,p)=="?","profile class");
            v.Kind=kind;
            p.Position=position=="Защитник"?"Нападающий":"Защитник";
            Require(PublicPositions32.Hand(c,p)=="?","position class");
            p.Position=position;
            v.Schema++;
            Require(PublicPositions32.Hand(c,p)=="?","profile schema");
            v.Schema--;
            p.Profile31=null;
            Require(PublicPositions32.Hand(c,p)=="?","missing profile");
            p.Profile31=v;
            var other=new Player { Id=p.Id,Position=p.Position,Profile31=v };
            Require(PublicPositions32.Hand(c,other)=="?","foreign object");
        }
        static void Direct(Career c)
        {
            var byId=c.Everyone31().ToDictionary(p=>p.Id);
            foreach(var r in direct) Gate(c,byId[r[0]],r);
            foreach(var id in pending)
            {
                var p=byId[id];
                Require(c.View31(p).Hand=="?","unresolved "+id);
                var v=p.Profile31;
                if(v==null) continue;
                if(v.Goalie) v.Catches="R"; else v.Shoots="R";
                Require(PublicPositions32.Hand(c,p)=="?","unapproved exception");
                if(v.Goalie) v.Catches=null; else v.Shoots=null;
            }
        }
        static void Owners(Career c)
        {
            int staff=0,n=0,grips=0,gloves=0;
            foreach(var p in c.Players.Where(x=>x.Team>=0))
            {
                c.Club=p.Team;
                var own=c.View31(p);
                string map=c.IntelSlice9(c.Club,p).Map;
                string best=PublicPositions32.Best(PublicPositions32.Recommend(c,c.Club,p,map),
                    !PublicPositions32.Rated(map) && !p.Profile31.Goalie);
                Require(best!="" && own.Observed.StartsWith(best),"role");
                if(best.Contains("рекомендует")) staff++;
                if(own.Hand=="?") { if(p.Profile31.Goalie) gloves++; else grips++; }
                c.Club=(p.Team+1)%22;
                var visitor=c.View31(p);
                Require(visitor.Hand==own.Hand && visitor.Positions.Values.All(x=>x=="?") &&
                    visitor.Focus==null && !visitor.Observed.Contains("Штаб") &&
                    PrivacyDesk9Test.Exact(own,p) && PrivacyDesk9Test.Intervals(visitor),"privacy "+p.Id);
                n++;
            }
            c.Club=0;
            Require(n==554 && staff==152 && grips==3 && gloves==1,"owner coverage");
            Console.WriteLine("PASS 554 owners + 554 visitors, 152 staff, missing 3/1");
        }
        static void Count(Career c,string stage,int through,bool moved=false)
        {
            int seen=0,sticks=0,gloves=0;
            foreach(var r in agents)
            {
                var p=c.Everyone31().SingleOrDefault(x=>x.Id==r[0]);
                Require((p!=null)==(through>=int.Parse(r[2])),"availability "+stage+" "+r[0]);
                if(p==null) continue;
                if(stage!="season") Require((p.Team>=0)==moved,"agent status");
                if(!p.Retired)
                {
                    Require(c.View31(p).Hand==r[3],"actual side "+stage+" "+p.Id);
                    if(p.Profile31.Goalie) gloves++; else sticks++;
                }
                seen++;
            }
            File.AppendAllText(Path.Combine(result,"agents.csv"),string.Join(",",c.Day,stage,seen,sticks,gloves)+"\n");
        }
        static void Timeline()
        {
            var c=Career.New(0,42191);
            File.WriteAllText(Path.Combine(result,"agents.csv"),"day,stage,present,grips,gloves\n");
            foreach(int day in new[]{0,31,32,33,67,68,69})
            {
                c.Day=day;
                Count(c,"before",day-1);
                c.ReleaseAgents040();
                Count(c,"issued",day);
                c.ReleaseAgents040();
                Count(c,"repeat",day);
                string path=Path.Combine(result,"day-"+day+".xml");
                Saves.Write(c,path);
                c=Saves.Read(path);
                Count(c,"reload",day);
                if(day!=32 && day!=68) continue;
                foreach(var row in agents.Where(r=>int.Parse(r[2])==day))
                {
                    var p=c.FindPro(row[0]);
                    Gate(c,p,row);
                    c.Day--;
                    Require(PublicPositions32.Hand(c,p)=="?","early reveal");
                    c.Day++;
                    var copy=Saves.Read(path);
                    var signed=copy.FindPro(row[0]);
                    copy.SignForCheck(signed);
                    Require(copy.View31(signed).Observed.Contains("Штаб") && copy.View31(signed).Hand==row[3],"signed");
                    int previous=copy.Club;
                    copy.MovePlayer(signed,(previous+1)%22);
                    Require(copy.View31(signed).Positions.Values.All(x=>x=="?"),"former team");
                    copy.Club=signed.Team;
                    string target=Path.Combine(result,"transfer.xml");
                    Saves.Write(copy,target);
                    var read=Saves.Read(target);
                    var member=read.Everyone31().Single(x=>x.Id==row[0]);
                    Require(member.Team==read.Club && member.Signed && read.View31(member).Hand==row[3] &&
                        read.View31(member).Observed.Contains("Штаб"),"transfer reload");
                }
            }
            Direct(c);
            Console.WriteLine("PASS 34 exceptions, 13 contracts, transfers, old/new owner, reload");
        }
        static void Season()
        {
            var c=Career.New(0,42191);
            c.DelegateDepth=true;
            while(c.SeasonYear==2026 && c.Day<367)
            {
                c.Advance();
                if(new[]{31,32,33,67,68,69}.Contains(c.Day))
                {
                    foreach(var a in agents)
                    {
                        var p=c.Everyone31().SingleOrDefault(x=>x.Id==a[0]);
                        Require(c.Day<int.Parse(a[2]) ? p==null : p!=null && c.View31(p).Hand==a[3],"live day");
                    }
                }
            }
            Require(c.SeasonYear==2027 && c.Day==365,"year transition");
            var slot=Path.Combine(result,"season.xml");
            Saves.Write(c,slot);
            c=Saves.Read(slot);
            Count(c,"season",69);
            Console.WriteLine("PASS 365 daily advances, natural releases, next season reload");
        }
        static void Legacy(string baseDir)
        {
            foreach(var mode in new[]{"none","strict","archive"})
            {
                var old=Saves.Read(Path.Combine(baseDir,mode+".xml"));
                string hash=mode=="none"?null:mode=="strict"?Career.Dated31:Career.Archive31;
                Require(old.OpeningHash31==hash && old.Players.Count(p=>p.Team>=0 && PublicPositions32.Rated(p.Profile31.Map))==
                    (mode=="none"?0:mode=="strict"?97:373),"legacy");
                if(hash==null) Direct(old);
                else foreach(var r in direct) Require(old.View31(old.Everyone31().Single(p=>p.Id==r[0])).Hand=="?","legacy leak");
                old.Advance();
                string path=Path.Combine(result,"legacy-"+mode+".xml");
                Saves.Write(old,path);
                var read=Saves.Read(path);
                Require(read.Day==1 && read.OpeningHash31==hash,"legacy reload");
            }
            Console.WriteLine("PASS 0.41.6 ordinary and both old cuts, advance, save, reload");
        }
        [STAThread] public static void Main(string[] args)
        {
            result=Directory.CreateDirectory(args[2]).FullName;
            var data=File.ReadAllLines(args[0]).Select(s=>s.Split('|')).ToArray();
            direct=data.Where(r=>r[2]=="0").ToArray();
            agents=data.Where(r=>r[2]!="0").ToArray();
            pending=File.ReadAllLines("PublicPositions32.csv").Select(s=>s.Split('|'))
                .Where(r=>r[4]=="!").Select(r=>r[0]).Except(data.Select(r=>r[0])).ToArray();
            Require(direct.Length==10 && agents.Length==13 && pending.Length==11,"exceptions");
            var c=Career.New(0,42191);
            string before=Digest(c);
            Direct(c);
            Owners(c);
            Require(before==Digest(c),"view mutated career");
            var actual=OpeningControl.Match(c);
            Require(actual==File.ReadAllLines(Path.Combine(args[1],"match.csv"))[1],"packed match");
            Console.WriteLine("PASS pure view, packed match "+actual);
            Legacy(args[1]);
            Timeline();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            PositionChecks.output=Directory.CreateDirectory(Path.Combine(result,"screens")).FullName;
            using(var f=new Office(i=>Path.Combine(result,"test-"+i+".xml")))
            {
                f.Show();Application.DoEvents();
                f.GrantScreens(direct,agents);
                f.Close();
            }
            Season();
        }
    }

    internal partial class Office
    {
        internal void GrantScreens(string[][] direct,string[][] agents)
        {
            var other=game.Players.First(x=>x.Team>=0 && x.Team!=game.Club && direct.Any(r=>r[0]==x.Id));
            var goalie=game.Everyone31().Single(x=>x.Position=="Вратарь" && direct.Any(r=>r[0]==x.Id));
            pages.SelectedTab=market28;Application.DoEvents();
            marketQuery.Text=other.Name;Application.DoEvents();
            Require(Selected==other,"actual market");
            DoubleClickRow(players);Application.DoEvents();
            var card=Desks.Last();
            CheckProfileBounds(card);
            Require(Side31(other).Contains("средняя") && !Side31(other).Contains("Штаб"),"market privacy");
            PositionChecks.Capture(card,"01-opponent");
            CloseDesks();marketQuery.Clear();
            OpenProfile(goalie);Application.DoEvents();
            Require(Side31(goalie).Contains("Ловушка") && Side31(goalie).Contains("средняя"),"goalie");
            PositionChecks.Capture(Desks.Last(),"02-glove");
            CloseDesks();
            game.Day=32;game.ReleaseAgents040();
            var agent=game.Players.First(x=>x.Team<0 && agents.Any(r=>r[0]==x.Id) && x.Position=="Вратарь");
            marketQuery.Text=agent.Name;Application.DoEvents();
            Require(Selected==agent,"agent in market");
            DoubleClickRow(players);Application.DoEvents();
            Require(Side31(agent).Contains("высокая"),"agent note");
            PositionChecks.Capture(Desks.Last(),"03-agent");
            CloseDesks();marketQuery.Clear();
            var report=new Report {PlayerId=other.Id,ReadyDay=game.Day,Span=5,Author="Скаут"};
            game.Reports.Add(report);game.Observe31(other,report);
            var prior=game.View31(other);
            game.MovePlayer(other,game.Club);
            pages.SelectedTab=squad28;
            RefreshAll(other.Id);
            Application.DoEvents();
            roster.SelectedItems.Clear();
            var member=roster.Items.Cast<ListViewItem>().Single(x=>x.Tag==other);
            member.Selected=true;
            member.EnsureVisible();
            Application.DoEvents();
            team28.Overview.PerformClick();Application.DoEvents();
            Require(rosterCard.Text.Contains(other.Name) && rosterCard.Text.Contains(game.Potential(other)),"roster transfer");
            CheckRosterBounds();
            PositionChecks.Capture(this,"04-roster");
            foreach(int pct in new[]{100,125,150})
            {
                zoom.SelectedIndex=1+(pct-100)/25;
                ClientSize=new Size(1040*pct/100,690*pct/100);
                Application.DoEvents();
                OpenProfile(other);Application.DoEvents();
                var f=Desks.Last();
                CheckProfileBounds(f);
                Require(Side31(other).Contains("Штаб") && prior.Hand==game.View31(other).Hand,"new owner");
                PositionChecks.Capture(f,"04-transfer-"+pct);
                f.Close();
            }
            Console.WriteLine("PASS market, goalie, agent, transfer with prior report, 100/125/150");
        }
    }
}
