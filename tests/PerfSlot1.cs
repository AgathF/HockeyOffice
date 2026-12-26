using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Xml;

namespace HockeyOffice
{
    internal static partial class PerfStudy1
    {
        // Offline only. One independent Deflate stream per name estimates packed shares.
        // Overlapping detail rows must not be added to the top-level rows.
        sealed class Part : IDisposable
        {
            readonly MemoryStream buffer = new MemoryStream();
            readonly DeflateStream zip;
            public int Count, Raw;
            public Part() { zip = new DeflateStream(buffer, CompressionLevel.Fastest, true); }
            public void Add(byte[] b, int start, int end)
            {
                zip.Write(b, start, end-start);
                Raw += end-start;
                Count++;
            }
            public void Report(string key)
            {
                zip.Dispose();
                Console.WriteLine("{0},{1},{2},{3}", key, Count, Raw, buffer.Length);
            }
            public void Dispose() { zip.Dispose(); buffer.Dispose(); }
        }

        static void Layout(string path)
        {
            Console.WriteLine("part,count,raw_bytes,packed_bytes");
            using (var z = ZipFile.OpenRead(path))
            {
                foreach (var e in z.Entries)
                    Console.WriteLine("zip/{0},1,{1},{2}", e.Name, e.Length, e.CompressedLength);
                long bytes = new FileInfo(path).Length;
                Console.WriteLine("zip/overhead,1,{0},{0}", bytes-z.Entries.Sum(e=>e.CompressedLength));
                var entry = z.GetEntry("career.xml");
                if (entry.Length > 768L*1024*1024) throw new InvalidDataException("offline sample too large");
                var xml = new byte[checked((int)entry.Length)];
                using (var input = entry.Open())
                {
                    for (int i=0, n; i<xml.Length; i+=n)
                        if ((n=input.Read(xml, i, xml.Length-i))==0) throw new EndOfStreamException();
                }
                // Validate before scanning byte offsets. Only compact UTF-8 XmlSerializer output.
                using (var reader = XmlReader.Create(new MemoryStream(xml), new XmlReaderSettings
                    { DtdProcessing=DtdProcessing.Prohibit, XmlResolver=null }))
                {
                    if (reader.MoveToContent()!=XmlNodeType.Element || reader.Name!="Career")
                        throw new InvalidDataException("expected Career");
                    while (reader.Read()) { }
                }
                var sections = new Dictionary<string,Part>();
                var stack = new int[128];
                int depth=0, first=-1, last=-1, topBytes=0;
                void Record(string key,int start,int end)
                {
                    if(!sections.TryGetValue(key,out var part)) sections.Add(key,part=new Part());
                    part.Add(xml,start,end);
                }
                for (int i=0; i<xml.Length; i++)
                {
                    if (xml[i]!='<') continue;
                    int start=i;
                    if (xml[++i]=='!') throw new InvalidDataException("unsupported markup");
                    bool closing=xml[i]=='/', header=xml[i]=='?';
                    byte quote=0;
                    while (i<xml.Length)
                    {
                        byte b=xml[i];
                        if (quote!=0) { if (quote==b) quote=0; }
                        else if (b=='"' || b==39) quote=b;
                        else if (b=='>') break;
                        i++;
                    }
                    if (header) continue;
                    if (!closing) stack[depth++]=start;
                    if (!closing && xml[i-1]!='/') continue;
                    start=stack[--depth];
                    if (depth==0) continue;
                    if (depth>1 && !Detail(xml,start+1)) continue;
                    int p=start+1;
                    while (xml[p]!=' ' && xml[p]!='>' && xml[p]!='/') p++;
                    string name=Encoding.UTF8.GetString(xml,start+1,p-start-1);
                    string key=(depth==1?"top/":"detail/")+name;
                    if (depth==1)
                    {
                        if (first<0) first=start;
                        if (last>=0 && last!=start) throw new InvalidDataException("noncompact XML");
                        last=i+1;
                        topBytes+=last-start;
                    }
                    Record(key,start,i+1);
                    if(name=="ClubEntry" && Stock(xml,start,i+1)) Record("detail/StockEntry",start,i+1);
                }
                if (depth!=0 || first<0 || topBytes!=last-first) throw new InvalidDataException();
                using (var root=new Part())
                {
                    root.Add(xml,0,first);
                    root.Add(xml,last,xml.Length);
                    root.Report("top/_envelope");
                }
                foreach (var item in sections.OrderByDescending(x=>x.Value.Raw))
                {
                    item.Value.Report(item.Key);
                    item.Value.Dispose();
                }
            }
        }

        // The study schema emits an integer attribute even for a zero cost.
        static bool Stock(byte[] xml,int pos,int end)
        {
            const string label=" StockPaid=\"";
            for(int i=pos;i<end-label.Length;i++)
            {
                if(xml[i]!=' ' || xml[i+1]!='S') continue;
                int n=2;
                while(n<label.Length && xml[i+n]==label[n]) n++;
                if(n==label.Length) return xml[i+n]>='1' && xml[i+n]<='9';
            }
            return false;
        }
        static readonly string[] details={"ClubEntry","Trace65","Detail6","Obs9","Sheet24","Sheet82"};
        static bool Detail(byte[] xml,int pos)
        {
            foreach (var s in details)
            {
                if (xml[pos]!=s[0] || pos+s.Length>=xml.Length) continue;
                int n=1;
                while (n<s.Length && xml[pos+n]==s[n]) n++;
                if (n==s.Length && (xml[pos+n]==' ' || xml[pos+n]=='>' || xml[pos+n]=='/')) return true;
            }
            return false;
        }
    }
}
