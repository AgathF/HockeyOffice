using System;
using System.Linq;
using System.IO;
using System.Globalization;

namespace HockeyOffice
{
    internal static class Money14
    {
        [STAThread] static void Main()
        {
            string root=Environment.GetEnvironmentVariable("HOCKEY_HOME");
            if(string.IsNullOrEmpty(root)||Directory.Exists(root))throw new IOException("Fresh profile required");
            Directory.CreateDirectory(root);
            CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo("ru-RU");
            var c=Career.NewOffice31(NhlRules82.Team("LAK"),4204,true);
            c.CheckMoney14();
            var k=Career.NewOffice31(0,4204,true);
            var pan=k.Players.Single(p=>p.Name.Contains("Панарин") && p.Team==c.Club);
            Require(k.MarketPay14(pan)=="10,1–12,0 млн USD","Panarin from SKA");
            Require(SortableTable.ComparePay14("81–100 млн ₽","0,81–1,00 млн USD")==0 &&
                SortableTable.ComparePay14("81–100 млн ₽","0,81–1,20 млн USD")<0 &&
                SortableTable.ComparePay14("41–60 млн ₽","10.1–12.0 млн USD")<0,"visible bounds");
        }
        internal static void Require(bool ok,string name)
        {
            if(!ok)throw new InvalidDataException(name);
            Console.WriteLine("PASS "+name);
        }
    }

    public partial class Career
    {
        internal void CheckMoney14()
        {
            var book=CapView82(Club);
            void Triple(string name,long salary,long cash,long charge)
            {
                var p=Players.Single(x=>x.Team==Club && x.Name.Contains(name));
                var row=book.Rows.Single(x=>x.Id==p.Id);
                Money14.Require(row.Base==salary && row.Cash==cash && row.Charge==charge &&
                    decimal.Parse(RosterPay14(p))*1000000==charge && PackageText41(p).Contains("выплаты за год"),name);
            }
            Triple("Панарин",1000000,12000000,11000000);
            Triple("Кларк",1400000,7400000,7400000);
            foreach(string name in new[]{"Голдобин","Педан"})
            {
                var p=Players.Single(x=>x.Team==0 && x.Name.Contains(name));
                Money14.Require(MarketPay14(p)==(name=="Голдобин"?"81–100":"41–60")+" млн ₽",name);
            }
            int kept=0,two=0;
            foreach(int team in Nhl82.Teams)
            {
                var rows=CapView82(team).Rows;
                foreach(var p in Main82(team).Concat(Subs82(team)))
                {
                    bool down=Reserve82.Contains(p);
                    var a=Rate82(p,CapYear82);
                    if(a.Kept==0 && !(down && a.TwoWay))continue;
                    var row=rows.Single(x=>x.Id==p.Id);
                    if(a.Kept>0)kept++;
                    if(down && a.TwoWay)two++;
                    if(row.Cash!=a.Cost(down)||row.Charge!=a.Charge(down)||row.Kept!=a.Kept||
                        (team==Club && decimal.Parse(RosterPay14(p).TrimStart('≈',' '))*1000000!=row.Charge))
                        throw new InvalidDataException("Payroll mismatch");
                }
            }
            Money14.Require(kept>0 && two>0,"retained "+kept+" / two-way reserve "+two);
        }
    }
}
