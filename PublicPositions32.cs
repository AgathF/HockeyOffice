using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace HockeyOffice
{
    // Presentation only. Never seeds the simulation, a save or a scouting assignment.
    internal static class PublicPositions32
    {
        const string Digest="27CC6FC799FD2846EE1E6963ABF0DD12926C8FB2C4AE27DE7E483730D0E233BA";
        static readonly Dictionary<string,string[]> Records=Load();
        static readonly Role31 Centre=Skills31.Roles.Single(r=>r.Key=="C");
        static readonly Role31 Forward=Skills31.Roles.Single(r=>r.Key=="F");

        static Dictionary<string,string[]> Load()
        {
            var rows=new Dictionary<string,string[]>(StringComparer.Ordinal);
            using(var src=typeof(PublicPositions32).Assembly.GetManifestResourceStream("PublicPositions32.csv"))
            {
                if(src==null) return rows;
                using(var sha=SHA256.Create())
                    if(BitConverter.ToString(sha.ComputeHash(src)).Replace("-","")!=Digest)
                        throw new InvalidDataException("Проверьте версию справочника позиций.");
                src.Position=0;
                using(var reader=new StreamReader(src,Encoding.UTF8))
                {
                    string line;
                    while((line=reader.ReadLine())!=null)
                    {
                        var r=line.Split('|');
                        rows.Add(r[0],r);
                    }
                }
            }
            return rows;
        }

        static string[] Lookup(Player p)
        {
            string[] row;
            if(p.Profile31==null || p.Id==null || !Records.TryGetValue(p.Id,out row)) return null;
            return row[1]==(p.Position=="Вратарь"?"G":p.Position=="Защитник"?"D":"F") ? row : null;
        }

        internal static string Hand(Career c,Player p)
        {
            var row=Lookup(p);
            if(p.Profile31==null || (row!=null && row[4]=="!")) return "?";
            var v=p.Profile31;
            var known=v.Goalie?v.Catches:v.Shoots;
            if(known=="L" || known=="R") return known;
            if(row==null) return "?";
            if(c.OpeningHash31==Career.Dated31) return row[2][6].ToString();
            if(c.OpeningHash31==Career.Archive31) return row[3][6].ToString();
            return row[4];
        }

        internal static bool Rated(string map)
        {
            return map!=null && map.Any(ch=>ch>='1' && ch<='3');
        }

        internal static string Recorded(Career c,Player p)
        {
            var saved=p.Profile31?.Map;
            if(Rated(saved) || (saved!=null && saved.Contains("0"))) return saved;
            var row=Lookup(p);
            if(row==null) return saved;
            return row[c.OpeningHash31==Career.Dated31?2:3].Substring(0,6);
        }

        // Only the owning staff can use this estimate. Equal flanks are intentional.
        // No hand, surname, club, jersey number or random seed is a proxy for laterality.
        internal static string Recommend(Player p,string map)
        {
            if(p.Profile31==null || Rated(map)) return map;
            var marks=(map??"??????").ToCharArray();
            if(p.Position=="Вратарь") { if(marks[5]=='?') marks[5]='3'; }
            else if(p.Position=="Защитник")
            {
                for(int i=3;i<5;i++) if(marks[i]=='?') marks[i]='1';
            }
            else if(p.Position=="Нападающий")
            {
                var points=p.Profile31.Points;
                bool centre=Centre.Score(points)>Forward.Score(points);
                if(centre && marks[1]=='?') marks[1]='1';
                else if(marks[0]=='?' || marks[2]=='?')
                {
                    if(marks[0]=='?') marks[0]='1';
                    if(marks[2]=='?') marks[2]='1';
                }
                else if(marks[1]=='?') marks[1]='1';
            }
            return new string(marks);
        }

        internal static string Best(string map,bool estimate)
        {
            if(!Rated(map)) return "";
            var names=new[]{"ЛН","ЦН","ПН","ЛЗ","ПЗ","ВР"};
            char top=map.Where(x=>x>='1' && x<='3').Max();
            var places=String.Join(" / ",names.Where((n,i)=>map[i]==top));
            return (estimate?"Штаб рекомендует  ":places.Contains("/")?"Лучшие позиции  ":"Лучшая позиция  ")+places;
        }
    }
}
