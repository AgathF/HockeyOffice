using System;
using System.Collections.Generic;
using System.Linq;
using static Acceptance17.Read17;
using static HockeyOffice.Windows17;

namespace HockeyOffice
{
    internal static partial class Rc12CareerStudy
    {
        sealed class Morning
        {
            internal string Issue,Book;
            internal readonly HashSet<string> Pool=new HashSet<string>();
        }
        static readonly Dictionary<int,Morning> morning=new Dictionary<int,Morning>();
        static readonly HashSet<string> onIce=new HashSet<string>();
        static string Stamp17(int t)
        {
            var n=c.North12(t);
            return Line(n.Active,n.Used,n.Floor,n.Relief,n.Carry,n.Exception,c.Reserves14Test(t).Length,
                string.Join(",",c.Signed14Test(t).Select(p=>p.Id).OrderBy(x=>x,StringComparer.Ordinal))).Replace(';','|');
        }
        static void Morning17(int t,int stage)
        {
            var m=new Morning();morning.Add(t,m);
            bool north=IsNorth(t);
            var pool=north?c.Signed14Test(t).Where(p=>p.ReturnDay<=c.Day&&p.WaiverUntil==0).ToArray():
                (Player[])Call(c,"DomesticPool15",t);
            if(north){
                m.Book=Stamp17(t);
                m.Issue=(string)Call(c,"MatchIssue15",t,stage)??((bool)Call(c,"CanStart88",t,stage)?null:"depth");
                North14(t,stage,"before");
            }else m.Issue=(string)Call(typeof(Career),"Shortage15",(object)pool);
            foreach(var p in pool)m.Pool.Add(p.Id);
        }
        // Morning is before repairs and warm-up. Never call the mutating CheckSide15 or BeforeGame88.
        // On changes or in-game injuries do not classify a morning refusal as a prohibited game.
        static void Admission17(int t,int stage,bool forfeit,bool simple,string[] ids,string[] ice,
            int keepers,int usedKeepers,int goals,int against,int gf,int ga,string reason)
        {
            bool north=IsNorth(t);
            morning.TryGetValue(t,out var m);
            string after=north?(string)Call(c,"MatchIssue15",t,stage):null;
            bool unchanged=north && m!=null && m.Book==Stamp17(t);
            int added=m==null?-1:ids.Count(id=>!m.Pool.Contains(id)&&!id.StartsWith("ebug88-"));
            var flags=new List<string>();
            if(c.Suspended16(t))flags.Add("suspended");
            if(m==null)flags.Add("no-pre");
            if(forfeit){
                if(ids.Length!=0 || ice.Length!=0 || !((gf==5 && ga==0)||(gf==0 && ga==5)||(gf==0&&ga==0)))
                    flags.Add("technical-sheet");
            }else{
                if(ice.Length==0 || usedKeepers==0)flags.Add("no-keeper");
                if(ids.Distinct().Count()!=ids.Length || ice.Any(id=>!onIce.Add(id)))flags.Add("duplicate");
                if(!north && (ids.Length-keepers<15 || keepers<(simple?1:2)))flags.Add("short-sheet");
                if(simple && (keepers!=1 || gf!=goals || ga!=against))flags.Add("lower-totals");
                if(north && stage>0 && unchanged && added==0 && !string.IsNullOrEmpty(m.Issue) && m.Issue==after)
                    flags.Add("denied-both");
            }
            Audit17("gate",t,stage,forfeit,simple,m?.Issue,after,unchanged,added,ids.Length,ice.Length,
                keepers,usedKeepers,goals,against,gf,ga,string.Join("|",flags),forfeit?reason:"");
            if(added>0 || flags.Count!=0 || forfeit || !string.IsNullOrEmpty(m?.Issue))
                Audit17("roster",t,string.Join("|",ids),string.Join("|",ice),
                    m==null?"":string.Join("|",m.Pool.OrderBy(x=>x,StringComparer.Ordinal)));
        }
    }
}
