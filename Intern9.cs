using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using System.Xml.Serialization;

namespace HockeyOffice
{
    public partial class StaffCandidate
    {
        [ScriptIgnore,XmlAttribute,DefaultValue(0)] public int CoachCap9, Teach9, Communicate9, Desire9, Pass9, IdleCoach9;
        [XmlAttribute,DefaultValue(0)] public int InternStart9, CoachBirth9;
        [XmlAttribute,DefaultValue(false)] public bool Certified9, PriorHead9;
    }

    public sealed class StaffExit9
    {
        [XmlAttribute] public string FromId, Name, Reason;
        [XmlAttribute] public int Year, Started, Role;
    }

    // Private to the career engine and tests. The three draws are independent of
    // hockey outcomes, club knowledge and the manager viewing the retirement.
    internal struct Vocation9
    {
        internal int Teaching, Communication, Desire, Cap, Entry, Chance;
        internal bool Study, Pass;

        internal static Vocation9 Draw(Player p,int seed,double career,int letter)
        {
            double Sample(string key)=>Development33.Sample(p.Id,seed,"second-career/"+key);
            int Scale(double n)=>(int)Math.Round(Measurements.Bound(n,1,99));
            int teach=Scale(18+70*Sample("teach")+.07*(p.HockeySense-50));
            int communication=Scale(16+58*Sample("communication")+.22*p.Teamwork+2*letter);
            int desire=Scale(1+98*Sample("wish"));
            double study=Measurements.Bound(.008+.22*Math.Pow(desire/99.0,2)+.085*career+
                .0015*(p.Discipline-60)+.014*letter,.008,.52);
            int pass=Scale(14+.4*teach+.3*communication+.2*(p.Discipline-50)+13*career);
            int cap=Math.Max(55,Scale(24+.32*teach+.16*communication+.095*p.HockeySense+
                .055*p.Discipline+17*Sample("potential")+8*career+(Sample("gift")<.035?13:0)));
            int skill=Scale(40+.15*teach+.1*communication+.12*p.HockeySense+5*career+5*Sample("entry"));
            return new Vocation9 {Teaching=teach,Communication=communication,Desire=desire,
                Cap=cap,Entry=Math.Min(cap,skill),Chance=pass,Study=Sample("study")<study,
                Pass=Passed(p.Id,seed,pass)};
        }

        internal static bool Passed(string id,int seed,int chance)=>
            100*Development33.Sample(id,seed,"second-career/exam")<chance;
    }

    public partial class Career
    {
        [XmlAttribute,DefaultValue(0)] public int LastInternYear9;
        public List<StaffExit9> StaffExits9=new List<StaffExit9>();
        public bool ShouldSerializeStaffExits9()=>StaffExits9.Count>0;

        // A posting to a school counts through the same record as a paid post.
        internal bool ReadyStaff9(StaffCandidate p)=>p!=null && !Pensioned19(p.Name) && p.ReadyYear<=SeasonYear &&
            (p.FromId==null || p.Certified9);
        internal bool MayLead9(StaffCandidate p)=>ReadyStaff9(p) && (p.FromId==null || p.PriorHead9 ||
            SeasonYear-p.CoachBirth9>=25 && SeasonYear-p.ReadyYear>=3 &&
            StaffRecords.Any(r=>r.Name==p.Name && r.Years>=2));

        // Read confirmed senior games once, including goalies with actual ice time.
        // A cache is rebuilt from the same compact boxes on reload.
        readonly Dictionary<string,int> seniorAppearances9=new Dictionary<string,int>(StringComparer.Ordinal);
        int seniorCursor9;
        double PlayingRecord9(Player p)
        {
            if(seniorCursor9>Games.Count){seniorCursor9=0;seniorAppearances9.Clear();}
            while(seniorCursor9<Games.Count)
            {
                var g=Games[seniorCursor9];
                if(g.Period!=3)break;
                seniorCursor9++;
                if(g.Forfeit || g.Stage<=0)continue;
                foreach(var a in g.SummaryOnly?g.SummaryRoster():g.Squad)
                {
                    if(!a.Played || string.IsNullOrEmpty(a.Id))continue;
                    seniorAppearances9.TryGetValue(a.Id,out int games);
                    seniorAppearances9[a.Id]=games+1;
                }
            }
            seniorAppearances9.TryGetValue(p.Id,out int major);
            double experience=major+.52*VhlStats.Where(x=>x.Id==p.Id).Sum(x=>x.Games)+
                .18*JuniorStats41.Where(x=>x.Id==p.Id).Sum(x=>x.Games);
            foreach(var r in Archive51.For(p.Id,p.Position=="Вратарь").Where(x=>!x.Total && x.Year<2026))
                experience+=r.Games*(r.League==History5.N || r.League==History5.K?1:
                    r.League==History5.M?.18:.52);
            int awards=Seasons5.Sum(s=>s.Prizes.Count(a=>a.Id==p.Id && a.Player && !a.Medal));
            return Math.Min(1,.74*(1-Math.Exp(-experience/260))+
                .13*Math.Min(2,p.CareerCups.Count)+.055*Math.Min(4,awards));
        }

        string StaffName9(Player p)
        {
            // Existing staff contracts reference names. Never rename an employed
            // coach, reuse a historical name, or present the player ID as a name.
            var used=new HashSet<string>(Candidates.Concat(Graduates).Select(c=>PersonKey18(c.Name)));
            used.UnionWith(StaffRecords.Select(x=>PersonKey18(x.Name)));
            used.UnionWith(StaffExits9.Select(x=>PersonKey18(x.Name)));
            used.UnionWith(StaffDeals.Select(x=>PersonKey18(x.Name)));
            if(!used.Contains(PersonKey18(p.Name)))return p.Name;
            string label=p.Name+(p.BirthYear>0?" ("+p.BirthYear+")":"");
            for(int n=1;;n++)
            {
                string key=n==1?label:label+" №"+n;
                if(!used.Contains(PersonKey18(key)))return key;
            }
        }

        void StartIntern9(Player p,int letter)
        {
            if(!p.Retired || string.IsNullOrEmpty(p.Id) || Graduates.Any(x=>x.FromId==p.Id) ||
                StaffExits9.Any(x=>x.FromId==p.Id))return;
            var draw=Vocation9.Draw(p,BargainingSeed,PlayingRecord9(p),letter);
            if(!draw.Study)return;
            int role=p.Position=="Вратарь"?3:p.Position=="Защитник"?2:1;
            var candidate=new StaffCandidate(StaffName9(p),role,draw.Entry,Math.Max(2,(draw.Entry-55)/3),
                Development33.Sample(p.Id,BargainingSeed,"second-career/style")<.5?0:1)
            {
                InternStart9=SeasonYear,CoachBirth9=SeasonYear-p.AgeIn(SeasonYear),
                ReadyYear=SeasonYear+(p.AgeIn(SeasonYear)<24 || Day-August(SeasonYear)>180?2:1),
                FromId=p.Id,CoachCap9=draw.Cap,Teach9=draw.Teaching,Communicate9=draw.Communication,
                Desire9=draw.Desire,Pass9=draw.Chance
            };
            Graduates.Add(candidate);
            Log(candidate.Name+" начал стажировку. "+StaffCandidate.Roles[role]+" · аттестация летом "+candidate.ReadyYear+".");
        }

        // Preserve the agreed terms and promised qualifications in pre-G9.4 worlds.
        internal void MigrateIntern9()
        {
            var ids=new HashSet<string>(StringComparer.Ordinal);
            if(StaffExits9.Any(x=>x==null || string.IsNullOrEmpty(x.FromId) || !ids.Add(x.FromId)))
                throw new InvalidDataException("Проверьте архив специалистов.");
            var active=new HashSet<string>(Everyone31().Concat(Outside9).Concat(Reserve82).Concat(DeferredAgents84)
                .Where(x=>!x.Retired).Select(x=>x.Id),StringComparer.Ordinal);
            if(Draft84!=null)active.UnionWith(Draft84.Unsigned.Select(x=>x.Id));
            foreach(var c in Graduates.Where(x=>x.FromId!=null))
            {
                if(!ids.Add(c.FromId) || active.Contains(c.FromId))
                    throw new InvalidDataException("Повтор ID специалиста или действующий игрок в тренерском штабе.");
                if(c.InternStart9==0)
                {
                    var p=FindPro(c.FromId);
                    c.CoachBirth9=p==null?SeasonYear-38:SeasonYear-p.AgeIn(SeasonYear);
                    c.InternStart9=c.ReadyYear>0?c.ReadyYear-1:SeasonYear-1;
                    c.CoachCap9=Math.Min(99,Math.Max(55,Math.Max(Grade(c),c.Skill+9)));
                    c.Teach9=c.Communicate9=c.Desire9=65;
                    c.Pass9=100;
                    c.PriorHead9=c.Role==0;
                    c.Certified9=c.ReadyYear<=SeasonYear;
                }
                if(c.Pass9<1 || c.Pass9>100 || c.CoachCap9<55 || c.CoachCap9>99 ||
                    c.Certified9 && c.ReadyYear>SeasonYear || !c.Certified9 && StaffDeals.Any(x=>x.Name==c.Name))
                    throw new InvalidDataException("Проверьте аттестацию специалиста.");
            }
        }

        void EndStaff9(StaffCandidate c,string reason)
        {
            Graduates.Remove(c);
            StaffExits9.Add(new StaffExit9{FromId=c.FromId,Name=c.Name,Reason=reason,
                Year=SeasonYear,Started=c.InternStart9,Role=c.Role});
        }

        internal void InternYear9()
        {
            if(LastInternYear9>=SeasonYear)return;
            MigrateIntern9();
            LastInternYear9=SeasonYear;
            StaffYear19();
            foreach(var c in Graduates.Where(x=>x.FromId!=null && x.ReadyYear<=SeasonYear).ToArray())
            {
                if(!c.Certified9)
                {
                    if(!Vocation9.Passed(c.FromId,BargainingSeed,c.Pass9))
                    {
                        EndStaff9(c,"Стажировка не пройдена");
                        continue;
                    }
                    c.Certified9=true;
                    if(c.Pass9<100)c.Skill=Math.Min(c.CoachCap9,c.Skill+1+c.Teach9/35);
                    continue;
                }
                if(StaffDeals.Any(d=>d.Name==c.Name) || StaffBids23.Any(b=>b.Name==c.Name) || AtSchool9(c))
                { c.IdleCoach9=0; continue; }
                var record=StaffRecords.Find(x=>x.Name==c.Name);
                bool taught=record!=null && record.LastYear>=SeasonYear-1 && record.Idle==0;
                c.IdleCoach9=taught?0:c.IdleCoach9+1;
                int age=SeasonYear-c.CoachBirth9;
                double risk=.04*Math.Max(0,age-59)+.08*Math.Max(0,c.IdleCoach9-4);
                if(age>=80 || Development33.Sample(c.FromId,BargainingSeed+SeasonYear,"second-career/leave")<risk)
                    EndStaff9(c,age>=60?"Завершил тренерскую карьеру":"Ушёл после простоя");
            }
        }
    }
}
