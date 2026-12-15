using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using HockeyOffice;

internal static class CheckRC1
{
    internal static void Verify(bool condition, string name)
    {
        if (!condition) throw new Exception(name);
        Console.WriteLine("OK "+name);
    }

    [STAThread] public static int Main(string[] args)
    {
        try
        {
            string root=Directory.CreateDirectory(Path.GetFullPath(args[0])).FullName;
            Environment.SetEnvironmentVariable("HOCKEY_HOME",root);
            Environment.SetEnvironmentVariable("HOCKEY_OPENING31",null);
            if (args.Length>1)
            {
                var old=Saves.Read(Path.GetFullPath(args[1]));
                Verify(old.Seasons5.Count>0 && old.Transactions41.Count>0,"Preview load");
                foreach (var p in old.Players.Take(5)) old.MarketWage(p);
            }
            var c=Career.New(0,42191);
            c.Cases42(root);
            Application.EnableVisualStyles();
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            using (var app=new Office(i=>Path.Combine(root,"ui-"+i+".xml")))
            {
                app.Show();
                Application.DoEvents();
                app.Windows42(root);
                app.Close();
            }
            Console.WriteLine("PASS RC1");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }
}

namespace HockeyOffice
{
    public partial class Career
    {
        internal void Cases42(string root)
        {
            var forecast=Forecast41(Club);
            Console.WriteLine("SKA cash={0} min={1} on {2:d} first={3:d} end={4} conditional={5} salary={6} insurance={7} passes={8}",
                Money(Club),forecast.Low,forecast.LowDate,forecast.FirstShort,forecast.End,forecast.Conditional,forecast.Payroll,forecast.Charges,PassSales(Club,Accounts[Club].Discount));
            CheckRC1.Verify(forecast.Payroll==AnnualWages(Club),"full wages including accrued day");
            Advance();
            Advance();
            CheckRC1.Verify(Day==2,"two career days");
            bool sent=OfferPackage42();
            CheckRC1.Verify(sent,"AI package offer");
            var letter=Inbox.Last(m=>m.Package42!=null);
            string pending=Path.Combine(root,"pending.xml");
            Saves.Write(this,pending);
            var pendingCopy=Saves.Read(pending);
            var open=pendingCopy.Inbox.Last(m=>m.Package42!=null);
            CheckRC1.Verify(pendingCopy.FromLetter42(open).Accepted && pendingCopy.Transactions41.Count==Transactions41.Count,
                "negotiation restored without a public deal");
            var proposed=FromLetter42(letter);
            CheckRC1.Verify(proposed.Accepted && proposed.Take.Length==2,"AI bid can be accepted");
            var a=proposed.Take;
            var b=proposed.Give;
            int t=proposed.Partner;
            Console.WriteLine("Offered by "+Hockey.Clubs[t]+" · "+Names42(a)+" for "+Names42(b)+" · "+proposed.Fee);
            long start=Money(Club),other=Money(t);
            int count=Transactions41.Count;
            var invalid=Quote42(t,new[]{a[0],a[0]},b,1);
            CheckRC1.Verify(!invalid.Accepted && Execute42(invalid)!=null && Money(Club)==start && Transactions41.Count==count,"duplicate rejected atomically");
            var more=b.Concat(Players.Where(p=>p.Team==Club && !b.Contains(p) && Available42(p,Club)).Take(1)).ToArray();
            var larger=Quote42(t,a,more,0);
            CheckRC1.Verify(larger.Us!=null && larger.Them!=null,"two for two valuation");
            var q=proposed.Fee==0 ? Quote42(t,a,b,1) : proposed;
            CheckRC1.Verify(q.Accepted && q.Fee!=0,"nonzero payment");
            Console.WriteLine(Execute42(q,letter));
            CheckRC1.Verify(a.All(p=>p.Team==Club && Cooling41(p)) && b.All(p=>p.Team==t) &&
                Players.Select(p=>p.Id).Distinct().Count()==Players.Count,"all registrations and cooldown");
            Execute42(q,letter);
            var move=History5.Moves(this).Single(x=>x.Kind=="пакетный обмен");
            Console.WriteLine("assets={0}, ledger={1}, cash={2}/{3}, cap={4}/{5}, low={6}/{7}",move.Assets.Length,Transactions41.Count-count,
                Money(Club)-start,Money(t)-other,Limits41(Club,registered:true).Cap,q.Us.After.Cap,Forecast41(Club).Low,q.Us.Budget.Low);
            CheckRC1.Verify(move.Assets.Length==3 && Transactions41.Count==count+1 &&
                Money(Club)==start-q.Fee*Million41 && Money(t)==other+q.Fee*Million41 &&
                Limits41(Club,registered:true).Cap==q.Us.After.Cap && Forecast41(Club).Low==q.Us.Budget.Low,"one fee, one deal and projection");
            var release=Players.Where(p=>p.Team==Club && !a.Contains(p) && p.ContractEnd41>FinanceYear41+1)
                .Select(p=>ReleaseTerms42(p,false,100)).First(r=>r.Issue==null && r.Future>0);
            var player=release.Player;
            CheckRC1.Verify(release.Rate==25 && release.Future==release.Later/5 && ReleaseTerms42(player,true,0).Issue!=null,"summer terms and refusal");
            long cash=Money(Club);
            Console.WriteLine(Release42(release));
            Release42(release);
            CheckRC1.Verify(player.Team<0 && !player.Signed && Money(Club)==cash-release.Now-release.Bonus &&
                Limits41(Club,registered:true).Cap==release.Cap && Transactions41.Count==count+2,"release once and cap");
            var first=Schedule(SeasonYear).First(f=>f.Home==Club);
            Day=first.Day;
            var match=OfficialMatch(1,first.Home,first.Away,null).GetAwaiter().GetResult();
            CheckRC1.Verify(!match.Forfeit && match.Period==3 && Stats5(SeasonYear).Totals.Any(x=>x.Games==1),"official match registered");
            var hero=Players.Where(p=>p.Team==Club && p.Position!="Вратарь").OrderByDescending(p=>p.Overall).First();
            int basePrice=MarketWage(hero), rating=hero.Overall, salary=hero.Wage;
            int baseAsk=Demand41(hero,Club,2,1,true);
            var season=new Season5{Year=SeasonYear,League=History5.K};
            var cup=new Prize5{Code="cup-player",Title="Кубок Гагарина",Id=hero.Id,Games=1,Seconds=60};
            season.Prizes.Add(cup);
            Seasons5.Add(season);
            hero.CareerCups.Add(SeasonYear+1);
            double bench=MarketFactors41(hero).Trophies;
            cup.Games=20;
            cup.Seconds=19200;
            season.Prizes.Add(new Prize5{Code="playoff",Title="MVP",Id=hero.Id});
            season.Prizes.Add(new Prize5{Code="star",Title="Золотой шлем",Id=hero.Id});
            double impact=MarketFactors41(hero).Trophies;
            hero.LastHonour41=SeasonYear;
            hero.CareerCups.Add(SeasonYear+1);
            CheckRC1.Verify(impact>bench && MarketFactors41(hero).Trophies==impact && MarketWage(hero)>basePrice &&
                Demand41(hero,Club,2,1,true)>=baseAsk && hero.Overall==rating && hero.Wage==salary,"award role, deduplication and economics");
            Console.WriteLine("Award {0} -> {1}, ask {2} -> {3}",basePrice,MarketWage(hero),baseAsk,Demand41(hero,Club,2,1,true));
            string path=Path.Combine(root,"rc1.xml");
            Saves.Write(this,path);
            var copy=Saves.Read(path);
            CheckRC1.Verify(copy.Money(Club)==Money(Club) && copy.Money(t)==Money(t) &&
                copy.Transactions41.Count==Transactions41.Count && copy.Seasons5.Single().Prizes.Count==3 &&
                copy.MarketFactors41(copy.FindPro(hero.Id)).Trophies==impact && copy.Games.Count==1 &&
                copy.Stats5(SeasonYear).Totals.Sum(x=>x.Games)==Stats5(SeasonYear).Totals.Sum(x=>x.Games) &&
                History5.Moves(copy).Single(x=>x.Id==move.Id).Assets.Length==3,"save and reload without duplicate payments or results");
            var d=copy.Departures41.Single(x=>x.Player==player.Id && x.Deferred42>0);
            copy.Day=(KhlRules41.End(d.Year)-Fixture.Start).Days;
            long instalment=copy.Due42(Club,copy.Date);
            copy.PayDeferred42(Club);
            long paid=copy.Money(Club);
            Saves.Write(copy,path);
            copy=Saves.Read(path);
            CheckRC1.Verify(instalment>0 && paid==Money(Club)-instalment && copy.Money(Club)==paid &&
                copy.Departures41.Single(x=>x.Player==player.Id).Paid42==instalment && copy.Due42(Club,copy.Date)==0,
                "deferred cash survives reload");

            var graduate=Youth41.First(p=>p.Team==Club && p.AgeIn(SeasonYear)>=18);
            Graduate41(graduate);
            CheckRC1.Verify(History5.Moves(this).Any(x=>x.HasPlayer(graduate.Id) && x.FromLeague=="МХЛ" && x.ToLeague=="ВХЛ"),
                "academy graduation route");
            var call=Farm.First(p=>p.Team==Club && p.JuniorRights && p.Position!="Вратарь" && p.AgeIn(SeasonYear)<=20);
            Recall(call);
            CheckRC1.Verify(History5.Moves(this).Any(x=>x.Kind=="вызов" && x.HasPlayer(call.Id)),"farm recall");
            RetirePro(call);
            CheckRC1.Verify(History5.Moves(this).Count(x=>x.Kind=="завершение карьеры" && x.HasPlayer(call.Id))==1,"retirement");

            var test=pendingCopy;
            var subject=test.FindPro(player.Id);
            int year=test.FinanceYear41;
            test.Day=test.Schedule(year).First().Day-14;
            CheckRC1.Verify(test.ReleaseTerms42(subject,false,100).Rate==50,"regular season minus 14");
            test.Day=(new DateTime(year+1,1,11)-Fixture.Start).Days;
            CheckRC1.Verify(test.ReleaseTerms42(subject,false,100).Rate==100,"deadline minus 14");
            test.Day=test.Schedule(year).Last().Day+3;
            CheckRC1.Verify(test.ReleaseTerms42(subject,false,100).Issue!=null,"playoff restriction");
            test.Day=3;
            subject.ReturnDay=7;
            CheckRC1.Verify(test.ReleaseTerms42(subject,false,100).Issue!=null,"injury restriction");
            subject.ReturnDay=0;
            var consent=test.Players.Where(x=>x.Team==Club && x.AgeIn(year)>=21 && x.Wage>=10)
                .Select(x=>test.ReleaseTerms42(x,true,100)).First(r=>r.Issue==null && r.Now>0);
            consent=test.ReleaseTerms42(consent.Player,true,consent.Ask);
            test.Release42(consent);
            test.Day=4;
            CheckRC1.Verify(consent.Player.Team<0 && consent.Future==0 && test.Money(Club)==consent.Cash &&
                test.Charge41(consent.Player,year,false,true,1,Club)>=consent.Departure.OldCap-consent.Departure.Retained,
                "mutual agreement, UFA and re-signing limit");
        }
    }

    internal partial class Office
    {
        internal void Windows42(string root)
        {
            var ours=game.Players.First(p=>p.Team==game.Club && !p.Relief);
            var rival=game.Players.First(p=>p.Team!=game.Club && p.Team>=0 && !p.Relief);
            OpenSwap(rival);
            var swaps=Desks.Last();
            ((ListView)swaps.Controls.Find("Give42",true).Single()).Items[0].Checked=true;
            OpenProfile(ours);
            OpenRelease42(ours);
            foreach (var f in Desks.ToArray())
            {
                Application.DoEvents();
                using (var bitmap=new Bitmap(f.Width,f.Height))
                {
                    f.DrawToBitmap(bitmap,new Rectangle(Point.Empty,f.Size));
                    bitmap.Save(Path.Combine(root,"form-"+Desks.IndexOf(f)+".png"));
                }
            }
            CheckRC1.Verify(Desks.Count>=3,"office, trade, player and release windows");
            CloseDesks();
        }
    }
}
