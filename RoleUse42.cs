using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // One disjoint ten-game window plus its most recent completed result.
    // No dependency on replay retention, MatchDays, or reopening a save.
    public sealed class IceWindow42
    {
        [XmlAttribute] public int Games, Played, Seconds, Top, LineSum, Power, Kill;
        [XmlAttribute] public int Starts, Relief, GoalieSeconds, Deep;
        public int Average => Played==0 ? 0 : Seconds/Played;
        public int Share => GoalieSeconds==0 ? 0 : (int)(100L*Seconds/GoalieSeconds);

        internal string Summary(bool goalie,bool farm=false)
        {
            string s = "Выходы "+Played+" из "+Games+" · среднее за выход "+(Played==0 ? "—" : MatchPlayer.Clock(Average));
            if (goalie) return s+"\r\nСтартов "+Starts+" · замен "+Relief+" · доля времени в воротах "+Share+"%";
            return s+(Played==0 || farm ? "" : "\r\nСредний номер звена / пары "+(LineSum/(double)Played).ToString("F1")+
                " · в первых двух "+Top+" из "+Played+"\r\nВ среднем в большинстве "+MatchPlayer.Clock(Power/Played)+
                " · в меньшинстве "+MatchPlayer.Clock(Kill/Played));
        }
    }

    public sealed class RoleUse42
    {
        [XmlAttribute] public int Club, LastDay=-1, Misses, Completed, Ignored;
        [XmlAttribute] public bool WaitForReview;
        // The scope belongs to the agreement. A recall or a demotion alone never rewrites it.
        [XmlAttribute,System.ComponentModel.DefaultValue(false)] public bool Farm427;
        [XmlAttribute,System.ComponentModel.DefaultValue(0)] public int ChanceYear427;
        public IceWindow42 Current=new IceWindow42();
        public IceWindow42 Previous;

        internal IceWindow42 Complete()
        {
            Previous=Current;
            Current=new IceWindow42();
            Completed++;
            WaitForReview=false;
            return Previous;
        }
    }

    public partial class Player
    {
        public RoleUse42 Usage42;
        internal bool FarmRole427 => Usage42?.Farm427==true && Usage42.Club==Team;
        internal string RoleLabel427 => FarmRole427 ? Role+" (ВХЛ)" : Role;
    }

    public partial class Career
    {
        internal const int Window42=10;
        static readonly int[] Appear42={3,7,8}, Starts42={1,3,5}, Share42={8,25,45};
        static readonly int[] Forward42={7,11,15}, Defence42={9,14,18};
        static int Promised42(Player p) => p.FarmRole427 ? -1 : Array.IndexOf(Hockey.Roles,p.Role);
        static bool Keeper42(Player p) => p.Position=="Вратарь";
        static int Target42(Player p,int role) => (p.Position=="Защитник" ? Defence42 : Forward42)[role]*60;
        static int Misses42(Player p) => p.Usage42?.Club==p.Team ? p.Usage42.Misses : 0;
        internal static bool Refuses42(Player p) => Misses42(p)>=2;
        internal static bool WantsTrade42(Player p) => Misses42(p)>=3 || (p.Team>=0 && p.LeagueRequest7==p.Team+1);

        internal static string RoleTerms42(string position,int role,bool farm=false)
        {
            if (role<0 || role>2) return "Выберите роль.";
            if (position=="Вратарь")
                return "За 10 игр · "+(role==0 ? "1 старт или 2 выхода на замену" : "стартов от "+Starts42[role])+
                    " и от "+Share42[role]+"% времени в воротах.";
            int minutes=(position=="Защитник" ? Defence42 : Forward42)[role];
            return "За 10 игр · выходов от "+Appear42[role]+" · в среднем от "+minutes+" мин."+
                (role==2 && !farm ? " В половине выходов — первые две "+(position=="Защитник"?"пары":"тройки")+
                 " или в среднем 1 мин в спецбригадах либо ещё 2 мин на льду." : "");
        }

        // Judge the use, not the result. A favourable context can trim a minute,
        // never the appearance, starter or share requirements.
        internal string Shortfall42(Player p,IceWindow42 w,int role)
        {
            var reasons=new List<string>();
            if (Keeper42(p))
            {
                if (w.Starts<Starts42[role] && !(role==0 && w.Relief>=2))
                    reasons.Add(role==0 ? "нужен старт или две замены" : "стартов "+w.Starts+" из нужных "+Starts42[role]);
                if (w.Share<Share42[role]) reasons.Add("в воротах "+w.Share+"% при цели "+Share42[role]+"%");
            }
            else
            {
                int age=p.AgeIn(SeasonYear);
                int target=Target42(p,role)-(age<=22 || age>=34 ? 30 : 0)-(w.Deep*2>=Window42 ? 30 : 0);
                if (w.Played<Appear42[role]) reasons.Add("выходов "+w.Played+" из нужных "+Appear42[role]);
                if (w.Played>0 && w.Average<target)
                    reasons.Add("среднее "+MatchPlayer.Clock(w.Average)+" при цели "+MatchPlayer.Clock(target));
                if (!p.FarmRole427 && role==2 && w.Top*2<w.Played && w.Power+w.Kill<60*w.Played && w.Average<target+120)
                    reasons.Add("редко в первых двух звеньях или парах, не хватает времени в спецбригадах");
            }
            return string.Join(", ",reasons);
        }

        internal void RecordRoles42(PeriodGame match)
        {
            if (match.Stage<1 || match.Forfeit || match.Period!=3 || match.Day!=Day) return;
            for (int side=0;side<2;side++)
            {
                int team=match.TeamAt(side);
                var sheet=match.Squad.Where(s=>s.Side==side).ToDictionary(s=>s.Id);
                // CreateMatch appends the chosen starter before the substitute.
                var starter=match.Squad.FirstOrDefault(x=>x.Side==side && x.Goalie);
                int total=sheet.Values.Where(s=>s.Goalie).Sum(s=>s.IceSeconds);
                if (total==0 && !sheet.Values.Any(x=>x.IceSeconds>0)) continue;
                var roster=Players.Where(x=>x.Team==team && !x.Retired && !x.Relief && !x.JuniorRights).ToArray();
                foreach(var member in roster)
                {
                    sheet.TryGetValue(member.Id,out var row);
                    RecordService64(member,row,total);
                }
                var depth=roster.Where(x=>x.ReturnDay<=Day && x.RehabDays<=0).ToLookup(x=>x.Position);
                // A healthy demotion is a club decision. Medical assignments are excused.
                var assigned=Farm.Where(x=>x.Team==team && !x.Retired && !x.Relief && !x.JuniorRights && Promised42(x)>=0);
                foreach(var p in roster.Concat(assigned))
                {
                    if (p.FarmRole427 || p.ClubEntryDay>Day || p.ReviewFrom>Day) continue;
                    if (p.Usage42==null || p.Usage42.Club!=team)
                    {
                        p.Usage42=new RoleUse42 { Club=team };
                        p.RoleReview=null;
                    }
                    var use=p.Usage42;
                    if (use.LastDay>=Day) continue;
                    use.LastDay=Day;
                    if (p.ReturnDay>Day || (p.ReturnDay==Day && Day>0) || p.RehabDays>0 || p.WaiverUntil>Day ||
                        p.ShortUntil>Day || (Keeper42(p) && total<=0))
                    {
                        use.Ignored++;
                        continue;
                    }
                    var w=use.Current;
                    w.Games++;
                    if (depth[p.Position].Count()>RoleSlots(p.Position)+1) w.Deep++;
                    if (Keeper42(p)) w.GoalieSeconds+=total;
                    MatchPlayer sk;
                    if (sheet.TryGetValue(p.Id,out sk) && sk.IceSeconds>0)
                    {
                        w.Played++;
                        w.Seconds+=sk.IceSeconds;
                        if (sk.Goalie)
                        {
                            if (sk==starter) w.Starts++; else w.Relief++;
                        }
                        else
                        {
                            int line=sk.Order/(p.Position=="Защитник" ? 2 : 3)+1;
                            w.LineSum+=line;
                            if (line<=2) w.Top++;
                            w.Power+=sk.PowerSeconds;
                            w.Kill+=sk.KillSeconds;
                        }
                    }
                    if (w.Games==Window42) ReviewRoles(p,use);
                }
            }
        }

        private void ReviewRoles(Player p,RoleUse42 use)
        {
            var w=use.Complete();
            p.ReviewFrom=Day+1;
            int role=Promised42(p);
            if (role<0) return; // Old contract with no promise. Usage is still available.
            string why=Shortfall42(p,w,role);
            bool met=why.Length==0;
            use.Misses=met ? 0 : use.Misses+1;
            int penalty=Math.Min(3,use.Misses);
            p.TrustOwner=Trust(p.TrustOwner+(met?2:-2*penalty));
            p.TrustCoach=Trust(p.TrustCoach+(met?1:-penalty));
            p.Morale=Measurements.Bound(p.Morale+(met?1:-2*penalty),0,100);
            p.RoleReview=(met ? "Договорённость выполнена." : "Не выполнено · "+why+".")+
                (!Keeper42(p) && w.Deep*2>=Window42 ? " Учтена конкуренция, порог снижен на 30 с." : "");
            if (!Managed(p.Team)) return;
            AsManager(p.Team,()=>{
                var pending=Inbox.LastOrDefault(m=>m.PlayerId==p.Id && m.Subject=="Обещанная роль" && string.IsNullOrEmpty(m.Resolution));
                if (met)
                {
                    if (pending!=null) Resolve(pending,"Игровое время восстановлено.");
                    return;
                }
                string body=LeagueName7(p.Team)+" · "+p.Role+" · "+p.RoleReview+"\r\n"+w.Summary(Keeper42(p))+"\r\n"+Conflict42(p);
                if (pending!=null) Resolve(pending,"Новая оценка за следующие 10 игр.");
                Receive(p.Name,"Обещанная роль",body,Day);
                Inbox.Last().PlayerId=p.Id;
            });
        }

        static string Conflict42(Player p)
        {
            if (WantsTrade42(p)) return "Прошу обмен. Не буду обсуждать продление, пока договорённость не выполнена.";
            if (Refuses42(p)) return "Два периода подряд без нужной нагрузки. Пока отказываюсь от продления.";
            if (Misses42(p)==0) return "";
            return p.InSystem ? "Мы договаривались об играх за основную команду. Обсудить роль можно после вызова из фарма." :
                "Хочу обсудить игровое время. В основном составе откройте мою карточку и выберите «Обсудить роль по контракту».";
        }
    }
}
