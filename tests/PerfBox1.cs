using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Collections.Generic;

namespace HockeyOffice
{
    internal static partial class PerfStudy1
    {
        // Measure a lossless alternative at the PublicSkater level. Dictionaries are
        // per league; preserve the historical spelling even when the same ID changes name.
        // Each stream has a length and checksum allowance. No on-disk importer.
        static long ProbeBuffer(Action<BinaryWriter> write,Action<BinaryReader> verify)
        {
            using(var buf=new MemoryStream())
            {
                using(var zip=new DeflateStream(buf,CompressionLevel.Fastest,true))
                using(var output=new BinaryWriter(zip)) write(output);
                buf.Position=0;
                using(var zip=new DeflateStream(buf,CompressionMode.Decompress,true))
                using(var input=new BinaryReader(zip))
                {
                    verify(input);
                    if(zip.ReadByte()!=-1)throw new InvalidDataException("trailing bytes");
                }
                return buf.Length+8;
            }
        }

        static long PackRows(string league,string[] sheets)
        {
            if(typeof(PublicSkater).GetFields().Length!=11) throw new InvalidDataException("schema");
            var keys=new Dictionary<Tuple<string,string>,int>();
            var rows=sheets.Select(s=>string.IsNullOrEmpty(s)?null:Sheets24.Unpack(s)).ToArray();
            foreach(var r in rows.Where(a=>a!=null).SelectMany(a=>a))
            {
                var key=Tuple.Create(r.Id,r.Name);
                if(!keys.ContainsKey(key))keys.Add(key,keys.Count);
            }
            var restored=new List<Tuple<string,string>>();
            long size=ProbeBuffer(w=>{
                w.Write(keys.Count);
                foreach(var k in keys.OrderBy(x=>x.Value))
                    foreach(var text in new[]{k.Key.Item1,k.Key.Item2})
                    {
                        w.Write(text!=null);
                        if(text!=null)w.Write(text);
                    }
            },r=>{
                int n=r.ReadInt32();
                if(n!=keys.Count)throw new InvalidDataException("dictionary");
                for(int i=0;i<n;i++)restored.Add(Tuple.Create(
                    r.ReadBoolean()?r.ReadString():null,r.ReadBoolean()?r.ReadString():null));
            });
            Metric(league+".names",keys.Count,"count");
            Metric(league+".dictionary",size,"bytes");
            Metric(league+".lines",rows.Sum(x=>x?.Length??0),"count");
            for(int start=0;start<rows.Length;start+=32)
            {
                int end=Math.Min(start+32,rows.Length);
                int Length(int i)=>rows[i]?.Length??(sheets[i]==null?-1:-2);
                size+=ProbeBuffer(w=>{
                    for(int i=start;i<end;i++)
                    {
                        w.Write(Length(i));
                        if(rows[i]==null)continue;
                        foreach(var p in rows[i])
                        {
                            w.Write(checked((ushort)keys[Tuple.Create(p.Id,p.Name)]));
                            w.Write(p.Goalie);
                            foreach(int x in new[]{p.Side,p.Jersey,p.Goals,p.Assists,p.Shots,p.Ice,p.Saves,p.Against})
                                w.Write(checked((short)x));
                        }
                    }
                },r=>{
                    for(int i=start;i<end;i++)
                    {
                        if(r.ReadInt32()!=Length(i))throw new InvalidDataException("size");
                        if(rows[i]==null)continue;
                        foreach(var p in rows[i])
                        {
                            var key=restored[r.ReadUInt16()];
                            if(key.Item1!=p.Id || key.Item2!=p.Name || r.ReadBoolean()!=p.Goalie ||
                                r.ReadInt16()!=p.Side || r.ReadInt16()!=p.Jersey || r.ReadInt16()!=p.Goals ||
                                r.ReadInt16()!=p.Assists || r.ReadInt16()!=p.Shots || r.ReadInt16()!=p.Ice ||
                                r.ReadInt16()!=p.Saves || r.ReadInt16()!=p.Against)
                                throw new InvalidDataException("changed player row");
                        }
                    }
                });
            }
            Metric(league+".box",size,"bytes");
            return size;
        }

        static void Box(Career c)
        {
            long bytes=PackRows("vhl",c.VhlGames.Select(g=>g.Sheet24).ToArray())+
                PackRows("mhl",c.JuniorGames41.Select(g=>g.Sheet82).ToArray());
            Metric("checked",1,"bool");
            // Size estimates only. No installation of a truncated world.
            foreach(var g in c.VhlGames)g.Sheet24=null;
            foreach(var g in c.JuniorGames41)g.Sheet82=null;
            void Bound(string key,bool binary)
            {
                using(var buf=new MemoryStream())
                using(var journal=binary?new MemoryStream():null)
                {
                    Saves.WriteTrial1(c,buf,journal,new List<byte[]>());
                    Metric(key,buf.Length+(journal?.Length??0)+bytes,"bytes");
                }
            }
            Bound("boxOnly",false);
            Bound("boxLedger",true);
            FoldStock(c);
            Bound("boxStock",false);
            Bound("boxStockLedger",true);
        }
    }
}
