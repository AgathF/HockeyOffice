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
        [XmlAttribute] public bool Migrated,Intel9;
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
            // A width requested by a compatibility caller must never trigger observation.
            bool goalie=p.Position=="Вратарь";
            int n=Skills31.For(goalie).Length;
            var old=new ScoutSlice31{Schema344=3,Day=day,Club=club,Id=p.Id,Kind=goalie?"G":"S",
                Intel9=true,Migrated=true,Map="??????",Min=new byte[n],Max=new byte[n]};
            int center=p.Press9?[0]??65;
            old.RatingLow36=(byte)Math.Max(1,center-12);
            old.RatingHigh36=(byte)Math.Min(99,center+12);
            for(int i=0;i<n;i++)
            {
                int value=p.Press9?[7+i]??65;
                old.Min[i]=(byte)Math.Max(1,value-16);
                old.Max[i]=(byte)Math.Min(99,value+16);
            }
            return old;
        }
        internal void Check(Report report,int club,int day)
        {
            if(Intel9 && (RatingLow36<=0 || RatingHigh36-RatingLow36<4) ||
                Schema344!=3 || RatingLow36>RatingHigh36 || RatingHigh36>99 || (RatingLow36==0)!=(RatingHigh36==0) ||
                FutureLow<0 || FutureLow>99 || Sample<0 || FutureWidth<0 || FutureWidth>99 ||
                Id!=report.PlayerId || Club!=club || Day<0 || Day>day || report.ReadyDay>day ||
                (Kind!="S" && Kind!="G") || !Skills31.ValidMap(Map) || !Skills31.Hand(Hand) ||
                Behavior342>(Kind=="G"?3:15) || Min==null || Max==null || Min.Length!=Skills31.For(Kind=="G").Length ||
                Min.Length!=Max.Length || Enumerable.Range(0,Min.Length).Any(i=>Min[i]<1 || Min[i]>Max[i] || Max[i]>99 || Intel9 && Max[i]-Min[i]<4))
                throw new InvalidDataException("Сохранённый отчёт не соответствует игроку или клубу.");
        }
    }

    public partial class Career
    {
        internal void Observe31(Player p,Report report,bool migrated=false)
        {
            if(p?.Profile31!=null && report.Scan31==null && report.ReadyDay<=Day && report.PlayerId==p.Id)
            {
                if(migrated){report.Scan31=ScoutSlice31.Make(p,Day,Club,16,true);return;}
                var author=ScoutProfile.Market.FirstOrDefault(x=>x.Name==report.Author);
                int quality=author==null?0:ScoutQuality9(p,author);
                LearnClub9(Club,p,report.Deep36?3:2,quality);
                report.Scan31=IntelSlice9(Club,p);
                report.Span=report.Scan31.RatingHigh36-report.Scan31.RatingLow36+1;
                RecordScoutV2(p,report);
            }
        }

        internal void ReportProfiles31(bool migration)
        {
            CheckIntel9();
            Action<int,System.Collections.Generic.List<Report>> check=(club,items)=>{
                foreach(var r in items)
                {
                    if(r.Scan31!=null && !r.Scan31.Intel9)
                    {
                        r.Scan31.Check(r,club,Day);
                        var old=ScoutTarget36(r.PlayerId);
                        r.Scan31=old==null?null:ScoutSlice31.Make(old,Day,club,16,true);
                    }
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
            if(OwnNow27(p)){lo=hi=p.Overall;return;}
            Band9(Club,p,out lo,out hi);
        }
        internal void PublicBand36(Player p,out int lo,out int hi)=>Band9(-1,p,out lo,out hi);
        internal string Rating36(Player p)
        {
            RatingBand36(p,out int lo,out int hi);
            return Range(lo,hi);
        }
        internal int Mid36(Player p)=>OwnNow27(p)?p.Overall:Estimate9(Club,p);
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
            bool owner=OwnNow27(p);
            bool goalie=Keeper42(p);
            var view=IntelSlice9(Club,p);
            if(owner)card.Focus=p.Profile31?.Focus??"";
            card.Development344=owner?Potential27(p):IntelNote9(Club,p)+" · "+ForecastV2(p);
            card.Traits342=Visible31.Traits(owner && p.Profile31!=null?Visible31.Behavior(p.Profile31):view.Behavior342,goalie);
            card.Observed=owner?"Точные данные клуба":IntelAge9(Club,p)<0?"Публичная оценка":"Оценка клуба";
            if(!owner)card.Observed+=" · "+DateOf(view.Day)+(IntelAge9(Club,p)>=60?" · устарело":"");
            foreach(var d in Skills31.For(goalie))
                card.Skills.Add(d.Key,p.Profile31==null?"?":owner?p.Profile31.Points[d.Index].ToString():Range(view.Min[d.Index],view.Max[d.Index]));
            string map=view.Map;
            if(owner && p.Profile31!=null)
            {
                map=PublicPositions32.Recommend(this,Club,p,view.Map);
                string best=PublicPositions32.Best(map,!PublicPositions32.Rated(view.Map) && !goalie);
                if(best!="")card.Observed=best+"  ·  "+card.Observed;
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
            if(band[0]==band[1])return lo.ToString();
            if(lo>=hi){lo=Math.Max(1,lo-1);hi=Math.Min(99,hi+1);}
            return lo+"–"+hi;
        }
        internal static string Hand(CardInfo c,bool goalie)
        {
            return (goalie ? "Ловушка  " : "Хват  ")+(c.Hand=="L" ? (goalie?"левая":"левый") :
                c.Hand=="R" ? (goalie?"правая":"правый") : "нет данных");
        }
    }
}
