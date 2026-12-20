using System;
using System.IO;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // Text only, no raw tendencies or host profile on the guest.
    internal sealed partial class CardInfo { public string Traits342, AgeText344, Position344, Development344; }

    // Private to the owning desk. The snapshot contains the interval itself,
    // never a pointer back to the current player or an RNG for reconstructing it.
    public sealed class ScoutSlice31
    {
        [XmlAttribute] public int Day, Club, Schema344;
        [XmlAttribute] public string Id, Map, Hand, Kind;
        [XmlAttribute] public bool Migrated;
        [XmlAttribute] public int FutureLow, FutureWidth, Sample;
        [XmlAttribute] public string League;
        [XmlAttribute] public byte[] Min, Max;
        [XmlAttribute] public byte Behavior342;
        [XmlAttribute] public byte RatingLow36, RatingHigh36;

        // A two-point grid leaves a singleton at 99. Merge the final three values
        // for every player in that bin so its width cannot reveal which one it was.
        internal static int Bottom36(int value,int span) =>
            span==2 && value>=97 ? 97 : 1+((value-1)/span)*span;
        internal static int Top36(int low,int span) =>
            span==2 && low==97 ? 99 : Math.Min(99,low+span-1);

        internal static ScoutSlice31 Make(Player p,int day,int club,int span,bool migrated=false)
        {
            var v=p.Profile31;
            span=Math.Max(1,Math.Min(99,span));
            byte[] lo=v.Points.Select(x=>(byte)Bottom36(x,span)).ToArray();
            int low=Bottom36(Math.Min(99,Math.Max(1,p.Overall)),span);
            return new ScoutSlice31 { Schema344=v.Schema, Day=day, Club=club, Id=p.Id, Kind=v.Kind, Migrated=migrated,
                Min=lo, Max=lo.Select(x=>(byte)Top36(x,span)).ToArray(),
                RatingLow36=(byte)low, RatingHigh36=(byte)Top36(low,span),
                Behavior342=migrated ? (byte)0 : Visible31.Behavior(v),
                Map=v.Map, Hand=v.Goalie?v.Catches:v.Shoots };
        }
        internal void Check(Report report,int club,int day)
        {
            if(Schema344!=3 || RatingLow36>RatingHigh36 || RatingHigh36>99 || (RatingLow36==0)!=(RatingHigh36==0) ||
                FutureLow<0 || FutureLow>99 || Sample<0 || FutureWidth<0 || FutureWidth>99 ||
                Id!=report.PlayerId || Club!=club || Day<0 || Day>day || report.ReadyDay>day ||
                (Kind!="S" && Kind!="G") || !Skills31.ValidMap(Map) || !Skills31.Hand(Hand) ||
                Behavior342>(Kind=="G"?3:15) || Min==null || Max==null || Min.Length!=Skills31.For(Kind=="G").Length ||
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
            foreach(var ai in AiScouts36)check(ai.Club,ai.Reports);
            if(Room!=null) foreach(var m in Room.Members.Where(x=>x.Club!=Club))
                if(m.Private!=null) check(m.Club,m.Private.Reports);
        }

        // One projection for headings, filters, recommendations and the guest.
        // Old slots have no overall snapshot. Use a public band until the next report.
        internal void RatingBand36(Player p,out int lo,out int hi)
        {
            if(Club>=0 && p.Team==Club){lo=hi=p.Overall;return;}
            var report=LeadingV2(p,true);
            var view=report?.Scan31;
            if(view!=null && view.RatingLow36>0 && view.RatingHigh36>view.RatingLow36)
            {
                int pad=AgePenaltyV2(report)/2;
                lo=Math.Max(1,view.RatingLow36-pad);
                hi=Math.Min(99,view.RatingHigh36+pad);
                return;
            }
            PublicBand36(p,out lo,out hi);
        }
        internal void PublicBand36(Player p,out int lo,out int hi)
        {
            int span=PublicSpan36(p);
            lo=ScoutSlice31.Bottom36(Math.Min(99,Math.Max(1,p.Overall)),span);
            hi=ScoutSlice31.Top36(lo,span);
        }
        internal string Rating36(Player p)
        {
            RatingBand36(p,out int lo,out int hi);
            return Range(lo,hi);
        }
        internal int Mid36(Player p)
        {
            RatingBand36(p,out int lo,out int hi);
            return (lo+hi)/2;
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
        // CountryNote is public and independent of the scouting report.
        internal string Fill31(Player p,CardInfo card)
        {
            card.CountryNote=CountryCard64(p);
            card.Position344=p.Position;
            card.AgeText344=p.AgeText344(Date);
            var v=p.Profile31;
            bool owner=Club>=0 && p.Team==Club;
            bool goalie=p.Position=="Вратарь";
            var report=LeadingV2(p,true);
            var view=report?.Scan31;
            if(v==null) view=null;
            else if(owner) view=ScoutSlice31.Make(p,Day,Club,1);
            else if(view==null)
            {
                view=ScoutSlice31.Make(p,Day,Club,PublicSpan36(p));
                view.Map="??????"; view.Hand=null;
            }
            if(owner && v!=null)
            {
                card.Focus=v.Focus??"";
                // Changes actually observed this season. Never expose a ceiling,
                // a remaining budget, or the private physiological parameter.
                var log=p.Progress33;
                card.Development344=log!=null && log.Year==SeasonYear && (log.IceGains+log.PracticeGains+log.RustLosses>0)
                    ? "За сезон   ·   матчи +"+log.IceGains+"   ·   занятия +"+log.PracticeGains+"   ·   простой −"+log.RustLosses
                    : "За сезон пока нет изменений от матчей, тренировок и простоя";
            }
            else if(report!=null && view!=null)
                card.Development344=ForecastV2(p);
            if(view!=null && (owner || report!=null))
                card.Traits342=Visible31.Traits(view.Behavior342,goalie);
            card.Observed=view==null ? "Навыки не изучены" :
                (owner ? "Штаб" : report==null ? "Публичная оценка" : report.Author+
                    (view.Migrated ? " · при переносе" : ""))+" · "+DateOf(view.Day);
            int pad=owner || report==null ? 0 : AgePenaltyV2(report)/2;
            if(pad>0 && view!=null) card.Observed+=" · устарело";
            foreach(var d in Skills31.For(goalie))
            {
                if(view==null) {card.Skills.Add(d.Key,"?");continue;}
                int lo=view.Min[d.Index],hi=view.Max[d.Index];
                // A migrated snapshot can predate the final-bin rule.
                if(!owner && lo>=97 && (lo==hi || hi-lo<=1)) {lo=97;hi=99;}
                if(!owner && lo==hi) {lo=Math.Max(1,lo-1);hi=Math.Min(99,hi+1);}
                lo=Math.Max(1,lo-pad);hi=Math.Min(99,hi+pad);
                card.Skills.Add(d.Key,Range(lo,hi));
            }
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
        // Two bits per tendency, zero is "not observed". A scout records only
        // these broad classes on the report date, never the underlying numbers.
        internal static byte Behavior(PlayerProfileV1 v)
        {
            int Band(int n,int low,int high) => n<=0 ? 0 : n<low ? 1 : n<high ? 2 : 3;
            return (byte)(v.Goalie ? Band(v.Communication342,65,80) :
                Band(v.Aggression342,34,58) | (Band(v.Decisiveness342,42,59)<<2));
        }
        internal static string Traits(byte code,bool goalie)
        {
            if(goalie)
                return code==1?"Редко подсказывает защитникам":code==2?"Координирует игру с защитой":
                    code==3?"Активно руководит защитой":null;
            string contact=(new[]{null,"Избегает лишнего контакта","Избирательно идёт в контакт","Активно ищет контакт"})[code&3];
            string initiative=(new[]{null,"Выжидает момент","Решает по ситуации","Сразу берёт инициативу"})[(code>>2)&3];
            return contact==null?initiative:initiative==null?contact:contact+"   ·   "+initiative;
        }
        internal static int[] RoleBand(CardInfo card,Role31 role)
        {
            if(card.Position344!=null && !role.Applies344(card.Position344))return null;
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
