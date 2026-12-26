using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml.Serialization;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace HockeyOffice
{
    public partial class Career
    {
        static string Status18(Career c,int t)
        {
            var a=c.Office62(t);var b=a.Board17;
            return b.Interim!=null?"trial":c.Post23(t,0)==null?"vacant":"signed";
        }

        static string League18(Career c,int t)=>Nhl82.Is(t)?"NHL":c.Lower7(t)?"VHL":"KHL";

        // Independent, direct reviews of the closest sealed state no later
        // than the end of each run. Some predate game five. No fabricated score.
        internal static void AuditStaff18(string dir)
        {
            Console.WriteLine("world;from;day;slot;league;losses;low35;pay1;min;people;occupied;external;free;contact;consent;affordable;registered;offers;refused;result;sport;deadline;next;cause");
            int count=0;
            foreach(string line in File.ReadLines(Path.Combine(dir,"slumps.txt")))
            {
                var parts=line.Split(' ');
                var c=Saves.Read(Path.Combine(dir,parts[0]+"-"+parts[1]+".xml"));
                int t=int.Parse(parts[2]);
                var a=c.Office62(t);var b=a.Board17;
                int first=a.History17.Count;
                Check17(!c.Managed(t) && c.Post23(t,0)==null && b.Version==2,"expected an AI vacancy");
                var s=c.SnapshotFor62(t);
                int losses=c.Form17For(t).TakeWhile(g=>g.Lost).Count();
                var q=c.SearchCoach18(s,null,0,false);
                var pay=c.CanPayStaff62(s,1);
                c.HeadReview62(s,true);
                var v=b.Vacancy18;
                var records=a.History17.Skip(first).ToArray();
                var sport=records.FirstOrDefault(e=>e.Coach=="поручение" && e.Trigger!="вакансия");
                int entries=a.History17.Count;
                Check17(!c.HeadReview62(s,true) && entries==a.History17.Count,"duplicate");
                Check17(c.Post23(t,0)!=null || v!=null && v.Next>c.Day,"no plan");
                Check17(losses<5 || sport!=null || b.DueGames>0,"slump without a deadline");
                Console.WriteLine(string.Join(";",parts[0],parts[4],c.Day,t,League18(c,t),losses,s.Cash17.Low,pay?1:0,q.Min,
                    q.People,q.Occupied,q.External,q.Free,q.Contact,q.Consent,q.Affordable,q.Registered,
                    v?.Offers??records.Count(e=>e.Trigger=="назначение"),v?.Refused??0,Status18(c,t),
                    sport?.Trigger??"-",sport?.ReviewDue??0,v?.Next??0,v?.Cause??"-"));
                count++;
            }
            Check17(count==33,"sample size");
        }

        internal static void MatrixStaff18(string dir)
        {
            Console.WriteLine("world;year;slot;league;status;low35;pay1;min;people;occupied;external;free;contact;consent;affordable;registered;offers;signed;block");
            foreach(string point in new[]{"N2-0","K2-485","K1-851","K1-1216"})
            {
                var c=Saves.Read(Path.Combine(dir,point+".xml"));
                Console.WriteLine($"SOURCE {point} total={c.PeopleMarket.Count(x=>x.Role==0)} jobs={c.StaffDeals.Count(x=>x.Role==0)} labeled={c.StaffDeals.Count(x=>x.Role==0 && !Named18(x.Name))} graduates={c.Graduates.Count(x=>x.FromId!=null)} eligible={c.Graduates.Count(x=>x.FromId!=null && x.ReadyYear<=c.SeasonYear)} released={c.ReleasedOutside.Count}");
                if(c.Day==0)
                {
                    int old=c.PeopleMarket.Count(x=>x.Role==0);
                    var expanded=Saves.Read(Path.Combine(dir,point+".xml"));
                    expanded.OpeningStaff18();
                    expanded.OpenPool18();
                    int Legacy(Career w)=>w.PeopleMarket.Count(p=>p.Role==0 && (p.Origin==null || p.Origin=="Свободен") &&
                        !w.StaffDeals.Any(d=>d.Name==p.Name));
                    Console.WriteLine($"CONTROL raw={old} legacy={Legacy(c)} expanded={Legacy(expanded)} revised={c.SearchCoach18(c.SnapshotFor62(12),null,0,false).Consent} expandedRevised={expanded.SearchCoach18(expanded.SnapshotFor62(12),null,0,false).Consent}");
                    Check17(!c.PeopleMarket.Any(x=>x.Origin=="МХЛ") && expanded.PeopleMarket.Count(x=>x.Origin=="МХЛ")==30,"old slot isolation");
                }
                // Quote a replacement with actual exit cost at staffed clubs.
                // For vacancies only, take the live decision in office order.
                foreach(int t in c.Playing16.Where(x=>!c.Managed(x)).OrderBy(x=>x))
                {
                    var s=c.SnapshotFor62(t);
                    var head=c.Post23(t,0);
                    string status=Status18(c,t);
                    var q=c.SearchCoach18(s,head,0,false);
                    bool pay=c.CanPayStaff62(s,1);
                    if(head==null)c.HeadReview62(s,true);
                    int hire=head==null && Status18(c,t)=="signed"?1:0;
                    Console.WriteLine(string.Join(";",point,c.SeasonYear,t,League18(c,t),status,s.Cash17.Low,pay?1:0,q.Min,
                        q.People,q.Occupied,q.External,q.Free,q.Contact,q.Consent,q.Affordable,q.Registered,
                        hire+(head==null?c.Office62(t).Board17.Vacancy18?.Offers??0:0),hire,
                        q.Affordable==0?c.StaffBlock18(s,q.Min)??q.Block:"-"));
                }
            }
        }

        static string Fingerprint18(Career c)
        {
            var sb=new StringBuilder();
            var xml=new XmlSerializer(typeof(List<OfficePlan62>));
            using(var output=new StringWriter(sb))xml.Serialize(output,c.Offices62);
            foreach(var d in c.StaffDeals)sb.Append($"{d.Club}/{d.Role}/{d.Name}/{d.Salary}/{d.Until}/{d.Previous}|");
            foreach(int t in c.Offices7)sb.Append($"{t}/{c.Money(t)}/{c.Accounts[t].Unpaid73}/{c.Accounts[t].Journal.Sum(e=>e.StaffCost)}|");
            return sb.ToString();
        }

        internal static void ResumeStaff18(string old,string newer)
        {
            int index=0;
            foreach(var file in new[]{old,newer})
            {
                var c=Saves.Read(file);
                Check17(c.Offices62.Any(a=>a.Board17?.Version==2),"mandate v2");
                c.Advance();
                var copy=Reload15(c,"resume18-"+index++);
                Check17(Fingerprint18(c)==Fingerprint18(copy),"save contents");
                for(int i=0;i<2;i++)
                {
                    c.Advance();copy.Advance();
                    Check17(Fingerprint18(c)==Fingerprint18(copy),"continuous and reload "+c.Day);
                }
                Console.WriteLine("continued "+Path.GetFileName(file)+" through "+c.Day);
            }
        }

        internal static void WindowStaff18()
        {
            Application.EnableVisualStyles();
            var sample=Fresh15(0);
            sample.Day=75;
            sample.StaffRecords.Add(new StaffRecord{Name=sample.HeadName(0),Team=0,Games=48,
                Work18={Example18(0,0,48,54,562)},Trend18={"2025 · 84 (+1)"}});
            foreach(int scale in new[]{100,150})
            using(var window=new ClubWindow232(sample,"staff",action=>action()))
            {
                window.Font=new Font("Segoe UI",9f*scale/100);
                window.Size=scale==100?new Size(960,650):new Size(1220,820);
                window.Show();window.Reload232();Application.DoEvents();
                var panel=window.Panel232;
                int item=panel.Current.Rows.FindIndex(x=>x.Info?.Contains("при прогнозе")==true);
                Check17(item>=0 && panel.Current.Rows[item].Info.Contains("2025 · 84 (+1)"),"season detail and history");
                var grid=panel.Grid;
                grid.Items[item].Selected=true;
                grid.Items[item].Focused=true;
                grid.EnsureVisible(item);
                Application.DoEvents();
                using(var image=new Bitmap(window.Width,window.Height))
                {
                    window.DrawToBitmap(image,new Rectangle(Point.Empty,window.Size));
                    image.Save(Path.Combine(Rosters15.Root,"year-"+scale+".png"));
                }
                window.Close();
            }
            var c=Setup18(0,3500000000);
            PrepareManager18(c);
            foreach(int scale in new[]{100,150})
            {
                using(var window=new ClubWindow232(c,"staff",action=>action()))
                {
                    window.Font=new Font("Segoe UI",9f*scale/100);
                    window.Size=scale==100?new Size(960,650):new Size(1220,820);
                    window.Show();window.Reload232();Application.DoEvents();
                    var panel=window.Panel232;
                    Check17(!window.Modal && panel.Current.Rows.Any(x=>x.Key?.StartsWith("staff/trial-")==true),"modeless trial");
                    var grid=panel.Grid;
                    int item=panel.Current.Rows.FindIndex(x=>x.Key?.StartsWith("staff/invite-")==true);
                    Check17(item>=0,"guest actions");
                    grid.Items[item].Selected=true;
                    grid.Items[item].Focused=true;
                    grid.EnsureVisible(item);
                    Application.DoEvents();
                    using(var image=new Bitmap(window.Width,window.Height))
                    {
                        window.DrawToBitmap(image,new Rectangle(Point.Empty,window.Size));
                        image.Save(Path.Combine(Rosters15.Root,"staff-"+scale+".png"));
                    }
                    window.Close();
                }
            }
            Office.CheckMarket18(c);
        }
    }

    internal partial class Office
    {
        internal static void CheckMarket18(Career c)
        {
            string Slot(int t)=>Path.Combine(Rosters15.Root,"staff-market-"+t+".xml");
            Saves.Write(c,Slot(0));
            using(var ui=new Office(Slot){Opacity=0,ShowInTaskbar=false})
            {
                ui.Show();
                Application.DoEvents();
                ui.Activate(c,Slot(0));
                ui.OpenStaffMarket();
                Application.DoEvents();
                var w=ui.Desks.Single(f=>f.Text=="Рынок тренерского штаба");
                var filter=w.Controls.OfType<ComboBox>().Single();
                var grid=w.Controls.OfType<ListView>().Single();
                var detail=w.Controls.OfType<TextBox>().Single();
                foreach(int i in new[]{7,8,9})
                {
                    filter.SelectedIndex=i;
                    Application.DoEvents();
                    int count=grid.Items.Count;
                    if(i==7 && count!=7 || i==8 && count!=30 || count==0)
                        throw new InvalidDataException("staff filter "+i+" count "+count);
                    foreach(ListViewItem item in grid.Items)
                    {
                        item.Selected=true;
                        item.Focused=true;
                        grid.EnsureVisible(item.Index);
                        Application.DoEvents();
                        if(string.IsNullOrWhiteSpace(detail.Text) || detail.Text=="Выберите специалиста.")
                            throw new InvalidDataException(item.Text);
                        if(i==9 && w.Controls.OfType<Button>().Any(b=>b.Text.StartsWith("Пригласить") && b.Enabled))break;
                    }
                    using(var image=new Bitmap(w.Width,w.Height))
                    {
                        w.DrawToBitmap(image,new Rectangle(Point.Empty,w.Size));
                        image.Save(Path.Combine(Rosters15.Root,"market-"+i+".png"));
                    }
                    Console.WriteLine("filter "+filter.Text+" "+count);
                }
                var name=grid.SelectedItems[0].Text;
                w.Controls.OfType<Button>().Single(b=>b.Enabled && b.Text.StartsWith("Пригласить")).PerformClick();
                Application.DoEvents();
                var confirm=ui.Desks.Single(f=>f.Name=="Confirm14");
                if(confirm.Modal || c.Post23(c.Club,0)!=null)throw new InvalidDataException("confirmation");
                confirm.Controls.OfType<FlowLayoutPanel>().Single().Controls.OfType<Button>()
                    .Single(b=>b.Text=="Подтвердить").PerformClick();
                Application.DoEvents();
                if(c.Post23(c.Club,0)?.Name!=name)throw new InvalidDataException("market hire "+name);
                ui.Exit14();
            }
        }
    }
}
