using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using System.Globalization;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // Tests on copies only. Never invoke the broad RC7/RC11 test entry points.
    internal static class Rc12Checks
    {
        static string root;
        static string File12(string name)=>Path.Combine(root,name);
        internal static void Check(bool test,string name)
        {
            if(!test)throw new InvalidDataException("RC12 · "+name);
        }
        static void Pass(string text)=>Console.WriteLine("PASS "+text);

        static string Books(Career c)
        {
            c.Validate65();
            var text=new StringBuilder();
            foreach(int t in c.Offices7)
            {
                var a=c.Accounts[t];var s=a.Retail6;
                text.AppendLine(string.Join("|",t,c.Money(t),a.Debt,a.Accrued73,a.Paid73,a.Accrued,a.Unpaid73,
                    a.Trust,a.LastDay,a.LastMonth,s.DelegateDeals,s.DelegatePrices,s.AutoStock,s.Deals.Count,
                    a.Journal.Count,a.Journal.Sum(x=>x.Net)));
            }
            if(c.Active65)using(var output=new StringWriter(text))new XmlSerializer(typeof(Ledger65[])).Serialize(output,c.Finance65);
            using(var output=new StringWriter(text))new XmlSerializer(typeof(List<PayLine41>)).Serialize(output,c.SeasonPay41);
            return Wire.Hash(text.ToString());
        }
        static string Snapshot(Career c)=>string.Join("/",c.Fund16==null?c.Format84:6,c.ProfileSchema31,c.SkillsHash341,c.OpeningHash11,c.DataStamp11);
        static void Cycle(string name,bool finance,bool full,StreamWriter f)
        {
            var c=Saves.Read(File12(name+".slot"));
            Check(c.Room==null && c.Active65==finance && (finance?c.Fund16!=null && (c.Format84==5 || c.Format84==6):c.Format84==Career.CurrentFormat84) &&
                c.ProfileSchema31==3 && c.ValidData11 && c.SkillsHash341==(full?Snapshots11.Full:OpeningSkills341.Digest) &&
                c.OpeningHash11==(full?Snapshots11.Delta:null) && c.DataStamp11==(full?Snapshots11.Client:null),name+" input");
            var snapshot=Snapshot(c);
            void Record(string step)
            {
                var a=c.Accounts[c.Club];var shop=a.Retail6;
                f.WriteLine(string.Join(";",name,step,c.Day,c.Format84,c.ProfileSchema31,c.SkillsHash341,c.OpeningHash11,c.DataStamp11,
                    c.Money(c.Club),a.Unpaid73,a.Debt,c.Active65?c.Finance65[c.Club].Drawn:0,shop.DelegateDeals,shop.DelegatePrices,shop.AutoStock,
                    c.Active65?c.Finance65.Sum(b=>b.Bills.Count(x=>x.Paid!=0)):0,c.SeasonPay41.Count,Rc11Checks.Signature(c),Books(c)));
            }
            Record("input");
            int day=c.Day;
            string path=File12(name+"-saved.xml");
            void Same()
            {
                var sport=Rc11Checks.Signature(c);var cash=Books(c);
                Saves.Write(c,path);
                c=Saves.Read(path);
                Check(snapshot==Snapshot(c) && sport==Rc11Checks.Signature(c),name+" sports reload");
                Check(cash==Books(c),name+" ledger reload");
            }
            Same();
            File.Copy(path,File12(name+"-unchanged.xml"),true);
            c.Advance();
            Check(c.Day==day+1 && Snapshot(c)==snapshot,name+" advance");
            Record("advanced");
            Same();
            Record("reread");
            var money=Books(c);
            c.AccrueRoster();c.FinanceDay();
            Check(money==Books(c),name+" day charged twice");
            Pass(name+" "+day+" -> "+c.Day+" -> reload + replay, format "+c.Format84);
        }
        static void Cycles()
        {
            using(var f=new StreamWriter(File12("Slots.csv"),false,Encoding.UTF8))
            {
                f.WriteLine("source;stage;day;format;profile;skills;opening;stamp;cash;arrears;credit;drawn;deals;prices;stock;paid_terms;pay_lines;roster_hash;ledger_hash");
                Cycle("RC10",false,false,f);
                Cycle("Finance",true,false,f);
                Cycle("Data",false,true,f);
                Cycle("RC12",true,true,f);
                foreach(var n in new[]{"Aid","Partial"})if(File.Exists(File12(n+".slot")))Cycle(n,true,false,f);
            }
        }
        static void Payroll(Career c)
        {
            var edits=Opening11.Changes.ToArray();
            Check(c.Club==0 && c.BargainingSeed==4204 && c.Active65 && c.Day==0 && c.LastAccrual41==0 &&
                Opening8.Moves.Count()==82 && Opening11.Rows.Count==878 && edits.Length==8 && edits.Count(x=>x.Club!=x.To)==6,"opening");
            Rc11Checks.CheckOpening12(c,root);
            var expected=File.ReadLines(File12("Payers.csv")).Skip(1).Select(s=>s.Split(';')).ToDictionary(s=>s[0]);
            var pool=c.Vhl7().SelectMany(t=>c.LowerRoster7(Registry7.VId(t))).Where(p=>!p.JuniorRights).ToArray();
            Func<Player,PayLine41> line=p=>c.SeasonPay41.Single(l=>l.Player==p.Id);
            Check(pool.Sum(p=>line(p).Cost)==9897463 && pool.Where(p=>p.InSystem).Sum(p=>line(p).Cost)==486820 &&
                  pool.Where(p=>!p.InSystem).Sum(p=>line(p).Cost)==9410643,"VHL day 0");
            var records=new List<string>{"day;id;club;payer;annual;first_day;cost_to_date;registered_cap_delta;owner_cap;club_cap;loan;end"};
            void Row(int day)
            {
                foreach(var e in edits)
                {
                    var p=c.FindPro(e.Source);var l=line(p);var b=expected[e.Source];int t=Registry7.VSlot(e.To);
                    long rate=Package41.Read(p,p.InSystem).Club;
                    long impact=c.Limits41(e.Payer,registered:true).Cap-c.Limits41(e.Payer,p,p,registered:true,sendDown:p.InSystem).Cap;
                    long charge=c.TestCharge12(p,e.Payer);
                    Check(impact==0 && p.Team==e.Payer && p.ContractEnd41==int.Parse(b[11]) &&
                        Hockey.Clubs[t]==b[3] && Hockey.Clubs[p.Team]==b[5] && (b[7]=="Да")==p.InSystem &&
                        rate==long.Parse(b[8]) && l.LastDay==day && l.Team==p.Team && l.Seconded==p.InSystem &&
                        l.Cost==long.Parse(b[9])+(day==0?0:Career.Portion41(rate,1,KhlRules41.Days(2026))) &&
                        charge==(p.InSystem?0:rate),"pay / cap "+e.Source+" day "+day+" "+charge+" "+impact);
                    records.Add(string.Join(";",day,p.Id,Hockey.Clubs[t],Hockey.Clubs[p.Team],rate,b[9],l.Cost,charge,
                        c.Limits41(p.Team,registered:true).Cap,c.Limits41(t,registered:true).Cap,p.InSystem,p.ContractEnd41));
                }
            }
            Row(0);
            c.Advance();Saves.Write(c,File12("day1.xml"));c=Saves.Read(File12("day1.xml"));c.AccrueRoster();
            Row(1);
            File.WriteAllLines(File12("Eight.csv"),records,Encoding.UTF8);
            Pass("8 payers, cap and daily amounts. No receiver duplicates");
        }
        static void Do(Career c,Order order,Reviewed231 reviewed=null)
        {
            var result=Decision231.Local(c,order,reviewed);
            Check(result.Ok,order.Kind+" "+result.Text);
        }
        static void Transfers()
        {
            var c=Career.NewOffice31(2,4204,true);
            var p=c.FindPro("vhl42057");
            long line(int t)=>c.SeasonPay41.SingleOrDefault(x=>x.Player==p.Id && x.Team==t)?.Cost??0;
            var rows=new List<string>{"day;event;player;owner;loan;rate;delta;previous_owner_total;current_owner_total"};
            void Step(string label,bool loan)
            {
                int t=p.Team;
                long prev=line(t);
                long rate=Package41.Read(p,loan).Club;
                c.Advance();c.AccrueRoster();
                Check(p.InSystem==loan && p.Team==t && line(t)-prev==Career.Portion41(rate,c.Day,KhlRules41.Days(2026)) &&
                    line(Registry7.VSlot(90))==0,label+" "+p.Name);
                rows.Add(string.Join(";",c.Day,label,p.Id,t,p.AffiliateId,rate,line(t)-prev,line(2),line(t)));
            }
            Do(c,Order.Local(c,"promote",p.Id));Step("recall",false);
            Do(c,Order.Local(c,"down",p.Id).With(90));Step("loan",true);
            Do(c,Order.Local(c,"promote",p.Id));Step("recall",false);
            Pass("Andriyanov recalled, assigned and recalled via local orders");
            var offers=c.Khl7().Concat(c.Vhl7()).Where(t=>t!=2).Select(t=>Decision231.SalePrice(c,p,t)).Where(b=>b.Available).OrderByDescending(b=>b.Value).ToList();
            bool transferred=false;
            foreach(var bid in offers)
            {
                var order=Order.Local(c,"sell",p.Id).With(confirm:true);
                order.Seller=bid.Buyer;order.Fee=bid.Value;
                var before=line(2);
                var result=Decision231.Local(c,order);
                if(!result.Ok)continue;
                Check(p.Team==bid.Buyer && line(2)==before && line(p.Team)==0,"transfer cutoff");
                c.Advance();
                var rate=Package41.Read(p,false).Club;
                Check(line(2)==before && line(p.Team)==Career.Portion41(rate,c.Day,KhlRules41.Days(2026)),"new payer");
                rows.Add(string.Join(";",c.Day,"sale",p.Id,p.Team,p.AffiliateId,rate,line(p.Team),before,line(p.Team)));
                Saves.Write(c,File12("sale.xml"));
                c=Saves.Read(File12("sale.xml"));c.AccrueRoster();
                Check(line(2)==before && line(bid.Buyer)==Career.Portion41(rate,c.Day,KhlRules41.Days(2026)),"sale after reload");
                transferred=true;
                Pass("secondment and transfer on same contract "+p.Id+" -> "+Hockey.Clubs[p.Team]);
                break;
            }
            Check(transferred,"No registered Andriyanov sale");
            // Independent accepted domestic offer. Solo registration is immediate, pay changes tomorrow.
            c=Saves.Read(File12("RC12.slot"));
            p=c.Players.Where(x=>x.Team==3 && c.Available42(x,3) && x.Position=="Нападающий")
                .OrderBy(x=>x.Overall).First(x=>c.BuyingIssue(x,0,3,50,4,1,55,0)==null &&
                    c.Protection42(3,new[]{x},Array.Empty<Player>())==null);
            long prior=line(3);
            Do(c,Order.Local(c,"offer",p.Id).Terms(3,50,4,1,55).With(1,true));
            Check(p.Team==0 && line(3)==prior && prior>0 && line(0)==0,"transfer cutoff "+p.Id+" team="+p.Team);
            c.Advance();c.AccrueRoster();
            var wage=Package41.Read(p,false).Club;
            Check(p.Team==0 && line(3)==prior && line(0)==Career.Portion41(wage,1,KhlRules41.Days(2026)) &&
                c.Transactions41.Count(x=>x.Player==p.Id && x.Buyer==0 && x.Fee==55)==1,"transfer "+p.Id+" team="+p.Team);
            rows.Add(string.Join(";",c.Day,"purchase",p.Id,p.Team,p.AffiliateId,wage,line(0),line(3),line(0)));
            Saves.Write(c,File12("trade.xml"));c=Saves.Read(File12("trade.xml"));
            c.AccrueRoster();Check(line(3)==prior && c.SeasonPay41.Count(x=>x.Player==p.Id)==2,"historic lines");
            File.WriteAllLines(File12("Transfers.csv"),rows,Encoding.UTF8);
            Pass("new owner "+p.Id+" old="+prior+" new="+line(0));
        }

        static void Depth()
        {
            var c=Saves.Read(File12("day1.xml"));
            var option=c.Choose62(c.SnapshotFor62(49));
            Console.WriteLine("Training camp evaluation: "+option+" "+option.Add?.Position+" offers="+c.AgentOffers.Count(o=>o.Club==49));
            using(var file=new StreamWriter(File12("Depth.csv"),false,Encoding.UTF8))
            {
                file.WriteLine("club;id;name;position;map;age;loan;eligible;ready;reason");
                foreach(int t in new[]{49,23,35})
                {
                    var all=c.LowerRoster7(Registry7.VId(t)).Where(x=>!x.JuniorRights).ToArray();
                    var registered=c.Eligible73(t).ToArray();
                    var ready=registered.Where(p=>p.ReturnDay<=c.Day && p.LastFarmGame!=c.Day && (p.AffiliateId==0||p.AssignedDay<c.Day)).ToArray();
                    Check(c.RosterLimits24(t,registered,new Player[0])==null && c.Limits41(t,registered:true).Cap<=c.Cap73(t)*1000000L,"limits");
                    Check(t!=49 || all.Count(p=>p.Position=="Защитник")==5 && ready.Count(p=>p.Position=="Защитник")==5,"Chelmet");
                    Check(t!=23 || all.Length==39 && registered.Length==38 && registered.Count(p=>p.Team==t)==32 &&
                        all.Except(registered).Single().Id=="vhl42314","Bars");
                    Console.WriteLine(Hockey.Clubs[t]+" ready="+ready.Length+" own="+registered.Count(p=>p.Team==t)+" defense="+ready.Count(p=>p.Position=="Защитник")+" cap="+c.Limits41(t,registered:true).Cap);
                    foreach(var p in all)
                    {
                        string why=registered.Contains(p)?"":c.RosterLimits24(t,registered,new[]{p},p.Team!=t);
                        Check(registered.Contains(p) || !string.IsNullOrEmpty(why),"unexplained omission "+p.Id);
                        if(why!="")Console.WriteLine("outside "+p.Id+" "+p.Name+" "+p.Position+" "+why);
                        file.WriteLine(string.Join(";",Hockey.Clubs[t],p.Id,p.Name,p.Position,p.Profile31?.Map,p.AgeIn(2026),p.Team!=t,
                            registered.Contains(p),ready.Contains(p),why));
                    }
                }
            }
            foreach(int t in new[]{49,23})
            {
                var world=Career.NewOffice31(t,4204,true);
                world.Advance();
                world.PlayFirst12(t);
            }
        }
        static int Main(string[] args)
        {
            try
            {
                Console.OutputEncoding=Encoding.UTF8;CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
                root=Environment.GetEnvironmentVariable("HOCKEY_HOME");
                Check(Directory.Exists(root) && File.Exists(File12("RC12.slot")),"expected an isolated fixture folder");
                foreach(string mode in args)
                {
                    if(mode=="pay")Payroll(Saves.Read(File12("RC12.slot")));
                    else if(mode=="depth")Depth();
                    else if(mode=="transactions")Transfers();
                    else if(mode=="saves")Cycles();
                    else if(mode=="reject")
                    {
                        var bad=Directory.GetFiles(root,"reject-*.slot");
                        Check(bad.Length>=5,"missing tamper fixtures");
                        foreach(string path in bad)
                        {
                            try{Saves.Read(path);}catch(InvalidDataException ex){Pass(Path.GetFileName(path)+" "+ex.Message);continue;}
                            throw new Exception("accepted "+path);
                        }
                    }
                    else throw new ArgumentException(mode);
                }
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }

    public partial class Career
    {
        internal long TestCharge12(Player p,int owner)
        {
            Rc12Checks.Check(Offices7.Sum(t=>ContractsOf41(t).Count(q=>q.Id==p.Id))==1,"contract "+p.Id);
            var without=Limits41(owner,drop:p,registered:true);
            long retained=DepartureFor41(p).Retained;
            var delta=Limits41(owner,registered:true).Cap-without.Cap+(Lower7(owner)?0:retained);
            return delta;
        }

        internal void PlayFirst12(int t)
        {
            int id=Registry7.VId(t);
            var card=VhlSchedule41(SeasonYear).OrderBy(g=>g.Day).First(g=>g.Day>=Day && (g.Home==id || g.Away==id));
            Day=card.Day;
            var squad=SelectSquad(t,SystemFor(t),null);
            var allowed=new HashSet<string>(Eligible73(t).Select(p=>p.Id));
            PlayLower24(card,null).GetAwaiter().GetResult();
            var rows=Sheets24.Unpack(card.Sheet24).Where(s=>s.Side==(card.Home==id?0:1)).ToArray();
            Rc12Checks.Check(squad.Keepers.Length==2 && squad.Forwards.Length==12 && squad.Defenders.Length==(t==49?5:6) &&
                rows.Length==squad.All.Count() && rows.Count(s=>s.Ice>0 && FindPro(s.Id).Position=="Защитник")==squad.Defenders.Length,
                "match roles "+t);
            Rc12Checks.Check(card.Full24 && !card.Forfeit24 && rows.Any(s=>s.Goalie && s.Ice>0) &&
                rows.Where(p=>p.Ice>0).All(p=>allowed.Contains(p.Id)) && rows.Select(s=>s.Id).Distinct().Count()==rows.Length,
                "match "+t);
            Console.WriteLine("PASS "+Hockey.Clubs[t]+" "+DateOf(Day)+" vs "+Hockey.Clubs[Registry7.VSlot(card.Home==id?card.Away:card.Home)]+
                " G/D/F "+squad.Keepers.Length+"/"+squad.Defenders.Length+"/"+squad.Forwards.Length+" sheet="+rows.Length+
                " score="+card.A+"-"+card.B+" D ice="+rows.Count(s=>s.Ice>0 && FindPro(s.Id).Position=="Защитник"));
        }
    }
}
