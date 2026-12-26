using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Collections.Generic;
using System.Windows.Forms;
using static CoopChecks;
using static HockeyOffice.CheckClub23;

namespace HockeyOffice
{
    internal static class Staff30
    {
        [STAThread] static int Main(string[] args)
        {
            CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo("ru-RU");
            Console.OutputEncoding=System.Text.Encoding.UTF8;
            var root=Rosters15.Root=Directory.CreateDirectory("artifacts/rates30-"+Guid.NewGuid().ToString("N")).FullName;
            Environment.SetEnvironmentVariable("HOCKEY_HOME",root);
            Environment.SetEnvironmentVariable("HOCKEY_FINANCE_RC10",null);
            Console.WriteLine(root);
            Application.EnableVisualStyles();
            try
            {
                if(args.Length==0 || args[0]=="pay")Career.StaffContracts30();
                if(args.Length==0 || args[0]=="school")Career.SchoolTest30();
                if(args.Length==0 || args[0]=="trial")Career.TrialTest30();
                if(args.Length==0 || args[0]=="bids")Bids(root);
                if(args.Length>0 && args[0]=="replay")
                    for(int i=1;i<args.Length;i+=2)
                        Saves.Read(Path.GetFullPath(args[i])).ReplayStaff30(int.Parse(args[i+1]));
                if(args.Length>0 && args[0]=="old")
                    foreach(string path in args.Skip(1))Career.ReadStaff30(path);
                if(args.Length>0 && args[0]=="interim")StaffV2.Run();
                Console.WriteLine("PASS Staff30");
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }

        // Two seats on the local model. No guest client or network transport.
        static void Bids(string root)
        {
            var people=People(2);
            using(var session=Session.Create(Path.Combine(root,"host.hcoop"),2,false,people,42191))
            {
                var c=session.Model;
                var chairs=new[]{session.Enter(0,people[0].Pin),session.Enter(1,people[1].Pin)};
                var p=StaffCandidate.Pool.First(q=>q.Role==5 && q.Price==6);
                long[] before={c.Money(0),c.Money(1)};
                for(int i=0;i<2;i++)
                {
                    var seat=chairs[i];
                    var row=Read(session,seat,"market",p.Name).Rows.Single(x=>x.Cells[0]==p.Name);
                    Check(row.Fields[0].Tenths30 && row.Fields[2].Max==9,"wire bounds");
                    var command=Choose(session,seat,row,6,0,i==0?1:2);
                    Send(session,seat,command);
                    Check(Send(session,seat,command).Repeat && c.Money(i)==before[i],"one bid, no prepayment");
                    var view=Read(session,seat,"staff",p.Name);
                    Check(view.Rows.Count(r=>r.Cells[0]=="Моя заявка")==1 &&
                        view.Rows.All(r=>!r.Cells.Contains(i==0?"6,2":"6,1")),"other salary private");
                }
                Check(c.StaffBids23.Count==2 && c.StaffBids23.Sum(b=>b.Salary)==12.3m,"fractional bids");
                var loaded=Career.ReloadBids30(c);
                Check(loaded.StaffBids23.Count==2 && loaded.StaffBids23.Sum(b=>b.Salary)==12.3m,"saved bids");
                foreach(var world in new[]{c,loaded})
                {
                    world.ResolveStaff23();world.ResolveStaff23();
                    Check(world.Post23(1,5)?.Salary==6.2m && world.Money(0)==before[0] &&
                        before[1]-world.Money(1)==6200000 && world.StaffBids23.Count==0,"higher fractional offer wins once");
                }
                Console.WriteLine("PASS two local bids 6.1 and 6.2, privacy, reload and settlement");
            }
        }
    }

    public partial class Career
    {
        internal static Career ReloadBids30(Career c)=>Reload15(c,"pending");
        static void Require30(bool ok,string text)
        {
            if(!ok)throw new InvalidDataException(text);
            Console.WriteLine("OK "+text);
        }

        static IEnumerable<Control> Controls30(Control c)
        {
            foreach(Control child in c.Controls)
            {
                yield return child;
                foreach(var a in Controls30(child))yield return a;
            }
        }
        static int[] Edit30(ClubRow23 row,decimal salary)
        {
            using(var form=new ClubEdit23(row))
            {
                var pay=Controls30(form).OfType<NumericUpDown>().Single(n=>n.DecimalPlaces==1);
                pay.Value=salary;
                Require30(pay.Increment==.1m && pay.Text.Contains(","),"ru-RU editor "+pay.Text);
                var result=form.Values();
                var choice=Controls30(form).OfType<ComboBox>().FirstOrDefault();
                if(choice!=null){choice.SelectedIndex=0;Require30(!pay.Enabled,"no editable pay on dismissal");}
                return result;
            }
        }

        internal static void StaffContracts30()
        {
            var c=Fresh15(0);
            var p=StaffCandidate.Pool.First(x=>x.Role==5 && x.Price==6);
            long start=c.Money(0),cap=c.AnnualWages(0);
            var row=ClubBoard23.Read232(c.Local232(),"market",c.SeasonYear,p.Name,0).Rows.Single(x=>x.Cells[0]==p.Name);
            var order=Order.ClubLocal231(c,row.Key,Edit30(row,12.7m));
            var preview=ClubBoard23.Decision232(c.Local232(),row.Key,order.ClubFields231(),false);
            Require30(preview.Ok && preview.Cost==12700000 && c.Money(0)==start,preview.Text);
            Require30(!c.Hire232(c.Local232(),p,null,6.12m,0,true).Applied &&
                !c.Hire232(c.Local232(),p,null,5.9m,0,true).Applied &&
                !ClubBoard23.Decision232(c.Local232(),row.Key,new[]{6,0,10,0,0,0},true).Ok &&
                !c.Hire232(c.Computer232(0),p,null,6.2m,0,true).Applied &&
                !c.Hire232(c.Computer232(Nhl82.First),p,null,6.2m,0,true).Applied &&
                c.Money(0)==start,"grid, floor, digit, authority, NHL");
            var answer=Decision231.Local(c,order);
            Require30(answer.Ok && Decision231.Local(c,order).Repeat && start-c.Money(0)==12700000 &&
                c.Post23(0,5).Salary==12.7m && cap==c.AnnualWages(0),"one payment "+answer.Text);
            c=Reload15(c,"staff");
            var d=c.Post23(0,5);
            Require30(c.Storage21==3 && d.Salary==12.7m && c.Exit23(d)==4.5m,"exact contract and severance");
            d.Salary=12.71m;
            bool rejected=false;
            try{c.ValidateStaff30();}catch(InvalidDataException){rejected=true;}
            Require30(rejected,"reject invalid precision on disk");
            d.Salary=12.7m;
            var work=ClubBoard23.Read232(c.Local232(),"staff",c.SeasonYear,p.Name,0).Rows.Single(r=>r.Key?.StartsWith("staff/contract-")==true);
            var renew=Order.ClubLocal231(c,work.Key,Edit30(work,13.2m));
            Require30(!c.Contract232(c.Local232(),d,true,true,12.6m).Applied &&
                Decision231.Local(c,renew).Ok && Decision231.Local(c,renew).Repeat && d.Salary==13.2m &&
                start-c.Money(0)==25900000 && d.Until==c.Day+730,"one 13.2 extension");
            c=Reload15(c,"renew");
            d=c.Post23(0,5);
            Require30(c.BaseStaff30(d)==12.7m && c.Exit23(d)==9.1m,"both rates count once for severance");
            Require30(!c.Contract232(c.Local232(),d,true,true).Ok &&
                c.Contract232(c.Local232(),d,false,true).Applied && start-c.Money(0)==35000000 &&
                !c.Contract232(c.Local232(),d,false,true).Applied && c.Post23(0,5)==null &&
                c.AnnualWages(0)==cap,"dismissal 9.1 once, cap unchanged");
            c=Fresh15(22);
            int t=c.Club;
            var rookie=new StaffCandidate("Тестовый помощник",2,64,3,1){ReadyYear=c.SeasonYear,FromId="fixture-30",Certified9=true};
            c.Graduates.Add(rookie);
            c.RemoveStaff232(c.Post23(t,2));
            c.Adjust14(t,799999);
            Require30(c.Request23(rookie,null)==.8m && !c.Hire232(c.Local232(),rookie,null,.8m,0,true).Ok,"one rouble short");
            c.Adjust14(t,800000);
            var ok=c.Hire232(c.Local232(),rookie,null,.8m,0,true);
            Require30(ok.Applied && c.Money(t)==0 && c.Renewal232(c.Post23(t,2))==.8m && c.Exit23(c.Post23(t,2))==.3m,ok.Text);
            c=Reload15(c,"entry");
            Require30(c.Post23(t,2).Salary==.8m,"rookie contract reload");
            var ai=Fresh15(0);
            long original=0,revised=0;
            int counts=0;
            foreach(var job in ai.StaffDeals.Where(x=>ai.Lower7(x.Club) && x.Role>0 && x.Role<=3))
            {
                var q=ai.NamedStaff41(job.Name);
                if(q==null || !StaffPool18.Rows.ContainsKey(q.Name))continue;
                original+=q.Price*1000000L;revised+=StaffPay30.Cash(ai.Renewal232(job));counts++;
            }
            Require30(counts>50 && revised<original,"VHL assistant quotes, count "+counts+", old "+original+", new "+revised);
            var target=ai.StaffDeals.First(x=>x.Club==22 && x.Role==1);
            ai.Adjust14(22,3500000000);ai.Changed62(22);
            long money=ai.Money(22);
            decimal rate=ai.Renewal232(target);
            var extension=ai.Contract232(ai.Computer232(22),target,true,true);
            Require30(extension.Applied && rate%1!=0 && money-ai.Money(22)==rate*Million41,"AI renewal "+extension.Text);
        }
        internal static void SchoolTest30()
        {
            var c=Fresh15(0);
            var opening=c.SchoolHeads30();
            Require30(opening.Count==30 && opening.Values.All(x=>x.SchoolPay30>=15 && x.SchoolPay30<=50),
                "MHL existing head posts "+opening.Count);
            var active=opening.Values.First();
            c.ReleasedOutside.Add(active.Name);
            Require30(!c.SchoolHeads30().ContainsKey(active.School),"no school pay after pro move");
            c.ReleasedOutside.Remove(active.Name);
            var keeper=new StaffCandidate("Проверка вратарей",3,75,3,1){ReadyYear=c.SeasonYear,FromId="school-30",Certified9=true};
            Require30(c.SchoolRate30(keeper,0)==33 && c.SchoolRate30(keeper,1)==8 &&
                c.SchoolRate30(keeper,2)==8,"school head and beginner bands");
            c.Experience9(keeper).Years=3;
            Require30(c.SchoolRate30(keeper,1)==13 && c.SchoolLimit30(-1)==50,"school goalie and independent budget");
            c.ClassJobs9=0;
            for(int i=0;i<380;i++)
            {
                var p=new StaffCandidate("Школа тест "+i,i%4,71+i%13,3,0){
                    FromId="school-"+i,ReadyYear=c.SeasonYear-4,Certified9=true,CoachBirth9=1985,PriorHead9=true
                };
                c.Graduates.Add(p);
                var r=c.Experience9(p);
                r.Years=3;
            }
            c.SchoolSpent41[0]=6;
            Require30(c.SchoolLimit30(0)==54,"funding shared by two schools");
            long start=c.Money(0);
            int entries=c.Accounts[0].Journal.Count;
            c.PlaceMentors9();
            int count=c.Jobs9.Count(j=>j.SchoolPay30>0);
            c.PlaceMentors9();
            var jobs=c.Jobs9.Where(j=>j.SchoolPay30>0).ToArray();
            Require30(count>20 && jobs.Length==count && jobs.Select(j=>j.FromId).Distinct().Count()==count &&
                c.SchoolPayroll30().GroupBy(j=>j.School).All(g=>g.Count(j=>j.Post==0)<=1 && g.Sum(j=>j.SchoolPay30)<=g.First().SchoolLimit30) &&
                c.Money(0)==start && c.Accounts[0].Journal.Count==entries,"school appointments "+count+", budget and no second debit");
            var owned=jobs.First(j=>j.Slot>=0);
            var copy=Reload15(c,"schools");
            Require30(copy.SchoolPayroll30().Sum(j=>j.SchoolPay30)==c.SchoolPayroll30().Sum(j=>j.SchoolPay30) &&
                copy.Jobs9.Sum(j=>j.SchoolPay30)==jobs.Sum(j=>j.SchoolPay30) &&
                !copy.PeopleMarket.Any(p=>p.FromId==owned.FromId),"school contracts reload and no simultaneous job");
            var panel=ClubBoard23.Read232(copy.Local232(),"staff",copy.SeasonYear,"",0);
            Require30(panel.Rows.Count(r=>r.Cells[0]=="Наставники")==c.SchoolPayroll30().Where(j=>j.Slot==0).Select(j=>j.School).Distinct().Count() &&
                !panel.Rows.Any(r=>r.Info.Contains(jobs.First(j=>j.Slot!=0).Name+" · ")),"own school only");
        }

        internal static void TrialTest30()
        {
            var c=Setup18(0,3500000000);
            Require30(TrialCost18(12)==1.5m && TrialCost18(12,true)==2m,"45 days exact grid and legacy");
            var p=c.TrialList18(c.SnapshotFor62(0)).First(q=>TrialCost18(c.TrialRate18(q))%1!=0);
            decimal rate=c.TrialRate18(p);
            long start=c.Money(0);
            var trial=c.Invite18(c.Local232(),p,true);
            Require30(trial.Applied && trial.Cost==Math.Ceiling(rate*450/365)*100000 &&
                c.Money(0)==start-trial.Cost && c.Calendar18(0).HeadPlan==rate*Million41-trial.Cost,trial.Text);
            var copy=Reload15(c,"trial");
            // A whole-million guarantee prepaid by a previous version must
            // not be reduced at load or charged a second time on approval.
            var legacy=Reload15(c,"legacy-control");
            var old=legacy.Office62(0).Board17.Interim;
            old.Fine30=false;
            decimal paid=TrialCost18(rate,true);
            long extra=StaffPay30.Cash(paid-old.Advance);
            old.Advance=paid;
            legacy.Post(0,new ClubEntry{Day=legacy.Day,StaffCost=extra,Description="Test previous advance"});
            legacy.Storage21=1;
            legacy=Reload15(legacy,"legacy-paid");
            Require30(legacy.Storage21==1 && legacy.StaffNeed18(0)==rate-paid,"legacy advance retained");
            Period18(legacy,0,10);
            Require30(legacy.Promote18(legacy.Local232(),legacy.SnapshotFor62(0),p.Name,true).Applied &&
                legacy.Money(0)==start-rate*Million41,"legacy credit exactly once");
            Period18(copy,0,10);
            var ok=copy.Promote18(copy.Local232(),copy.SnapshotFor62(0),p.Name,true);
            Require30(ok.Applied && copy.Money(0)==start-rate*Million41 && copy.StaffNeed18(0)==0 &&
                !copy.Promote18(copy.Local232(),copy.SnapshotFor62(0),p.Name,true).Applied,"advance credited "+ok.Text);
            Period18(c,0,0);
            Require30(c.Money(0)==start-trial.Cost && c.Post23(0,0)==null,"no second debit if failed");
        }

        internal void ReplayStaff30(int end)
        {
            int start=Day;
            var old=StaffDeals.ToDictionary(d=>d.Club+"/"+d.Role,d=>d.Name+"/"+d.Until);
            while(Day<end)
            {
                int today=Day;
                Advance();
                if(Day!=today+1)throw new InvalidDataException("Stopped on "+today);
            }
            var lower=StaffDeals.Where(d=>Lower7(d.Club) && d.Salary>0 &&
                (!old.TryGetValue(d.Club+"/"+d.Role,out string prior) || prior!=d.Name+"/"+d.Until)).ToList();
            var copy=Reload15(this,"after-"+start);
            Require30(copy.StaffDeals.Select(d=>d.Salary).SequenceEqual(StaffDeals.Select(d=>d.Salary)) &&
                copy.Offices7.All(t=>copy.AnnualWages(t)==AnnualWages(t)) &&
                copy.Jobs9.Sum(j=>j.SchoolPay30)==Jobs9.Sum(j=>j.SchoolPay30),
                "days "+start+"-"+end+" VHL new or renewed "+lower.Count+", fractional "+lower.Count(d=>d.Salary%1!=0)+
                ", below 1 "+lower.Count(d=>d.Salary<1)+", mentors "+Jobs9.Count(j=>j.Year==SeasonYear && j.SchoolPay30>0)+
                ", reload and payroll");
        }

        internal static void ReadStaff30(string path)
        {
            var c=Saves.Read(Path.GetFullPath(path));
            int version=c.Storage21;
            var copy=Reload15(c,"import-"+version);
            Require30(copy.StaffDeals.Select(d=>d.Salary).SequenceEqual(c.StaffDeals.Select(d=>d.Salary)) &&
                copy.Offices7.All(t=>copy.AnnualWages(t)==c.AnnualWages(t)),"load and rewrite HM46/"+version+" day "+c.Day);
        }
    }
}
