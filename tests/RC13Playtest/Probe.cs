// Standalone study entry point. Copy only into tests/ of a disposable restored Source ZIP.
// No edits to game logic. The offline replay is optional and accepts only fixed test case IDs.
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal partial class Office
    {
        internal string[] Playtest13Headers(Career c, string slot)
        {
            Activate(c, slot);
            return new[]{roster.Columns[8].Text, players.Columns[players.Columns.Count-1].Text};
        }
    }

    public partial class Career
    {
        internal NhlPay82 Playtest13Rate(Player p) => Rate82(p,CapYear82);
    }

    internal static class ProbeRC13
    {
        static string root;
        static void Check(bool ok,string detail)
        {
            Console.WriteLine((ok?"OK ":"FAIL ")+detail);
            if(!ok)throw new InvalidDataException(detail);
        }
        static Career Read(string name)
        {
            var c=Saves.Read(Path.Combine(root,"cases",name+".xml"));
            if(!c.World73 || c.Room!=null || !c.ValidData11 || !c.Active65 || c.Finance65.Length!=84 || c.Format84!=5)
                throw new InvalidDataException("Expected a solo RC12 test copy: "+name);
            return c;
        }
        static Player Find(Career c,string name) => c.Players.Concat(c.Farm).Single(x=>x.Name==name);
        static void Money(Career c,string folder)
        {
            var p=Find(c,"Артемий Панарин");
            var g=Find(c,"Николай Голдобин");
            var a=c.Playtest13Rate(p);
            Check(c.Club==64 && c.Day==0 && p.Team==64 && g.Team==0 && c.ValidData11 &&
                a.Base==1000000 && a.Net==11000000 && a.Cash==12000000,"LA on 01.08.2026, known contract");
            using(var form=new Office(t=>Path.Combine(folder,t+".xml")))
            {
                var h=form.Playtest13Headers(c,Path.Combine(folder,"test.xml"));
                var own=c.VisibleWage41(p);
                var other=c.VisibleWage41(g);
                Console.WriteLine("P1-01 {0} | {1} | base={2} cap={3} cash={4}",h[0],own,a.Base,a.Net,a.Cash);
                Console.WriteLine("P1-02 {0} | {1} | KHL estimate in RUB millions",h[1],other);
                // Reproducing a known issue is not a pass. Exit 2 distinguishes it from test failure.
                if(h[0].Contains("Оклад") && own=="$11" || h[1].Contains("$") && other=="81–100")
                    Environment.ExitCode=2;
            }
        }
        static void Compete()
        {
            var c=Read("B07");
            var p=Find(c,"Никита Гусев");
            var initial=c.AgentOffers.Single(x=>x.PlayerId==p.Id);
            Check(initial.Club==0 && initial.Wage==17 && initial.Due==2 && p.Team<0,"pending SKA 17");
            int buyer=1;
            for(;buyer<22;buyer++)
            {
                c.SubmitFreeAgentOffer(p,buyer,30,2,1);
                if(c.AgentOffers.Any(x=>x.PlayerId==p.Id && x.Club==buyer))break;
            }
            var bids=c.AgentOffers.Where(x=>x.PlayerId==p.Id).ToArray();
            Check(bids.Length==2 && bids.All(x=>x.Due==2) && p.Team<0,"rival "+buyer+" "+c.OfferStatus(p));
            c.Advance();
            Check(c.Day==1 && p.Team<0,"day 1 "+c.OfferStatus(p));
            c.Advance();
            Check(c.Day==2 && p.Team==buyer && p.Wage==30 && !c.AgentOffers.Any(x=>x.PlayerId==p.Id) &&
                c.Players.Count(x=>x.Id==p.Id)==1,"day 2 "+(p.Team<0?"unsigned":Hockey.Clubs[p.Team])+" wage="+p.Wage);
        }
        static void Commerce(string name)
        {
            var c=Read(name); var a=c.Accounts[c.Club]; var r=a.Retail6;
            Check(c.Club==0 && r.DelegateDeals && !r.DelegatePrices && r.AutoStock,
                name+" day="+c.Day+" cash="+c.Money(c.Club)+" price="+a.PricePlan+
                " deals="+r.Deals.Count+" stock="+r.Items.Sum(x=>x.Stock)+" reports="+c.Reports.Count+
                " bids="+c.AgentOffers.Count(x=>x.Club==c.Club));
        }
        static void Lower()
        {
            var c=Read("C09");
            foreach(string who in new[]{"Егор Андриянов","Тимофей Королёв"})
            {
                var p=Find(c,who);
                var lines=c.SeasonPay41.Where(x=>x.Player==p.Id && x.Cost>0).ToArray();
                var log=String.Join(", ",lines.Select(x=>x.Team+" cost="+x.Cost+" day="+x.LastDay+" seconded="+x.Seconded));
                Console.WriteLine(who+" "+p.Id+" owner="+p.Team+" affiliate="+p.AffiliateId+" "+log);
                var total=lines.Sum(x=>x.Cost);
                c.AccrueRoster();
                var today=lines.Single(x=>x.LastDay==1);
                var amount=Career.Portion41(Package41.Read(p,p.InSystem).Club,1,KhlRules41.Days(2026));
                // Wages already earned with the seller on day zero stay in the ledger.
                bool paid=p.AffiliateId>0 ? lines.Length==1 && today.Team==2 && today.Seconded &&
                    total==amount+Career.Portion41(Package41.Read(p,p.InSystem).Club,0,KhlRules41.Days(2026))
                    : lines.Length==2 && lines.Any(x=>x.Team==1 && x.LastDay==0) &&
                      today.Team==35 && today.Cost==amount;
                Check(paid && c.SeasonPay41.Where(x=>x.Player==p.Id).Sum(x=>x.Cost)==total,
                    "one charge per day, expected day 1="+amount+", repeat accrual unchanged");
                if(p.AffiliateId>0)
                {
                    int team=p.Team,assignment=p.AffiliateId;
                    var answer=Decision231.Local(c,Order.Local(c,"promote",p.Id));
                    Check(!answer.Ok && p.Team==team && p.AffiliateId==assignment,"recipient refused: "+answer.Text);
                }
            }
            var owner=Career.NewOffice31(2,4204,true);
            var loan=owner.FindPro("vhl42057");
            Check(loan.Team==owner.Club && loan.AffiliateId==90,"opening loan from Lokomotiv");
            var recalled=Decision231.Local(owner,Order.Local(owner,"promote",loan.Id));
            Check(recalled.Ok && loan.Team==owner.Club && loan.AffiliateId==0,"owner recall: "+recalled.Text);
            c=Read("C10");
            var pool=c.LowerRoster7(Registry7.VId(c.Club)).Where(x=>!x.JuniorRights).ToArray();
            var reg=c.Eligible73(c.Club).ToArray();
            var candidate=pool.Single(x=>x.Name=="Елисей Андреев");
            var reason=c.RosterLimits24(c.Club,reg,new[]{candidate});
            Check(!reg.Contains(candidate) && reg.Count(x=>x.Team==c.Club)==32 && reason!=null,
                "Bars: documented roster rule applies");
            Console.WriteLine("Bars owned="+pool.Count(x=>x.Team==c.Club)+" eligible="+reg.Count(x=>x.Team==c.Club)+
                " candidate="+candidate.Id+" in eligible="+reg.Contains(candidate)+" "+reason+
                " excluded="+String.Join(", ",pool.Except(reg).Select(x=>x.Name)));
        }
        static void Load()
        {
            foreach(var name in new[]{"E05","E06"})
            {
                var c=Read(name); var p=Find(c,"Андрей Педан");
                var row=c.ClubRow7(0,2026);
                Console.WriteLine(name+" day="+c.Day+" games="+row.Played+" points="+row.Points+
                    " score="+row.For+"-"+row.Against+" fatigue="+p.Fatigue);
            }
            foreach(int minutes in new[]{1,20})
            {
                var c=Read("E07"); var p=Find(c,"Андрей Педан"); double before=p.Fatigue;
                Development33.GameLoad(p,2026,c.Day+1,minutes,League33.Khl);
                Console.WriteLine("minutes="+minutes+" before="+before+" after="+p.Fatigue);
            }
            foreach(int load in new[]{0,3})
            {
                var c=Read("E05"); var p=Find(c,"Андрей Педан"); double before=p.Fatigue;
                Development33.Recover(p,2026,c.Day+1,load,1,0,false);
                Console.WriteLine("training="+load+" before="+before+" after="+p.Fatigue);
            }
        }
        [STAThread] static void Main(string[] args)
        {
            Console.OutputEncoding=Encoding.UTF8;
            root=Path.GetFullPath(args[0]);
            if(!File.Exists(Path.Combine(root,"RC13-TEST-ONLY")))throw new InvalidOperationException("Missing marker");
            string folder=Directory.CreateDirectory(Path.Combine(root,"study-"+Guid.NewGuid().ToString("N"))).FullName;
            foreach(string key in new[]{"HOCKEY_HOME","LOCALAPPDATA"})Environment.SetEnvironmentVariable(key,folder);
            foreach(string key in new[]{"HOCKEY_OPENING31","HOCKEY_FINANCE_RC10","HOCKEY_G21_LOG"})Environment.SetEnvironmentVariable(key,null);
            Application.EnableVisualStyles();
            try
            {
                if(args.Length==1) Money(Career.NewOffice31(64,4204,true),folder);
                else if(args[1]=="replay")
                {
                    Commerce("B07"); Commerce("F02"); Lower(); Load(); Compete();
                }
                else throw new ArgumentException("Expected replay or no mode");
            }
            catch(Exception e){Console.Error.WriteLine(e); Environment.ExitCode=1;}
        }
    }
}
