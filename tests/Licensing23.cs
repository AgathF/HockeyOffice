using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Drawing;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal static class Licensing23
    {
        [STAThread] static int Main(string[] args)
        {
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            Application.EnableVisualStyles();
            Rosters15.Root=Directory.CreateDirectory("artifacts/licence23-"+Guid.NewGuid().ToString("N")).FullName;
            Environment.SetEnvironmentVariable("HOCKEY_HOME",Rosters15.Root);
            Environment.SetEnvironmentVariable("HOCKEY_FINANCE_RC10",null);
            try
            {
                Console.WriteLine(Rosters15.Root);
                Career.Opening23();
                Career.NewClub23();
                foreach(string file in args)Career.Continue23(file);
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }

    public partial class Career
    {
        static void Desk23(Career c,string file,bool canAsk)
        {
            using(var f=new LeagueDesk7(c,SystemFonts.MessageBoxFont,a=>a(),null,null,null,null))
            {
                f.ShowInTaskbar=false;f.StartPosition=FormStartPosition.Manual;f.Left=-10000;f.Page(0);f.Show();
                ScoutingV2Smoke.Capture(f,Path.Combine(Rosters15.Root,file+"-commission.png"));
                var tabs=f.Controls.OfType<TabControl>().Single();
                var buttons=tabs.SelectedTab.Controls.OfType<FlowLayoutPanel>().SelectMany(p=>p.Controls.OfType<Button>());
                Assert15(buttons.Any(b=>b.Text=="Заявка с поддержкой")==canAsk,"support button "+file+" "+string.Join("/",buttons.Select(b=>b.Text)));
                f.Page(4);
                var grid=tabs.SelectedTab.Controls.OfType<TableLayoutPanel>().Single().Controls.OfType<DataGridView>().Single();
                Assert15(grid.Rows.Count==8 && grid.Rows[1].Cells[1].Value.ToString()==(canAsk?"20%":"—"),"sport share "+file);
                ScoutingV2Smoke.Capture(f,Path.Combine(Rosters15.Root,file+".png"));
            }
        }

        static void Coverage23(Career c)
        {
            var clubs=c.Khl7().Concat(c.Vhl7()).ToArray();
            int count=0;
            foreach(int t in clubs)
            {
                var h=c.Window72(t);
                int key=Registry7.Keys[t],expected=key==99?0:key==88 || key==92?2:3;
                Assert15(h.Length==expected && h.Select(x=>x.Year).SequenceEqual(Enumerable.Range(2026-expected,expected)),
                    "history "+Hockey.Clubs[t]);
                Assert15(h.All(s=>s.Key==key && s.Played>0 && s.Rank>=1 && s.Rank<=s.Teams && s.Archive23 &&
                    s.Mark[1]>=0 && s.Mark.Where((x,i)=>i!=1).All(x=>x<0) && !s.Distress && s.Total<0),"only sport "+Hockey.Clubs[t]);
                count+=h.Length;
            }
            Assert15(count==151 && c.Window72(Nhl82.First).Length==0 && !c.History72.Any(),"no NHL or persisted archive");
            var jugra=c.Window72(Registry7.Slot(105)).Last();
            Assert15(jugra.Rank==2 && jugra.Points==101 && jugra.Played==62 && jugra.SeriesWon==4 &&
                jugra.Mark[1]==90.20,"champion bonus "+jugra.Mark[1]);
            Assert15(c.Window72(12).Last().Points==105 && c.Window72(Registry7.Slot(89)).Last().Points==106 &&
                c.Window72(21).First().Points==56 && c.Window72(Registry7.Slot(96)).First().Points==74,"aliases");
            var missing=new double[]{70,0,-1,50,-1,-1,90};
            double low=Composite72(missing);missing[1]=100;
            Assert15(Math.Abs(Composite72(missing)-low-20)<1e-8 && Shares23(missing)[1]==20 &&
                Math.Abs(Shares23(missing).Sum()-100)<1e-8 && Composite72(new double[]{-1,99,-1,-1,-1,-1,-1})<0,"20% cap");
            var complete=new double[]{93,10,20,50,45,50,50};
            Assert15(Math.Abs(Composite72(complete)-52.05)<1e-8,"unchanged complete score");
            Assert15(IndexText23(74.999)=="<75" && IndexText23(75)=="75.00","display at the threshold");
            Console.WriteLine("PASS 52 clubs, 151 observations, aliases, championship, fixed sport weight");
        }

        internal static void Opening23()
        {
            int t=Registry7.Slot(105);
            var c=Fresh15(t);c.Enable7(true);
            Coverage23(c);
            var v=c.Evaluate7(t);
            var rows=c.Window72(t);var avg=c.Average72(v,rows);
            Console.WriteLine("Opening index {0:F4}, marks {1}, sports {2}",v.Index72,
                string.Join("/",avg.Select(z=>z.ToString("0.00"))),string.Join("/",rows.Select(r=>r.Mark[1])));
            Assert15(v.Seasons72==3 && v.Index72>=75 && avg[0]==85 && avg[1]==rows.Average(s=>s.Mark[1]) &&
                avg[2]<0 && avg[3]>=0 && avg[4]<0 && avg[5]<0 && avg[6]>=0,"opening components");
            Desk23(c,"opening",true);
            bool Order()=>Decision231.Local(c,c.LicenseOrder16("support21")).Ok;
            var order=c.LicenseOrder16("support21");
            Assert15(Decision231.Local(c,order).Ok && !Decision231.Local(c,order).Ok,"first application and stale token");
            var stress=c.Evaluate7(t);
            Assert15(stress.Entry.Requested && !stress.Entry.Approved && !stress.Ready && stress.Entry.Stress.Any(x=>x<0) &&
                c.FundDebt16(t)==0,"a high index cannot bypass the downside");
            c.File7(t).Overdue=5000000;
            var late=c.Evaluate7(t);
            Assert15(late.Index72<75 && !late.Ready && Order() && c.File7(t).Wants && !c.File7(t).Support21 && !Order(),
                "withdraw after rating drops");
            c.File7(t).Overdue=0;
            var ad=c.Offers6(t).Where(d=>d.Covers(2027)).OrderByDescending(d=>d.Annual).First();
            Assert15(c.Sponsor232(c.Local232(),ad,true).Applied && Order(),"sign an in-game offer and reapply");
            var signed=c.Evaluate7(t);
            Console.WriteLine("Offer "+ad.Name+" "+ad.Annual+" until "+ad.Until+" "+Details21(signed.Entry));
            Assert15(signed.Funds>stress.Funds && !signed.Ready && signed.Entry.Stress[2]<0,"no assumed renewal");
            Assert15(Decision231.Local(c,c.LicenseOrder16("economy")).Ok,"economy plan");
            var covered=c.Evaluate7(t);
            Console.WriteLine("Before "+Details21(stress.Entry)+"\nWith sponsor and economy "+Details21(covered.Entry));
            Assert15(covered.Ready && covered.Entry.Approved && covered.Entry.Stress.All(x=>x>=0),"signed commitments and lower costs");
            c=Reload15(c,"applied");
            Assert15(c.History72.Count==0 && c.File7(t).Support21 && c.Evaluate7(t).Index72==covered.Index72,"restart");
            c.HearingDate16(1,15);c.HearingDate16(3,1);c.HearingDate16(3,15);c.HearingDate16(4,15);
            var april=c.Review7Now.Cases.Single(x=>x.Team==t);
            Console.WriteLine("April "+april.Decision+" "+april.Reason+" "+Details21(april.Entry));
            Assert15(c.Review7Now.Plan.K.Except(c.Khl7()).SequenceEqual(new[]{t}) && april.Entry.Approved &&
                c.FundDebt16(t)==0 && !Order(),"2027 April, one slot and no early cash");
            c=Reload15(c,"april");
            c.End20();
            Console.WriteLine("August "+c.SeasonYear+" "+c.LeagueName7(t)+" debt "+c.FundDebt16(t));
            Assert15(c.SeasonYear==2027 && c.Member16(t) && c.Khl7().Length==23 && c.FundDebt16(t)>0 &&
                c.Loans16(t).Single().Parts.Count==4 && c.FundService16(t,2027)==0,"first summer");
            var copy=Reload15(c,"funded");
            Assert15(copy.FundDebt16(t)==c.FundDebt16(t) && copy.Window72(t).All(h=>h.Key==105),"same club after promotion");
            Console.WriteLine("PASS application, downside, arrears, withdrawal, in-game sponsor, cost cut, 2027 promotion, reload");
        }

        internal static void NewClub23()
        {
            int t=Registry7.Slot(99),u=Registry7.Slot(105);
            var c=Fresh15(t);c.Enable7(true);
            var v=c.Evaluate7(t);
            Assert15(v.Seasons72==0 && v.Index72<0 && !Decision231.Local(c,c.LicenseOrder16("support21")).Ok &&
                Decision231.Local(c,c.LicenseOrder16("bid")).Ok,"debutant without an assigned past");
            Desk23(c,"new",false);
            foreach(int id in new[]{88,92})
            {
                int team=Registry7.Slot(id);
                var rows=c.Window72(team);
                var x=c.Evaluate7(team);
                Assert15(rows.Length==2 && x.Seasons72==2 && c.Average72(x,rows)[1]==rows.Sum(h=>h.Mark[1])/2,"two seasons");
            }
            c.HearingDate16(1,15);
            var ai=c.Review7Now.Cases.Single(x=>x.Team==u);
            Assert15(ai.Offered && ai.Entry.Requested && c.File7(u).Support21 && !c.File7(t).Support21 &&
                !c.Vhl7().Where(i=>c.LinkFor73(i)!=null).Any(i=>c.File7(i).Support21),"AI request and farm exclusion");
            // Standings fixture, only for the debut club. Close through the normal
            // season boundary and keep a real observation under its stable key.
            c=Fresh15(t);
            foreach(var game in c.VhlSchedule41(2026).Where(g=>g.Home==99 || g.Away==99).ToArray())
            {
                game.A=2;game.B=1;c.VhlGames.Add(game);
            }
            c.End20();
            var first=c.Window72(t).Single();
            Assert15(first.Year==2026 && first.Played==58 && first.Points==58 && c.Evaluate7(t).Seasons72==1,"one played season");
            var mixed=c.Window72(u);
            Assert15(mixed.Select(h=>h.Year).SequenceEqual(new[]{2024,2025,2026}) && mixed.Count(h=>h.Archive23)==2 &&
                c.Average72(c.Evaluate7(u),mixed)[1]==mixed.Average(h=>h.Mark[1]),"mixed window");
            c=Reload15(c,"first");
            Assert15(c.Window72(t).Single().Mark[1]==first.Mark[1] && c.History72.All(h=>h.Year>=2026),"no duplicated archive");
            c.Window72(t).Single().Mark=Enumerable.Repeat(75d,7).ToArray();
            c.Enable7(true);
            Assert15(c.Evaluate7(t).Index72==75 && Decision231.Local(c,c.LicenseOrder16("support21")).Ok,
                "one played season is sufficient for a request at 75");
            // Model a missed season, a return and a change of league without
            // simulating extra years. No current, future or duplicate row counts.
            var gap=new Season72{Key=105,Year=2027,Played=0,League="ВХЛ"};
            var next=new Season72{Key=105,Year=2028,Played=68,League="КХЛ",Mark=Enumerable.Repeat(80d,7).ToArray()};
            c.History72.AddRange(new[]{gap,next,next});
            c.SeasonYear=2028;
            Assert15(c.Window72(u).Select(h=>h.Year).SequenceEqual(new[]{2025,2026}),"one archive year and a gap");
            c.SeasonYear=2029;
            Assert15(c.Window72(u).Select(h=>h.Year).SequenceEqual(new[]{2026,2028}) &&
                !c.Window72(u).Any(h=>h.Archive23) && c.Window72(u).Last().League=="КХЛ","archive aged out");
            Console.WriteLine("PASS new clubs 0/1/2, AI, mixed seasons, gap, archive expiry");
        }

        internal static void Continue23(string file)
        {
            var c=Saves.Read(file);
            int t=Registry7.Slot(105);
            var v=c.Evaluate7(t);
            Assert15(c.SeasonYear==2026 && !c.History72.Any() && v.Seasons72==3 && v.Index72>=75,"legacy archive lookup");
            var copy=Reload15(c,"continued");
            Assert15(copy.Evaluate7(t).Index72==v.Index72 && !copy.History72.Any(),"legacy save reload");
            Console.WriteLine("PASS pre-RC23 save, archive derived without changes to history");
        }
    }
}
