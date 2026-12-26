using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace HockeyOffice
{
    internal static class StaffPool18
    {
        internal const string Break="Пауза";
        internal static readonly Dictionary<string,string[]> Rows=LeagueData.ReadRows("StaffPool18.csv")
            .ToDictionary(r=>r[0],StringComparer.Ordinal);

        internal static bool OpeningJob(StaffCandidate p,int club)=>
            p.Native==club || p.Native<0 && p.Origin==null && p.FromId==null &&
            Rows.TryGetValue(p.Name,out var row) && row[2]==Hockey.Clubs[club] && row[3]==p.Role.ToString();

        // These are opening facts, not an instruction to rewrite an existing slot.
        internal static string Background(StaffCandidate p)
        {
            if(p.Native<0 && p.Origin==null || !Rows.TryGetValue(p.Name,out var r))return "";
            string location=r[1]==Break?"На старте вне клубного штаба":r[1]+" · "+r[2]+" на старте";
            return location+". "+r[7]+".";
        }
    }

    public partial class Career
    {
        void OpenPool18()
        {
            var keys=new HashSet<string>(PeopleMarket.Select(x=>PersonKey18(x.Name)));
            foreach(var r in StaffPool18.Rows.Values.OrderBy(r=>r[0],StringComparer.Ordinal))
            {
                string name=r[0],group=r[1],club=r[2];
                int role=int.Parse(r[3]);
                // A previously independent candidate can already be in the permanent
                // pool. Supply the actual contract in new worlds, without cloning
                // or changing a static candidate shared by other careers.
                var existing=StaffCandidate.Pool.FirstOrDefault(x=>x.Name==name && x.Role==role);
                if(!Named18(name) || !keys.Add(PersonKey18(name)) &&
                    (existing==null || existing.Role<1 || existing.Role>3 || StaffDeals.Any(x=>x.Name==name)))
                    throw new InvalidDataException("Повтор специалиста · "+name);
                var p=new StaffCandidate(name,role,int.Parse(r[4]),int.Parse(r[5]),int.Parse(r[6])){ReadyYear=SeasonYear};
                if(group==StaffPool18.Break || group=="МХЛ")
                {
                    if(group=="МХЛ" && (role!=0 || club.Length==0) || group==StaffPool18.Break && club.Length>0)
                        throw new InvalidDataException("Проверьте статус · "+name);
                    p.Origin=group;
                    if(group=="МХЛ")p.Employer=club;
                }
                else
                {
                    int t=Array.IndexOf(Hockey.Clubs,club);
                    if(!HasNhl82 && group=="НХЛ")continue;
                    var post=Post23(t,role);
                    if(t<0 || group!=(Nhl82.Is(t)?"НХЛ":Lower7(t)?"ВХЛ":"КХЛ") ||
                        role<1 || role>3 || post==null || Named18(post.Name))
                        throw new InvalidDataException("Занятая должность · "+club+" · "+name);
                    // VHL/NHL opening offices may already contain an anonymous
                    // entry. Drop only the matching placeholder in this office.
                    Graduates.RemoveAll(x=>x.Native==t && x.Role==role && x.Name==post.Name);
                    post.Name=name;
                    if(existing==null)p.Native=t;
                    SetStaffValue(role,t,existing?.Skill??p.Skill);
                }
                if(existing==null)Graduates.Add(p);
            }
        }
    }
}
