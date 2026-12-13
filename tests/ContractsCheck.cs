using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
namespace HockeyOffice {
 public partial class Career {
    static void Check41(bool ok,string msg){if(!ok)throw new Exception(msg);}
    internal void ContractTest41(){
        var v=FindPro("free-verba");
        Check41(v!=null&&v.Team<0&&Players.Contains(v),"FA Verba");
        var p=FindPro("sim100024");var q=FindPro("sim100079");
        Check41(p.Wage==70&&CapCharge(p)==70 && Package41.Read(p).Base==20000000&&q.Wage==124&&p.TopThreeBonus41==50,"Leivo or Barabanov");
        Check41(ContractText41(p)=="31.05.2027"&&ExtraCap41(5)==0 && CapCharge(q)==124,"contract end or club exemption");
        Console.WriteLine("KHL "+Players.Count(x=>x.Team>=0)+", reserve "+Farm.Count+", independent "+Independent41.Count+", MHL "+Youth41.Count+", measured juniors "+Youth41.Count(x=>x.VerifiedSize41));
        Console.WriteLine("payroll "+string.Join(",",Hockey.Teams.Select(Payroll)));
        Check41(Hockey.Teams.All(i=>Payroll(i)<=SalaryCap && Limits41(i,registered:true).Cap<=SalaryCap*Million41 && Limits41(i).Floor>=SalaryFloor*900000L),"initial payroll");
        var union=Players.Concat(Farm).Concat(Independent41).Concat(Youth41).ToArray();
        Check41(union.GroupBy(x=>x.Id).All(g=>g.Count()==1),"unique id");
        Check41(union.All(x=>x.BirthYear>0),"birth");
        Console.WriteLine("Leivo "+DealText41(p)+"\n"+MarketSummary(p));
        int lo=MarketWage(p),low=ClubFee(p);
        Check41(Quote(p,2,false,4,2,2).Accept>=70,"pay floor");
        p.Overall+=2;int raised=MarketWage(p);int high=ClubFee(p);
        Console.WriteLine("OVR +2, wage and transfer "+lo+" / "+low+" => "+raised+" / "+high);
        Check41(raised>lo&&high>low,"growth");p.Overall-=2;
        var a=Players.First(x=>x.Team==Club&&x!=p&&x.ContractEnd41==2027&&x.Overall<80);
        int trust=a.TrustOwner;Renew41(a,1,1,0);Check41(a.Cooldown41>Day&&a.TrustOwner<trust,"conflict");
        int old=RenewalAsk41(p,2,1);p.Morale=20;p.TrustOwner=20;int strained=RenewalAsk41(p,2,1);Check41(strained>old,"negotiation tension");p.Morale=50;p.TrustOwner=50;
        int cost=RenewalAsk41(p,2,1);
        Console.WriteLine(Renew41(p,2,cost,1));Check41(p.NextWage41==cost&&p.Wage==70&&p.Years==1,"deferred");
        long cash=Money(Club);Invest41(Club,6);Invest41(Club,15);Invest41(Club,6);Check41(Money(Club)==cash-15000000,"investment");
        string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".xml");
        Saves.Write(this,path);var c=Saves.Read(path);File.Delete(path);
        var cp=c.FindPro(p.Id);Check41(cp.NextWage41==cost&&c.SchoolSpent41[Club]==15&&c.Youth41.Count==Youth41.Count,"roundtrip");
        var defenders=c.Players.First(x=>x.Team==Club&&x.Position=="Защитник");
        var keeper=c.Players.First(x=>x.Team==Club&&x.Position=="Вратарь");
        for(int i=0;i<64;i++){
            var g=new PeriodGame{Home=Club,Away=0,Period=3,Day=70+i,Stage=1,MatchPoints=new[]{2,0},Score=new[]{4,1}};
            g.Squad.Add(new MatchPlayer{Played=true,Side=0,Id=p.Id,Goals=1,Assists=1,IceSeconds=1080,Shots=4});
            g.Squad.Add(new MatchPlayer{Played=true,Side=0,Id=defenders.Id,Assists=1,Takeaways=3,KillSeconds=145,IceSeconds=1400});
            g.Squad.Add(new MatchPlayer{Played=true,Side=0,Id=keeper.Id,Goalie=true,Saves=31,Against=1,IceSeconds=3600});
            c.Games.Add(g);
        }
        foreach(var x in new[]{cp,defenders,keeper}){
            double effect=c.MarketFactors41(x).Reg; Console.WriteLine("role signal "+x.Position+" "+effect);
            Check41(effect>.05,"season performance");
        }
        long before=c.Money(Club);
        c.Day=c.Schedule(2026).Last().Day;c.TopBonus41();c.TopBonus41();
        Check41(cp.PaidBonus41==50&&c.Money(Club)==before-50000000,"top bonus once");
        c.Day=(new DateTime(2027,6,1)-Fixture.Start).Days;c.ReviewDeals41();c.ReviewDeals41();
        Check41(cp.Team==Club&&cp.Wage==cost&&cp.NextWage41==0&&cp.ContractEnd41==2029&&cp.OpeningCommercial==0,"extension active");
        Check41(c.FindPro(a.Id).Team==-1,"unextended to FA");
        Console.WriteLine("OK. Economy / roles / performance / settlement / roster / renewals");
    }
 }
 internal partial class Office {
    internal void Screens41(){
        var p=game.Players.Single(x=>x.Id=="sim100024");
        OpenProfile(p); OpenRenewal41(p); OpenFarm(); OpenAcademy41(); OpenFunding41(); OpenStats41();
        Application.DoEvents();
        Console.WriteLine("Forms "+string.Join(", ",Desks.Select(d=>d.Text)));
        if(Desks.Count<6)throw new Exception("could not open forms independently");
        int i=0;
        foreach(var w in Desks.ToArray()){
            w.BringToFront();Application.DoEvents();
            using(var bmp=new Bitmap(w.Width,w.Height)){
                w.DrawToBitmap(bmp,new Rectangle(Point.Empty,w.Size));
                bmp.Save("screen"+i++ +".png");
            }
        }
        foreach(var w in Desks.ToArray())w.Close();
    }
 }
 internal class Tests41 {
    [STAThread] public static void Main(string[] args){
        Career.New(4,42191).ContractTest41();
        if(args.Contains("--headless"))return;
        var dir=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());
        Func<int,string> slot=i=>Path.Combine(dir,i+".xml");
        Saves.Write(Career.New(4,42191),slot(4));
        using(var f=new Office(slot)){ f.Show();Application.DoEvents();f.Screens41();f.Close();}
        Directory.Delete(dir,true);
    }
 }
}