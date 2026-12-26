using System;
using System.IO;
using System.IO.Compression;
using System.Linq;

namespace HockeyOffice
{
    internal static partial class PerfStudy1
    {
        static void Sheets(Career c)
        {
            MeasureSheets("vhl",c.VhlGames.Select(g=>g.Sheet24).ToArray());
            MeasureSheets("mhl",c.JuniorGames41.Select(g=>g.Sheet82).ToArray());
        }

        // Test the size of the public sheets only. Keep the order and distinguish absent
        // sheets from empty strings. No changes to the game serializer or protocol.
        static void MeasureSheets(string league,string[] sheets)
        {
            long rawBytes=0,gzipBytes=0;
            byte[][] plain=sheets.Select(s=>{
                if(s==null) return null;
                if(s=="") return new byte[0];
                var packed=Convert.FromBase64String(s);
                gzipBytes+=packed.Length;
                using(var zip=new GZipStream(new MemoryStream(packed),CompressionMode.Decompress))
                using(var body=new MemoryStream())
                {
                    zip.CopyTo(body,16384);
                    rawBytes+=body.Length;
                    return body.ToArray();
                }
            }).ToArray();
            Metric(league+".games",sheets.Length,"count");
            Metric(league+".sheets",sheets.Count(s=>!string.IsNullOrEmpty(s)),"count");
            Metric(league+".utf16",sheets.Sum(s=>(long)(s?.Length??0)*2),"bytes");
            Metric(league+".gzip",gzipBytes,"bytes");
            Metric(league+".json",rawBytes,"bytes");
            foreach(int width in new[]{1,8,32,128})
            {
                long bytes=0,largest=0;
                for(int start=0;start<plain.Length;start+=width)
                {
                    int end=Math.Min(plain.Length,start+width);
                    using(var packed=new MemoryStream())
                    {
                        using(var zip=new DeflateStream(packed,CompressionLevel.Fastest,true))
                        using(var output=new BinaryWriter(zip))
                        {
                            for(int i=start;i<end;i++)
                            {
                                output.Write(plain[i]?.Length??-1);
                                if(plain[i]!=null) output.Write(plain[i]);
                            }
                        }
                        bytes+=packed.Length+8; // allowance for length and checksum
                        packed.Position=0;
                        long inflated=0;
                        using(var zip=new DeflateStream(packed,CompressionMode.Decompress))
                        using(var input=new BinaryReader(zip))
                        {
                            for(int i=start;i<end;i++)
                            {
                                int length=input.ReadInt32();
                                if(length!=(plain[i]?.Length??-1) ||
                                    (length>0 && !input.ReadBytes(length).SequenceEqual(plain[i])))
                                    throw new InvalidDataException("public sheet mismatch");
                                inflated+=4+Math.Max(0,length);
                            }
                            if(zip.ReadByte()!=-1) throw new InvalidDataException("unexpected sheet");
                        }
                        largest=Math.Max(largest,inflated);
                    }
                }
                Metric(league+".block"+width,bytes,"bytes");
                Metric(league+".maxPlain"+width,largest,"bytes");
            }
        }
    }
}
