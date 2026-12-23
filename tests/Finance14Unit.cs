using System;
using System.IO;
using System.Linq;
using HockeyOffice;

internal static partial class Finance14
{
    static Career Fresh(int t)=>Career.NewOffice31(t,42191,true);
    static void Unit()
    {
        var c=Fresh(0);
        Check(c.Active65 && c.ValidData11 && c.SkillsHash341==Snapshots11.Full &&
            c.OpeningHash11==Snapshots11.Delta && c.Finance65.Length==84 && !ContractPolicy42.Bonuses,"data");
        var cash=c.Offices7.OrderBy(i=>i).Select(c.Money).ToArray();
        var pairs=c.Vhl7().Where(i=>c.Parent14(i)>=0).ToArray();
        Check(pairs.Length==11 && Terms65.All.Count(x=>x.Transfer>0)==7,"links");
        foreach(var p in Terms65.All.Where(x=>x.Transfer>0))
            Check(c.Parent14(p.Slot)==p.Owner.Slot,"CF1 parent "+p.Id);
        long total=0;
        foreach(int farm in pairs)
        {
            int parent=c.Parent14(farm);
            var p=Terms65.All[farm];
            var bills=c.Finance65[farm].Bills.Where(x=>x.Source=="farm").ToArray();
            Check(bills.Length==4 && bills.Sum(x=>x.Value)==Base14.Farm(p,parent) && bills.Sum(x=>x.Value)>=p.Transfer &&
                bills.All(x=>x.Peer==parent && x.Paid==0) && c.AnnualSupport(farm)==Base14.Support(p),"single guarantee");
            total+=bills.Sum(x=>x.Value);
        }
        Check(c.Offices7.Sum(c.Reserved14)==total && c.Available14(0)==cash[0]-c.Reserved14(0),"reserve");
        var preview=c.Project65(0,30);
        Check(preview.Plan.Free<=c.Available14(0) && preview.Parts.Take(8).Sum()==preview.Plan.End,"forecast");
        var all=c.Finance65.SelectMany(b=>b.Bills).Where(x=>x.Source=="farm").ToArray();
        Check(all.Select(x=>x.Id).Distinct().Count()==88 && all.Sum(x=>x.Value)==0,"pair IDs");
        c.Validate65();
        for(int i=1;i<=11;i++)c.Advance();
        Check(c.Date==new DateTime(2026,8,12) && c.Finance65[41].Bills.Single(x=>x.Source=="farm" && x.Due==11).Remaining==0,"12 August");
        var copy=Save(c,"after-12");
        long sent=copy.Money(0);
        copy.FinanceDay();copy.Sweep14();
        Check(sent==copy.Money(0),"no duplicate");
        Console.WriteLine("PASS 84 plans, 7 CF1 + 4 dependent, reserved "+total+", 12 August, reload");
        foreach(int percent in new[]{100,50,0})Aid(percent);
        Automatic();
        PartAndEnd();
        OldEnd();
        WageOrder();
        Risk(24);Risk(44);
        var loan=Fresh(0);
        loan.TestPayer65();
        loan.Validate65();
        var clubs=c.Vhl7().ToArray();
        Check(clubs.Length==30,"opening field");
        foreach(int team in clubs)
        {
            var office=Fresh(team);
            Check(office.Club==team && office.Lower7(team) && office.AnnualSupport(team)==Base14.Support(Terms65.All[team]),"VHL start "+team);
            office.Validate65();
        }
        Console.WriteLine("PASS 30 VHL solo starts");
    }
    static void Aid(int percent)
    {
        var c=Fresh(0);
        const int farm=41;
        var cap=c.Cap73(farm);
        c.TestMaturity65(farm,12000000,0);
        Check(c.Support232(c.Computer232(farm),true).Applied && c.Finance65[farm].Request14!=null,"request");
        Check(!c.Support232(c.Computer232(farm),true).Applied && !c.AnswerFarm14(c.Computer232(0),farm,0,100,true).Ok,"duplicate or unauthorised");
        c=Save(c,"request"+percent);
        if(percent==50)File.Copy(Slot("request50"),Path.Combine("artifacts","FinanceRequest14.xml"),true);
        Check(c.Offer14(farm)==12000000 && c.Finance65[farm].Drawn==0,"coverage "+c.Offer14(farm));
        var page=ClubBoard23.Read232(c.Local232(),"budget",c.SeasonYear,"",0);
        var key=page.Rows.Single(x=>x.Key?.StartsWith("budget/farm-41-")==true).Key;
        long before=c.Money(0),expected=12000000L*percent/100;
        var action=Order.ClubLocal231(c,key,percent);
        var answer=Decision231.Local(c,action);
        Check(answer.Ok && Decision231.Local(c,action).Repeat && !Decision231.Local(c,Order.ClubLocal231(c,key,percent)).Ok,
            "parent decision "+answer.Text);
        c=Save(c,"answer"+percent);
        Check(c.Finance65[farm].Drawn==expected && c.Money(0)==before-expected && c.Money(farm)==0 &&
            c.Accounts[farm].Unpaid73==12000000-expected && c.Draw65(farm)==0 && c.Cap73(farm)==cap &&
            !c.AnswerFarm14(c.Local232(),farm,0,percent,true).Ok,"aid once "+percent);
        Console.WriteLine("PASS parent "+percent+"% · "+expected+" with pending save, duplicate and stale keys");
    }
    static void Automatic()
    {
        var c=Fresh(41);
        c.TestMaturity65(41,80000000,0);
        var before=c.Money(0);var limit=c.Finance65[41].Limit;
        var view=ClubBoard23.Read232(c.Local232(),"budget",2026,"",0);
        Check(view.Rows.Any(x=>x.Cells[0].StartsWith("Родитель")) && view.Rows.Any(x=>x.Key=="budget/rescue"),"farm interface");
        Check(Decision231.Local(c,Order.ClubLocal231(c,"budget/rescue")).Ok &&
            c.Money(0)==before-limit && c.Finance65[41].Drawn==limit && c.Draw65(41)==0 &&
            c.Accounts[41].Unpaid73==80000000-limit,"AI parent limit");
        c.Validate65();
        c=Fresh(0);c.TestMaturity65(41,4500000,0);
        Check(Decision231.Local(c,Order.ClubLocal231(c,"budget/farm-aid",1)).Ok,"mandate");
        c.Support232(c.Computer232(41),true);
        Check(c.Finance65[41].Drawn==4500000 && c.Finance65[41].Request14==null,"delegated");
        c.Validate65();
        Console.WriteLine("PASS background and delegated parent, seasonal cap");
    }
    static void PartAndEnd()
    {
        var c=Fresh(38);const int farm=38,parent=4;
        var link=c.LinkFor73(farm);
        Check(c.Parent14(farm)==parent && c.RequestLink24(parent,link.Limit,1,false).Ok &&
            link.Through==2028 && c.Finance65[farm].Bills.Count(x=>x.Source=="farm")==4,"extension");
        c.Day=11;
        c.Adjust14(parent,5000000);
        c.Sweep14();
        var bill=c.Finance65[farm].Bills.Single(x=>x.Source=="farm" && x.Due==11);
        Check(bill.Paid==5000000 && bill.Remaining>0 && c.Money(parent)==0 &&
            c.Project65(farm,30).Parts[1]<bill.Remaining+c.AnnualSupport(farm)/10,"partial pair");
        long left=bill.Remaining;
        c=Save(c,"instalment");
        var result=c.RequestLink24(parent,0,0,true);
        Check(result.Ok && c.Parent14(farm)<0 && c.Reserved14(parent)==left,"end "+result.Text);
        Check(c.Finance65[farm].Bills.Count(x=>x.Source=="farm")==1,"future cancelled");
        c=Save(c,"ended");
        c.Adjust14(parent,left);c.Sweep14();c.Sweep14();
        Check(c.Reserved14(parent)==0 && c.Money(parent)==0,"old debt paid once");
        c.Validate65();
        Console.WriteLine("PASS extension, partial pair, end, reload, old balance "+left);
    }
    static void OldEnd()
    {
        const int farm=38,parent=4;
        var c=Fresh(farm);
        c.Day=10;
        // A v1 slot can still contain both future bills after a sporting termination.
        var oldFarm=c.Finance65[farm].Bills.Where(b=>b.Source=="farm").ToArray();
        var oldParent=c.Finance65[parent].Bills.Where(b=>b.Source=="farm" && b.Peer==farm).ToArray();
        Check(c.RequestLink24(parent,0,0,true).Ok,"legacy termination");
        c.Finance65[farm].Bills.AddRange(oldFarm);
        c.Finance65[parent].Bills.AddRange(oldParent);
        foreach(var b in c.Finance65)b.Version=1;
        c=Save(c,"old-end");
        c.Advance();
        Check(c.Day==11 && c.Finance65[farm].Bills.All(x=>x.Source!="farm") &&
            c.Finance65[parent].Bills.All(x=>x.Source!="farm" || x.Peer!=farm) &&
            c.Accounts[farm].Journal.All(x=>x.Trace65.Source!="farm"),"old pair reopened");
        c.Validate65();
        Console.WriteLine("PASS v1 termination before a due date");
    }
    static void WageOrder()
    {
        var c=Fresh(24);
        c.TestMaturity65(24,12000000,0);
        c=Save(c,"matured");
        c.Day++;
        c.TestMaturity65(24,9000000,0);
        c.Adjust14(24,13000000);
        var item=c.Accounts[24].Retail6.Items.First(x=>x.Active && x.Kind!=1);
        Check(!c.Merchandise232(c.Local232(),item,item.Price,0,1,true,true).Ok,"stock before payroll");
        c.Sweep14();c.Sweep14();
        var wages=c.Finance65[24].Bills.Where(x=>x.Source=="pay").OrderBy(x=>x.Due).ToArray();
        Check(wages[0].Remaining==0 && wages[1].Remaining==-8000000 && c.Money(24)==0,"FIFO");
        c.Adjust14(24,-10000000);
        Check(c.Interest14(0,c.Money(24))==0 && c.Interest14(120000000,c.Money(24))==1200000,"credit");
        c.Validate65();
        Console.WriteLine("PASS maturity save, stock block, evening FIFO, credit vs deficit");
    }
    static void Risk(int t)
    {
        var c=Fresh(t);
        long plan=c.AnnualSupport(t);
        var p=Terms65.All[t];
        long payroll=Base14.Payroll(p);
        long normal=plan+p.Reference-p.Core-p.Staff-p.Operations-162000000-payroll-payroll*p.Bps/10000;
        long risky=normal-(p.Reference-p.Core)/2-payroll/5-((payroll+payroll/5)*p.Bps/10000-payroll*p.Bps/10000);
        Check(c.Parent14(t)<0 && plan>p.Core && normal>=0 && risky<0 &&
            c.Project65(t,60,.5,payroll/5).Plan.End<c.Project65(t,60).Plan.End && plan==c.AnnualSupport(t),"independent risk");
        Console.WriteLine("PASS "+p.Id+" plan "+plan+" annual margin "+normal+" stress "+risky);
    }
}

namespace HockeyOffice
{
    public partial class Career
    {
        internal void Adjust14(int t,long target)
        {
            long delta=target-Money(t);
            Post(t,new ClubEntry{Day=Day,Description="Test cash",Costs=Math.Max(0,-delta),Tickets=Math.Max(0,delta)});
        }
    }
}
