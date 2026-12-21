using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;

namespace HockeyOffice
{
    internal static partial class Rc12CareerStudy
    {
        // Only for the small two-path proof. Never decode proposals or feed any data back into play.
        // Discover the IDs in their defining fields; preserve references and multiplicity bijectively.
        static string Normalized(string path)
        {
            var ids=new Dictionary<string,string>(StringComparer.Ordinal);
            var definitions=new Regex("(?<=<InternationalBid85 Id=\")[0-9a-f]{32}(?=\")|(?<=<Badges><Key>)[0-9a-f]{32}(?=</Key>)",
                RegexOptions.CultureInvariant);
            var parts=new SortedDictionary<string,string>(StringComparer.Ordinal);
            using(var zip=ZipFile.OpenRead(path))
            foreach(var e in zip.Entries)
            using(var input=e.Open())
            {
                if(e.FullName!="career.xml"){parts.Add(e.FullName,Hash(input));continue;}
                Check(e.Length<128L*1024*1024,"Proof is for short slots");
                string xml;
                using(var r=new StreamReader(input,Utf8))xml=r.ReadToEnd();
                foreach(Match m in definitions.Matches(xml))
                    if(!ids.ContainsKey(m.Value))ids.Add(m.Value,"{technical-"+ids.Count+"}");
                foreach(var k in ids)xml=xml.Replace(k.Key,k.Value);
                using(var stream=new MemoryStream(Utf8.GetBytes(xml)))parts.Add(e.FullName,Hash(stream));
            }
            Check(parts.ContainsKey("career.xml"),"No world");
            using(var h=new Digest())
            {
                h.Put(ids.Count);
                foreach(var kv in parts)h.Put(kv.Key,kv.Value);
                return h.Finish();
            }
        }
        static void Compare(string pathA,string pathB)
        {
            var a=Normalized(pathA);
            Check(a==Normalized(pathB),"Non-technical slot difference");
            Console.WriteLine(a);
        }
    }
}
