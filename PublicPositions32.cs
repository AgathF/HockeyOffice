using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace HockeyOffice
{
    // Visible to the owner's staff. Never copy a position into an opposing scouting report.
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

        const string GrantsHash="D84F99AB595B38D54359E75DEAE5177BE934B4EC2F2B45E47897E1EA12F83443";
        static readonly Dictionary<string,string[]> Grants=LoadGrants();

        static Dictionary<string,string[]> LoadGrants()
        {
            var rows=new Dictionary<string,string[]>(StringComparer.Ordinal);
            using(var src=typeof(PublicPositions32).Assembly.GetManifestResourceStream("OpeningSides32.dat"))
            {
                if(src==null || Records.Count==0) return rows;
                using(var sha=SHA256.Create())
                    if(BitConverter.ToString(sha.ComputeHash(src)).Replace("-","")!=GrantsHash)
                        throw new InvalidDataException("Проверьте версию разрешений на показ стороны.");
                src.Position=0;
                using(var reader=new StreamReader(src,Encoding.UTF8))
                {
                    string line;
                    while((line=reader.ReadLine())!=null)
                    {
                        var r=line.Split('|');
                        var old=Records[r[0]];
                        if(old[4]!="!" || old[1]!=r[1]) throw new InvalidDataException("Несовместимый справочник.");
                        rows.Add(r[0],r);
                    }
                }
            }
            return rows;
        }

        internal static string Hand(Career c,Player p)
        {
            string note;
            return Hand(c,p,out note);
        }

        internal static string Hand(Career c,Player p,out string note)
        {
            note=null;
            var v=p?.Profile31;
            if(v==null || p.Id==null || v.Kind!=(p.Position=="Вратарь"?"G":"S")) return "?";
            // A joint hands grade carries no laterality, even for an owner.
            if(v.Origin341!=null)
            {
                var side=v.Goalie?v.Catches:v.Shoots;
                return side=="L" || side=="R" ? side : "?";
            }
            var row=Lookup(p);
            var known=v.Goalie?v.Catches:v.Shoots;
            bool saved=known=="L" || known=="R";
            if(row==null && Records.ContainsKey(p.Id)) return "?";
            if(row!=null && row[4]=="!")
            {
                string[] grant;
                if(c.OpeningHash31!=null || !Grants.TryGetValue(p.Id,out grant)) return "?";
                return Granted(c,p,grant,known,out note);
            }
            if(saved) return known;
            if(row==null) return "?";
            if(c.OpeningHash31==Career.Dated31) return row[2][6].ToString();
            if(c.OpeningHash31==Career.Archive31) return row[3][6].ToString();
            return c.OpeningHash31==null ? row[4] : "?";
        }

        // Restrict the roster scan to the 23 exceptions. A market preview, an
        // earlier object with the same ID or an unrelated career cannot qualify.
        static string Granted(Career c,Player p,string[] grant,string known,out string note)
        {
            note=null;
            int day=int.Parse(grant[2]);
            var v=p.Profile31;
            if(p.Position!=(grant[1]=="G"?"Вратарь":grant[1]=="D"?"Защитник":"Нападающий")
                || v.Schema!=3 || (v.Model!="projection-1" && v.Model!="generated-3") || p.Retired || c.SeasonYear<2026
                || (c.SeasonYear==2026 && c.Day<day)
                || !c.Everyone31().Any(x=>ReferenceEquals(x,p))) return "?";
            if(known=="L" || known=="R")
            {
                if(known!=grant[3]) note="по профилю, есть расхождение со справочником";
                return known;
            }
            note=day==0?"средняя уверенность":"высокая уверенность";
            return grant[3];
        }

        internal static bool Rated(string map)
        {
            return map!=null && map.Any(ch=>ch>='1' && ch<='3');
        }

        internal static string Recorded(Career c,Player p)
        {
            var saved=p.Profile31?.Map;
            if(p.Detailed341) return saved;
            if(Rated(saved) || (saved!=null && saved.Contains("0"))) return saved;
            if(c.OpeningHash31!=null && c.OpeningHash31!=Career.Dated31 && c.OpeningHash31!=Career.Archive31)
                return saved;
            var row=Lookup(p);
            if(row==null) return saved;
            return row[c.OpeningHash31==Career.Dated31?2:3].Substring(0,6);
        }

        // Only the owning staff can use this estimate. Equal flanks are intentional.
        // No hand, surname, club, jersey number or random seed is a proxy for laterality.
        internal static string Recommend(Player p,string map)=>Recommend(null,-1,p,map);

        internal static string Recommend(Career c,int team,Player p,string map)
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
                var observed=c?.StaffMarks9(team,p);
                bool centre=observed==null ? marks[0]=='0' && marks[2]=='0' : Centre.Score(observed)>Forward.Score(observed);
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
