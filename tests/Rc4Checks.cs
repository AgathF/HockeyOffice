using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Drawing;
using System.Windows.Forms;
using System.Reflection;

namespace HockeyOffice
{
    internal partial class Office
    {
        internal void CheckProfileRc4(string dir)
        {
            var c=game;
            var buyer=c.Club;
            Rc4Checks.Check(buyer==NhlRules82.Team("DET") && c.Date==new DateTime(2026,8,1),"Detroit on 1 August");
            if(c.Players.Count(x=>x.Team==buyer)>=23)
                Rc4Checks.Check(c.Players.Where(x=>x.Team==buyer).OrderBy(x=>x.Overall).ToArray()
                    .Any(x=>c.LocalCap82("send",x.Id)==null),"local roster vacancy");
            var list=c.InternationalDesk85().Players;
            var rights=list.First(x=>x.CanRights && !x.CanOffer && c.Players.Contains(c.FindPro(x.Id)));
            var target=c.FindPro(rights.Id);
            Rc4Checks.Check(OfferIssue36(target)==null && DealCaption36(target).Contains("права") &&
                c.CanNegotiate85(target,buyer)!=null && c.CanNegotiate85(target,buyer,true)==null,"rights before signature");
            var scout=ScoutProfile.Market.First(s=>c.EmployedThrough(s)>c.Day);
            var row=list.Where(r=>r.CanOffer && !r.Entry && r.Fee>0 && r.Wage>=10 && r.Wage<60)
                .OrderBy(r=>r.Wage).ThenBy(r=>r.Id).First(r=>{
                    var x=c.FindPro(r.Id);
                    return x.Position!="Вратарь" && !c.IsForeign(x) && c.AssignmentIssue(x,scout)==null &&
                        c.CanClose85(x,buyer,r.Fee,r.Wage,r.Years,r.Role,false,c.Date.AddDays(2))==null;
                });
            var p=c.FindPro(row.Id);
            int seller=p.Team;
            var initial=c.Rating36(p);
            int width=Scouting36Checks.Spread(c.View31(p));
            OpenProfile(p);
            Application.DoEvents();
            var profile=Desks.Single(f=>f.Name=="PlayerProfile36" && (string)f.Tag==p.Id);
            ((Button)profile.Controls.Find("ProfileScout36",true).Single()).PerformClick();
            Application.DoEvents();
            var panel=Desks.Single(f=>f.Name=="ScoutPickerV2");
            ((Button)panel.Controls.Find("AssignV2",true).Single()).PerformClick();
            Application.DoEvents();
            var task=c.PendingV2(p);
            Rc4Checks.Check(task!=null && task.Cost36==0 && task.PlayerId==row.Id,"profile -> assignment: "+p.Name);
            c.Day=task.ReadyDay;
            c.ScoutMorning36();
            RefreshDesks();
            var report=(Button)profile.Controls.Find("ProfileReport36",true).Single();
            Rc4Checks.Check(report.Enabled && task.Scan31.Club==buyer && Scouting36Checks.Spread(c.View31(p))<width,
                "profile -> report: "+initial+" -> "+c.Rating36(p));
            report.PerformClick();
            Application.DoEvents();
            var sheet=Desks.Single(f=>f.Name=="ScoutReportV2");
            var talk=(Button)sheet.Controls.Find("ReportNegotiation36",true).Single();
            Rc4Checks.Check(talk.Visible && talk.Enabled && OfferIssue36(p)==null,"report -> negotiation");
            ScoutingV2Smoke.Capture(sheet,Path.Combine(dir,"Report.png"));
            Order command=null;
            Exception failure=null;
            using(var t=new Timer{Interval=140})
            {
                t.Tick+=(sender,e)=>{
                    var editor=Application.OpenForms.OfType<InternationalWindow85>().SingleOrDefault();
                    if(editor==null)return;
                    t.Stop();
                    try
                    {
                        T Field<T>(string name)=>(T)typeof(InternationalWindow85)
                            .GetField(name,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(editor);
                        Field<Button>("quote").PerformClick();
                        command=editor.ContractOrder36();
                        Rc4Checks.Check(command!=null && command.Target==p.Id && command.Amount==row.Wage &&
                            command.Fee==row.Fee && Field<Label>("notice").Text.Contains(p.Name),"focused player and quoted USD terms");
                        ScoutingV2Smoke.Capture(editor,Path.Combine(dir,"Market.png"));
                        editor.Size=new Size(880,655);ScoutLayoutV2.Zoom(editor,1.25f);Application.DoEvents();
                        Rc4Checks.Check(Field<Button>("offer").Visible && Field<Button>("offer").Enabled &&
                            editor.ContractOrder36().Target==p.Id,"compact layout, 125% controls");
                        ScoutingV2Smoke.Capture(editor,Path.Combine(dir,"Market125.png"));
                    }
                    catch(Exception ex){failure=ex;}
                    finally{editor.Close();}
                };
                t.Start();talk.PerformClick();
            }
            if(failure!=null)throw failure;
            if(command==null)throw new InvalidDataException("editor missing");
            var status=Decision231.Local(c,command);
            Rc4Checks.Check(status.Ok && c.InternationalBids85.Single(x=>x.Player==p.Id).Approved,status.Text);
            long prior=c.Money(buyer),other=c.Money(seller);
            c.Day+=2;c.ResolveInternational85();c.ResolveInternational85();
            Change(()=>"");
            Scouting36Checks.Estimated(c,p);
            Rc4Checks.Check(p.Team==buyer && p.Signed && !talk.Visible &&
                c.CapView82(buyer).Rows.Single(x=>x.Id==p.Id).Active &&
                c.Money(buyer)==prior-Career.Cost85(buyer,command.Fee) && c.Money(seller)==other+Career.Cost85(seller,command.Fee) &&
                c.People84().Single(x=>x.Id==p.Id)==p && c.Transactions41.Count(x=>x.Player==p.Id)==1 &&
                c.AgentOffers.All(x=>x.PlayerId!=p.Id) && c.PendingV2(p)==null &&
                c.LeadingV2(p,true)?.Scan31==task.Scan31 && !c.InternationalDesk85().Players.Any(x=>x.Id==p.Id),
                p.Name+" "+Hockey.Clubs[seller]+" -> "+Hockey.Clubs[buyer]+" rating "+c.Rating36(p)+
                " fee "+command.Fee+" RUBm / "+command.Amount*100000L+" USD");
            var restored=Saves.Read(activeSave);
            Rc4Checks.Check(restored.People84().Single(x=>x.Id==p.Id).Team==buyer &&
                restored.Transactions41.Count(x=>x.Player==p.Id)==1,"local save after signing");
            CloseDesks();
        }
    }

    // Prepared local states only. No listeners or match series.
    internal static class Rc4Checks
    {
        internal static void Check(bool ok,string detail)
        {
            if(!ok)throw new InvalidDataException(detail);
            Console.WriteLine("PASS "+detail);
        }

        static void Intelligence()
        {
            var c=Career.NewOffice31(14,8521,true);
            Scouting36Checks.Estimated(c,c.Players.First(x=>x.Team==c.Club && x.Position=="Вратарь"));
            var p=c.Players.First(x=>x.Team==c.Club && x.Position!="Вратарь" && x.AgeIn(2026)<25 && x.Overall<87);
            int buyer=NhlRules82.Team("DET"),other=NhlRules82.Team("SEA");
            c.PublicBand36(p,out int lo,out int hi);
            double prior=c.MarketRating36(buyer,p);
            double gain=c.ExpectedGain85(p,buyer,prior);
            var desk=new AiDesk36{Club=buyer};
            c.AiScouts36.Add(desk);
            var r=new Report{PlayerId=p.Id,ReadyDay=c.Day+1,Scan31=ScoutSlice31.Make(p,c.Day,buyer,2)};
            r.Scan31.FutureLow=94;r.Scan31.FutureWidth=3;
            desk.Reports.Add(r);
            Check(prior==(lo+hi)*.5 && c.AiReport36(buyer,p)==null &&
                c.MarketRating36(buyer,p)==prior && c.ExpectedGain85(p,buyer,prior)==gain,"no pending AI evidence");
            r.ReadyDay=c.Day;
            r.Scan31.Club=other;
            Check(c.AiReport36(buyer,p)==null && c.MarketRating36(buyer,p)==prior &&
                c.ExpectedGain85(p,buyer,prior)==gain,"ignore another club's report");
            r.Scan31.Club=buyer;
            double rating=c.MarketRating36(buyer,p),forecast=c.ExpectedGain85(p,buyer,rating);
            Check(c.AiReport36(buyer,p)==r && c.AiReport36(other,p)==null &&
                rating==(r.Scan31.RatingLow36+r.Scan31.RatingHigh36)*.5 && c.ExpectedGain85(p,buyer,prior)>gain &&
                c.MarketRating36(other,p)==prior,"only completed buyer report changes forecast");
            // Mutate a disposable fixture, keeping the visible band and the earlier snapshot fixed.
            p.Overall=p.Overall==lo?hi:lo;
            p.Ceiling=p.Ceiling==99?95:99;
            Check(c.MarketRating36(buyer,p)==rating && c.ExpectedGain85(p,buyer,rating)==forecast &&
                c.MarketRating36(other,p)==prior && c.ExpectedGain85(p,other,prior)==gain,"no live hidden rating or potential in estimates");
        }

        static void Legacy(string path,string scratch)
        {
            var file=Path.Combine(scratch,Path.GetFileName(path));
            File.Copy(path,file);
            var prior=File.ReadAllBytes(file);
            var c=Saves.Read(file);
            var state=new[]{c.Day,c.Club,c.Players.Count,c.Reports.Count,c.InternationalBids85.Count,c.AiScouts36.Count};
            bool old=Path.GetFileName(path)=="slot36.xml";
            Check(prior.SequenceEqual(File.ReadAllBytes(file)) &&
                (!old || prior.SequenceEqual(File.ReadAllBytes(file+".pre-g85-3.bak"))),
                "untouched RC3 copy and rollback "+Path.GetFileName(path));
            Saves.Write(c,file);
            var next=Saves.Read(file);
            Check(next.Format84==3 && next.HasNhl82 && next.SkillsHash341==OpeningSkills341.Digest &&
                state.SequenceEqual(new[]{next.Day,next.Club,next.Players.Count,next.Reports.Count,
                    next.InternationalBids85.Count,next.AiScouts36.Count}) &&
                next.Reports.Count(r=>r.Scan31!=null)==c.Reports.Count(r=>r.Scan31!=null) &&
                (!old || prior.SequenceEqual(File.ReadAllBytes(file+".pre-g85-3.bak"))),
                "RC3 -> RC4 reload "+Path.GetFileName(path)+" reports="+next.Reports.Count);
        }

        static void Shared(string path)
        {
            int det=NhlRules82.Team("DET"),seller=14;
            var people=CoopChecks.People(2);
            people[0].Club=seller;people[1].Club=det;
            string id,second;Order request;long before;
            using(var s=Session.Create(path,2,false,people,8502))
            {
                var c=s.Model;
                var a=s.Enter(0,people[0].Pin);var b=s.Enter(1,people[1].Pin);
                c.AsManager(det,()=>{
                    if(c.Players.Count(x=>x.Team==det)>=23)
                        Check(c.Players.Where(x=>x.Team==det).OrderBy(x=>x.Overall).ToArray()
                            .Any(x=>c.CapOrder82("send",x.Id)==null),"NHL roster space");
                });
                var v=CoopChecks.See(s,b);
                var row=v.International85.Players.Where(x=>x.CanOffer && !x.Entry && c.FindPro(x.Id)?.Team==seller)
                    .OrderBy(x=>x.Wage).ThenBy(x=>x.Id).First(x=>{
                        var player=c.FindPro(x.Id);
                        return !c.IsForeign(player) && player.AgeIn(2026)>=25 && player.Position!="Вратарь" &&
                            player.ReturnDay<=c.Day && c.CanClose85(player,det,x.Fee,Math.Max(13,x.Wage),x.Years,x.Role,false,c.Date.AddDays(2))==null;
                    });
                id=row.Id;
                var p=c.FindPro(id);
                var blocked=v.International85.Players.First(x=>!x.CanOffer && !x.CanRights && c.Players.Contains(c.FindPro(x.Id)));
                var right=v.International85.Players.First(x=>x.CanRights && !x.CanOffer && c.Players.Contains(c.FindPro(x.Id)));
                using(var guest=new CoopDesk(q=>s.Handle(b,q),false,true,()=>{}))
                {
                    guest.State=v;
                    var rr=v.League.Players.Single(x=>x.Id==right.Id);
                    var locked=v.League.Players.Single(x=>x.Id==blocked.Id);
                    using(var menu=guest.Actions23(rr))
                    Check(guest.InternationalIssue36(rr)==null &&
                        menu.Items.Cast<ToolStripItem>().Any(item=>item.Text.Contains("Приобрести права НХЛ")) &&
                        !String.IsNullOrEmpty(guest.InternationalIssue36(locked)) &&
                        guest.InternationalIssue36(locked)==blocked.Block36,"host reason and rights-only menu");
                }
                var json=Wire.Json().Serialize(v);
                Check(!s.Lan && Encoding.UTF8.GetByteCount(json)<Wire.Limit &&
                    !new[]{"Profile31","Origin341","NhlPayBook82","Ceiling","AiScouts36","Scan31","RatingId","August82","BargainingSeed"}.Any(json.Contains),
                    "private view, bytes="+Encoding.UTF8.GetByteCount(json));
                var initial=s.Handle(b,new Query{Kind="card",Target=id}).Card;
                var plan=initial.Options36.First(x=>x.Deep && x.Issue==null);
                var deep=Order.Make(v,"scoutDeep",id).With(plan.Index);
                long cash=c.Money(det);
                CoopChecks.Send(s,b,deep);
                Check(CoopChecks.Send(s,b,deep).Repeat && c.Money(det)==cash-1000000L,"one deep charge");
                c.Day=plan.Due;
                c.AsManager(det,()=>{c.ScoutMorning36();c.ScoutMorning36();});
                var reviewed=s.Handle(b,new Query{Kind="card",Target=id}).Card;
                Check(reviewed.Reports23!=null && Scouting36Checks.Spread(reviewed)<Scouting36Checks.Spread(initial) &&
                    c.Desk(det).Mail.Count(x=>x.PlayerId==id && x.Subject=="Отчёт готов")==1 &&
                    !c.Reports.Any(x=>x.PlayerId==id),"one private report, "+p.Name);
                CoopChecks.Send(s,b,Order.Make(CoopChecks.See(s,b),"watch",id).With(confirm:true));
                second=c.Players.First(x=>x.Team==seller && x.Id!=id && !x.Retired && !x.Relief && !x.InSystem).Id;
                CoopChecks.Send(s,b,Order.Make(CoopChecks.See(s,b),"scout",second).With(plan.Index));
                v=CoopChecks.See(s,b);
                row=v.International85.Players.Single(x=>x.Id==id);
                var prior=CoopChecks.See(s,a);
                before=c.Money(det);
                request=Order.Make(v,"intl85",id);
                request.Amount=Math.Max(13,row.Wage);request.Years=row.Years;request.Role=row.Role;request.Fee=row.Fee;
                CoopChecks.Send(s,b,request);
                var pushed=s.Handle(a,new Query{Kind="sync",After=prior.Total,Version=prior.League.Version}).View;
                var incoming=pushed?.International85.Inbox.SingleOrDefault(x=>x.Id==id);
                Check(incoming!=null && incoming.CanAccept && incoming.Wage==0 && incoming.Years==0 &&
                    !pushed.Sport.Reports.Any(x=>x.Player==id || x.Player==second) && c.Money(det)==before,
                    "seller sees only consent terms on next sync");
            }

            using(var s=Session.Load(path))
            {
                var c=s.Model;
                var a=s.Enter(0,people[0].Pin);var b=s.Enter(1,people[1].Pin);
                var p=c.People84().Single(x=>x.Id==id);
                var v=CoopChecks.See(s,b);
                Check(CoopChecks.Send(s,b,request).Repeat && v.International85.Inbox.Count(x=>x.Id==id)==1 &&
                    v.Sport.Reports.Count(x=>x.Player==second && x.Due>c.Day)==1 &&
                    v.Sport.Reports.Any(x=>x.Player==id && x.Deep) && File.Exists(path+".bak"),
                    "active assignment and negotiation survive reload");
                var sellerDesk=CoopChecks.See(s,a);
                var accept=Order.Make(sellerDesk,"accept85",sellerDesk.International85.Inbox.Single(x=>x.Id==id).Ref);
                CoopChecks.Send(s,a,accept);
                var sync=s.Handle(b,new Query{Kind="sync",After=v.Total,Version=v.League.Version}).View;
                Check(sync!=null && sync.International85.Inbox.Single(x=>x.Id==id).Status.Contains("Решение") &&
                    CoopChecks.Send(s,a,accept).Repeat,"consent reaches buyer, replay safe");
                long rub=c.Money(seller);
                c.Day+=2;c.ResolveInternational85();c.ResolveInternational85();
                var owner=s.Handle(b,new Query{Kind="card",Target=id});
                var former=s.Handle(a,new Query{Kind="card",Target=id});
                var view=CoopChecks.See(s,b);
                Check(p.Team==det && p.LocationClub==det && p.Signed && p.TermsG41.Currency=="USD" &&
                    c.People84().Single(x=>x.Id==id)==p && c.Room.Transfers.Count(x=>x.Player==id)==1 &&
                    c.Transactions41.Count(x=>x.Player==id && x.Kind=="переход")==1 &&
                    c.Money(det)==before-Career.Cost85(det,request.Fee) && c.Money(seller)==rub+Career.Cost85(seller,request.Fee) &&
                    view.Cap82.Rows.Single(x=>x.Id==id).Active,"one ID, transaction, payment and registration");
                Check(owner.Card.Skills.Count==Skills31.For(p.Position=="Вратарь").Length && Scouting36Checks.Spread(owner.Card)>0 &&
                    owner.Card.Forecast!=p.Ceiling.ToString() && !view.Sport.Watched.Contains(id) &&
                    view.Sport.Reports.Any(x=>x.Player==id) && !view.International85.Players.Any(x=>x.Id==id) &&
                    former.Card.Reports23==null && former.Card.Notes231.Sources==null && Scouting36Checks.Spread(former.Card)>0 &&
                    !Wire.Json().Serialize(former.Card).Contains("Ceiling") && !CoopChecks.See(s,a).Sport.Own.ContainsKey(id),
                    "owner and seller estimates, no private forecast transfer");
                var back=CoopChecks.See(s,a);
                var refuse=Order.Make(back,"intl85",id);
                refuse.Amount=10;refuse.Years=1;refuse.Role=1;
                long after=c.Money(det),other=c.Money(seller);
                var reason=CoopChecks.Send(s,a,refuse,false).Text;
                Check(!string.IsNullOrWhiteSpace(reason) && c.Money(det)==after && c.Money(seller)==other &&
                    !c.InternationalBids85.Any(x=>x.Player==id),"rejection unchanged: "+reason);
                Saves.Write(c,path);
            }
            var restored=Saves.Read(path);
            Check(restored.People84().Single(x=>x.Id==id).Team==det && restored.Transactions41.Count(x=>x.Player==id)==1,
                "registration and history persist");
        }

        [STAThread] static int Main(string[] args)
        {
            try
            {
                Console.OutputEncoding=Encoding.UTF8;
                var dir=Directory.CreateDirectory(Path.Combine("artifacts","rc4-check",Wire.NewId())).FullName;
                Console.WriteLine(dir);
                Environment.SetEnvironmentVariable("HOCKEY_OPENING31",null);
                Environment.SetEnvironmentVariable("HOCKEY_HOME",dir);
                Application.EnableVisualStyles();
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                if(args.Contains("legacy"))foreach(var f in new[]{"slot36.xml","slot85.xml"})
                    Legacy(Path.Combine("artifacts","legacy",f),dir);
                if(args.Contains("ai"))Intelligence();
                if(args.Contains("mixed"))Shared(Path.Combine(dir,"mixed.hcoop"));
                if(args.Contains("profile"))
                {
                    int team=NhlRules82.Team("DET");
                    string FileFor(int id)=>Path.Combine(dir,"slot-"+id+".xml");
                    Saves.Write(Career.NewOffice31(team,8502,true),FileFor(team));
                    using(var office=new Office(FileFor))
                    {
                        office.ShowInTaskbar=false;
                        office.Show(); Application.DoEvents();
                        office.CheckProfileRc4(dir);
                        office.Close();
                    }
                }
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }
}
