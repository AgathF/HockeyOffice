using System;
using System.IO;
using System.IO.Compression;
using System.Linq;

namespace HockeyOffice
{
    internal static partial class PerfStudy1
    {
        static void Controls(Career c,string input,int n)
        {
            for(trial=1;trial<=n;trial++)
            {
                Time("readWarmBytes",()=>{
                    using(var file=File.OpenRead(input)) file.CopyTo(Stream.Null);
                });
                Time("inflate",()=>{
                    using(var z=ZipFile.OpenRead(input))
                    using(var body=z.GetEntry("career.xml").Open()) body.CopyTo(Stream.Null);
                });
                Time("xmlNull",()=>Saves.WriteBody1(c,Stream.Null));
                foreach(var level in new[]{CompressionLevel.Fastest,CompressionLevel.Optimal})
                using(var output=new MemoryStream(64*1024*1024))
                {
                    Time("xml"+level,()=>{
                        using(var zip=new DeflateStream(output,level,true)) Saves.WriteBody1(c,zip);
                    });
                    Metric("bytes"+level,output.Length,"bytes");
                }
            }
        }

        static void CompareBlocks(Career a,Career b)
        {
            if(b.Room!=null || b.Club!=a.Club || b.Day<=a.Day || b.Accounts.Length!=a.Accounts.Length)
                throw new InvalidDataException("paired copies only");
            int same=0,whole=0;
            long bytes=0;
            const int size=JournalBlock1.Limit;
            foreach(int t in a.Offices7)
            {
                var old=a.Accounts[t].Journal;
                var now=b.Accounts[t].Journal;
                for(int i=0;i+size<=old.Count;i+=size)
                {
                    whole++;
                    if(i+size>now.Count) continue;
                    byte[] data=new JournalBlock1().Encode(old,i,size);
                    if(data.SequenceEqual(new JournalBlock1().Encode(now,i,size))) { same++; bytes+=data.Length; }
                }
            }
            Metric("days",b.Day-a.Day,"count");
            Metric("newTotal",b.Offices7.Sum(t=>b.Accounts[t].Journal.Count),"count");
            Metric("whole",whole,"count");
            Metric("same",same,"count");
            Metric("sameBytes",bytes,"bytes");
        }
    }

    public static partial class Saves
    {
        internal static void WriteBody1(Career c,Stream target)
        {
            using(var xml=Writer(target)) Codec.Main.Value.Serialize(xml,c);
        }
    }
}
