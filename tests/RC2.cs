using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
namespace HockeyOffice
{
    internal static class CheckRC2
    {
        static readonly string Root=Path.GetFullPath("artifacts/rc2-tests");
        static int U=Registry7.Slot(105),F=Registry7.Slot(96);
        static void Ok(bool check,string msg){if(!check)throw new Exception(msg);Console.WriteLine("OK "+msg);}
        static Career Start(int t)
        {
            var c=Career.NewOffice31(t,72341,true);
            Ok(c.Day==0 && c.Club==t && c.Offices7.Distinct().Count()==52,"opening "+Hockey.Clubs[t]);
            Ok(c.Everyone31().Select(p=>p.Id).Distinct().Count()==c.Everyone31().Count(),"unique player IDs");
            return c;
        }
        static Career Save(Career c)
        {
            string path=Path.Combine(Root,"career.xml");Saves.Write(c,path);return Saves.Read(path);
        }
        static Proposal73 Find(Career c,int seller,int buyer,bool swap=false)
        {
            foreach(var p in c.Players.Where(p=>p.Team==seller && !p.Retired && p.Position!="Вратарь").OrderBy(p=>p.Wage))
            foreach(var q in swap?c.Players.Where(x=>x.Team==buyer && x.Position==p.Position && !x.Retired).OrderBy(x=>x.Wage).Take(5):new Player[]{null})
            {
                var d=c.Draft73(p,buyer,q);
                var a=c.Check73(d);
                if(a.Accepted)return d;
                if(q==null && p==c.Players.FirstOrDefault(x=>x.Team==seller && x.Wage==p.Wage))Console.WriteLine(a.Reason);
            }
            throw new Exception("No terms "+seller+" -> "+buyer);
        }
        static void Market()
        {
            var c=Start(0);
            var d=Find(c,U,0);var p=d.Take;
            var cash=c.Money(U)+c.Money(0);int n=c.Transactions41.Count;
            int price=d.Fee;d.Fee=0;
            Ok(!c.Check73(d).Accepted && c.Check73(d).Fee>0,"club counter");
            d.Fee=price;Console.WriteLine(c.CloseDeal73(d));
            Ok(p.Team==0 && c.Money(U)+c.Money(0)==cash && c.Transactions41.Count==n+1,"V to K");
            Ok(!c.Check73(d).Accepted,"stale offer");
            var right=c.Farm.First(x=>c.Rights73(x) && x.Team==U);
            var r=c.Draft73(right,0);Console.WriteLine(c.CloseDeal73(r));
            Ok(right.Team==0 && right.JuniorRights && !right.Signed && !c.Players.Contains(right),"rights only");
            var v=Start(U);
            var star=v.Players.Where(x=>x.Team==0 && !x.Retired).OrderByDescending(x=>x.Overall).First();
            var refuse=v.Draft73(star,U);refuse.Wage=star.Wage+1;refuse.Role=0;
            Ok(!v.Check73(refuse).Accepted && star.Team==0,"star protected");
            var down=Find(v,0,U);Console.WriteLine(v.CloseDeal73(down));
            Ok(down.Take.Team==U && down.Take.Wage==down.Wage,"K to V");
            var pair=Find(v,1,U,true);
            var old=v.Money(U);var saved=pair.ReturnWage;pair.ReturnWage=1;
            var no=v.CloseDeal73(pair);Console.WriteLine(no);
            Ok(no.Contains("хоккеиста") && v.Money(U)==old && pair.Take.Team==1 && pair.Give.Team==U,"atomic refusal on second contract");
            pair.ReturnWage=saved;pair.Fee++;
            Console.WriteLine(v.CloseDeal73(pair));
            Ok(pair.Take.Team==U && pair.Give.Team==1 && v.Money(U)==old-pair.Fee*1000000L,"paired transfers + cash");
            var within=Find(v,Registry7.Slot(94),U);
            v.Day=(new DateTime(2027,1,26)-Fixture.Start).Days;
            Ok(v.Check73(within).Accepted && !v.Check73(refuse).Accepted,"separate deadlines");
            v.CloseDeal73(within);Ok(within.Take.Team==U,"V to V");
            v.Day=(new DateTime(2027,2,2)-Fixture.Start).Days;
            Ok(v.Check73(refuse).Reason.Contains("закрыты"),"late registration");
            var farm=Start(F);var loan=farm.Farm.First(x=>x.AffiliateId==96);
            var illegal=new Proposal73{Seller=F,Buyer=U,Take=loan,Fee=20};
            Ok(!farm.Check73(illegal).Accepted && loan.Team==0,"cannot sell a loan");
            farm.Enable7(true);Ok(!farm.Relief7("bid").Contains("подана"),"dependent applicant blocked");
            Console.WriteLine(farm.Agreement73(0,0,0,true));
            Ok(farm.LinkFor73(F)==null && loan.Team==0 && loan.AffiliateId<0 && farm.Relief7("bid").Contains("подана"),"independence and application");
            int parent=farm.Partners73(F).First();
            Ok(farm.Agreement73(parent,1,1,false).Contains("Встречное"),"partner counter");
            farm.Agreement73(parent,10,1,false);farm.Agreement73(parent,10,2,false);
            Ok(farm.LinkFor73(F).Through==2029 && !farm.File7(F).Wants,"new partner + renewal");
            v=Save(v);
            Ok(v.FindPro(pair.Take.Id).Team==U && v.FindPro(pair.Give.Id).Team==1,"deals persisted");
        }
        static void SeedRows(Career c,int team)
        {
            for(int i=0;i<3;i++)c.History72.Add(new Season72{Key=Registry7.Keys[team],League="ВХЛ",Year=2023+i,
                Mark=new double[]{63+i*8,56+i*12,32+i*5,62+i*6,39+i*8,60+i*5,68}});
        }
        static void Limits()
        {
            var c=Start(U);c.Enable7(true);
            var active=c.FieldFor7();
            var extra=c.Vhl7().Where(t=>t!=U && c.File7(t).Independent).Take(2).ToArray();
            active.Custom=true;active.K=active.K.Concat(extra).ToArray();active.V=active.V.Except(extra).ToArray();
            var r=new Review7{Year=2026};
            r.Cases.Add(new Verdict7{Team=U,Candidate=true,Offered=true,Ready=true,Score=120});
            c.Decide7(r);
            Ok(r.Plan!=null && r.Plan.K.Length==24 && !r.Plan.K.Contains(U),"24 clubs, no extra admission");
            Ok(Career.Weights72.Sum()==100 && Career.Composite72(new double[]{80,-1,-1,-1,-1,-1,-1})==80,"missing categories, total weight");
            c=Start(F);var a=c.Accounts[F];
            c.Cash[F]=0;a.Remainder=0;
            var due=a.Accrued;
            c.PayDue73(F,true);
            Ok(due>0 && a.Unpaid73==due && a.Accrued==0 && a.Paid73==0 && c.File7(F).WageArrears==due,"unpaid wages disclosed");
            c=Save(c);a=c.Accounts[F];Ok(a.Unpaid73==due,"arrears persisted");
            Console.WriteLine(c.Rescue73(F));int count=a.Journal.Count;
            c.PayDue73(F,false);c.Rescue73(F);
            Ok(a.Accrued73==a.Paid73 && a.Unpaid73==0 && a.Journal.Count==count && a.Journal.Count(x=>x.Rescue73>0)==1,"one rescue, one payment");
            var user=c.Players.Where(x=>x.Team==F).Select(x=>x.Id).ToArray();
            c.Day=4;c.Round73();int deals=c.Transactions41.Count;c.Round73();
            Ok(deals==c.Transactions41.Count && !user.Except(c.Players.Where(x=>x.Team==F).Select(x=>x.Id)).Any(),"one AI round, human office protected, signed "+deals);
            c.VhlGames.Clear();
            foreach(var g in c.VhlSchedule41(2026).ToArray()){g.A=g.Away==96?0:1;g.B=g.Away==96?1:0;c.VhlGames.Add(g);}
            c.Day=232;
            Ok(c.NextClubGame()?.Day==233,"next VHL playoff fixture");
        }
        static void At(Career c,int month,int day)
        {
            c.Day=(new DateTime(c.SeasonYear+1,month,day)-Fixture.Start).Days;
            c.Commission7();
        }
        static void Summer()
        {
            var c=Start(U);c.Enable7(true);
            Ok(c.Evaluate7(0).Index72<0,"missing history is unknown");
            var link=c.FieldFor7().Links.First(l=>!l.Dependent);
            link.Limit=8;Ok(Calendar7.Validate(c.FieldFor7(),out var error),"custom agreement, eight places");
            link.Limit=11;Ok(!Calendar7.Validate(c.FieldFor7(),out error),"partner limit enforced");
            link.Limit=8;
            var bad=new Season72{Key=0,Year=2025,League="КХЛ",Mark=new double[]{93,10,20,50,45,50,50},Rescue=1000000};
            c.History72.Add(bad);
            Ok(!c.Evaluate7(0).Warning72 && Math.Abs(c.Evaluate7(0).Index72-52.05)<.001,"weighted score and one poor year");
            c.History72.Add(new Season72{Key=0,Year=2024,League="КХЛ",Mark=bad.Mark,Rescue=1});
            Ok(c.Evaluate7(0).Warning72 && !c.Evaluate7(0).Review72,"warning after two years");
            var prev=new Review7{Year=2025};prev.Cases.Add(c.Evaluate7(0));c.Leagues.Reviews.Add(prev);
            c.History72.Add(new Season72{Key=0,Year=2023,League="КХЛ",Mark=bad.Mark,Rescue=1});
            Ok(c.Evaluate7(0).Review72,"chronic decline after warning");
            bad.Rescue=0;Ok(!c.Evaluate7(0).Warning72,"recovery");
            c.History72.Clear();c.Leagues.Reviews.Clear();
            foreach(int t in c.Vhl7())c.File7(t).Wants=false;
            Ok(c.Relief7("bid").Contains("подана"),"voluntary bid");
            var contest=new Review7{Year=2026};
            int other=c.Vhl7().First(t=>t!=U && c.File7(t).Independent);
            contest.Cases.Add(new Verdict7{Team=other,Candidate=true,Offered=true,Ready=true,Score=60});
            contest.Cases.Add(new Verdict7{Team=U,Candidate=true,Offered=true,Ready=true,Score=80});
            c.Decide7(contest);
            Ok(contest.Plan.K.Length==23 && contest.Plan.K.Contains(U) && !contest.Plan.K.Contains(other),"competition");
            foreach(var x in contest.Cases)x.Ready=false;
            c.Decide7(contest);Ok(contest.Plan.K.Length==22,"no eligible candidate");
            At(c,1,15);At(c,3,1);At(c,3,15);At(c,4,15);
            var r=c.Review7Now;
            foreach(var x in r.Cases.Where(x=>x.Team==U || !x.Candidate && x.Hard))
                Console.WriteLine(Hockey.Clubs[x.Team]+" "+x.Decision+" "+x.Reason+" "+x.Funds+"/"+x.Plan);
            Console.WriteLine(r.Summary);
            Ok(r.Plan!=null && r.Plan.K.Length==23 && r.Plan.K.Contains(U) && !c.Khl7().Except(r.Plan.K).Any(),"expansion without exit");
            c.Day=Career.August(2027)-2;
            var a=c.Accounts[U];a.Debt=55000000;a.DebtMonths=11;
            Console.WriteLine(c.Invest(Plan63.Video));
            Ok(a.Work==Plan63.Video,"active investment");
            int until=a.Completion;
            c.Day++;c.Settled41=2026;c.Advance();
            Ok(c.SeasonYear==2027 && c.Khl7().Contains(U) && c.Club==U && c.Vhl7().Length==29,"August, 23 + 29");
            Ok(a.Work==Plan63.Video && a.Completion==until && a.Debt>0 && a.Debt<=55000000,"project + loan survived");
            int count=a.Journal.Count;c.FinanceDay();Ok(a.Journal.Count==count,"finance idempotent");
            var again=Save(c);
            Ok(again.FieldFor7().Links.Any(l=>l.Affiliate==link.Affiliate && l.Limit==8),"negotiated 8 places retained");
            Ok(again.Window72(U).Single().League=="ВХЛ" && again.Accounts[U].Completion==until &&
                again.Accounts[U].Debt==a.Debt && again.Khl7().Contains(U),"promotion save + ID history");
        }
        static void Shot(Form f,string file)
        {
            f.Show();Application.DoEvents();f.Refresh();
            using(var bmp=new Bitmap(f.ClientSize.Width,f.ClientSize.Height))
            {
                using(var all=new Bitmap(f.Width,f.Height))
                {
                    f.DrawToBitmap(all,new Rectangle(0,0,f.Width,f.Height));
                    var at=f.PointToScreen(Point.Empty);
                    using(var g=Graphics.FromImage(bmp))g.DrawImageUnscaled(all,f.Left-at.X,f.Top-at.Y);
                }
                bmp.Save(Path.Combine(Root,file+".png"),System.Drawing.Imaging.ImageFormat.Png);
            }
            Console.WriteLine(file);
        }
        static void Viewer()
        {
            Func<int,string> path=t=>Path.Combine(Root,"viewer","club-"+t+".xml");
            Directory.CreateDirectory(Path.GetDirectoryName(path(F)));
            var first=Start(F);first.Day=first.NextClubGame().Day-1;Saves.Write(first,path(F));
            using(var o=new Office(path))
            {
                o.Show();Application.DoEvents();
                const System.Reflection.BindingFlags access=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
                var c=(Career)typeof(Office).GetField("game",access).GetValue(o);
                var view=typeof(Office).GetMethod("ViewOfficial",access);
                bool window=false;
                var played=c.AdvanceAsync(make=>(System.Threading.Tasks.Task<PeriodGame>)view.Invoke(o,new object[]{o,make}));
                var end=DateTime.UtcNow.AddSeconds(35);
                while(!played.IsCompleted && DateTime.UtcNow<end)
                {
                    Application.DoEvents();
                    var f=Application.OpenForms.Cast<Form>().FirstOrDefault(w=>w.Text.StartsWith("ВХЛ ·"));
                    if(f==null || window){System.Threading.Thread.Sleep(15);continue;}
                    window=true;Shot(f,"Board");f.Close();
                }
                Ok(played.IsCompleted,"viewer closed");
                played.GetAwaiter().GetResult();
                Ok(window && c.ClubRow7(F,2026).Played==1,"WinForms VHL lineup with loans and result");
            }
        }
        static void Screens()
        {
            using(var pick=new ChooseLeague73(U,true))Shot(pick,"League");
            var c=Start(U);c.Enable7(true);SeedRows(c,U);c.Relief7("bid");
            using(var desk=new LeagueDesk7(c,SystemFonts.MessageBoxFont,f=>f(),null,null,null,null))
            {
                desk.Page(4);
                desk.Controls.OfType<Label>().Single().Text="Тестовая история «Югры» за три сезона. При старте новой карьеры таблица заполняется по мере завершения сезонов.";
                Shot(desk,"License");desk.Page(5);desk.Controls.OfType<Label>().Single().Text="Управление соглашениями для клуба ВХЛ.";Shot(desk,"Partner");
            }
            Func<int,string> path=t=>Path.Combine(Root,"ui","club-"+t+".xml");
            Directory.CreateDirectory(Path.GetDirectoryName(path(U)));Saves.Write(Start(U),path(U));
            using(var o=new Office(path))
            {
                Shot(o,"Office");
                var tabs=(TabControl)typeof(Office).GetField("pages",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(o);
                for(int i=0;i<tabs.TabCount;i++){tabs.SelectedIndex=i;Application.DoEvents();Console.WriteLine(tabs.SelectedTab.Text);}
                using(var f=o.MarketWindow73(1,0))Shot(f,"Market");
            }
        }
        [STAThread] static int Main(string[] args)
        {
            try
            {
                Directory.CreateDirectory(Root);Environment.SetEnvironmentVariable("HOCKEY_HOME",Root);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                Application.EnableVisualStyles();
                string mode=args.FirstOrDefault()??"start";
                if(mode=="market")Market();
                if(mode=="summer")Summer();
            if(mode=="limits")Limits();
            if(mode=="ui")Screens();
            if(mode=="viewer")Viewer();
                if(mode=="game")
                {
                    var c=Start(F);var f=c.NextClubGame();
                    c.Day=f.Day-1;
                    bool viewed=false;
                    c.AdvanceAsync(make=>{var m=make(null);viewed=m.Squad.Count>20 && m.LiveModel;return System.Threading.Tasks.Task.FromResult(m);}).GetAwaiter().GetResult();
                    var g=c.VhlGames.Single(x=>x.Home==96 || x.Away==96);
                    Ok(viewed && g.A!=g.B && c.VhlStats.Any(x=>x.Team==96 && x.Minutes>0) && c.ClubRow7(F,2026).Played==1,"full VHL engine, viewer, table, time");
                    Ok(c.Accounts[f.Home].Journal.Count(x=>x.Capacity>0 && x.Day==f.Day)==1,"one gate");
                }
                if(mode=="start")
                {
                    var c=Start(U);
                    foreach(var t in c.Vhl7())
                    {
                        var pool=c.Players.Where(p=>p.Team==t);
                        Console.WriteLine(Hockey.Clubs[t]+" "+pool.Count()+" "+string.Join("/",Career.FarmRoles.Select(r=>pool.Count(p=>p.Position==r)))+" wages "+c.Payroll(t)+"/"+c.Cap73(t)+" "+c.Status73(t));
                    }
                    Console.WriteLine(c.BudgetText41(U));
                    c.Advance();c=Save(c);
                    Ok(c.Club==U && c.Day==1 && c.NextClubGame()!=null,"VHL day + save");
                }
                return 0;
            }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
        }
    }
}
