using System;
using System.IO;
using System.Linq;

namespace HockeyOffice
{
    internal static class StaffV2
    {
        internal static void Run()
        {
            if(string.IsNullOrEmpty(Rosters15.Root))
            {
                Rosters15.Root=Directory.CreateDirectory("artifacts/bench-"+Guid.NewGuid().ToString("N")).FullName;
                Environment.SetEnvironmentVariable("HOCKEY_HOME",Rosters15.Root);
            }
            Career.TestInterimV2();
        }
    }

    public partial class Career
    {
        // Controlled outcomes, not simulated games. Forecast dates, payroll, staff,
        // appointment commands and the persisted career all use the game code.
        internal static void TestInterimV2()
        {
            const int t=2;
            var c=Fresh15(0);
            c.Day=75;
            c.Adjust14(t,3500000000);
            c.Changed62(t);
            var b=c.Office62(t).Board17;
            int target=b.Target;
            var s=c.SnapshotFor62(t);
            s.Games=6;s.Points=0;s.Rank=21;s.Injured=s.Shallow=0;
            int sixth=c.TrialDateV2(t,c.Day+45,s.Games);
            Check17(sixth>c.Day && c.TrialDateV2(t,sixth,s.Games)==0 && c.TrialDateV2(t,sixth+1,s.Games)==sixth,
                "trial needs six games strictly before the expiration morning");
            c.FormTest17(t,6,0);
            string old=c.HeadName(t);
            Check17(!c.HeadReview62(s,true) && c.Office62(t).Warnings==1 && b.DueGames>=11,"initial warning");
            c.Games.Clear();
            Reload15(c,"warning-v2");

            foreach(string key in new[]{"recover","cash","contract","protected","resign","board"})
            {
                var z=Saves.Read(Path.Combine(Rosters15.Root,"warning-v2.xml"));
                z.Day+=14;
                if(key=="cash")z.Adjust14(t,0);
                if(key=="protected")z.Accounts[t].LastBoardReview=z.Day-80;
                if(key=="contract")foreach(var d in z.StaffDeals.Where(d=>d.Club==t && (d.Role==1 || d.Role==2)))d.Until=z.Day+10;
                var office=z.Office62(t);var plan=office.Board17;
                var view=z.SnapshotFor62(t);
                int games=plan.DueGames;
                bool success=key=="recover";
                view.Games=games;view.Points=success?12:0;view.Rank=21;view.Strength=82;view.Injured=view.Shallow=0;
                view.Climate=key=="resign"?-4:0;view.Mood=key=="resign"?40:60;
                z.FormTest17(t,success?6:games,success?6:0);
                long before=z.Money(t);
                var former=z.Post23(t,0);
                long cost=StaffPay30.Cash(z.Severance62(former));
                int count=z.Accounts[t].Journal.Count;
                bool changed=z.HeadReview62(view,true);
                Console.WriteLine("staff-v2 synthetic "+key+" "+old+" => "+z.HeadName(t)+" cost "+(before-z.Money(t))+" goal "+target);
                if(key!="resign" && key!="board")
                {
                    Check17(!changed && z.HeadName(t)==old && plan.Interim==null && z.Money(t)==before,"no change "+key);
                    Check17(success?office.Warnings==0:office.Warnings==2,"review "+key);
                    continue;
                }

                var trial=plan.Interim;
                var now=z.Post23(t,0);
                Check17(changed && now!=null && trial!=null && z.ValidInterimV2(t,plan) && plan.Coach==now.Name &&
                    z.HeadName(t)==trial.Name && z.Head(t).Role==0 && z.CurrentStaff41(t,0).Role==0 &&
                    z.NamedStaff41(trial.Name).Role==trial.Role && plan.Style==z.ClubStyle(t) && office.Warnings==0 && plan.DueGames==games+6 &&
                    plan.Target==target && z.StaffDeals.Count(d=>d.Name==trial.Name)==1,"interim job");
                var record=office.History17.Single(x=>x.Trigger=="назначение и. о.");
                Check17(record.Amount==-cost && record.Reason.Contains(key=="resign"?"заявление тренера":"решение клуба"),"cause and fee");
                var replacement=z.PeopleMarket.First(p=>p.Role==0 && z.StaffAvailability232(t,p,null)==null);
                Check17(!z.Hire232(z.Computer232(t),replacement,null,z.Request23(replacement,null),z.Fee23(replacement,null,t),true).Applied &&
                    !z.Contract232(z.Computer232(t),now,true,true).Applied &&
                    !z.Interim232(z.Computer232(t),view,former,now,false,true).Applied &&
                    !z.Interim232(z.Computer232(0),view,former,now,false,true).Applied &&
                    !z.HeadReview62(view,true) && before-z.Money(t)==cost && z.Accounts[t].Journal.Count==count+1,"one seat, one charge");
                z.Games.Clear();
                if(key=="resign")
                {
                    z.Day=trial.Until;
                    z.Changed62(t);
                    z.ReviewBench();
                    Check17(plan.Interim==null && z.Post23(t,trial.Role)==now,"deadline");
                    continue;
                }
                var copy=Reload15(z,"acting-v2");
                Check17(copy.ValidInterimV2(t,copy.Office62(t).Board17) && copy.HeadName(t)==trial.Name && copy.Head(t).Role==0,"interim reload");
                string result(Career career,bool recover)
                {
                    var a=career.Office62(t);var agenda=a.Board17;
                    var original=career.Post23(t,0);
                    decimal originalSalary=original.Salary;
                    int originalEnd=original.Until;
                    string path="";
                    int first=games;
                    for(int i=1;i<=2;i++)
                    {
                        career.Day=agenda.ReviewDue;
                        var state=career.SnapshotFor62(t);
                        state.Games=first+i*6;state.Points=recover?i*10:0;
                        career.HeadReview62(state,true);
                        Check17(agenda.Target==target && a.Warnings==0,"target and independent trial");
                        path+=$" {6*i} games, {state.Points} pts, goal {target}, {career.HeadName(t)}, paid {before-career.Money(t)}, entries {career.Accounts[t].Journal.Count-count}";
                        if(recover && i==1)
                        {
                            Check17(agenda.Interim!=null && agenda.DueGames==games+12 && before-career.Money(t)==cost,"one extension");
                            continue;
                        }
                        var back=career.Post23(t,trial.Role);
                        Check17(agenda.Interim==null && career.HeadName(t)!=old &&
                            career.StaffDeals.Count(d=>d.Name==trial.Name)==1,"one post after interim");
                        if(recover)
                            Check17(back==null && career.HeadName(t)==trial.Name && before-career.Money(t)>cost &&
                                career.NamedStaff41(trial.Name).Role==0,"successful interim succeeds dismissed head");
                        else
                            Check17(back==original && back.Name==trial.Name && back.Salary==originalSalary &&
                                back.Until==originalEnd,"unsuccessful assistant returns");
                        break;
                    }
                    Console.WriteLine("staff-v2 synthetic continuation"+path);
                    return path;
                }
                Check17(result(z,true)==result(copy,true),"interim continuous vs reloaded");
                result(Saves.Read(Path.Combine(Rosters15.Root,"acting-v2.xml")),false);
            }
        }
    }
}
