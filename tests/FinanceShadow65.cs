using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Collections.Generic;
using System.Text;
using System.Threading;

namespace HockeyOffice
{
    // Reads a COPY of a frozen RC9 fixture through the RC10 compatibility path.
    // No advancement, orders, sampling, gate projection, RNG or writes to the model.
    internal static class FinanceShadow65
    {
        static void Check(bool ok,string s){if(!ok)throw new InvalidDataException(s);}
        static readonly string[] Modes={"RC10","timing","contracts","expenses","reserve","full"};
        static void Main(string[] args)
        {
            Thread.CurrentThread.CurrentCulture=CultureInfo.InvariantCulture;
            Console.OutputEncoding=Encoding.UTF8;
            var dest=Directory.CreateDirectory(args[1]).FullName;
            Environment.SetEnvironmentVariable("HOCKEY_HOME",dest);
            Environment.SetEnvironmentVariable("HOCKEY_FINANCE_RC10","1");
            var lines=new List<string>{"fixture,club,currency,month,variant,opening,start_debt,due,paid,closing,debt,net_before_aid,aid,min_cash_less_debt,first_arrears"};
            Career Copy(string f)
            {
                string to=Path.Combine(dest,f.Replace('/','-'));
                File.Copy(Path.Combine(args[0],"runA",f),to,true);
                return Saves.Read(to);
            }
            var k=Copy("K1/year-2026.xml");
            var v=Copy("V3/year-2027.xml");
            Compare(k,0,2026,340000000,"RC9-K1",lines);
            Compare(k,82,2026,120000000,"RC9-K1",lines);
            Compare(v,44,2027,52470037,"RC9-V3",lines);
            // Short live RC10 control: financial dates only, identical fixed events in all six columns.
            var c=Copy("K1/opening.xml");
            long opening=c.Money(0);
            for(int d=1;d<=31;d++){c.Day=d;c.AccrueRoster();c.FinanceDay();}
            Compare(c,0,2026,opening,"RC10-K1-Aug",lines,1);
            File.WriteAllLines(Path.Combine(dest,"Comparison-RC11.csv"),lines,new UTF8Encoding(true));
            Console.WriteLine("PASS shadow, rows "+(lines.Count-1));
        }

        static void Compare(Career c,int t,int y,long opening,string fixture,List<string> lines,int months=12)
        {
            var a=c.Accounts[t];
            var p=Terms65.All[t];
            int begin=Career.August(y),end=Career.August(y+1);
            long initial=c.Money(t);
            var events=a.Journal.Where(e=>e.Day>begin && e.Day<=end).ToArray();
            var fixedRows=events.Where(e=>e.Description=="Учредители, регион и спонсор").ToList();
            long partners=fixedRows.Sum(e=>e.Partners);
            var signed=new List<Bill65>();
            // In a frozen tape the total observed consideration is binding, even for mid-year replacements.
            Terms65.Split(signed,y,t,"ad",partners,months==12?4:1,3,0,28);
            var onlyDates=signed.ToList();
            Terms65.Split(onlyDates,y,t,"owner",fixedRows.Sum(e=>e.Founder),months==12?(Nhl82.Is(t)?11:10):1);
            Terms65.Split(onlyDates,y,t,"region",fixedRows.Sum(e=>e.Region),months==12?4:1,3);
            Terms65.Split(onlyDates,y,t,"league",events.Sum(e=>e.League),1,1,1,15);
            var plan=p.Plan(y,p.Id.StartsWith("V"),p.Owner?.Slot??-1,p.Children,p.External);
            plan.AddRange(signed);
            decimal scale=ClubMoney86.Scale(t)*1000000m;
            string M(long z)=>(z/scale).ToString("0.#######");
            for(int mode=0;mode<Modes.Length;mode++)
            {
                bool control=mode==0;
                long cash=mode>=4&&y==2026?p.Reserve:opening,debt=0,used=0,low=cash,tax=0;
                string first="";
                for(int m=0;m<months;m++)
                {
                    long start=cash,old=debt,due=0,paid=0,aid=0;
                    int stop=m==11?end:Terms65.Due(y,m+1,1)-1;
                    for(int day=Terms65.Due(y,m,1);day<=stop;day++)
                    {
                        var rows=events.Where(x=>x.Day==day).ToArray();
                        long value=rows.Sum(e=>e.Net);
                        long newDue=rows.Sum(e=>e.Due73);
                        long received=rows.Sum(e=>e.Rescue73);
                        long wages=rows.Sum(e=>e.Salary);
                        due+=newDue;
                        if(!control)
                        {
                            value+=wages-fixedRows.Where(e=>e.Day==day).Sum(e=>e.Net)-rows.Sum(e=>e.League);
                            if(mode>=2){value-=received;received=0;}
                            if(mode>=3)
                            {
                                value+=rows.Sum(e=>e.Operations+e.Insurance+(e.Description=="Аппарат клуба и инфраструктура"?e.StaffCost:0));
                                tax+=newDue*p.Bps;
                                value-=tax/10000;tax%=10000;
                            }
                            value+=(mode==1?onlyDates:plan).Where(b=>b.Due==day&&(mode>=3||b.Value>0||b.Source=="farm")).Sum(b=>b.Value);
                            if(mode==5 && debt+newDue>0)
                            {
                                received=Math.Min(Terms65.Line(p.Limit,0,0,used,0,80,false),
                                    Math.Min(debt+newDue,Math.Max(0,debt+newDue-cash-value)));
                                value+=received;used+=received;
                            }
                            wages=Math.Min(newDue+debt,Math.Max(mode==5?received:0,cash+value));
                            value-=wages;
                        }
                        aid+=received;
                        cash+=value;debt+=newDue-wages;paid+=wages;
                        if(first==""&&debt>0)first=Fixture.Start.AddDays(day).ToString("yyyy-MM-dd");
                        low=Math.Min(low,cash-debt);
                    }
                    if(control && m==months-1)
                        Check(cash==opening+events.Sum(e=>e.Net) && cash==c.Money(t) && debt==a.Unpaid73,"closing reconciliation "+p.Id);
                    Check(debt==old+due-paid && debt>=0,"wages");
                    if(control && t==82 && m==10)Check(debt==2529660 && first=="2027-06-30","WPG "+debt+" "+first);
                    if(control && t==44 && m==6)Check(debt==833831 && cash==-1054145,"Kaluga "+debt+" "+cash);
                    if(control && t==44 && m==7)Check(debt==0 && cash==10319237,"Kaluga March");
                    if(control && t==0 && m==11)Check(debt==239771702,"SKA");
                    lines.Add(string.Join(",",fixture,p.Id,p.Currency,new DateTime(y,8,1).AddMonths(m).ToString("yyyy-MM"),
                        Modes[mode],M(start),M(old),M(due),M(paid),M(cash),M(debt),M(cash-start-debt+old-aid),M(aid),M(low),first));
                }
                Console.WriteLine("{0} {1} {2} cash {3} debt {4} first {5}",fixture,p.Id,Modes[mode],M(cash),M(debt),first);
            }
            Check(initial==c.Money(t),"cash mutation");
        }
    }
}
