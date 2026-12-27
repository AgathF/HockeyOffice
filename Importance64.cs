using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Web.Script.Serialization;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // A dated observation is local to the same player and club in the 2025/26
    // register. It does not imply a current appointment or a sporting skill.
    internal static class CaptainFacts344
    {
        static readonly ILookup<string,string[]> facts=LeagueData.ReadRows("Captains64.csv")
            .Where(x=>x.Length>=6 && (x[2]=="C" || x[2]=="A") &&
                (x[4]=="current" || x[4]=="history") &&
                DateTime.TryParseExact(x[3],"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var when) &&
                when>=new DateTime(2025,8,1) && when<Fixture.Start)
            .ToLookup(x=>x[0],StringComparer.Ordinal);

        internal static string[] At(string id,int team) => facts[id]
            .Where(x=>x[1]==team.ToString(CultureInfo.InvariantCulture))
            .OrderByDescending(x=>x[3],StringComparer.Ordinal).FirstOrDefault();
    }

    // Private evidence for one uninterrupted spell. No rating, skill key or financial
    // decision is persisted here. The save owns this state, never a guest projection.
    public sealed class ClubSpell64
    {
        [XmlAttribute] public int Team, From, Seasons, Letter, Last=-1;
        [XmlAttribute] public double Duty, Work, Sample;
        [XmlAttribute] public bool Champion;
        [XmlAttribute] public int LetterDay344=-1;
        public bool ShouldSerializeLetterDay344() => Letter>0 && LetterDay344>=0;
    }

    public partial class Player
    {
        [ScriptIgnore] public ClubSpell64 Spell64;
        // Already included in the contractual amount. Used only to *subtract* the
        // previous club component from a negotiating anchor, never from a payment.
        [ScriptIgnore,XmlAttribute] public int Included64, NextIncluded64;
        public bool ShouldSerializeIncluded64()=>Included64>0;
        public bool ShouldSerializeNextIncluded64()=>NextIncluded64>0;
        internal int Anchor64=>Math.Max(0,Wage-Included64);
        internal ClubSpell64 Current64=>Spell64?.Team==Team && Spell64.From>=ClubEntryDay ? Spell64 : null;
        internal int Letter64=>Current64?.Letter??0;
    }

    internal struct Importance64
    {
        internal double Standing,Tenure,Usage,Duty,Scarcity,Prizes;
        internal double Score=>Standing+Tenure+Usage+Duty+Scarcity+Prizes;
        // MarketFactors41 already prices trophies. Rating and minutes qualify
        // the player, but cannot create leverage without a history at this club.
        internal double Leverage=>Math.Min(1,(Tenure+Duty)/20)*Math.Max(0,Math.Min(1,(Score-Prizes-55)/40));
        internal int Extra(int basis)=>(int)Math.Floor(basis*.15*Leverage+1e-8);
        internal double Priority=>Math.Min(3,(Tenure+Duty)*.09)*Math.Min(1,Score/65);
        internal string Reason
        {
            get
            {
                var reasons=new List<string>();
                if(Tenure>=5)reasons.Add("стаж в клубе");
                if(Duty>=3)reasons.Add("опыт в капитанской группе");
                if(Usage>=12)reasons.Add("нагрузку в составе");
                if(Scarcity>=7.5)reasons.Add("нехватку равноценной замены");
                return reasons.Count==0?"свою роль в команде":string.Join(", ",reasons);
            }
        }
    }

    public partial class Career
    {
        [XmlAttribute] public bool Began64;
        public bool ShouldSerializeBegan64()=>Began64;
        static double Unit64(double x)=>Math.Max(0,Math.Min(1,x));

        static bool SameClub64(int team,string name)
        {
            if(Nhl82.Is(team))return name==NhlData82.Codes[team-Nhl82.First];
            if(string.IsNullOrEmpty(name))return false;
            if(name.StartsWith("ХК ",StringComparison.Ordinal))name=name.Substring(3);
            return name==Hockey.Clubs[team] || team==9 && name=="Динамо Мн" ||
                team==10 && name=="Динамо М" || team==12 && name=="Металлург Мг";
        }

        // Opening evidence is limited to positive, club-specific observations.
        // A missing season, ambiguous total or competing stint ends the sequence.
        static void OpeningSpell64(Player p,ClubSpell64 s)
        {
            bool g=Keeper42(p);
            string league=Nhl82.Is(p.Team)?History5.N:p.Team<Registry7.First?History5.K:History5.V;
            var rows=Archive51.For(p.Id,g).Where(x=>x.League==league && x.Year>=2022 &&
                x.Year<=2025 && !x.Total && x.Games>0).ToLookup(x=>x.Year);
            for(int y=2025;y>=2022;y--)
            {
                if(!rows[y].Any(x=>x.Stage=="Регулярка") || rows[y].Any(x=>x.Partial || !SameClub64(p.Team,x.Team)))break;
                s.Seasons++;
                if(league==History5.K && StartingCups[p.Id].Contains(y+1) && rows[y].Any(x=>x.Stage=="Плей-офф"))s.Champion=true;
            }
            if(s.Seasons==0)return;
            var r=rows[2025].Where(x=>x.Stage=="Регулярка" && x.Seconds>0).ToArray();
            int games=r.Sum(x=>x.Games),ice=r.Sum(x=>x.Seconds.Value);
            if(games==0)return;
            // Keep at most eight equivalent observations into the new season.
            // Historical goalie workload uses season share, not average time per appearance.
            int calendar=league==History5.N?82:league==History5.K?68:62; // 2025/26
            s.Sample=Math.Min(8,games);
            s.Work=s.Sample*Unit64(g ? ice/(calendar*3600*.60) : ice/(games*Target42(p,2)*1.12));
        }

        internal void BeginImportance64()
        {
            if(Began64)return;
            Began64=true;
            var roster=Players.Concat(Farm).Concat(Reserve82).Where(p=>p.Team>=0 &&
                !p.Retired && !p.Relief && !p.JuniorRights).ToArray();
            foreach(var p in roster)
            {
                if(p.Spell64!=null)continue;
                var s=p.Spell64=new ClubSpell64{Team=p.Team,From=p.ClubEntryDay<0?Day:p.ClubEntryDay};
                // Some legacy opening lists use -1 for an unknown date. At day
                // zero the club is known independently of any prior employment.
                if(s.From==0 && (Day==0 || p.ClubEntryDay==0))
                {
                    OpeningSpell64(p,s);
                    var fact=CaptainFacts344.At(p.Id,p.Team);
                    if(fact!=null && !Keeper42(p))
                    {
                        int letter=fact[2]=="C"?2:1;
                        // A single dated sheet is evidence of service, not a new season appointment.
                        if(fact[4]=="current" && SeasonYear==2026 && Players.Contains(p) &&
                            roster.Count(q=>q.Team==p.Team && q.Letter64==letter)<(letter==2?1:2))s.Letter=letter;
                        double past=fact.Length>6 && int.TryParse(fact[6],out int games)
                            ? .20+.60*Unit64(games/12.0) : .6;
                        s.Duty=(letter==2?1:.6)*(s.Letter==0?past:1)*Math.Exp(-Day/365.0);
                    }
                }
                // A migrated RC5 save may have usable windows but no RC6 ledger.
                var old=p.Usage42;
                if(old?.Club!=p.Team || old.Farm427 || old.LastDay<s.From)continue;
                s.Last=old.LastDay;
                foreach(var w in new[]{old.Previous,old.Current}.Where(w=>w!=null && w.Games>0))
                {
                    double rate=Keeper42(p)?w.Share/60.0:w.Seconds/(w.Games*Target42(p,2)*1.12);
                    s.Work+=w.Games*Unit64(rate);
                    s.Sample+=w.Games;
                }
            }
        }

        ClubSpell64 SpellFor64(Player p)=>p.Current64??(p.Spell64=new ClubSpell64{
            Team=p.Team,From=p.ClubEntryDay<0?Day:p.ClubEntryDay});

        // Same official sheet as role review, independent of renegotiation and
        // promises. A medical absence or a loan never records a zero-minute game.
        internal void RecordService64(Player p,MatchPlayer row,int goalieSeconds)
        {
            if(p.ReturnDay>Day || p.ReturnDay==Day && Day>0 || p.RehabDays>0 ||
                p.WaiverUntil>Day || p.ShortUntil>Day || p.ClubEntryDay>Day || p.InSystem ||
                Keeper42(p) && goalieSeconds<=0)return;
            var s=SpellFor64(p);
            if(s.Last>=Day)return;
            s.Last=Day;
            int seconds=row?.IceSeconds??0;
            double work=Keeper42(p)?seconds/(goalieSeconds*.60):seconds/(Target42(p,2)*1.12);
            s.Work=.95*s.Work+Unit64(work);
            s.Sample=.95*s.Sample+1;
            if(seconds>0)s.Duty=.95*s.Duty+.05*(s.Letter==2?1:s.Letter==1?.6:0);
        }

        internal Importance64 ImportanceFor64(Player p)
        {
            int t=p.Team;
            if(t<0 || p.Retired || p.JuniorRights || p.Relief)return new Importance64();
            var s=p.Current64;
            int since=s?.From??(p.ClubEntryDay>=0?p.ClubEntryDay:Day);
            var depth=Players.Where(q=>q.Team==t && q!=p && q.Position==p.Position && !q.Retired &&
                !q.Relief && !q.JuniorRights).OrderByDescending(q=>Estimate9(t,q)).ToArray();
            int slots=RoleSlots(p.Position);
            double above=depth.Count(q=>Estimate9(t,q)>Estimate9(t,p))+.5*depth.Count(q=>Estimate9(t,q)==Estimate9(t,p));
            bool active=!p.InSystem && !Reserve82.Contains(p);
            // Restore injured teammates for long-term comparisons. Compare with
            // the next player outside the active unit and available internal cover.
            int replacement=slots<=depth.Length?Estimate9(t,depth[slots-1]):0;
            foreach(var q in Farm.Concat(Reserve82))
                if(q!=p && q.Team==t && q.Position==p.Position && !q.JuniorRights && !q.Retired &&
                    !q.Relief && q.WaiverUntil==0)replacement=Math.Max(replacement,Estimate9(t,q));
            double scarcity=Unit64((Estimate9(t,p)-replacement)/12.0);
            // External alternatives attenuate scarcity only. No rival reports,
            // competing bids or exact agent requests enter the manager's message.
            if(scarcity>0 && RegistrationWindow42(t,Date.AddDays(2)) && Players.Any(q=>
                q.Team<0 && !q.Retired && !q.Relief && !q.JuniorRights && q.Position==p.Position &&
                q.ReturnDay<=Day && Estimate9(t,q)>=Estimate9(t,p)-2 && !Cooling41(q) && CanRegister(t,q,p)))
                scarcity*=.35;
            bool medal=s?.Champion==true || Seasons5.Any(y=>y.Day>=since &&
                y.Prizes.Any(x=>x.Team==t && x.Id==p.Id && x.Player));
            return new Importance64{
                Standing=25*Unit64(1-above/slots)*(active?1:.5),
                Tenure=20*Unit64(((s?.Seasons??0)+(Day-since)/365.25)/4),
                Usage=20*Unit64((s?.Work??0)/Math.Max(6,s?.Sample??0))*(active?1:.5),
                Duty=15*Unit64(s?.Duty??0),Scarcity=active?15*scarcity:0,Prizes=medal?5:0};
        }

        internal double Retain64(Player p)=>ImportanceFor64(p).Priority;
        internal string Motive64(Player p,int years,int role)
        {
            if(p.Team!=Club || p.NextWage41>0)return "";
            var value=ImportanceFor64(p);
            if(value.Extra(BaseDemand64(p,Club,years,role,true))==0)return "";
            return "Агент учитывает "+value.Reason+" при продлении именно здесь. Текущий договор сохраняется.\r\n";
        }

        internal bool CanWear64(Player p)=>p!=null && p.Team>=0 && !Keeper42(p) && !p.Retired &&
            !p.InSystem && !p.Relief && !p.JuniorRights && p.WaiverUntil==0 && Players.Contains(p);

        internal string Appointment344(Player p)
        {
            if(p.Letter64==0 || p.Team<0)return "";
            var s=p.Current64;
            string source="назначение в карьере";
            if(s.LetterDay344>=0)source+=" от "+DateOf(s.LetterDay344);
            else
            {
                var fact=CaptainFacts344.At(p.Id,p.Team);
                if(fact!=null && fact[4]=="current" && Uri.TryCreate(fact[5],UriKind.Absolute,out var uri))
                    source=uri.Host+" · "+fact[3];
            }
            return (s.Letter==2?"C · капитан":"A · ассистент капитана")+" · "+Hockey.Clubs[p.Team]+
                " · "+SeasonName(SeasonYear)+" · "+source;
        }

        void SetLetter344(Player p,int letter)
        {
            var s=SpellFor64(p);
            s.Letter=letter;
            s.LetterDay344=letter==0?-1:Day;
        }

        internal Answer AssignLetter64(Player p,int letter)
        {
            if(p==null || p.Team!=Club || (letter!=0 && !CanWear64(p)) || letter<0 || letter>2 || p.Letter64==letter)
                return Answer.No("Выберите полевого игрока своей основной команды и проверьте назначение.");
            var group=Players.Concat(Farm).Concat(Reserve82).Where(q=>q.Team==Club && !q.Retired && q.Letter64>0).ToArray();
            if(letter==1 && group.Count(q=>q.Letter64==1)>=2)
                return Answer.No("Оба ассистента уже назначены. Сначала снимите букву с одного из них.");
            if(letter==2)foreach(var old in group.Where(q=>q.Letter64==2))SetLetter344(old,0);
            SetLetter344(p,letter);
            return Answer.Yes(p.Name+(letter==2?" · капитан.":letter==1?" · ассистент капитана.":" · буква снята.")+
                " Условия договора не меняются.");
        }

        internal void CaptainDay64()
        {
            if((Day-August(SeasonYear))%28!=1)return;
            var candidates=Players.Where(p=>!Managed(p.Team) && p.Team>=0 && !p.InSystem &&
                !p.JuniorRights && !p.Relief && !p.Retired && !Keeper42(p) && p.WaiverUntil==0).ToLookup(p=>p.Team);
            foreach(var team in candidates)
            {
                var list=team.OrderByDescending(p=>Estimate9(team.Key,p)+2*(p.Current64?.Seasons??0)+6*(p.Current64?.Duty??0))
                    .ThenBy(p=>p.Id,StringComparer.Ordinal).ToArray();
                var holders=Players.Concat(Farm).Concat(Reserve82).Where(p=>p.Team==team.Key && p.Letter64>0 && !p.Retired).ToArray();
                foreach(int letter in new[]{2,1})
                {
                    int need=(letter==2?1:2)-holders.Count(x=>x.Letter64==letter);
                    foreach(var p in list.Where(x=>x.Letter64==0 && x.ReturnDay<=Day && x.RehabDays==0).Take(need))
                        SetLetter344(p,letter);
                }
            }
        }
    }

    internal sealed partial class Decision231
    {
        internal Answer Letter64(int role)
        {
            var target=role==0?Projection.Visible23(game,club,o.Target):p;
            return target?.Team==club?game.AssignLetter64(target,role):invalid;
        }
    }
}
