using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // Private to the office. Quotes are captured before execution, never inferred on load.
    public sealed class RequestV2
    {
        [XmlAttribute] public string Player, Alternative;
        [XmlAttribute] public int Day, Slot, Role, Fee, Wage, Signing, Years, ReviewAfter=6, Gap10, Estimate, Cover;
        [XmlAttribute] public bool Goalie, Defender;
        internal string SummaryV2 => Need62.Names[Slot]+", "+Hockey.Roles[Role]+", дефицит "+(Gap10/10.0).ToString("F1")+
            ", альтернатива "+Alternative+", заявка "+Wage+" × "+Years+" и "+(Fee+Signing)+", оценить через "+ReviewAfter+" доступных игр";
    }

    public sealed partial class Addition17
    {
        public RequestV2 RequestV2;
        [XmlAttribute] public int SentWageV2, TrialUntilV2=-1, DetailV2, ForYearV2;
        [XmlAttribute] public long FutureV2;
        public IceWindow42 PracticeV2;
    }

    public sealed class MatchReviewV2
    {
        [XmlAttribute] public int Day, Stage, Rival, Missing, Deficit, Vacant, Expect, Points;
        [XmlAttribute] public bool Home, StarOut;
    }

    public sealed partial class Mandate17
    {
        [XmlAttribute] public int FocusV2=-1, FocusUntilV2=-1, LastSheetV2=-1;
        [XmlAttribute] public long IceV2, AgeIceV2;
        public List<RequestV2> RequestsV2=new List<RequestV2>();
        public List<MatchReviewV2> ResultsV2=new List<MatchReviewV2>();
    }

    internal sealed class ReviewV2
    {
        internal int Bench, Recruiting;
        internal double Expected, Strength, Shortage;
        internal string Reason;
    }

    public partial class Career
    {
        static bool ValidEvidenceV2(Mandate17 b)
        {
            bool valid(RequestV2 r)=>r!=null && r.Player!=null && r.Slot>=0 && r.Slot<7 &&
                r.Role>=0 && r.Role<=2 && r.ReviewAfter>=1 && r.Years>=1;
            return b.FocusV2>=-1 && b.FocusV2<7 && b.IceV2>=0 && b.AgeIceV2>=0 &&
                b.ResultsV2.Count<=12 && b.ResultsV2.All(x=>x!=null && x.Expect>=0 && x.Expect<=1000 &&
                    x.Points>=0 && x.Points<=2 && x.Missing>=0 && x.Deficit>=0) &&
                b.ResultsV2.Select(x=>x.Day).Distinct().Count()==b.ResultsV2.Count &&
                b.RequestsV2.All(valid) && b.RequestsV2.Select(x=>x.Player).Distinct().Count()==b.RequestsV2.Count &&
                b.Additions.All(x=>x.RequestV2==null || valid(x.RequestV2) && x.RequestV2.Player==x.Player);
        }

        internal int FocusSlotV2(int t)
        {
            var b=Offices62.Find(o=>o.Team==t)?.Board17;
            return b!=null && b.FocusUntilV2>=Day && !b.Crisis && !Managed(t)?b.FocusV2:-1;
        }

        void FocusV2(Snapshot62 s,int until)
        {
            int t=s.Team;
            var office=Office62(t);var b=office.Board17;
            if(Managed(t) || b.Crisis || Nhl82.Is(t))return;
            b.FocusV2=s.Needs.Main;
            b.FocusUntilV2=until;
            office.Urgent=true;
        }

        void QuoteV2(int t,Player p,Mandate17 b,int wage,int fee,int role,int years,int signing)
        {
            if(Suspended16(t) || b.Year!=SeasonYear || !Playing16.Contains(t))return;
            var s=SnapshotFor62(t);
            double grade=MarketRating36(t,p);
            if(role<0)role=CredibleRole42(p,t,grade);
            int slot=VacancyV2(s,p);
            // The alternative is an existing healthy player at the edge of the rotation,
            // or an available member of the reserve. It creates no assumed transaction.
            var cover=s.Roster.Where(q=>q!=p && q.Position==p.Position && q.ReturnDay<=Day &&
                s.Needs.Slot.TryGetValue(q,out int assigned) && assigned==slot)
                .OrderBy(q=>Estimate9(t,q)).ThenBy(q=>q.Id,StringComparer.Ordinal).FirstOrDefault();
            var reserve=s.Reserve.Where(q=>q.Position==p.Position && q.ReturnDay<=Day && !q.JuniorRights &&
                q.WaiverUntil==0 && OutOfRole419(Map419(q,t),Math.Min(slot,5))<3)
                .OrderByDescending(q=>Estimate9(t,q)).ThenBy(q=>q.Id,StringComparer.Ordinal).FirstOrDefault();
            if(reserve!=null && (cover==null || Estimate9(t,reserve)>Estimate9(t,cover)))cover=reserve;
            b.RequestsV2.RemoveAll(q=>q.Player==p.Id || q.Day<Day-14);
            b.RequestsV2.Add(new RequestV2{Player=p.Id,Day=Day,Role=role,Fee=fee,Signing=signing,Wage=wage,
                Years=years>0?years:Math.Max(1,p.ContractEnd41+p.NextTerm41-s.Year),Goalie=Keeper42(p),
                Defender=p.Position=="Защитник",Slot=slot,Gap10=(int)Math.Round(10*s.Needs.Gap[slot]),
                Estimate=(int)Math.Round(grade),Alternative=cover?.Id??"ожидание",Cover=cover==null?0:Estimate9(t,cover)});
        }

        // Capture availability before simulation, including on resuming PendingFixtures.
        // Match-only scratch is not part of a save. Only completed games enter ResultsV2.
        sealed class AvailabilityV2
        {
            internal Player[] Roster;
            internal HashSet<string> Ready;
            internal int Day, Missing, Deficit, Vacant;
            internal bool StarOut;
            internal double Strength, Relative18;
        }
        readonly Dictionary<int,AvailabilityV2> slateV2=new Dictionary<int,AvailabilityV2>();

        void BeforeGamesV2()
        {
            slateV2.Clear();
            if(!DueFixtures86())return;
            var rosters=Players.Where(p=>p.Team>=0 && !p.InSystem && !p.Retired && !p.Relief).ToLookup(p=>p.Team);
            var loans=Farm.Where(p=>p.AffiliateId>0 && !p.Retired).ToLookup(p=>p.AffiliateId);
            foreach(int t in Playing16)
            {
                var b=Offices62.Find(o=>o.Team==t)?.Board17;
                if(b==null)continue;
                var group=Lower7(t)?rosters[t].Concat(loans[Registry7.VId(t)]):rosters[t];
                var team=group.OrderByDescending(p=>Estimate9(t,p)).ThenBy(p=>p.Id,StringComparer.Ordinal).ToArray();
                var ready=(Lower7(t)?LowerPool15(t):team.Where(Available15)).Where(p=>p.RehabDays<=0).ToArray();
                var core=team.Take(12).ToArray();
                slateV2[t]=new AvailabilityV2{Day=Day,Roster=team,Strength=core.Select(p=>Estimate9(t,p)).DefaultIfEmpty(62).Average(),
                    Missing=core.Count(p=>p.ReturnDay>Day),StarOut=core.Take(4).Any(p=>p.ReturnDay>Day),
                    Vacant=FarmRoles.Sum(pos=>Math.Max(0,RoleSlots(pos)-team.Count(p=>p.Position==pos))),
                    Deficit=FarmRoles.Sum(pos=>Math.Max(0,RoleSlots(pos)-ready.Count(p=>p.Position==pos))),
                    Ready=new HashSet<string>(ready.Select(p=>p.Id),StringComparer.Ordinal)};
            }
            foreach(var group in slateV2.GroupBy(entry=>CoachLeague18(entry.Key)))
            {
                double mean=group.Average(entry=>entry.Value.Strength);
                foreach(var entry in group)entry.Value.Relative18=entry.Value.Strength-mean;
            }
        }

        void SheetV2(int t,int rival,int stage,int side,int points,MatchPlayer[] full,PublicSkater[] lower)
        {
            var b=Offices62.Find(o=>o.Team==t)?.Board17;
            if(b==null || b.Closed || b.LastSheetV2>=Day)return;
            b.LastSheetV2=Day;
            bool known=slateV2.TryGetValue(t,out var pre) && pre.Day==Day;
            if(known)
            {
                // Forecast at full health. Score discounts observed absences separately.
                // Opponent target is public in this model; never inspect a rival's injuries.
                int norm=Lower7(t)?72:Nhl82.Is(t)?82:79;
                double expectation=.52+.022*(pre.Strength-norm)+.009*(ProfileFor(rival).Target-11)+(side==0?.04:-.04);
                b.ResultsV2.Add(new MatchReviewV2{Day=Day,Stage=stage,Rival=rival,Home=side==0,Points=points,
                    Expect=(int)Math.Round(1000*Measurements.Bound(expectation,.27,.77)),
                    Missing=pre.Missing,StarOut=pre.StarOut,Deficit=pre.Deficit,Vacant=pre.Vacant});
                if(b.ResultsV2.Count>12)b.ResultsV2.RemoveAt(0);
                void weight(string id,int seconds)
                {
                    if(seconds<=0)return;
                    var p=Array.Find(pre.Roster,q=>q.Id==id);
                    if(p==null)return;
                    b.IceV2+=seconds;
                    b.AgeIceV2+=(long)p.AgeIn(SeasonYear)*seconds;
                }
                if(full!=null)foreach(var x in full)weight(x.Id,x.IceSeconds);
                if(lower!=null)foreach(var x in lower)weight(x.Id,x.Ice);
            }
            if(full?.Length==0 || lower?.Length==0)return;
            foreach(var h in b.Additions.Where(x=>x.Day<Day && (x.Purpose=="усиление" || x.RequestV2!=null)))
            {
                var sk=full?.FirstOrDefault(x=>x.Id==h.Player && x.Played);
                var simple=lower?.FirstOrDefault(x=>x.Id==h.Player);
                int ice=sk?.IceSeconds??simple?.Ice??0;
                bool ready=known?pre.Ready.Contains(h.Player):Players.Any(p=>p.Team==t && p.Id==h.Player && p.ReturnDay<=Day);
                if(ice<=0 && !ready)continue;
                if(ice>0){h.Starts++;h.Minutes+=ice/60;}
                h.Available++;
                var request=h.RequestV2;
                if(!known || request==null || !ready)continue;
                int total=request.Goalie?(full?.Where(x=>x.Goalie).Sum(x=>x.IceSeconds)??lower.Where(x=>x.Goalie).Sum(x=>x.Ice)):0;
                if(request.Goalie && total==0)continue;
                var w=h.PracticeV2??(h.PracticeV2=new IceWindow42());
                w.Games++;w.GoalieSeconds+=total;
                if(ice<=0)continue;
                w.Played++;w.Seconds+=ice;
                if(request.Goalie)
                {
                    // CreateMatch puts the starter first. A lower sheet with two keepers
                    // does not establish their order, so only credit the observed share.
                    if(sk!=null || lower.Count(x=>x.Goalie && x.Ice>0)==1)
                    {
                        h.DetailV2++;
                        if(sk==null || sk==full.FirstOrDefault(x=>x.Goalie))w.Starts++;else w.Relief++;
                    }
                }
                else if(sk!=null)
                {
                    h.DetailV2++;
                    int line=sk.Order/(request.Defender?2:3)+1;
                    w.LineSum+=line;
                    if(line<=2)w.Top++;
                    w.Power+=sk.PowerSeconds;w.Kill+=sk.KillSeconds;
                }
            }
        }

        // Scale the existing RoleUse42 thresholds by actual availability, allowing
        // one appearance of slack on the small sample before a full window.
        static bool UnusedV2(Addition17 h)
        {
            var r=h.RequestV2;var w=h.PracticeV2;
            if(r==null || w==null || w.Games<r.ReviewAfter)return false;
            int role=r.Role;
            int margin=w.Games<Window42?1:0;
            if(r.Goalie)return w.Share<Share42[role] ||
                h.DetailV2==w.Played && (w.Starts+margin)*Window42<Starts42[role]*w.Games &&
                !(role==0 && w.Relief*Window42>=2*w.Games);
            int seconds=(r.Defender?Defence42:Forward42)[role]*60;
            return (w.Played+margin)*Window42<Appear42[role]*w.Games || w.Average<seconds-60 ||
                role==2 && h.DetailV2==w.Played && w.Top*2<w.Played && w.Power+w.Kill<60*w.Played && w.Average<seconds+120;
        }

        static double AbsenceV2(MatchReviewV2 x)=>Math.Max(x.Missing*1.35+(x.StarOut?.65:0),Math.Max(0,x.Deficit-1));
        bool BadReplacementV2(int t,Addition17 h,Player p)
        {
            var q=h.RequestV2;
            if(q==null || h.PracticeV2==null || h.PracticeV2.Games<q.ReviewAfter)return false;
            // Do not charge a coach for an overvalued signing who brings no upgrade.
            bool costly=h.Cost>=12*Million41 || h.Annual>=20*Million41 || h.Sent!=null && h.SentWageV2>=h.Wage;
            return costly && (q.Cover>0 && Estimate9(t,p)+2<q.Cover || Estimate9(t,p)+4<q.Estimate);
        }

        ReviewV2 EvidenceV2For(Snapshot62 s,Form17[] recent)
        {
            int t=s.Team;var b=Office62(t).Board17;
            var games=b.ResultsV2.Where(x=>x.Stage==1 && recent.Any(r=>r.Day==x.Day && r.Rival==x.Rival)).ToArray();
            int technical=recent.Count(x=>x.Technical);
            var view=new ReviewV2();
            if(games.Length==0)
            {
                view.Expected=.52;
                view.Strength=Measurements.Bound((s.Strength-(Lower7(t)?72:79))*.47,-2,2)-
                    recent.Count(x=>ProfileFor(x.Rival).Target+3<b.Target)*.32;
                view.Shortage=Math.Max(s.Injured*1.35,Math.Max(0,s.Shallow-1));
                view.Reason="нет предматчевых снимков, травмы сейчас "+s.Injured;
            }
            else
            {
                int n=games.Length;
                view.Expected=.52+games.Sum(x=>x.Expect/1000.0-.52)/recent.Length;
                view.Shortage=Math.Min(5.4,games.Sum(AbsenceV2)/recent.Length);
                view.Reason=$"прогноз при полном составе {view.Expected:P0}, наблюдений {n} из {recent.Length}, "+
                    $"дома {games.Count(x=>x.Home)}, пропусков у ядра {games.Sum(x=>x.Missing)}";
                if(n>=4 && games.Count(x=>x.Vacant>=2)*2>=n)view.Recruiting++;
            }
            view.Shortage+=1.25*technical;
            foreach(var h in b.Additions.Where(x=>x.Purpose=="усиление" && x.RequestV2!=null))
            {
                var player=s.Roster.FirstOrDefault(q=>q.Id==h.Player);
                if(player==null)continue;
                if(BadReplacementV2(t,h,player)){view.Recruiting++;continue;}
                if(!UnusedV2(h))continue;
                view.Bench++;
                if(!Managed(t) && h.TrialUntilV2<0)h.TrialUntilV2=Day+14;
            }
            if(view.Recruiting>0)
            {
                FocusV2(s,Day+21);
                view.Reason+=". Генменеджеру проверить глубину и стоимость замены · "+Need62.Names[s.Needs.Main];
            }
            if(view.Bench>0)view.Reason+=". Штабу проверить игровое время новичков · "+view.Bench;
            return view;
        }

        static double IceAgeV2(Mandate17 b,Snapshot62 s)=>b.IceV2>0?b.AgeIceV2/(double)b.IceV2:s.Age;

        // A single missed cup target does not by itself destroy a viable young core.
        bool RetainCoreV2(Snapshot62 s,Mandate17 b)
        {
            return !b.Crisis && !s.Cash17.Danger && b.Failures<2 && s.Rank<=b.Target+2 &&
                b.IceV2>=6L*5*60*60 && IceAgeV2(b,s)<=27.5 && s.Young>=2 && s.Expiring<=5 &&
                s.Strength>=(Lower7(s.Team)?73:80) && s.Shallow<=2 &&
                s.Cash17.Gap+s.Cash17.Buffer<=Money(s.Team);
        }
    }
}
