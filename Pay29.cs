using System;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // Older roster/scouting code ranks whole-million offers. Keep its non-zero
    // ceiling and store the distance to the agreed amount in 100,000 RUB units.
    // All ledgers, bids and limits use integer roubles. Zero is the legacy case.
    internal static class Pay29
    {
        internal const int MaxWage=250;
        internal static long Rub(int ceiling,int cut=0)=>ceiling*1000000L-cut*100000L;
        internal static decimal Value(int ceiling,int cut)=>ceiling-cut/10m;
        internal static string Text(int ceiling,int cut)=>Value(ceiling,cut).ToString("0.#");
        internal static bool Valid(int team,int ceiling,int cut)=>cut==0 ||
            cut>0 && cut<10 && ceiling>=1 && ceiling<=MaxWage && !Nhl82.Is(team) && Rub(ceiling,cut)>=600000;

        internal static decimal Input(NumericUpDown editor)=>Math.Round(editor.Value,editor.DecimalPlaces,MidpointRounding.AwayFromZero);

        internal static void Configure(NumericUpDown input,bool enabled,bool lower)
        {
            input.DecimalPlaces=enabled?1:0;
            input.Increment=enabled?.1m:1m;
            input.Minimum=enabled && lower?.6m:1m;
            if(!enabled)input.Value=Math.Ceiling(input.Value);
        }
    }

    internal sealed partial class Order
    {
        // Arg is included in the decision digest and rejected by older hosts.
        internal int Cut29=>Arg==null?0:Arg.Length==1 && Arg[0]>='1' && Arg[0]<='9'?Arg[0]-'0':-1;
        internal Order Salary29(int seller,decimal salary,int years,int role,int fee=0)
        {
            int amount=(int)Math.Ceiling(salary);
            decimal cut=(amount-salary)*10;
            if(cut!=Math.Truncate(cut))throw new ArgumentOutOfRangeException(nameof(salary));
            Arg=cut==0?null:((int)cut).ToString();
            return Terms(seller,amount,years,role,fee);
        }
    }

    public partial class Player
    {
        [XmlAttribute,DefaultValue(0)] public int NextCut29;
        internal int Cut29=>TermsG41?.Cut29??0;
    }

    public partial class Career
    {
        long WageRub29(Player p,int year)
        {
            int amount=WageAt41(p,year);
            return amount==0?0:Pay29.Rub(amount,year>=p.ContractEnd41?p.NextCut29:p.Cut29);
        }

        // Only the lowest domestic VHL market tier is eligible. A different
        // position, a higher role or a new demand can change the floor.
        int EntryCut29(Player p,int t,int amount,int role)
        {
            if(amount!=1 || role!=0 || !World73 || !Lower7(t) || p.Team>=0 || p.JuniorRights)return 0;
            double rating=MarketRating36(t,p);
            return rating<60?4:rating<65?2:0;
        }
        internal decimal Rotation29(Player p)
        {
            if(p.Team>=0 || !World73 || !Lower7(Club) || !Domestic82(Club,p) || p.JuniorRights ||
                p.Retired || p.InSystem || p.Relief || MarketRating36(Club,p)>=65)return 0;
            int accept=Quote(p,Club,false,1,0,0).Accept;
            int cut=EntryCut29(p,Club,accept,0);
            return cut>0?Pay29.Value(accept,cut):0;
        }
        string AskText29(Player p,int ask,int accept,int role)=>
            EntryCut29(p,Club,accept,role)>0?Amount41(AgentFloor29(p,Club,accept,role)):ask.ToString();
        long AgentFloor29(Player p,int t,int amount,int role)=>Pay29.Rub(amount,EntryCut29(p,t,amount,role));
        internal long ExtensionAsk29(Player p,int amount,int role)=>Pay29.Rub(amount,
            amount==1 && p.Wage==1 && role==0 && Lower7(p.Team)?p.Cut29:0);

        internal bool Fractions29()=>Players.Concat(Farm).Any(p=>p.Cut29!=0 || p.NextCut29!=0) ||
            AgentOffers.Any(o=>o.Cut29!=0) || Talks.Any(x=>x.PreviousCut29!=0);
        internal void ValidatePay29()
        {
            if(Players.Concat(Farm).Any(p=>!Pay29.Valid(p.Team,p.Wage,p.Cut29) ||
                !Pay29.Valid(p.Team,p.NextWage41,p.NextCut29)) ||
                AgentOffers.Any(o=>!Pay29.Valid(o.Club,o.Wage,o.Cut29) || o.Cut29!=0 && o.Cross85))
                throw new InvalidDataException("Проверьте точную сумму оклада в сохранении.");
        }
    }
}
