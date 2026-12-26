using System;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        private int Medicine33(Player p)
        {
            return Accounts != null && p.Team>=0 && p.Team<Accounts.Length ? Accounts[p.Team].Medics : 0;
        }

        // Innate growth is expressed through learning speed, not an additional August bonus.
        // Match minutes and regular practice keep their existing fractional balances.
        private void Earn33(Player p, bool match, double units)
        {
            if (units <= 0 || p.Retired || p.ReturnDay > Day || p.GrowthRoom341 <= 0) return;
            p.PrepareDevelopment();
            p.Learn9(BargainingSeed);
            if(p.Uses343 && !p.CanPay343(SeasonYear)) return;
            double credit = units * Development33.Trainability(p,SeasonYear) * Development33.Readiness(p);
            // A long healthy spell outside the lineup reduces transfer from drills to play.
            // A return from injury receives only the rehabilitation adjustment.
            if (!match && p.RehabDays==0 && p.Progress33?.Year==SeasonYear)
            {
                double idle=Math.Max(0,p.Progress33.Rust-(p.Position=="Вратарь" ? 12 : 6));
                credit*=Math.Max(.35,1-.10*idle);
            }
            if (match) p.MinutesCredit += credit;
            else p.PracticeProgress += credit;
            double threshold = match ? 105 : 24;
            // More than one threshold can be crossed by a long match. Never
            // consume experience for a channel that made no real change.
            int step=0;
            while((match?p.MinutesCredit:p.PracticeProgress)>=threshold && p.GrowthRoom341>0)
            {
                int seed=unchecked(BargainingSeed+Day*113+(match?31:71)+step++*65537);
                if(!Spend9(p,match,seed,out var channel))break;
                var log=p.Log33(SeasonYear);
                if(match){p.MinutesCredit-=threshold;log.IceGains++;}
                else{p.PracticeProgress-=threshold;log.PracticeGains++;}
                Development33.Mark(log,Day,match?1:2,channel);
            }
        }

        bool Spend9(Player p,bool match,int seed,out int channel)
        {
            bool focus = p.TrainingFocus >= 0 && Development33.Sample(p.Id,seed,"focus") < (match ? .23 : .54+.068*Active63(p.Team,Plan63.Video));
            int first = focus ? p.TrainingFocus : (int)(Development33.Sample(p.Id,seed,"channel")*6);
            first = CoachedSkill41(TeachingStaff41(p.Team),p,first,SeasonYear);
            if(p.Uses343)return Improve343(p,first,seed,out channel);
            int cap = Math.Min(99,p.Ceiling+3);
            var v = p.Profile31;
            bool goalie = p.Position=="Вратарь";
            for (int j=0;j<6;j++)
            {
                channel = (first+j)%6;
                string main = Skills31.Main(goalie,channel);
                if(v==null)
                {
                    if(p.Attributes[channel]>=cap || !p.CanTrainSkill(SeasonYear,channel))continue;
                    p.Attributes[channel]++;
                }
                else
                {
                    bool gained=false;
                    foreach (var d in v.Keys)
                    {
                        if (d.Channel!=channel || v.Points[d.Index]>=cap) continue;
                        bool target = v.Focus==d.Key;
                        double rate = Development33.Rate(p,SeasonYear,d.Key);
                        if (rate<=-.8 || (Development33.Curve(d.Key)==Curve33.Trait && !target)) continue;
                        double chance = .58 + Math.Min(.30,.11*rate);
                        if (d.Key==main || target || Development33.Sample(p.Id,seed,d.Key)<chance)
                        {
                            v.Points[d.Index]++;
                            gained=true;
                        }
                    }
                    if(!gained)continue;
                }
                Skills341.Refresh(p);
                return true;
            }
            channel=-1;
            return false;
        }

        internal void IceGrowth33(Player p, double minutes, League33 league, double opposition)
        {
            if (minutes<=0 || p.ReturnDay>Day || p.GrowthRoom341<=0 || p.Retired) return;
            var ledger=p.Log33(SeasonYear);
            if(ledger.LastIce343==Day) return;
            ledger.LastIce343=Day;
            double school = p.DevelopmentAge343(SeasonYear)<23 && (league==League33.Mhl || league==League33.Vhl)
                ? SchoolBoost41(p.Team) : 1;
            double staff = FarmSpeed41(TeachingGrade41(league==League33.Mhl?YouthStaff9(p.Team,p.JuniorClub41):TeachingStaff41(p.Team),p));
            Earn33(p,true,MatchUnits9(p,minutes,league,opposition,Development33.Teaching42(staff,facility:school)));
        }

        static double MatchUnits9(Player p,double minutes,League33 league,double opposition,double teaching)
        {
            double role=Development33.Exposure(p.Position,minutes);
            if(league==League33.Nhl || league==League33.Khl)role*=RolePractice84(p);
            double challenge=Development33.Challenge(p.Overall,opposition);
            double normalization=league==League33.Mhl ? 19 : league==League33.Vhl ? 18 : 20;
            return normalization*role*challenge*teaching;
        }

        private void LoadAndLearn33(Player p,double minutes,League33 level,double opposition,double effort=1)
        {
            if(minutes<=0 || p.Progress33?.LastGame==Day || p.ReturnDay>Day || p.Retired)return;
            Development33.GameLoad(p,SeasonYear,Day,minutes,level,effort);
            Development33.Opportunity(p,SeasonYear,Day,minutes);
            IceGrowth33(p,minutes,level,opposition);
        }

        internal void FarmGrowth(Player p, int minutes, bool goalie)
        {
            IceGrowth33(p, minutes, League33.Vhl, Development33.Anchor(League33.Vhl));
        }

        private void ReserveTraining33(System.Collections.Generic.IEnumerable<Player> players)
        {
            foreach(var group in players.GroupBy(x=>x.Team))
            {
                var staff=TeachingStaff41(group.Key);
                foreach(var p in group) ReserveMorning33(p,staff);
            }
        }

        private void ReserveMorning33(Player p,Teaching41 staff)
        {
            if (p.Retired || p.Progress33?.LastRest==Day) return;
            if (p.RehabDays > 0) p.RehabDays--;
            if (p.ReturnDay == Day)
                p.RehabDays=Injuries.LastOrDefault(x=>x.PlayerId==p.Id && x.ReturnDay==Day)?.Reconditioning ?? 0;
            bool healthy=p.ReturnDay<=Day && p.WaiverUntil==0;
            int load=healthy ? (p.LastFarmGame>=0 && p.LastFarmGame==Day-1 ? 0 : 1) : 0;
            if(healthy && p.Team>=0 && load>0) load=SafeLoad63(p,Work418(p,load));
            if(p.RehabDays>0) load=Math.Min(1,load);
            if(p.Registered9 && !p.Called9 && staff.Head>=76 && p.Fatigue>35)load=Math.Min(1,load);
            p.Acclimate();
            Recover63(p,load,0,false);
            p.ConditionBody(false,!healthy,load);
            // Reserve practice is a modest baseline. The school bonus is only for minutes.
            if (load>0 && Day%7!=6 && p.AssignedDay<Day)
            {
                p.Log33(SeasonYear).Practices++;
                Earn33(p,false,(load==1?.29:load==2?.58:.83)*Development33.Teaching42(PracticeSpeed41(staff,p),facility:Practice63(p)));
            }
        }

        private void AgeSeason33(Player p)
        {
            if (p.Retired || p.Progress33?.LastAge==SeasonYear) return;
            p.PrepareDevelopment();
            p.Learn9(BargainingSeed);
            var log = p.Log33(SeasonYear);
            log.LastAge=SeasonYear;
            bool goalie=p.Position=="Вратарь";
            var v=p.Profile31;
            var old=p.Attributes;
            if(v!=null)
            {
                foreach(var d in v.Keys)
                    v.Points[d.Index]=(byte)Math.Max(1,v.Points[d.Index]-Development33.Loss(p,SeasonYear,d.Key));
                // Keep the original Burst sample and pre-age fitness for the private field.
                v.Recovery344=Math.Max(1,v.Recovery344-Development33.Loss(p,SeasonYear,goalie?"g_recovery":"recovery"));
            }
            else
            {
                p.Attributes=(int[])old.Clone();
                for(int i=0;i<6;i++)
                    p.Attributes[i]=Math.Max(1,old[i]-Development33.Loss(p,SeasonYear,Skills31.Main(goalie,i)));
            }
            Skills341.Refresh(p);
            for(int i=0;i<6;i++)
                if(p.Attributes[i]<old[i]) Development33.Mark(log,Day,4,i);
        }

        // Compare an available role with actual chances in the reserve. No hidden ceiling.
        internal static bool PreferCall33(Player p, Player[] sorted, int year, out string why)
        {
            int places=RoleSlots(p.Position);
            if(sorted.Length<places)
            {
                why="В основе свободно место по амплуа.";
                return true;
            }
            var last=sorted[places-1];
            double difference=p.Overall-last.Overall;
            bool keeper=p.Position=="Вратарь";
            double expected=keeper ? (p.Overall>=sorted[0].Overall-2 ? .4 : .15)
                : Math.Max(.05,Math.Min(1,.55+.12*difference));
            bool young=p.AgeIn(year)<=(keeper ? 25 : 23);
            if (young && expected < (keeper ? .25 : .55))
            {
                why=keeper ? "В основе мало стартов. Полезнее играть в воротах фарма."
                    : "В основе ожидаются короткие смены. Регулярная роль в фарме полезнее.";
                return false;
            }
            bool ready = difference>=2 || (young && difference>=0 && p.Progress33?.Rust>=6);
            why=ready ? "Игрок выдерживает конкуренцию за регулярное место." : "На этой позиции основа укомплектована.";
            return ready;
        }

        private static double Candidate33(Player p)
        {
            var log=p.Progress33;
            return p.Overall * p.Efficiency() + .10*Math.Min(10,log?.Appearances ?? 0);
        }

        internal string Notes33(Player p)
        {
            if (p.Team!=Club || p.Retired) return "Индивидуальный план доступен штабу своего клуба.";
            var log=p.Progress33;
            string note=AdviceText418(p);
            if(log!=null && log.Year==SeasonYear)
            {
                note+="\r\nМинуты за сезон · "+(HasNhl82?"НХЛ "+log.SecondsN84/60+" · ":"")+"КХЛ "+log.SecondsK/60+" · ВХЛ "+log.SecondsV/60+" · МХЛ "+log.SecondsM/60+
                    ". Пропуски без травмы · "+log.Misses+".";
                note+="\r\nУспешные циклы за матчи +"+log.IceGains+", на занятиях +"+log.PracticeGains+
                    ", за простой −"+log.RustLosses+".";
                if(log.LastChannel>=0 && log.LastChannel<6 && log.LastCause>0 && log.LastCause<=5)
                {
                    string[] reasons={"","игровая практика","тренировка","длительный простой −1","возрастное снижение","последствия травмы −1"};
                    note+="\r\nПоследнее изменение · "+DateOf(log.LastDay)+" · "+(p.Position=="Вратарь" ? Hockey.GoalieSkills : Hockey.Skills)[log.LastChannel]+
                        " · "+reasons[log.LastCause]+".";
                }
            }
            if(p.ReturnDay>Day) return note+"\r\nДо допуска счётчик простоя заморожен.";
            if(p.RehabDays>0) return note+"\r\nРеабилитация снижает темп роста. Пропуски не считаются простоем.";
            if(p.Fatigue>52) note+="\r\nВысокая усталость замедляет обучение. Полезна разгрузка.";
            if(log!=null && log.Rust>=4) note+="\r\nМало практики. Проверьте, где игрок получит больше минут.";
            if(Nhl82.Is(p.Team))
            {
                if(Reserve82.Contains(p)) note+="\r\n"+ReserveNote84(p);
                else if(p.Position=="Вратарь") note+="\r\nДля развития вратаря важны регулярные старты. Часы тренировок не заменяют матчи.";
                else note+="\r\nЗначимы фактические минуты, выходы в ведущих звеньях и работа в спецбригадах.";
            }
            else if(p.AgeIn(SeasonYear)<=25 && p.Team>=0)
            {
                string reason;
                PreferCall33(p,Players.Where(x=>x!=p && x.Team==p.Team && !x.Retired && x.Position==p.Position &&
                    x.ReturnDay<=Day).OrderByDescending(x=>x.Overall).ToArray(),SeasonYear,out reason);
                note+="\r\n"+reason;
            }
            return note;
        }
    }
}
