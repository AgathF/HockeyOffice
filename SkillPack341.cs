using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Serialization;

namespace HockeyOffice
{
    internal static partial class OpeningSkills341
    {
        internal const string FileName = "Skills343.gz";
        internal const string Digest = "c3f597637565a7322376c23528b019ecc2905d51c2b6f3a38e7e7298e1c0ef0e";
        internal const string PotentialOnly = "8128535d4daf70d2dc80261a61dccf802347e593a34349d2ae64016359fa7c5c";
        internal static string InstalledDigest => data.Value.Hash;
        internal const string PriorDigest342 = "3756039b2a02b3a96427b7316ecf7d6df095981c5b6c7e3a035994bee6275a81";
        internal const string LegacyDigest = "f8e2de128f22d1db3f2cb6f95e2b2c769574a877f9f15c046b14622db667ce8b";
        internal static string Location => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, FileName);
        internal static bool Installed => File.Exists(Location);

        // Only this factory opens private data. Saves contain their own state, including the opening provenance.
        static readonly Lazy<Store> data = new Lazy<Store>(()=>Read(File.ReadAllBytes(Location)));
        internal static void Require()
        {
            if (!Installed) throw new InvalidDataException("Для новой карьеры нужен файл хозяина Skills343.gz версии 5.1.");
            if (data.Value.Rows.Count!=3760 || InstalledDigest!=Digest) throw Invalid();
        }
        internal static InvalidDataException Invalid() =>
            new InvalidDataException("Не совпадают версия, схема или контрольная сумма PlayerSkills v5.");

        internal sealed class Row
        {
            internal readonly string Id, League, Rating, Kind, Alias, Map, Hand, Grades, Selection;
            internal readonly int StartAge, Birth, GameBirth, Club, Pay, Promise, Height, Weight, Current100, Role100, Peak;
            internal readonly int Base1000, Adjusted1000, Future100000, Aggression, Decisiveness;
            internal readonly byte[] Points;
            internal string Position => Kind=="G" ? "Вратарь" : Kind=="D" ? "Защитник" : "Нападающий";
            internal Row(string[] r)
            {
                if(r.Length!=25 && r.Length!=26) throw Invalid();
                int Number(int col) => int.Parse(r[col],CultureInfo.InvariantCulture);
                Id=r[0]; League=r[1]; Rating=r[2]; Kind=r[3]; Birth=Number(4); Alias=r[5]; Map=r[6];
                Hand=r[7]=="?" ? null : r[7]; Height=Number(8); Weight=Number(9); Grades=r[10];
                Current100=Number(11); Base1000=Number(12); Adjusted1000=Number(13); Future100000=Number(14);
                Points=Convert.FromBase64String(r[15]); Role100=Number(16); Peak=Number(17);
                Club=League=="NHL"?-1:Number(18); Pay=League=="NHL"?0:Number(19);
                GameBirth=League=="NHL"?Birth:Number(20); Selection=r[21]; Promise=Number(22);
                StartAge=r.Length==26 ? Number(25) : 0;
                Aggression=Number(23); Decisiveness=Number(24);
                if(Aggression<1 || Aggression>99 || Decisiveness<1 || Decisiveness>99 ||
                    Selection!="v5" || StartAge<0 || StartAge>99 || Base1000<Current100*10 || Current100!=Role100 || Grades.Any(c=>"ABCDE".IndexOf(c)<0) ||
                    (Kind!="G" && Kind!="D" && Kind!="F")) throw Invalid();
                if(League=="VHL" ? Promise<0 || Promise>2 || Pay<1 : Promise!=-1) throw Invalid();
                if((League!="NHL" && League!="KHL" && League!="VHL") || !Skills31.ValidMap(Map) ||
                    !Skills31.Hand(Hand) || Points.Length!=Skills31.For(Kind=="G").Length ||
                    Points.Any(v=>v<1 || v>99) || Grades.Length!=Points.Length ||
                    Skills341.Role(Kind).Score(Points)!=Role100 || Current100<100 || Current100>9900 ||
                    !Skills341.ValidPotential(Base1000,Adjusted1000,Future100000)) throw Invalid();
            }
        }

        internal sealed class Store
        {
            internal string Hash;
            internal readonly Dictionary<string,Row> Rows=new Dictionary<string,Row>(StringComparer.Ordinal);
            internal readonly Dictionary<string,Row> Aliases=new Dictionary<string,Row>(StringComparer.Ordinal);
        }
        internal static Store Read(byte[] packed)
        {
            byte[] raw;
            using(var src=new GZipStream(new MemoryStream(packed),CompressionMode.Decompress))
            using(var output=new MemoryStream())
            {
                var chunk=new byte[16384];
                int n;
                while((n=src.Read(chunk,0,chunk.Length))>0)
                {
                    if(output.Length+n>1024*1024) throw Invalid();
                    output.Write(chunk,0,n);
                }
                raw=output.ToArray();
            }
            var store=new Store();
            using(var sha=SHA256.Create())
                store.Hash=BitConverter.ToString(sha.ComputeHash(raw)).Replace("-","").ToLowerInvariant();
            // The v5.0 comparison stamp is still valid in existing saves only.
            if(store.Hash!=Digest) throw Invalid();
            using(var reader=new StringReader(Encoding.UTF8.GetString(raw)))
            {
                if(reader.ReadLine()!=Schema+"|"+AsOf+"|3760|3623") throw Invalid();
                foreach(bool keeper in new[]{false,true})
                    if(reader.ReadLine()!=string.Join("|",Skills31.For(keeper).Select(x=>x.Key))) throw Invalid();
                string line;
                while((line=reader.ReadLine())!=null)
                {
                    var row=new Row(line.Split('|'));
                    store.Rows.Add(row.Id,row);
                    if(row.League=="NHL" && row.Alias.Length>0) store.Aliases.Add(row.Alias,row);
                }
            }
            if(store.Rows.Count!=3760 || store.Rows.Values.Select(x=>x.Rating).Distinct().Count()!=3623 ||
                store.Rows.Values.Where(x=>x.Future100000!=0).Select(x=>x.Rating).Distinct().Count()!=25)
                throw Invalid();
            foreach(var x in store.Rows.Values)
            {
                Row main;
                if(!store.Rows.TryGetValue(x.Rating,out main) || main.Rating!=x.Rating || main.Kind!=x.Kind ||
                    main.StartAge!=x.StartAge || main.Grades!=x.Grades || main.Peak!=x.Peak || main.Current100!=x.Current100 || main.Base1000!=x.Base1000 || main.Adjusted1000!=x.Adjusted1000 ||
                    main.Aggression!=x.Aggression || main.Decisiveness!=x.Decisiveness || main.Future100000!=x.Future100000 ||
                    !main.Points.SequenceEqual(x.Points)) throw Invalid();
            }
            return store;
        }

        static Row Find(string league,string id)
        {
            Row row;
            if(id==null || (!data.IsValueCreated && !Installed)) return null;
            if(league=="NHL" && data.Value.Aliases.TryGetValue(id,out row)) return row;
            return data.Value.Rows.TryGetValue(id,out row) && row.League==league ? row : null;
        }
        static partial void Resolve(string league,string sourceId,ref string ratingId)
        {
            ratingId=Find(league,sourceId)?.Rating;
        }
        internal static void MatchIdentity82(NhlPerson82 person)
        {
            var r=Find("NHL",person.CanonicalId);
            if(r==null || r.Id!="nhl"+person.NhlId || r.Id!=person.CanonicalId ||
                r.Rating!=person.RatingId || r.Alias!=(person.ExistingId??"") ||
                person.PersonId!=(person.ExistingId??("nhl:"+person.NhlId)))
                throw new InvalidDataException("Разные реестры НХЛ и PlayerSkills v5.1 · "+person.NhlId);
        }
        static partial void ApplyNew(Player player,string league,string sourceId,ref bool applied)
        {
            var r=Find(league,sourceId);
            if(r==null || r.Position!=player.Position || player.Retired || player.Progress33!=null) return;
            if(league=="NHL")
            {
                if(player.Id!=r.Id && player.Id!=r.Alias && player.Id!="nhl:"+r.Id.Substring(3)) return;
                if(player.BirthYear>0 && player.BirthYear!=r.Birth) return;
            }
            else if(player.Id!=sourceId || (player.BirthYear>0 && player.BirthYear!=r.GameBirth && player.BirthYear!=r.Birth)) return;
            Skills341.Install(player,r);
            applied=true;
        }

        // G4.2 model terms are frozen independently of the sporting model.
        internal static int OpeningWage(Player p,int club)
        {
            var r=Find("KHL",p.Id);
            if(r==null || r.Club!=club || r.Pay<1) throw Invalid();
            return r.Pay;
        }
        internal static void VhlTerms(Player p)
        {
            var r=Find("VHL",p.Id);
            if(r==null || r.Club!=p.Team || !p.Detailed341) throw Invalid();
            p.Wage=p.StartingMarketWage=r.Pay;
            p.Role=Hockey.Roles[r.Promise];
        }
        internal static IEnumerable<int> PreviewKhl(int team)
        {
            return data.Value.Rows.Values.Where(x=>x.League=="KHL" && x.Club==team)
                .Select(x=>Skills341.Round(x.Current100/100.0));
        }
        internal static int OpeningRating(string league,string id)
        {
            var r=Find(league,id);
            return r==null ? 0 : Skills341.Round(r.Current100/100.0);
        }
    }

    public partial class Career
    {
        [XmlAttribute] public string SkillsVersion341, SkillsHash341;
        internal bool HasSkills341 => SkillsVersion341!=null;
        internal void CheckSkills341()
        {
            // A migrated career keeps its original source stamp. Never attach a new
            // opening pack on load, even if a different pack is installed on this PC.
            bool legacy=SkillsVersion341==OpeningSkills341.LegacySchema && SkillsHash341==OpeningSkills341.LegacyDigest;
            bool current=SkillsVersion341==OpeningSkills341.Schema &&
                (SkillsHash341==OpeningSkills341.Digest || SkillsHash341==OpeningSkills341.PotentialOnly);
            legacy|=SkillsVersion341==OpeningSkills341.Previous342 && SkillsHash341==OpeningSkills341.PriorDigest342;
            if(HasSkills341 ? !legacy && !current : SkillsHash341!=null) throw OpeningSkills341.Invalid();
            var unique=new HashSet<string>(StringComparer.Ordinal);
            foreach(var p in Everyone31().Concat(Reserve82).Concat(DeferredAgents84).Where(x=>x.Profile31?.Origin341!=null))
                if(!HasSkills341 || p.Profile31.Model!=SkillsVersion341 || !unique.Add(p.Profile31.Origin341.RatingId)) throw OpeningSkills341.Invalid();
        }
    }
}
