using System;
using System.Linq;

namespace HockeyOffice
{
    // One registry for every transport. The host checks membership, season, applicable rows
    // and field ranges again using the authenticated manager's own ClubBoard23.
    internal static partial class Rules23
    {
        static partial void RegisterClub23()
        {
            Add("club23",o=>Only(o,"tswyrfoc") &&
                ClubBoard23.Writable.Contains(o.Target.Split('/')[0]) &&
                o.Target.IndexOf('/')>0 && !o.Target.EndsWith("/",StringComparison.Ordinal),d=>d.Club(),
                route:"quote",preview:(d,r)=>d.PreviewClub(r));
            Add("rates",o=>Only(o,"swyrfoca") && o.Confirm && Token(o.Arg) &&
                (o.Arg=="manual" || o.Arg=="auto" || o.Arg.All(x=>x>='0' && x<='9') && int.TryParse(o.Arg,out _)),
                d=>d.Rates());
            Add("affiliation",o=>Only(o,"owyc") && o.Years>=1 && o.Years<=3 && o.Amount>=1 && o.Amount<=40,
                d=>d.Affiliation(),Impact231.Roster,Audience231.LocalLeague);
        }

        static bool ClubRead23(Query q)
        {
            if(q.Command!=null || !Token(q.Target) || q.After<0 || q.Version< -1 ||
                q.Year<2026 || !Hockey.Teams.Contains(q.Club) ||
                q.Name!=null && (!Token(q.Name) || q.Name.Length>24))return false;
            var parts=q.Target.Split('/');
            bool Number(string s)=>s.Length>0 && s.All(x=>x>='0' && x<='9') && int.TryParse(s,out _);
            if(parts[0]=="quote")
                return q.Name==null && parts.Length==8 && Token(parts[1]) && parts.Skip(2).All(Number);
            return parts.Length==2 && ClubBoard23.Sections.Contains(parts[0]) && Number(parts[1]);
        }
    }


    internal sealed partial class CoopDesk
    {
        partial void ClubPages23()=>AttachClub23();
        partial void ClubRender23(Overview v)=>SyncClub23(v);
    }
}
