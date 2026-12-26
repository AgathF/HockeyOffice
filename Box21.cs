using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

namespace HockeyOffice
{
    internal sealed class Name21
    {
        internal string Id,Name;
    }

    // One dictionary per league. A spelling belongs to an appearance, not to
    // today's roster. Int32 indices also work beyond 65,535 distinct pairs.
    internal sealed class Names21
    {
        internal readonly List<Name21> All=new List<Name21>();
        Dictionary<Tuple<string,string>,int> lookup;
        internal int Key(PublicSkater player)
        {
            if(lookup==null)
            {
                lookup=new Dictionary<Tuple<string,string>,int>();
                foreach(var n in All)lookup.Add(Tuple.Create(n.Id,n.Name),lookup.Count);
            }
            var key=Tuple.Create(player.Id,player.Name);
            if(!lookup.TryGetValue(key,out var index))
            {
                lookup.Add(key,index=All.Count);
                All.Add(new Name21 { Id=player.Id,Name=player.Name });
            }
            return index;
        }
    }

    public partial class Career
    {
        internal readonly Names21 LowerNames21=new Names21(),JuniorNames21=new Names21();
    }

    // The in-memory representation keeps a small numeric buffer per match.
    // Validate it once at load. Only a request for this match materializes rows.
    internal sealed class Box21
    {
        const int MaxRows=1024, MaxSize=64*1024;
        string original;
        Names21 names;
        byte[] bytes;
        internal Box21(string sheet=null) { original=sheet; }
        internal string Legacy => bytes==null?original:Sheets24.Pack(Read());

        internal static Box21 Create(Names21 table,IEnumerable<PublicSkater> rows)
        {
            var box=new Box21();
            box.Encode(table,rows.ToArray());
            return box;
        }

        void Encode(Names21 table,PublicSkater[] rows)
        {
            using(var data=new MemoryStream())
            using(var w=new BinaryWriter(data))
            {
                var codec=new Rows21(w);
                codec.Size(rows.Length,MaxRows);
                foreach(var p in rows)codec.Skater(p,table);
                Rows21.Require(data.Length<=MaxSize);
                bytes=data.ToArray();
                original=null;
                names=table;
            }
        }

        internal void Prepare(Names21 table)
        {
            if(table!=names && (bytes!=null || !string.IsNullOrEmpty(original)))Encode(table,Read());
        }

        internal PublicSkater[] Read() => bytes==null?Sheets24.Unpack(original):Decode(true);

        PublicSkater[] Decode(bool materialize)
        {
            using(var data=new MemoryStream(bytes))
            using(var r=new BinaryReader(data))
            {
                var codec=new Rows21(r);
                int n=codec.Size(0,MaxRows);
                var rows=materialize?new PublicSkater[n]:null;
                var scratch=materialize?null:new PublicSkater();
                for(int i=0;i<n;i++)codec.Skater(materialize?(rows[i]=new PublicSkater()):scratch,names);
                Rows21.Require(data.Position==data.Length);
                return rows;
            }
        }

        internal void Transfer(Names21 table,BinaryReader reader,BinaryWriter writer)
        {
            if(writer!=null)
            {
                writer.Write(bytes?.Length??(original==null?-1:0));
                if(bytes!=null)writer.Write(bytes);
            }
            else
            {
                int n=reader.ReadInt32();
                Rows21.Require(n>=-1 && n<=MaxSize);
                if(n<=0)original=n==0?"":null;
                else
                {
                    names=table;
                    bytes=reader.ReadBytes(n);
                    Rows21.Require(bytes.Length==n);
                    Decode(false);
                }
            }
        }
    }
}
