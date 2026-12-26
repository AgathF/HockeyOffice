using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Collections.Generic;

namespace HockeyOffice
{
    // In-memory experiment only. No reader for user-supplied binary data.
    // Order matches a fixed study schema. All public fields are checked independently by Review19.
    internal sealed class JournalBlock1
    {
        internal const int Limit=512;
        readonly Dictionary<string,int> keys = new Dictionary<string,int>(StringComparer.Ordinal);
        readonly List<string> texts = new List<string>();
        BinaryWriter output;
        BinaryReader input;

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
                    if(b<128) { x=(long)(v>>1)^-((long)v&1); return; }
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
            else x=input.ReadBoolean();
        }
        void Label(ref string x)
        {
            if(output!=null)
            {
                output.Write(x!=null);
                if(x!=null) output.Write(x);
            }
            else x=input.ReadBoolean()?input.ReadString():null;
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
                if(output!=null) output.Write(x);
                else texts.Add(x=input.ReadString());
            }
            else if(input!=null) x=k==0?null:texts[k-1];
        }
        void Row(ClubEntry e)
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
                Label(ref t.Id); Label(ref t.Contract); Text(ref t.From); Text(ref t.To);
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

        internal byte[] Encode(List<ClubEntry> entries,int first,int count)
        {
            using(var raw=new MemoryStream(128*1024))
            using(var packed=new MemoryStream())
            using(output=new BinaryWriter(raw))
            {
                for(int i=first;i<first+count;i++) Row(entries[i]);
                output.Flush();
                using(var deflate=new DeflateStream(packed,CompressionLevel.Fastest,true))
                    deflate.Write(raw.GetBuffer(),0,(int)raw.Length);
                return packed.ToArray();
            }
        }
        internal void Decode(byte[] data,List<ClubEntry> entries,int count)
        {
            using(var raw=new MemoryStream(128*1024))
            using(var packed=new MemoryStream(data))
            using(var deflate=new DeflateStream(packed,CompressionMode.Decompress))
            using(input=new BinaryReader(raw))
            {
                deflate.CopyTo(raw,16384);
                raw.Position=0;
                for(int i=0;i<count;i++)
                {
                    var e=new ClubEntry();
                    Row(e);
                    entries.Add(e);
                }
                if(raw.Position!=raw.Length) throw new InvalidDataException("block length");
            }
        }
    }

    public static partial class Saves
    {
        // The two buffers are test fixtures, never installed in a slot. The cache is valid
        // only for repeated writes of the SAME frozen world. No mutation tracking here.
        internal static void WriteTrial1(Career c,MemoryStream main,MemoryStream ledger,List<byte[]> cache)
        {
            if(ledger==null) { Write41(c,main); return; }
            var lists=c.Accounts.Select(a=>a.Journal).ToArray();
            try
            {
                int k=0;
                using(var writer=new BinaryWriter(ledger,System.Text.Encoding.UTF8,true))
                {
                    uint crc=0;
                    for(int t=0;t<lists.Length;t++)
                    {
                        var rows=lists[t];
                        writer.Write(rows.Count);
                        for(int start=0;start<rows.Count;start+=JournalBlock1.Limit)
                        {
                            int n=Math.Min(JournalBlock1.Limit,rows.Count-start);
                            byte[] data;
                            if(n==JournalBlock1.Limit && k<cache.Count) data=cache[k++];
                            else
                            {
                                data=new JournalBlock1().Encode(rows,start,n);
                                if(n==JournalBlock1.Limit) { cache.Add(data); k++; }
                            }
                            WriteBlock(writer,data,ref crc);
                        }
                        c.Accounts[t].Journal=new List<ClubEntry>();
                    }
                }
                Write41(c,main);
            }
            finally { for(int t=0;t<lists.Length;t++) c.Accounts[t].Journal=lists[t]; }
        }

        internal static Career ReadTrial1(MemoryStream main,MemoryStream ledger)
        {
            main.Position=0;
            Career copy=Read41(main);
            if(ledger==null) return copy;
            ledger.Position=0;
            using(var reader=new BinaryReader(ledger,System.Text.Encoding.UTF8,true))
            {
                uint crc=0;
                foreach(var a in copy.Accounts)
                {
                    int count=reader.ReadInt32();
                    if(count<0 || count>100000 || a.Journal.Count!=0) throw new InvalidDataException("rows");
                    a.Journal.Capacity=count;
                    while(a.Journal.Count<count)
                        new JournalBlock1().Decode(ReadBlock(reader,ref crc),a.Journal,
                            Math.Min(JournalBlock1.Limit,count-a.Journal.Count));
                }
                if(ledger.Position!=ledger.Length) throw new InvalidDataException("tail");
            }
            return copy;
        }
    }

    internal static partial class PerfStudy1
    {
        static void Ledger(Career c,int n)
        {
            var rows=c.Accounts.SelectMany(a=>a.Journal).ToArray();
            Metric("pastSeasons",rows.Count(e=>e.Day<Career.August(c.SeasonYear)),"count");
            Metric("web",rows.Count(e=>e.Detail6?.Web==true),"count");
            Metric("stock",rows.Count(e=>e.Detail6?.StockPaid>0),"count");
            Metric("gate",rows.Count(e=>e.Capacity>0),"count");
            Metric("descriptionCount",rows.Select(e=>e.Description).Distinct().Count(),"count");
            Metric("partialRows",c.Accounts.Sum(a=>a.Journal.Count%JournalBlock1.Limit),"count");
            for(trial=1;trial<=n;trial++)
            {
                var cache=new List<byte[]>();
                if(trial%2==1) MeasureCodec(c,"xml",null,false);
                MeasureCodec(c,"split",cache,false);
                MeasureCodec(c,"reuse",cache,trial==n);
                if(trial%2==0) MeasureCodec(c,"xml",null,false);
            }
        }

        static void MeasureCodec(Career c,string mode,List<byte[]> cache,bool checkFields)
        {
            GC.Collect();
            using(var main=new MemoryStream(64*1024*1024))
            using(var ledger=cache==null?null:new MemoryStream(24*1024*1024))
            {
                Time(mode+".encode",()=>Saves.WriteTrial1(c,main,ledger,cache));
                Metric(mode+".total",main.Length+(ledger?.Length??0),"bytes");
                Metric(mode+".ledger",ledger?.Length??0,"bytes");
                Career copy=null;
                GC.Collect();
                Time(mode+".decode",()=>copy=Saves.ReadTrial1(main,ledger));
                copy.Validate65();
                if(copy.Day!=c.Day || copy.OfficialSheets.Count!=c.OfficialSheets.Count ||
                    c.Offices7.Any(t=>c.Accounts[t].Journal.Count!=copy.Accounts[t].Journal.Count ||
                        c.Money(t)!=copy.Money(t))) throw new InvalidDataException(mode);
                if(checkFields)
                {
                    var stdout=Console.Out;
                    try { Console.SetOut(TextWriter.Null); Career.CompareLedger1(c,copy); }
                    finally { Console.SetOut(stdout); }
                    Metric("fieldsEqual",1,"bool");
                }
            }
        }
    }

    public partial class Career
    {
        internal static void CompareLedger1(Career a,Career b) => SameJournal19(a,b);
    }
}
