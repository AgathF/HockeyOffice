using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Security.Cryptography;

namespace HockeyOffice
{
    internal static class Opening8
    {
        const string Digest="97e93f81ec975f1a090456d26fc9d4f9ce234f48c358c95a47e2c5b54944b21b";
        static string Location=>Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"OpeningRC8.dat");
        internal sealed class Entry
        {
            internal string Source,Rating;
            internal DateTime Birth;
            internal int From,To,Parent;
        }
        static readonly Lazy<Dictionary<string,Entry>> data=new Lazy<Dictionary<string,Entry>>(Read);
        static Dictionary<string,Entry> Read()
        {
            var rows=new Dictionary<string,Entry>(StringComparer.Ordinal);
            if(!File.Exists(Location))return rows; // Guest has no opening pack.
            byte[] raw=File.ReadAllBytes(Location);
            using(var sha=SHA256.Create())
                if(!string.Equals(BitConverter.ToString(sha.ComputeHash(raw)).Replace("-",""),Digest,StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Проверьте файл OpeningRC8.dat в комплекте Windows RC12 Integration.");
            foreach(var row in System.Text.Encoding.UTF8.GetString(raw).TrimEnd().Split('\n').Skip(1))
            {
                var f=row.Split('|');
                rows.Add(f[0],new Entry{Source=f[0],Rating=f[1],Birth=f[2]==""?default(DateTime):
                    DateTime.ParseExact(f[2],"yyyy-MM-dd",CultureInfo.InvariantCulture),
                    From=int.Parse(f[3]),To=int.Parse(f[4]),Parent=int.Parse(f[5])});
            }
            return rows;
        }
        internal static void Require()
        {
            if(data.Value.Count!=2428)throw new InvalidDataException("Для новой карьеры нужен OpeningRC8.dat из комплекта Windows RC12 Integration.");
        }
        internal static bool Birthday(Player p,out DateTime birthday)
        {
            birthday=default(DateTime);
            var o=p.Profile31?.Origin341;
            if(o?.SourceId==null || !data.Value.TryGetValue(o.SourceId,out var row) || row.Rating!=o.RatingId ||
                row.Birth==default(DateTime)) return false;
            birthday=row.Birth;
            return true;
        }
        internal static IEnumerable<Entry> Moves=>data.Value.Values.Where(r=>r.To!=0).OrderBy(r=>r.Source,StringComparer.Ordinal);
        internal static IEnumerable<int> Preview(string[][] seed,int team)
        {
            if(Snapshots11.UseMoves)
            {
                foreach(var rating in Opening11.Preview(team))yield return rating;
                yield break;
            }
            foreach(string k in seed.Where(r=>int.Parse(r[4])==team).Select(r=>r[0])
                .Concat(team==93?new[]{"sim100464","sim100465","sim100467"}:new string[0]))
            {
                if(data.Value.TryGetValue(k,out var r) && r.To!=0) continue;
                yield return OpeningSkills341.OpeningRating("VHL",k);
            }
            foreach(var r in Moves.Where(x=>x.To==team))
                yield return OpeningSkills341.OpeningRating("VHL",r.Source);
        }
    }

    public partial class Career
    {
        // Only between original terms and opening the first office. No load-time migration.
        void ApplyOpening8()
        {
            Opening8.Require();
            var players=VhlPlayers41().Where(p=>p.Profile31?.Origin341?.Selection=="v6")
                .ToDictionary(p=>p.Profile31.Origin341.SourceId);
            foreach(var r in Opening8.Moves)
            {
                if(!players.TryGetValue(r.Source,out var p) || p.Profile31.Origin341.RatingId!=r.Rating ||
                   p.AffiliateId!=r.From || (r.Parent>=0 && Affiliate.All.Single(a=>a.Id==r.To).Parent!=r.Parent))
                    throw new InvalidDataException("Не совпадают исходные составы ВХЛ и слой RC8.");
                bool loan=r.Parent>=0;
                p.Team=loan?r.Parent:Registry7.VSlot(r.To);
                p.AffiliateId=r.To;
                p.TwoWay=loan;
                if(loan)
                {
                    Independent41.Remove(p);
                    if(!Farm.Contains(p))Farm.Add(p);
                }
                else
                {
                    Farm.Remove(p);
                    if(!Independent41.Contains(p))Independent41.Add(p);
                }
                p.Source="ВХЛ · на 01.08.2026 · "+Hockey.Clubs[Registry7.VSlot(r.To)]+
                    (loan?" · клуб КХЛ "+Hockey.Clubs[r.Parent]:"")+" · условия договора в игре расчётные.";
            }
            ApplyOpening11(players);
        }
    }
}