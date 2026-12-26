using System;
using System.IO;
using System.Text;
using System.Xml.Serialization;
using System.Web.Script.Serialization;
using System.Linq;
using System.Collections.Generic;

namespace HockeyOffice
{
    // HM46 v1. Signed values use ZigZag. String dictionaries never outlive a block.
    internal sealed class Rows21
    {
        internal const int Limit=512;
        readonly Dictionary<string,int> keys = new Dictionary<string,int>(StringComparer.Ordinal);
        readonly List<string> texts = new List<string>();
        BinaryWriter output;
        BinaryReader input;
        internal Rows21(BinaryReader r) { input=r; }
        internal Rows21(BinaryWriter w) { output=w; }
        static readonly Encoding Utf8=new UTF8Encoding(false,true);
        const int MaxText=1024*1024;
        internal static void Require(bool ok)
        {
            if(!ok)throw new InvalidDataException("Повреждены данные архива карьеры.");
        }
        void Literal(ref string x)
        {
            if(output!=null)
            {
                Require(Utf8.GetByteCount(x)<=MaxText);
                output.Write(x);
            }
            else
            {
                // BinaryWriter prefixes a UTF-8 byte length, encoded in 7-bit groups.
                int n=0;
                for(int shift=0;;shift+=7)
                {
                    Require(shift<=14);
                    int b=input.ReadByte();
                    n|=(b&127)<<shift;
                    if(b<128)break;
                }
                Require(n<=MaxText && n<=input.BaseStream.Length-input.BaseStream.Position);
                x=Utf8.GetString(input.ReadBytes(n));
            }
        }
        internal int Size(int n,int max,int min=0)
        {
            Int(ref n);
            Require(n>=min && n<=max);
            return n;
        }
        internal void Match(int n)
        {
            int v=n; Int(ref v); Require(v==n);
        }
        bool Present(bool value)
        {
            Bit(ref value);
            return value;
        }

        void Number(ref long x)
        {
            if(output!=null)
            {
                ulong v=unchecked((ulong)((x<<1)^(x>>63)));
                while(v>=128) { output.Write((byte)((v&127)|128)); v>>=7; }
                output.Write((byte)v);
            }
            else
            {
                ulong v=0;
                for(int shift=0;shift<=63;shift+=7)
                {
                    byte b=input.ReadByte();
                    if(shift==63 && b>1) throw new InvalidDataException();
                    v|=(ulong)(b&127)<<shift;
                    if(b<128) { Require(shift==0 || b!=0); x=(long)(v>>1)^-((long)v&1); return; }
                }
                throw new InvalidDataException();
            }
        }
        void Int(ref int x)
        {
            long v=x;
            Number(ref v);
            if(input!=null) x=checked((int)v);
        }
        void Bit(ref bool x)
        {
            if(output!=null) output.Write(x);
            else { int n=input.ReadByte(); Require(n<=1); x=n!=0; }
        }
        void Label(ref string x)
        {
            if(Present(x!=null))Literal(ref x);
            else x=null;
        }
        // Dictionary local to one block, never String.Intern on career data.
        void Text(ref string x)
        {
            int k=0;
            if(output!=null && x!=null && !keys.TryGetValue(x,out k))
            {
                keys.Add(x,keys.Count+1);
                k=-1;
            }
            Int(ref k);
            if(k==-1)
            {
                Literal(ref x);
                if(input!=null)texts.Add(x);
            }
            else if(input!=null) { Require(k>=0 && k<=texts.Count); x=k==0?null:texts[k-1]; }
        }
        internal void Row(ClubEntry e)
        {
            Int(ref e.Day); Text(ref e.Description); Int(ref e.Opponent);
            Int(ref e.Price); Int(ref e.Crowd); Int(ref e.Capacity);
            Int(ref e.Signing); Bit(ref e.ExemptSigning41);
            Number(ref e.Tickets); Number(ref e.Food); Number(ref e.Drinks);
            Number(ref e.Merch); Number(ref e.Parking); Number(ref e.Partners);
            Number(ref e.Costs); Number(ref e.Salary); Number(ref e.Rescue73); Number(ref e.Due73);
            Number(ref e.Travel); Number(ref e.Investment); Number(ref e.Other); Number(ref e.Operations);
            Number(ref e.Founder); Number(ref e.Region); Number(ref e.League);
            Number(ref e.Events); Number(ref e.Passes); Number(ref e.Rent); Number(ref e.Settlement);
            Number(ref e.StaffCost); Number(ref e.Lodging); Number(ref e.Camp); Number(ref e.Interest);
            Number(ref e.DebtFlow); Number(ref e.FundFlow16); Number(ref e.Bonus); Number(ref e.Insurance);
            bool bill=e.Trace65!=null, receipt=e.Detail6!=null;
            Bit(ref bill); Bit(ref receipt);
            if(bill)
            {
                var t=e.Trace65??(e.Trace65=new Bill65());
                Identity(t,e.Day); Text(ref t.From); Text(ref t.To);
                Text(ref t.Source); Text(ref t.Currency); Text(ref t.WageFund16);
                Int(ref t.Year); Int(ref t.Accrued); Int(ref t.Due); Int(ref t.LastPayment);
                Int(ref t.Peer); Number(ref t.Value); Number(ref t.Paid); Number(ref t.Held16);
                Bit(ref t.Warned14);
            }
            if(receipt)
            {
                var r=e.Detail6??(e.Detail6=new Receipt6());
                Int(ref r.FoodUnits); Int(ref r.Cups); Int(ref r.FoodLimit); Int(ref r.DrinkLimit);
                Int(ref r.Lost); Int(ref r.Expected); Number(ref r.FoodCost); Number(ref r.DrinkCost);
                Number(ref r.ParkCost); Number(ref r.GoodsCost); Number(ref r.StockPaid);
                Number(ref r.Penalty); Number(ref r.Handling); Number(ref r.ExpectedGate);
                Bit(ref r.Web); Bit(ref r.Campaign);
            }
        }


        // Cash IDs are generated from the same club and serial as most contracts.
        // Fall back to the full strings whenever the reversible rule does not fit.
        void Identity(Bill65 b,int day)
        {
            int k=output!=null && b.Id!=null?b.Id.LastIndexOf("/cash/",StringComparison.Ordinal):-1;
            string club=k>0?b.Id.Substring(0,k):null;
            int serial=0;
            if(Present(k>0 && int.TryParse(b.Id.Substring(k+6),out serial) &&
                b.Id==club+"/cash/"+serial && b.Contract==club+"/"+day+"/"+serial))
            {
                Text(ref club); Int(ref serial);
                if(input!=null)
                {
                    b.Id=club+"/cash/"+serial;
                    b.Contract=club+"/"+day+"/"+serial;
                }
            }
            else { Label(ref b.Id); Label(ref b.Contract); }
        }

        internal void Row(Decision41 d)
        {
            Label(ref d.Id); Text(ref d.Kind); Text(ref d.Actor); Text(ref d.Player); Text(ref d.Other);
            Int(ref d.Day); Int(ref d.Buyer); Int(ref d.Seller); Int(ref d.Fee); Int(ref d.Signing);
            Int(ref d.Previous); Int(ref d.Wage); Int(ref d.End); Int(ref d.OtherWage);
            Number(ref d.Before); Number(ref d.After); Number(ref d.CashBefore); Number(ref d.CashAfter);
            Number(ref d.ForecastBefore); Number(ref d.ForecastAfter); Number(ref d.SellerBefore); Number(ref d.SellerAfter);
            Number(ref d.SellerCashBefore); Number(ref d.SellerCashAfter); Number(ref d.PayrollBefore); Number(ref d.PayrollAfter);
            Number(ref d.FutureBefore); Number(ref d.FutureAfter);
            if(Present(d.Public5!=null))
            {
                var p=d.Public5??(d.Public5=new PublicDeal5());
                Text(ref p.From); Text(ref p.To); Text(ref p.FromLeague); Text(ref p.ToLeague);
                Text(ref p.Name); Text(ref p.ReturnName); Text(ref p.Manager); Text(ref p.Currency);
                Int(ref p.Year); Text(ref p.Conditions); Int(ref p.FromClub); Int(ref p.ToClub);
                int n=Size(p.Extra?.Count??-1,1024,-1);
                if(input!=null && n>=0)p.Extra=new List<Asset5>(n);
                for(int i=0;i<n;i++)
                {
                    if(input!=null)p.Extra.Add(new Asset5());
                    var a=p.Extra[i];
                    Text(ref a.Player); Text(ref a.Name); Text(ref a.Kind); Bit(ref a.Reverse);
                }
            }
            if(Present(d.Exchange18!=null))
            {
                var x=d.Exchange18??(d.Exchange18=new ExchangeView18());
                Text(ref x.Counter); Int(ref x.Role); Int(ref x.Depth); Int(ref x.End); Int(ref x.Grade);
                Number(ref x.Wage);
            }
        }

        internal void Row(NewsItem n) { Int(ref n.Day); Text(ref n.Text); }
        internal void Row(Trip21 t) { Int(ref t.Day); Text(ref t.Route); Number(ref t.Travel); Number(ref t.Lodging); }
        void Labels(ref string[] list)
        {
            int n=Size(list?.Length??-1,1024,-1);
            if(input!=null && n>=0)list=new string[n];
            for(int i=0;i<n;i++)Text(ref list[i]);
        }
        internal void Row(ClubMessage m)
        {
            Bit(ref m.Seen); Int(ref m.Day); Text(ref m.Sender); Text(ref m.Subject); Text(ref m.Body);
            Text(ref m.Resolution); Text(ref m.PlayerId); Text(ref m.OfferedId); Text(ref m.CoachAtIssue);
            if(Present(m.Package42!=null))
            {
                var p=m.Package42??(m.Package42=new PackageBid42());
                Labels(ref p.Take); Labels(ref p.Give); Int(ref p.Fee);
            }
            if(Present(m.Staff64!=null))
            {
                var s=m.Staff64??(m.Staff64=new StaffThread64());
                Text(ref s.Key); Text(ref s.Author); Text(ref s.Signature); Text(ref s.LastResult);
                Int(ref s.Until); Int(ref s.WaitUntil); Int(ref s.Severity); Int(ref s.LastSent);
                Int(ref s.Deferred); Int(ref s.Reviewed); Int(ref s.GateDay); Number(ref s.InitialCash);
            }
        }

        internal void Observer(Player player)
        {
            string id=player.Id;
            Label(ref id);
            Require(id==player.Id);
            int n=Size(player.Sights9?.Count??0,256,1);
            if(input!=null)player.Sights9=new List<Sight9>(n);
            for(int i=0;i<n;i++)
            {
                if(input!=null)player.Sights9.Add(new Sight9());
                Sight(player.Sights9[i]);
            }
        }

        void Sight(Sight9 s)
        {
            Int(ref s.T); Int(ref s.D); Int(ref s.N); Int(ref s.Q); Int(ref s.R); Int(ref s.First);
            Int(ref s.Low); Int(ref s.High); Int(ref s.ForecastDay);
            int n=Size(s.V?.Length??-1,256,-1);
            if(output!=null)
            {
                output.Write(s.B);output.Write(s.F);output.Write(s.W);
                if(n>=0)output.Write(s.V);
            }
            else
            {
                s.B=input.ReadByte();s.F=input.ReadByte();s.W=input.ReadByte();
                if(n>=0) { s.V=input.ReadBytes(n); Require(s.V.Length==n); }
            }
            Text(ref s.M);
        }

        internal void Name(Name21 p) { Label(ref p.Id); Label(ref p.Name); }
        internal void Skater(PublicSkater p,Names21 names)
        {
            int key=Size(output==null?0:names.Key(p),names.All.Count-1);
            if(input!=null) { var n=names.All[key]; p.Id=n.Id; p.Name=n.Name; }
            Bit(ref p.Goalie);
            Int(ref p.Side); Int(ref p.Jersey); Int(ref p.Goals); Int(ref p.Assists);
            Int(ref p.Shots); Int(ref p.Ice); Int(ref p.Saves); Int(ref p.Against);
        }
    }

    // XmlSerializer visits all player occurrences, including historical copies
    // and future drafts. Use the same order as the XML rather than matching by
    // the current roster or assuming that a player ID occurs only once.
    internal sealed class Observers21 : IDisposable
    {
        [ThreadStatic] static Observers21 current;
        readonly Observers21 previous=current;
        internal readonly List<Player> Entries=new List<Player>();
        internal Observers21() { current=this; }
        public void Dispose() { current=previous; }
        internal static int Add(Player p)
        {
            if(current==null)throw new InvalidOperationException("Нет таблицы наблюдений.");
            current.Entries.Add(p);
            return current.Entries.Count;
        }
    }

    public partial class Player
    {
        // Only enabled inside the synchronous HM46 XML serializer.
        [XmlIgnore,ScriptIgnore]
        public int Observations21
        {
            get => Observers21.Add(this);
            set => Rows21.Require(value==Observers21.Add(this));
        }
        public bool ShouldSerializeObservations21()=>Sights9!=null && Sights9.Count!=0;
    }
}
