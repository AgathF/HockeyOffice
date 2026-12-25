using System;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        internal static void TestRealDatesV2(string file,int start,int finish)
        {
            var c=Saves.Read(file);
            const int team=12;
            var dates=c.RegularDatesV2(team);
            Check17(c.Room==null && c.Day==start && dates.Length==68,"source");
            int n=c.Office62(team).History17.Count;
            int windows=0;
            for(int i=start+1;i<=finish;i++)
            {
                Career reload=i==205?Reload15(c,"K1-day204"):null;
                c.Advance();
                Check17(c.Day==i,"one regular advance");
                var a=c.Office62(team);
                foreach(var e in a.History17.Skip(n))
                {
                    if(e.DueGames>0)
                    {
                        Check17(e.DueGames<=dates.Length && e.ReviewDue==dates[e.DueGames-1],"history calendar");
                        windows++;
                    }
                    Console.WriteLine("real "+e.Day+" "+e.Trigger+" "+e.Coach+" games "+e.Games+" -> "+e.DueGames+" day "+e.ReviewDue);
                }
                n=a.History17.Count;
                if(reload!=null)
                {
                    reload.Advance();
                    Check17(Products17(c)==Products17(reload) && a.Board17.DueGames==reload.Office62(team).Board17.DueGames &&
                        a.Board17.Decision==reload.Office62(team).Board17.Decision &&
                        c.Offices7.All(t=>c.Accounts[t].Journal.Count==reload.Accounts[t].Journal.Count),"real date replay");
                }
            }
            var b=c.Office62(team).Board17;
            c.Validate65();
            Check17(finish<dates.Last() || b.DueGames==0,"no future regular games");
            Console.WriteLine("PASS real dates "+start+" -> "+finish+" checked records with deadlines "+windows);
        }

        internal static void TestDatesV2()
        {
            // Real opening calendar. Controlled standings and prior results, no simulated full season.
            const int t=12;
            var c=Fresh15(0);
            var dates=c.RegularDatesV2(t);
            Check17(dates.Length==68 && dates[54]==192 && dates[58]==205 && dates[59]==207,"K1 calendar");
            var a=c.Office62(t);var b=a.Board17;
            b.Target=3;a.Manager.Patience=10;
            void review(int played,bool morning)
            {
                c.Day=morning?dates[played]-1:dates[played-1];
                c.FormTest17(t,10,0);
                if(morning)c.Day++;
                c.Changed62(t);
                var s=c.SnapshotFor62(t);
                s.Games=played;s.Rank=21;s.Points=18;s.Injured=s.Shallow=0;s.Strength=82;
                b.LastDiscussion=-100;b.LastGame=-1;b.DueGames=b.Required=0;a.Warnings=0;
                c.HeadReview62(s,true);
                Console.WriteLine("deadline "+played+" day "+c.Day+" => game "+b.DueGames+" day "+b.ReviewDue);
                c.Games.Clear();
            }
            review(54,true);
            Check17(b.DueGames==59 && b.ReviewDue==205 && b.Required==6 && a.Warnings==1,"today is still ahead");
            int entries=a.History17.Count;
            c.Day=204;
            var z=Reload15(c,"warning-eve-v2");
            Check17(z.Office62(t).Board17.ReviewDue==205,"deadline on reload");
            b.Version=1;b.ReviewDue=207;
            var old=Reload15(c,"warning-eve-v1");
            Check17(old.Office62(t).Board17.ReviewDue==205 && old.Office62(t).History17.Count==entries,"repair RC17 deadline");
            b.Version=2;b.ReviewDue=205;
            foreach(var world in new[]{c,z,old})
            {
                world.Day=205;world.FormTest17(t,1,6);world.Changed62(t);
                var s=world.SnapshotFor62(t);
                s.Games=59;s.Points=26;s.Rank=11;
                world.HeadReview62(s,true);
                var office=world.Office62(t);
                Check17(office.Warnings==0 && office.Board17.DueGames==0 &&
                    office.History17.Last().Trigger=="срок проверки" && office.History17.Last().Day==205,"same deadline action");
            }
            review(55,false);
            Check17(b.DueGames==60 && b.ReviewDue==207,"today has finished");
            review(67,true);
            Check17(b.DueGames==68 && b.ReviewDue==dates.Last(),"last game is available");
            review(68,false);
            Check17(a.Warnings==0 && b.DueGames==0 && b.ReviewDue==0 && b.Required==0,"no game 69");
            b.Version=1;b.DueGames=69;b.WarningGames=68;b.Required=2;a.Warnings=1;
            var beyond=Reload15(c,"impossible-v1").Office62(t);
            Check17(beyond.Warnings==0 && beyond.Board17.DueGames==0,"old unreachable warning closed");
        }
    }
}
