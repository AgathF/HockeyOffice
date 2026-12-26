using System;
using System.IO;
using System.Diagnostics;
using System.Globalization;
using System.Linq;

namespace HockeyOffice
{
    // This driver also compiles against the unmodified Club AI v2 tree.
    internal static class ReplayRosters18
    {
        [STAThread] static int Main(string[] args)
        {
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            var root=Directory.CreateDirectory("artifacts/replay18-"+Guid.NewGuid().ToString("N")).FullName;
            Environment.SetEnvironmentVariable("HOCKEY_HOME",root);
            Environment.SetEnvironmentVariable("HOCKEY_FINANCE_RC10",null);
            try {
                for(int i=0;i<args.Length;i+=3)
                {
                    var c=Saves.Read(args[i]);
                    if(c.Room!=null)throw new InvalidDataException("solo");
                    c.Replay18(int.Parse(args[i+1]),int.Parse(args[i+2]),root);
                }
                return 0;
            } catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }

    public partial class Career
    {
        string StampR18()
        {
            var clubs=Playing16.OrderBy(x=>x).Select(t=>string.Join("/",t,Money(t),AnnualWages(t),Accounts[t].Unpaid73));
            var players=Players.Concat(Farm).Concat(Reserve82).OrderBy(p=>p.Id,StringComparer.Ordinal)
                .Select(p=>string.Join("/",p.Id,p.Team,p.AffiliateId,p.Wage,p.ReturnDay,p.Relief,p.JuniorRights,p.WaiverUntil));
            return Day+"|"+string.Join(",",clubs)+"|"+string.Join(",",players)+"|"+
                string.Join(",",Transactions41.Select(d=>d.Id+"/"+d.Kind+"/"+d.Player+"/"+d.Buyer+"/"+d.Wage+"/"+d.Fee))+"|"+
                string.Join(",",LeagueBids24.Select(b=>b.Id+"/"+b.Fee+"/"+b.Until+"/"+b.Approved+"/"+
                    string.Join(";",b.All.Select(x=>x.Id+"/"+x.Role+"/"+x.Wage+"/"+x.Years))))+"|"+
                string.Join(",",AgentOffers.Select(o=>o.Club+"/"+o.PlayerId+"/"+o.Due+"/"+o.Wage))+"|"+
                string.Join(",",Offices62.OrderBy(x=>x.Team).Select(x=>x.Board17.Sequence+"/"+x.Board17.Decision));
        }

        internal void Replay18(int t,int end,string dir)
        {
            int from=Day, first=Transactions41.Count, n=0, technical=0;
            bool nhl=Nhl82.Is(t);
            var clock=new Stopwatch();
            Console.WriteLine("START "+Day+" "+Date.ToString("yyyy-MM-dd")+" "+Hockey.Clubs[t]+" managed="+Managed(t)+" assisted="+(Managed(t) && Assisted(t))+" "+dir);
            Console.WriteLine("BOARD v2 "+Offices62.Count(x=>x.Board17?.Version==2));
            void Show(bool detail)
            {
                if(nhl)
                {
                    var v=Count82(t,CapYear82);
                    Console.WriteLine("N "+string.Join(" ",Day,v.Active,v.Goalies,v.Defenders,v.Forwards,
                        v.Floor-NhlRules82.Lower(CapYear82),v.Limit(CapYear82)-v.Used,Freeze87,Valid82(v,CapYear82)??"ok",
                        string.Join("/",Main82(t).Where(p=>p.ReturnDay>Day).Select(p=>p.Position[0]+":"+p.ReturnDay)),
                        "G",string.Join("/",Main82(t).Concat(Subs82(t)).Where(Keeper42).Select(p=>p.Id+":"+p.ReturnDay+(Reserve82.Contains(p)?"R":"")))));
                    if(detail && t==52){
                        var a=Players.Find(p=>p.Id=="nhl:8477034");
                        var b=Players.Find(p=>p.Id=="nhl:8484262");
                        if(a!=null && b!=null)Console.WriteLine("PAIR "+string.Join(" ",a.Team,b.Team,SwapGain82(a,b),SwapGain82(b,a),
                            a.Overall,MarketRating36(b.Team,a),b.Overall,MarketRating36(a.Team,b),CanSwap82(a,b)??"OK"));
                    }
                    return;
                }
                var pool=DomesticPool15(t);
                Console.WriteLine("D "+string.Join(" ",Day,Lower7(t)?"V":"K",Money(t),AnnualWages(t),Limits41(t).Cap,Cap73(t),
                    string.Join("/",FarmRoles.Select(r=>pool.Count(p=>p.Position==r))),"offers",string.Join("/",AgentOffers.Where(o=>o.Club==t).Select(o=>o.PlayerId+"@"+o.Wage+":"+o.Due))));
                foreach(var p in Players.Concat(Farm).Where(p=>p.Team==t && !p.Retired && (Keeper42(p) || t==15 && p.Position=="Защитник")))
                {
                    if(!detail && !p.Relief && p.ReturnDay<=Day)continue;
                    bool farm=Farm.Contains(p);
                    Console.WriteLine(string.Join(" ",farm?"R":"A",p.Id,p.Name,p.ReturnDay,p.AgeIn(SeasonYear),p.Wage,p.Years,p.AffiliateId,
                        p.Relief?"relief":p.JuniorRights?"rights":"signed",pool.Contains(p),MarketCountry64(p,t),
                        farm?(Registration73(t,p)??Issue41(t,p,p,p.JuniorRights?p.Wage:0,p.Years,automated:true)??"OK"):""));
                }
            }
            Show(true);
            if(end<0){
                if(nhl)return;
                Console.WriteLine("plan "+(Review7Now?.Plan?.V.Contains(t)==true)+" unpaid "+Accounts[t].Unpaid73+" low "+Forecast41(t).Low);
                foreach(var p in Youth41.Where(p=>p.Team==t && !p.Retired && (Keeper42(p) || t==15 && p.Position=="Защитник")))
                    Console.WriteLine("Y "+string.Join(" ",p.Id,p.Name,p.AgeIn(SeasonYear),p.Overall,p.ReturnDay,p.LastFarmGame));
                if(!Lower7(t)){
                    var pool=Players.Where(p=>Keeper42(p) && p.Team>=0 && Lower7(p.Team) && !Managed(p.Team) && p.ReturnDay<=Day &&
                        !p.Retired && !p.InSystem && !p.Relief && p.NextWage41==0 && !Cooling41(p) && !Suspended16(p.Team)).ToArray();
                    var rated=pool.Where(p=>MarketRating36(t,p)>=70).OrderByDescending(p=>MarketRating36(t,p)+.45*Math.Max(0,25-p.AgeIn(SeasonYear))-
                        .14*ExpectedCost419(p,t,FinanceYear41)).ThenBy(p=>p.Id,StringComparer.Ordinal).ToArray();
                    Console.WriteLine("OLD "+pool.Length+" rated "+rated.Length+" top6 "+rated.Take(6).Count(p=>Eligible17(t,p) && !Thin73(p.Team,p,null)));
                    foreach(var g in pool.GroupBy(p=>{var b=Draft73(p,t);return Check73(b,true).Reason??"available";}))
                        Console.WriteLine("BUY "+g.Count()+" "+g.Key+" "+g.First().Name+" "+Draft73(g.First(),t).Fee);
                }
                foreach(var p in Players.Where(p=>p.Team<0 && Keeper42(p) && Available15(p) && !p.JuniorRights && !p.InSystem && CanRegister(t,p) && !Cooling41(p))
                    .OrderBy(p=>p.Wage).Take(8)){
                    int ask=Quote(p,t,false,1,0,0).Ask;
                    Console.WriteLine("FREE "+string.Join(" ",p.Id,ask,BidIssue41(p,t,ask,1,0)??"OK"));
                }
                Console.WriteLine("gate "+(CheckSide15(t)??"OK")+" calls "+(Transactions41.Count-first));
                return; // discard this copy immediately
            }
            var process=Process.GetCurrentProcess();
            double cpu=0;
            while(Day<end)
            {
                int next=Day+1;
                var proposed=LeagueBids24.Where(x=>!Managed(x.Buyer) && !Managed(x.Seller)).ToArray();
                var before=process.TotalProcessorTime;
                clock.Start();Advance();clock.Stop();
                cpu+=(process.TotalProcessorTime-before).TotalMilliseconds;
                if(Day!=next || PendingFixtures)throw new InvalidDataException("day");
                foreach(var b in proposed)
                {
                    bool settled=Transactions41.Skip(first).Any(d=>d.Player==b.Take[0].Id && d.Buyer==b.Buyer &&
                        d.Seller==b.Seller && d.Fee==b.Fee && (d.Kind=="обмен" || d.Kind=="переход"));
                    if(!settled)continue;
                    string depth(int team){
                        var side=Lower7(team)?Eligible73(team):Players.Where(p=>p.Team==team && !p.InSystem);
                        return string.Join("/",FarmRoles.Select(r=>side.Count(p=>!p.Relief && p.Position==r && p.ReturnDay<=Day+1)));
                    }
                    Console.WriteLine("REGISTER "+string.Join(" ",Day,b.Buyer,b.Seller,b.Fee,b.Key42,depth(b.Buyer),depth(b.Seller),
                        b.Take.Length,b.Give.Length,b.Take[0].Resolve(this).Position,Lower7(b.Buyer)?"V":"K"));
                }
                foreach(var d in Transactions41.Skip(first).Where(d=>d.Buyer==t || d.Seller==t))
                {
                    Console.WriteLine("TX "+string.Join(" ",d.Day,d.Kind,d.Player,d.Other,d.Buyer,d.Seller,d.Wage,d.Fee));
                    if(d.Buyer>=0 && d.Seller>=0 && !Nhl82.Is(d.Buyer) && !Nhl82.Is(d.Seller)){
                        var a=Players.Find(p=>p.Id==d.Player);
                        var b=Players.Find(p=>p.Id==d.Other);
                        Console.WriteLine("LEG "+d.Day+" "+a?.Name+" "+a?.Position+" "+a?.Years+" / "+b?.Name+" "+b?.Position+" "+b?.Wage+
                            " cash "+(d.CashAfter-d.CashBefore)+" "+(d.SellerCashAfter-d.SellerCashBefore)+
                            " payroll "+d.PayrollBefore+" "+d.PayrollAfter);
                    }
                }
                first=Transactions41.Count;
                foreach(var g in Games.Where(g=>g.Day==Day && (g.Home==t || g.Visitors==t))){
                    n++; if(g.Forfeit)technical++;
                    Console.WriteLine("GAME "+Day+" "+g.Home+" "+g.Visitors+" "+g.Forfeit+" "+(g.Forfeit?g.Events.FirstOrDefault(e=>e.Contains("допуск")):""));
                }
                if(!nhl && Lower7(t)){
                    int id=Registry7.VId(t);
                    foreach(var g in VhlGames.Where(g=>g.Day==Day && (g.Home==id || g.Away==id))){
                        n++; if(g.Forfeit24)technical++;
                        Console.WriteLine("LOWER "+Day+" "+g.Forfeit24+" "+g.Reason15);
                    }
                }
                Show(Day==end || Day==from+1);
                foreach(var b in LeagueBids24.Where(x=>!Managed(x.Buyer)&&!Managed(x.Seller)))
                    Console.WriteLine("BID "+string.Join(" ",Day,b.Buyer,b.Seller,b.Fee,b.Key42));
                foreach(var d in Decisions62.Where(x=>x.StartsWith(DateOf(Day)+" · "+Hockey.Clubs[t]+" · ")))
                    Console.WriteLine("TRACE "+d);
            }
            Validate65();
            var file=Path.Combine(dir,t+"-"+Day+".xml");
            Saves.Write(this,file);
            var loaded=Saves.Read(file);
            if(StampR18()!=loaded.StampR18())throw new InvalidDataException("load "+Day);
            Console.WriteLine("RESULT "+string.Join(" ",t,from,Day,n,technical,clock.ElapsedMilliseconds,cpu));
            Advance();loaded.Advance();Validate65();loaded.Validate65();
            if(StampR18()!=loaded.StampR18())throw new InvalidDataException("resume "+Day);
            Console.WriteLine("PASS continuation "+Day);
        }
    }
}
