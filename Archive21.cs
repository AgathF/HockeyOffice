using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Xml.Serialization;
using static HockeyOffice.Rows21;

namespace HockeyOffice
{
    internal sealed class Page21
    {
        internal byte[] Hash,Packed;
    }

    public partial class Career
    {
        [XmlAttribute, System.ComponentModel.DefaultValue(0)] public int Storage21;
        internal string LegacySlot21;
        internal Dictionary<string,Page21> Pages21=new Dictionary<string,Page21>();
        internal int Reused21;
    }

    public static partial class Saves
    {
        const int StorageTag21=0x36344D48; // HM46, fail closed for HM45 readers
        const string Ledger21="ledger.bin", History21="history.bin", Lower21="lower.bin";

        static XmlSerializer CompactCodec21()
        {
            var fields=new XmlAttributeOverrides();
            void Skip(Type type,params string[] names)
            {
                foreach(string name in names)fields.Add(type,name,new XmlAttributes { XmlIgnore=true });
            }
            Skip(typeof(Career),"OfficialSheets","Transactions41","News","Inbox");
            Skip(typeof(ClubAccount),"Journal");
            Skip(typeof(VhlGame),"Sheet24");
            Skip(typeof(JuniorGame41),"Sheet82");
            Skip(typeof(ManagerDesk),"Mail");
            Skip(typeof(Player),"Sights9");
            fields.Add(typeof(Player),"Observations21",new XmlAttributes { XmlAttribute=new XmlAttributeAttribute("obs21") });
            return new XmlSerializer(typeof(Career),fields);
        }

        // ZipArchive on .NET Framework does not check the CRC of the XML on
        // extraction. Bind the other parts to the exact XML that owns them.
        sealed class Body21 : Stream
        {
            readonly Stream source;
            uint crc=uint.MaxValue;
            internal Body21(Stream stream) { source=stream; }
            internal uint Checksum => (source as SlotWriter.PartStream)?.Checksum??~crc;
            public override bool CanRead=>source.CanRead;
            public override bool CanWrite=>source.CanWrite;
            public override bool CanSeek=>false;
            public override long Length=>throw new NotSupportedException();
            public override long Position { get=>throw new NotSupportedException();set=>throw new NotSupportedException(); }
            public override long Seek(long offset,SeekOrigin origin)=>throw new NotSupportedException();
            public override void SetLength(long value)=>throw new NotSupportedException();
            public override void Flush()=>source.Flush();
            public override int Read(byte[] data,int offset,int size)
            {
                int n=source.Read(data,offset,size);
                crc=SlotWriter.PartStream.Update(crc,data,offset,n);
                return n;
            }
            public override void Write(byte[] data,int offset,int size)
            {
                source.Write(data,offset,size);
                if(!(source is SlotWriter.PartStream))crc=SlotWriter.PartStream.Update(crc,data,offset,size);
            }
        }

        // All parts are self-contained in every slot. The cache is disposable.
        // Re-encode mutable rows and compare the entire raw block's digest.
        // Never reuse compressed data based on count, dates or object identity.
        sealed class Archive21 : IDisposable
        {
            readonly Career c;
            readonly List<Player> observers;
            readonly SlotWriter zip;
            readonly ZipArchive source;
            readonly MemoryStream buffer=new MemoryStream(128*1024);
            readonly SHA256 hash=new SHA256CryptoServiceProvider();
            readonly Dictionary<string,Page21> next=new Dictionary<string,Page21>();
            BinaryReader input;
            BinaryWriter output;
            uint chain;
            const int MaxRaw=8*1024*1024;
            int total,reused;

            internal Archive21(Career career,SlotWriter writer,ZipArchive reader,List<Player> players)
            {
                c=career; zip=writer; source=reader; observers=players;
            }
            public void Dispose() { buffer.Dispose(); hash.Dispose(); }
            int Header(int value,bool match=true)
            {
                if(input!=null)
                {
                    int stored=input.ReadInt32();
                    Require(!match || stored==value);
                    value=stored;
                }
                else output.Write(value);
                chain=IndexCrcG1(chain,BitConverter.GetBytes(value));
                return value;
            }
            void Part21(string part,int tag,Action body)
            {
                using(var data=source==null?zip.Add(part,false):Part(source,part).Open())
                {
                    if(source!=null)input=new BinaryReader(data);
                    else output=new BinaryWriter(data);
                chain=bodyChecksum;
                    Header(StorageTag21); Header(tag); Header(c.Storage21); Header(c.Day);
                    Header(c.Club); Header(c.SeasonYear);
                    body();
                    if(source==null){output.Write(chain);output.Flush();}
                    else Require(input.ReadUInt32()==chain && data.ReadByte()==-1);
                }
            }

            void Frame(string key,int start,int count,Action<Rows21,BinaryReader,BinaryWriter> action)
            {
                buffer.SetLength(0);
                if(input==null)
                {
                    var w=new BinaryWriter(buffer);
                    var codec=new Rows21(w);
                    codec.Match(start); codec.Match(count);
                    action(codec,null,w);
                    w.Flush();
                    int size=Header(checked((int)buffer.Length));
                    Require(size>0 && size<=MaxRaw);
                    var digest=hash.ComputeHash(buffer.GetBuffer(),0,size);
                    if(c.Pages21.TryGetValue(key,out var old) && old.Hash.SequenceEqual(digest))
                    {
                        next.Add(key,old);
                        reused++;
                    }
                    else
                    {
                        using(var bytes=new MemoryStream())
                        {
                            using(var deflate=new DeflateStream(bytes,CompressionLevel.Optimal,true))
                                deflate.Write(buffer.GetBuffer(),0,size);
                            next.Add(key,new Page21 { Hash=digest,Packed=bytes.ToArray() });
                        }
                    }
                    WriteBlock(output,next[key].Packed,ref chain);
                }
                else
                {
                    int size=Header(0,false);
                    Require(size>0 && size<=MaxRaw);
                    var block=ReadBlock(input,ref chain);
                    buffer.SetLength(size);
                    using(var packed=new MemoryStream(block))
                    using(var inflate=new DeflateStream(packed,CompressionMode.Decompress))
                    {
                        for(int offset=0;offset<size;)
                        {
                            int n=inflate.Read(buffer.GetBuffer(),offset,size-offset);
                            Require(n>0);
                            offset+=n;
                        }
                        Require(inflate.ReadByte()==-1 && packed.Position==packed.Length);
                    }
                    var r=new BinaryReader(buffer);
                    var codec=new Rows21(r);
                    codec.Match(start); codec.Match(count);
                    action(codec,r,null);
                    Require(buffer.Position==size);
                    next.Add(key,new Page21 { Hash=hash.ComputeHash(buffer.GetBuffer(),0,size),Packed=block });
                }
            }

            void List21<T>(string name,List<T> rows,Action<Rows21,T> row,int step=Limit) where T:class,new()
            {
                int n=Header(rows.Count,false);
                Require(n>=0 && n<=10000000 && (total=checked(total+n))<=20000000);
                for(int start=0;start<n;start+=step)
                {
                    int count=Math.Min(step,n-start);
                    Frame(name+"/"+start,start,count,(codec,r,w)=>{
                        for(int i=start;i<start+count;i++)
                        {
                            if(r!=null)rows.Add(new T());
                            row(codec,rows[i]);
                        }
                    });
                }
            }

            void Ledger()
            {
                Header(c.Accounts?.Length??-1);
                if(c.Accounts==null)return;
                for(int i=0;i<c.Accounts.Length;i++)
                {
                    var a=c.Accounts[i];
                    Header(a==null?-1:i);
                    if(a!=null)
                    {
                        List21("cash"+i,a.Journal,(codec,e)=>codec.Row(e));
                        List21("trips"+i,a.Routes21,(codec,e)=>codec.Row(e));
                    }
                }
            }
            void History()
            {
                Header(observers.Count);
                for(int start=0;start<observers.Count;start+=64)
                {
                    int count=Math.Min(64,observers.Count-start);
                    Frame("scout/"+start,start,count,(codec,r,w)=>{
                        for(int i=start;i<start+count;i++)codec.Observer(observers[i]);
                    });
                }
                List21("deals",c.Transactions41,(codec,d)=>codec.Row(d));
                List21("news",c.News,(codec,n)=>codec.Row(n));
                List21("inbox",c.Inbox,(codec,m)=>codec.Row(m),128);
                Header(c.Room?.Members.Count??-1);
                if(c.Room==null)return;
                foreach(var m in c.Room.Members)
                {
                    Header(m.Club); Header(m.Slot); Header(m.Private==null?0:1);
                    chain=IndexCrcG1(chain,System.Text.Encoding.UTF8.GetBytes(m.Id??""));
                    if(m.Private!=null)List21("mail"+m.Slot,m.Private.Mail,(codec,e)=>codec.Row(e),128);
                }
            }

            void League(string name,Names21 table,int n,Func<int,Box21> box,Action<Rows21,int> game)
            {
                if(source==null)for(int i=0;i<n;i++)box(i).Prepare(table);
                List21(name+"names",table.All,(codec,p)=>codec.Name(p));
                Header(n);
                const int step=128;
                for(int start=0;start<n;start+=step)
                {
                    int count=Math.Min(step,n-start);
                    Frame(name+"/"+start,start,count,(codec,r,w)=>{
                        for(int i=start;i<start+count;i++)
                        {
                            game(codec,i);
                            box(i).Transfer(table,r,w);
                        }
                    });
                }
            }
            void Lower()
            {
                League("vhl",c.LowerNames21,c.VhlGames.Count,i=>c.VhlGames[i].Box,(codec,i)=>{
                    var g=c.VhlGames[i];
                    codec.Match(g.Year);codec.Match(g.Day);codec.Match(g.Stage);codec.Match(g.Home);
                    codec.Match(g.Away);codec.Match(g.A);codec.Match(g.B);codec.Match(g.Extra?1:0);
                    codec.Match(g.Forfeit24?1:0);codec.Match(g.Full24?1:0);
                });
                League("mhl",c.JuniorNames21,c.JuniorGames41.Count,i=>c.JuniorGames41[i].Box,(codec,i)=>{
                    var g=c.JuniorGames41[i];
                    codec.Match(g.Year);codec.Match(g.Day);codec.Match(g.Stage);codec.Match(g.Home);
                    codec.Match(g.Away);codec.Match(g.A);codec.Match(g.B);codec.Match(g.Extra);
                });
            }

            uint bodyChecksum;
            internal void Run(uint checksum)
            {
                bodyChecksum=checksum;
                Part21(Ledger21,1,Ledger);
                Part21(History21,2,History);
                Part21(Lower21,3,Lower);
                c.Pages21=next;
                c.Reused21=reused;
            }
        }
    }
}
