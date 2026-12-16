using System;
using System.IO;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // Private to the owning desk. The snapshot contains the interval itself,
    // never a pointer back to the current player or an RNG for reconstructing it.
    public sealed class ScoutSlice31
    {
        [XmlAttribute] public int Day, Club;
        [XmlAttribute] public string Id, Map, Hand, Kind;
        [XmlAttribute] public bool Migrated;
        [XmlAttribute] public int FutureLow, FutureWidth, Sample;
        [XmlAttribute] public string League;
        [XmlAttribute] public byte[] Min, Max;

        internal static ScoutSlice31 Make(Player p,int day,int club,int span,bool migrated=false)
        {
            var v=p.Profile31;
            span=Math.Max(1,Math.Min(99,span));
            byte[] lo=v.Points.Select(x=>(byte)(1+((x-1)/span)*span)).ToArray();
            return new ScoutSlice31 { Day=day, Club=club, Id=p.Id, Kind=v.Kind, Migrated=migrated,
                Min=lo, Max=lo.Select(x=>(byte)Math.Min(99,x+span-1)).ToArray(),
                Map=v.Map, Hand=v.Goalie?v.Catches:v.Shoots };
        }
        internal void Check(Report report,int club,int day)
        {
            if(FutureLow<0 || FutureLow>99 || Sample<0 || FutureWidth<0 || FutureWidth>99 ||
                Id!=report.PlayerId || Club!=club || Day<0 || Day>day || report.ReadyDay>day ||
                (Kind!="S" && Kind!="G") || !Skills31.ValidMap(Map) || !Skills31.Hand(Hand) ||
                Min==null || Max==null || Min.Length!=Skills31.For(Kind=="G").Length ||
                Min.Length!=Max.Length || Enumerable.Range(0,Min.Length).Any(i=>Min[i]<1 || Min[i]>Max[i] || Max[i]>99))
                throw new InvalidDataException("Сохранённый отчёт не соответствует игроку или клубу.");
        }
    }

    public partial class Career
    {
        internal void Observe31(Player p,Report report,bool migrated=false)
        {
            if(p?.Profile31!=null && report.Scan31==null && report.ReadyDay<=Day && report.PlayerId==p.Id)
            {
                report.Scan31=ScoutSlice31.Make(p,Day,Club,Math.Max(2,report.Span),migrated);
                report.Scan31.Map=PublicPositions32.Recorded(this,p);
                RecordScoutV2(p,report);
            }
        }

        internal void ReportProfiles31(bool migration)
        {
            Action<int,System.Collections.Generic.List<Report>> check=(club,items)=>{
                foreach(var r in items)
                {
                    if(migration && r.ReadyDay<=Day && r.Scan31==null)
                    {
                        var p=Everyone31().FirstOrDefault(x=>x.Id==r.PlayerId);
                        if(p?.Profile31!=null)
                            r.Scan31=ScoutSlice31.Make(p,Day,club,Math.Max(2,r.Span),true);
                    }
                    r.Scan31?.Check(r,club,Day);
                }
            };
            check(Club,Reports);
            if(Room!=null) foreach(var m in Room.Members.Where(x=>x.Club!=Club))
                if(m.Private!=null) check(m.Club,m.Private.Reports);
        }

        internal CardInfo View31(Player p)
        {
            var card=new CardInfo { Id=p.Id };
            Fill31(p,card);
            return card;
        }
        // The same allow-list serves WinForms and the wire. Unknown slots do
        // not expose whether a category is absent at the host or just private.
        // The extra confidence note belongs to the local player detail only.
        // Leave the original scouting text and the shared card schema unchanged.
        internal string Fill31(Player p,CardInfo card)
        {
            var v=p.Profile31;
            bool owner=p.Team==Club;
            bool goalie=p.Position=="Вратарь";
            var report=LeadingV2(p,true);
            var view=report?.Scan31;
            if(v==null) view=null;
            else if(owner) view=ScoutSlice31.Make(p,Day,Club,SkillSpan(p));
            else if(view==null && p.Known)
            {
                view=ScoutSlice31.Make(p,Day,Club,8);
                view.Map="??????"; view.Hand=null;
            }
            if(owner && v!=null) card.Focus=v.Focus??"";
            card.Observed=view==null ? "Навыки не изучены" :
                (owner ? "Штаб" : report==null ? "Публичная оценка" : report.Author+
                    (view.Migrated ? " · при переносе" : ""))+" · "+DateOf(view.Day);
            int pad=owner || report==null ? 0 : AgePenaltyV2(report)/2;
            if(pad>0 && view!=null) card.Observed+=" · устарело";
            foreach(var d in Skills31.For(goalie))
                card.Skills.Add(d.Key,view==null ? "?" : Range(Math.Max(1,view.Min[d.Index]-pad),Math.Min(99,view.Max[d.Index]+pad)));
            // The hand is public and current. A report freezes only the private assessment.
            string map=view?.Map??"??????";
            if(owner && v!=null)
            {
                string recorded=PublicPositions32.Recorded(this,p);
                map=PublicPositions32.Recommend(p,recorded);
                string best=PublicPositions32.Best(map,!PublicPositions32.Rated(recorded) && !goalie);
                if(best!="") card.Observed=best+"  ·  "+card.Observed;
            }
            for(int i=0;i<6;i++) card.Positions.Add(Skills31.Slots[i],map[i].ToString());
            string note;
            card.Hand=PublicPositions32.Hand(this,p,out note);
            return note;
        }
    }

    // Pure client function. Sort and comparison consume only the decoded
    // ranges of CardInfo. No hidden precision is available to break ties.
    internal static class Visible31
    {
        internal static int[] RoleBand(CardInfo card,Role31 role)
        {
            var defs=Skills31.For(role.Goalie);
            byte[] lo=new byte[defs.Length], hi=new byte[defs.Length];
            foreach(var d in defs)
            {
                string text;
                if(!card.Skills.TryGetValue(d.Key,out text) || text=="?") return null;
                string[] pair=text.Split('–');
                lo[d.Index]=byte.Parse(pair[0]); hi[d.Index]=byte.Parse(pair.Last());
            }
            return new[]{role.Score(lo),role.Score(hi)};
        }
        internal static string Display(int[] band)
        {
            if(band==null) return "?";
            int lo=(band[0]+50)/100, hi=(band[1]+50)/100;
            return lo==hi?lo.ToString():lo+"–"+hi;
        }
        internal static string Hand(CardInfo c,bool goalie)
        {
            return (goalie ? "Ловушка  " : "Хват  ")+(c.Hand=="L" ? (goalie?"левая":"левый") :
                c.Hand=="R" ? (goalie?"правая":"правый") : "нет данных");
        }
    }
}
