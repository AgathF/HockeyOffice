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
        internal const string FileName = "Skills344.gz";
        internal const string Digest = "8bab020b209b02660f9eef7df434e9a74a1431a1b91f97c389759aebcd96c2a2";
        internal const string Packed344 = "fceca0420c340a797cb8a92edc937cd2f1d5efe65c0e6b63c9b4957352aa3c51";
        internal const string PreviousDigest343 = "c3f597637565a7322376c23528b019ecc2905d51c2b6f3a38e7e7298e1c0ef0e";
        internal const string PotentialOnly = "8128535d4daf70d2dc80261a61dccf802347e593a34349d2ae64016359fa7c5c";
        internal static string InstalledDigest => data.Value.Hash;
        internal const string PriorDigest342 = "3756039b2a02b3a96427b7316ecf7d6df095981c5b6c7e3a035994bee6275a81";
        internal const string LegacyDigest = "f8e2de128f22d1db3f2cb6f95e2b2c769574a877f9f15c046b14622db667ce8b";
        internal static string Location => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, FileName);
        internal static bool Installed => File.Exists(Location);

        // Only this factory opens private data. Saves contain their own state, including the opening provenance.
        static readonly Lazy<Store> original = new Lazy<Store>(()=>Read(Snapshots11.FileBytes(FileName,1024*1024)));
        static readonly Lazy<Store> full = new Lazy<Store>(()=>ReadFull(Snapshots11.FileBytes("Skills61.gz",1024*1024)));
        static Lazy<Store> data => Snapshots11.UseFull ? full : original;
        internal static void Require()
        {
            Snapshots11.Require();
            if(original.Value.Hash!=Digest || full.Value.Hash!=Snapshots11.Full)throw Invalid();
        }
        internal static InvalidDataException Invalid() =>
            new InvalidDataException("Не совпадают версия, схема или контрольная сумма PlayerSkills. Проверьте снимок карьеры и комплект RC18 Staff v3.");

        internal sealed class Row
        {
            internal readonly string Id, League, Rating, Kind, Alias, Map, Hand, Grades, Selection;
            internal readonly int StartAge, Birth, GameBirth, Club, Pay, Promise, Height, Weight, Current100, Role100, Peak;
            internal readonly int Base1000, Adjusted1000, Future100000, Aggression, Decisiveness;
            internal readonly int Recovery, OldOpening100;
        internal readonly string RecoveryGrade;
        internal readonly bool Conflict;
        internal readonly byte[] Points;
            internal string Position => Kind=="G" ? "Вратарь" : Kind=="D" ? "Защитник" : "Нападающий";
            internal Row(string[] r)
            {
                if(r.Length!=30) throw Invalid();
                int Number(int col) => int.Parse(r[col],CultureInfo.InvariantCulture);
                Id=r[0]; League=r[1]; Rating=r[2]; Kind=r[3]; Birth=Number(4); Alias=r[5]; Map=r[6];
                Hand=r[7]=="?" ? null : r[7]; Height=Number(8); Weight=Number(9); Grades=r[10];
                Current100=Number(11); Base1000=Number(12); Adjusted1000=Number(13); Future100000=Number(14);
                Points=Convert.FromBase64String(r[15]); Role100=Number(16); Peak=Number(17);
                Club=League=="NHL"?-1:Number(18); Pay=League=="NHL"?0:Number(19);
                GameBirth=League=="NHL"?Birth:Number(20); Selection=r[21]; Promise=Number(22);
                StartAge=Number(25);
                Recovery=Number(26); RecoveryGrade=r[27]; Conflict=r[28]=="1"; OldOpening100=Number(29);
                if(Recovery<1 || Recovery>99 || RecoveryGrade.Length!=1 || !"ABCDE".Contains(RecoveryGrade) ||
                    (r[28]!="0" && r[28]!="1") || Conflict!=(Base1000<Current100*10) ||
                    OldOpening100<100 || OldOpening100>9900 || Base1000<OldOpening100*10) throw Invalid();
                Aggression=Number(23); Decisiveness=Number(24);
                if(Aggression<1 || Aggression>99 || Decisiveness<1 || Decisiveness>99 ||
                    (Selection!="v6" && Selection!="bridge") || StartAge<0 || StartAge>99 || Current100!=Role100 || Grades.Any(c=>"ABCDE".IndexOf(c)<0) ||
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
        internal static Store Read(byte[] packed) => Decode(packed,false);
        internal static Store ReadFull(byte[] packed) => Decode(packed,true);
        static Store Decode(byte[] packed,bool isFull)
        {
            if(packed==null || packed.Length>1024*1024) throw Invalid();
            using(var sha=SHA256.Create())
                if(BitConverter.ToString(sha.ComputeHash(packed)).Replace("-","").ToLowerInvariant()!=(isFull?Snapshots11.Packed:Packed344))
                    throw Snapshots11.Broken(isFull?"Skills61.gz":FileName);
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
            if(store.Hash!=(isFull?Snapshots11.Full:Digest)) throw Invalid();
            using(var reader=new StringReader(new UTF8Encoding(false,true).GetString(raw)))
            {
                if(reader.ReadLine()!=(isFull?Snapshots11.FullSchema:Schema)+"|"+AsOf+"|3760|3623") throw Invalid();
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
            var club=store.Rows.Values.Where(x=>x.Selection=="v6").GroupBy(x=>x.Rating).Select(g=>g.First()).ToArray();
            if(club.Length!=2428 || club.Count(x=>x.Kind=="G")!=253 || club.Count(x=>x.Conflict)!=(isFull?464:458) ||
               club.Count(x=>x.Adjusted1000<x.Current100*10)!=(isFull?461:455) || club.Count(x=>x.Adjusted1000==x.Current100*10)!=(isFull?10:14))
                throw Invalid();
            foreach(var x in store.Rows.Values)
            {
                Row main;
                if(!store.Rows.TryGetValue(x.Rating,out main) || main.Rating!=x.Rating || main.Kind!=x.Kind ||
                    main.Recovery!=x.Recovery || main.RecoveryGrade!=x.RecoveryGrade || main.Selection!=x.Selection ||
                    main.OldOpening100!=x.OldOpening100 || main.StartAge!=x.StartAge || main.Grades!=x.Grades || main.Peak!=x.Peak || main.Current100!=x.Current100 || main.Base1000!=x.Base1000 || main.Adjusted1000!=x.Adjusted1000 ||
                    main.Aggression!=x.Aggression || main.Decisiveness!=x.Decisiveness || main.Future100000!=x.Future100000 ||
                    !main.Points.SequenceEqual(x.Points)) throw Invalid();
            }
            return store;
        }

        // Resolve only immutable provenance and the migration exception. Never reinstall opening
        // marks, reset training or restore lost potential when opening a saved game.
        internal static void Verify344(Player p,PlayerProfileV1 v,SkillOrigin341 o)
        {
            Row r;
            if(string.IsNullOrEmpty(o.SourceId) || !Installed || !(o.Full11?full:original).Value.Rows.TryGetValue(o.SourceId,out r) ||
                r.Rating!=o.RatingId || r.Kind!=o.Role || r.Selection!=o.Selection || r.Current100!=o.Opening100 ||
                r.Grades!=o.Evidence || r.Base1000!=o.Baseline1000 || r.Adjusted1000!=o.Adjusted1000 ||
                r.Future100000!=o.Weight100000 || r.StartAge!=o.StartAge343 || r.Conflict!=o.Conflict344 ||
                r.RecoveryGrade!=v.RecoveryGrade344 || r.Recovery!=o.OpeningRecovery344 ||
                (p.Id!=r.Id && p.Id!=r.Alias && !(r.League=="NHL" && p.Id=="nhl:"+r.Id.Substring(3)))) throw Invalid();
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
                throw new InvalidDataException("Разные реестры НХЛ и PlayerSkills · "+person.NhlId);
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
        internal static bool OriginalVhlRole427(Player p)
        {
            var origin=p.Profile31?.Origin341;
            return origin!=null && origin.SourceId==p.Id &&
                (origin.Full11?full:original).Value.Rows.TryGetValue(p.Id,out var r) &&
                r.League=="VHL" && p.Role==Hockey.Roles[r.Promise];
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
            if(HasSkills341 ? !ValidData11 : SkillsHash341!=null || OpeningHash11!=null || DataStamp11!=null) throw OpeningSkills341.Invalid();
            var unique=new HashSet<string>(StringComparer.Ordinal);
            foreach(var p in Everyone31().Concat(Reserve82).Concat(DeferredAgents84)
                .Concat(Draft84==null?Enumerable.Empty<Player>():Draft84.Unsigned).Where(x=>x.Profile31?.Origin341!=null))
                if(!HasSkills341 || p.Profile31.Model!=SkillsVersion341 ||
                    p.Profile31.Origin341.Full11!=(SkillsHash341==Snapshots11.Full) || !unique.Add(p.Profile31.Origin341.RatingId)) throw OpeningSkills341.Invalid();
        }
    }
}
