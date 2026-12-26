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

        // These are opening facts, not an instruction to rewrite an existing slot.
        internal static string Background(StaffCandidate p)
        {
            if(!Rows.TryGetValue(p.Name,out var r))return "";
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
                if(!Named18(name) || !keys.Add(PersonKey18(name)))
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
                    p.Native=t;
                    SetStaffValue(role,t,p.Skill);
                }
                Graduates.Add(p);
            }
        }
    }
}
