using System;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // One small ledger per active player, shared by every league. Missing on pre-G3.3 slots.
    public sealed class DevelopmentLog33
    {
        [XmlAttribute] public int Power418, Kill418;
        [XmlAttribute] public int PowerV24,KillV24;
        [XmlAttribute] public int SecondsN84, PowerN84, KillN84, ReservePractices84;
        public bool ShouldSerializeSecondsN84()=>SecondsN84!=0;
        public bool ShouldSerializePowerN84()=>PowerN84!=0;
        public bool ShouldSerializeKillN84()=>KillN84!=0;
        public bool ShouldSerializeReservePractices84()=>ReservePractices84!=0;
        public bool ShouldSerializePowerV24()=>PowerV24!=0;
        public bool ShouldSerializeKillV24()=>KillV24!=0;
        [XmlAttribute] public int Year, SecondsK, SecondsV, SecondsM, Appearances;
        [XmlAttribute] public int Misses, Practices, PracticeGains, IceGains, RustLosses;
        [XmlAttribute] public int LastIce343 = -1;
        [XmlAttribute] public int LastGame = -1, LastRest = -1, LastChance = -1, LastAge = -1;
        [XmlAttribute] public int LastChannel = -1, LastCause, LastDay = -1;
        [XmlIgnore] public double Rust, Acute;
        [XmlAttribute("Rust")] public string RustXml13
        {
            get=>SaveNumber13.Encode(Rust);
            set=>Rust=SaveNumber13.Decode(value);
        }
        [XmlAttribute("Acute")] public string AcuteXml13
        {
            get=>SaveNumber13.Encode(Acute);
            set=>Acute=SaveNumber13.Decode(value);
        }
        [XmlAttribute] public bool Consecutive;

        internal void Check(int day)
        {
            if (LastIce343 < -1 || LastIce343>day || Year<0 || LastGame>day || LastGame< -1 || LastRest>day || LastRest< -1 ||
                LastChance>day || LastChance< -1 || LastDay>day || LastDay< -1 ||
                !(Acute>=0 && Acute<=6) || !(Rust>=0 && Rust<=22) ||
                LastChannel< -1 || LastChannel>5 || LastCause<0 || LastCause>5 ||
                ReservePractices84<0 || ReservePractices84>Practices || SecondsN84<0 ||
                PowerN84<0 || KillN84<0 || (long)PowerN84+KillN84>SecondsN84 ||
                PowerV24<0 || KillV24<0 || (long)PowerV24+KillV24>SecondsV ||
                Power418<0 || Kill418<0 || (long)Power418+Kill418>SecondsK || SecondsK<0 || SecondsM<0 || SecondsV<0 || Appearances<0 || Practices<0 ||
                Misses<0 || PracticeGains<0 || IceGains<0 || RustLosses<0)
                throw new System.IO.InvalidDataException("Повреждены данные развития игрока.");
        }

        internal void Season(int year)
        {
            if (Year == year) return;
            Year = year;
            SecondsN84 = PowerN84 = KillN84 = ReservePractices84 = 0;
            PowerV24 = KillV24 = Power418 = Kill418 = SecondsK = SecondsV = SecondsM = Appearances = Misses = 0;
            Practices = PracticeGains = IceGains = RustLosses = 0;
            // Do not turn summer into idle fixtures or reset credit on a transfer.
            Rust = 0;
        }
    }

    public partial class Player
    {
        public DevelopmentLog33 Progress33;
        internal DevelopmentLog33 Log33(int year)
        {
            if (Progress33 == null) Progress33 = new DevelopmentLog33();
            Progress33.Season(year);
            return Progress33;
        }
    }

    internal enum League33 { Khl, Vhl, Mhl, Nhl }
    internal enum Curve33 { Burst, Power, Motor, Craft, Reading, Mind, Trait }

    internal static class Development33
    {
        // Explicit membership by stable ID. A new skill must select a trajectory.
        internal static Curve33 Curve(string key)
        {
            switch (key)
            {
                case "acceleration": case "agility": case "endurance": case "recovery":
                case "g_lateral": case "g_reaction":
                case "g_recovery": case "g_endurance": return Curve33.Burst;
                case "strength": case "balance": case "puck_battle": case "net_front":
                case "shot_block": case "g_balance": return Curve33.Power;
                case "speed": case "g_hands": case "g_pads": return Curve33.Motor;
                case "dribbling": case "reception": case "long_shot": case "finishing":
                case "shootout": case "stick_check": case "g_stick":
                case "g_rebound_control": case "g_puck_freeze": case "g_post":
                case "g_breakaway": case "g_shootout": return Curve33.Craft;
                case "passing": case "faceoff": case "hockey_sense": case "positioning":
                case "off_puck": case "creativity":
                case "g_behind_net": case "g_shot_read": case "g_pass_read":
                case "g_positioning": return Curve33.Reading;
                case "teamwork": case "concentration": case "discipline":
                case "g_concentration": return Curve33.Mind;
                case "aggression": case "natural_fitness": return Curve33.Trait;
                default: throw new ArgumentOutOfRangeException(nameof(key), key);
            }
        }

        static double Clamp(double x, double lo, double hi) { return Math.Min(hi, Math.Max(lo, x)); }
        internal static double NormalMinutes(string pos)
        {
            return pos == "Вратарь" ? 60 : pos == "Защитник" ? 19 : 15;
        }
        // Values are game calibration anchors, not observed league equivalencies.
        internal static double Anchor(League33 league)
        {
            switch (league)
            {
                case League33.Mhl: return 62;
                case League33.Vhl: return 69;
                case League33.Khl: return 78;
                case League33.Nhl: return 84;
                default: throw new ArgumentOutOfRangeException(nameof(league));
            }
        }
        internal static double Challenge(double overall, double opposition)
        {
            double gap = opposition - overall - 3;
            return .48 + .55 / (1 + gap * gap / 256);
        }
        internal static double Exposure(string position, double minutes)
        {
            double share = Math.Max(0, minutes) / NormalMinutes(position);
            return Math.Min(1.16, 1.55 * share / (.55 + share));
        }
        internal static double Learning(double level, double room)
        {
            double ability = .94 + .58 / (1 + Math.Exp((level - 75) / 5.7));
            return ability * (room <= 0 ? 0 : .47 + .53 * (1 - Math.Exp(-room / 4)));
        }
        internal static double AgeRate(Curve33 c, double age, double peak, double physical, double fitness, int loss)
        {
            if (c == Curve33.Trait) return 0;
            double pivot, speed;
            switch (c)
            {
                case Curve33.Burst: pivot = physical; speed = .39; break;
                case Curve33.Motor: pivot = physical + 1; speed = .27; break;
                case Curve33.Power: pivot = physical + 2; speed = .24; break;
                case Curve33.Craft: pivot = peak + 2; speed = .19; break;
                case Curve33.Reading: pivot = peak + 5; speed = .11; break;
                default: pivot = peak + 7; speed = .075; break;
            }
            double delta = age - pivot;
            if (delta <= 0) return .22 + 2.98 * (1 - Math.Exp(delta / 4.5));
            double wear = c <= Curve33.Motor ? Clamp(1 - (fitness-72)/95 + loss*.035, .7, 1.65) : 1;
            return -Math.Min(4.5, speed * delta * delta / (3 + delta) * wear);
        }
        internal static double Rate(Player p, int year, string key)
        {
            double span=p.PeakSpan9>0?p.PeakSpan9-2:0;
            double rate=AgeRate(Curve(key),p.DevelopmentAge343(year),p.PeakAge+span,
                p.PhysicalPeak+.35*span,p.NaturalFitness,p.RecoveryLoss);
            return rate<0 && p.Decline9>0 ? Math.Max(-4.5,rate*p.Decline9) : rate;
        }
        // Separate deterministic samples. Reading a projection never advances the career RNG.
        internal static double Sample(string id, int seed, string item)
        {
            uint h = unchecked((uint)seed ^ 2166136261u);
            unchecked
            {
                foreach (char x in id) h = (h ^ x) * 16777619;
                foreach (char x in item) h = (h ^ x) * 16777619;
                h ^= h >> 16; h *= 0x7feb352d; h ^= h >> 15;
            }
            return h / 4294967296.0;
        }
        internal static int Loss(Player p, int year, string key)
        {
            double amount = Math.Max(0, -Rate(p, year, key));
            return (int)Math.Floor(amount + Sample(p.Id, year, key));
        }
        // Independent improvements share a baseline. No extra productivity for the
        // cross-products of coaches, facilities, mentoring and the training camp.
        internal static double Teaching42(double rate,double group=0,double mentor=1,double camp=0,double facility=1)
        {
            double total=rate-1+group+(mentor-1)+camp+(facility-1);
            // Preserve a single strong coach. Additional advantages have diminishing returns.
            return total<=.4 ? Math.Max(.45,1+total) : 1.4+.4*(1-Math.Exp(-2.5*(total-.4)));
        }

        internal static double Trainability(Player p, int year)
        {
            int age=p.DevelopmentAge343(year);
            double level=Skills341.Level(p),room=p.GrowthRoom341;
            if(room<=0)return 0;
            // Learning remains a continuous cost at the top end, with no
            // cut at any displayed rating. The spurt shifts with maturation.
            double learning=Learning(level,room);
            int phase=age-p.Mature9;
            double spurt=phase< -1?.5:phase==-1?.82:phase<=2?1.36:phase==3?1.13:1;
            double prime=1/(1+Math.Exp((age-p.PeakAge-.5*(p.PeakSpan9-2))/2.1));
            double transition=.79+.3/(1+Math.Exp((20.5-age)/1.2));
            return learning*transition*(.055+prime)*spurt*(p.Pace9>0?p.Pace9:1)*(1-.035*Math.Min(10,p.RecoveryLoss));
        }
        internal static double Readiness(Player p)
        {
            return (p.RehabDays > 0 ? .55 : 1) * Clamp(1 - .012 * Math.Max(0,p.Fatigue-52),.40,1);
        }
        static readonly int[] Edges = {25,43,60,80};
        internal static double Form(double rhythm)
        {
            // Keep the five original plateau values, soften only the tier transitions.
            var factors = Career.FormFactors;
            for (int i=0; i<Edges.Length; i++)
            {
                double x = (rhythm - Edges[i] + 4) / 8;
                if (x <= 0) return factors[i];
                if (x < 1) return factors[i] + (factors[i+1]-factors[i])*x*x*(3-2*x);
            }
            return factors[4];
        }

        internal static void GameLoad(Player p, int year, int day, double minutes, League33 league, double effort=1)
        {
            if (minutes <= 0) return;
            var log = p.Log33(year);
            bool goalie = p.Position=="Вратарь";
            double dose = minutes / NormalMinutes(p.Position);
            double stress = Math.Min(2.5, dose * (.86 + .14 * dose));
            double scale = league == League33.Vhl || league == League33.Mhl ? .89 : 1;
            log.Consecutive = log.LastGame >= 0 && day == log.LastGame + 1;
            log.LastGame = day;
            log.Acute = Math.Min(6, log.Acute + stress);
            log.Appearances++;
            int seconds = (int)Math.Round(minutes*60);
            if (league == League33.Mhl) log.SecondsM += seconds;
            if (league == League33.Vhl) log.SecondsV += seconds;
            if (league == League33.Khl) log.SecondsK += seconds;
            if (league == League33.Nhl) log.SecondsN84 += seconds;
            double endurance = p.Profile31 == null ? 72 : p.Profile31.Mark(goalie ? "g_endurance" : "endurance");
            double fatigue = stress * (goalie ? 27 : p.Position=="Защитник" ? 23 : 19)
                * scale * effort * p.Body.Load * Clamp(1+(72-endurance)*.004,.90,1.14);
            p.Fatigue = Math.Min(100, p.Fatigue + fatigue);
            p.Rhythm = Math.Min(100, p.Rhythm + (100-p.Rhythm)*.155*Exposure(p.Position,minutes));
        }

        internal static int MatchRisk(Player p, int day, double monitor=0)
        {
            var log = p.Progress33;
            if (log == null || log.LastGame != day) return p.InjuryRisk;
            double extra = (log.Consecutive ? 7 : 0) + Math.Max(0,log.Acute-1.6)*4
                + Math.Max(0,p.Fatigue-60)*.28 + (p.RehabDays > 0 ? Math.Max(2,6-2*monitor) : 0);
            return Math.Min(100, p.InjuryRisk + (int)Math.Round(Math.Min(22,extra)));
        }
        internal static double PracticeRisk(Player p, int load)
        {
            double baseline = load==3 ? .0011 : load==2 ? .00046 : load==1 ? .00013 : 0;
            return baseline * (.5+p.InjuryRisk/100.0) * (1+p.Fatigue/100)
                * (1 + Math.Min(.18, Math.Max(0,(p.Progress33?.Acute ?? 0)-1.5)*.09));
        }

        // One recovery per calendar day. Old saves have no retrospective load debt.
        internal static void Recover(Player p, int year, int day, int load, int medicine, int camp, bool played, double recoveryRoom=0, double gym=0)
        {
            var log = p.Log33(year);
            if (log.LastRest >= day) return;
            log.LastRest = day;
            p.PrepareDevelopment();
            if (p.ReturnDay > day || played) load = 0;
            if (p.RehabDays > 0) load = Math.Min(1,load);
            bool goalie = p.Position=="Вратарь";
            double recovery = p.Profile31?.Recovery344 ?? p.NaturalFitness;
            double factor = Clamp(1 + .004*(recovery-72) + .002*(p.Profile31==null ? p.NaturalFitness-72 : p.Profile31.Mark(goalie ? "g_endurance" : "endurance")-72)
                + .025*medicine + .032*recoveryRoom - .016*Math.Max(0,p.AgeIn(year)-30) - .023*p.RecoveryLoss
                - .015*Math.Min(10,Math.Abs(p.ClockGap)) - .02*Math.Max(0,log.Acute-2), .58, 1.22);
            double clearance = (played ? 7 : load==0 ? 18 : load==1 ? 14 : load==2 ? 11 : 6) + camp*.8;
            double work = load==3 ? 12 : load==2 ? 7 : load==1 ? 2 : 0;
            log.Acute = Math.Min(6, log.Acute*Math.Exp(-factor/3) + work/24);
            p.Fatigue = Clamp(Math.Max(0,p.Fatigue-clearance*factor)+work,0,100);
            if (!played)
            {
                double target = p.ReturnDay>day ? 24 : load==3 ? 64 : load==2 ? 53 : load==1 ? 43 : 32;
                // The same healthy player should not retain more rhythm by skipping a light drill.
                double response = load==3 ? .075 : p.ReturnDay>day ? .038 : .05;
                if(load>0 && target>p.Rhythm) response*=1+.09*gym;
                p.Rhythm = Clamp(p.Rhythm + (target-p.Rhythm)*response,0,100);
            }
        }

        // Match opportunities, not calendar days, drive healthy inactivity.
        internal static void Opportunity(Player p, int year, int day, double minutes)
        {
            if (p.ReturnDay>day || p.RehabDays>0 || p.Retired || p.WaiverUntil>0) return;
            var log = p.Log33(year);
            if (log.LastChance >= day) return;
            log.LastChance = day;
            bool goalie = p.Position=="Вратарь";
            double share = Math.Min(1, minutes/NormalMinutes(p.Position));
            log.Rust = Math.Max(0,log.Rust + 1 - (goalie ? 7 : 3.5)*share);
            if (minutes<=0) log.Misses++;
            if (log.Rust <= (goalie ? 12 : 6)) return;
            p.Rhythm = Math.Max(0, p.Rhythm - (goalie ? 1.0 : 1.7)*(1-share));
            double interval = goalie ? 10 : 7;
            if (log.Rust < (goalie ? 12 : 6)+interval) return;
            log.Rust -= interval;
            int channel = (goalie ? new[]{0,1,3} : new[]{0,3,1})[log.RustLosses%3];
            if (p.Attributes[channel] <= 1) return;
            p.Attributes[channel]--;
            p.Adjust31(channel,-1);
            Skills341.Refresh(p);
            log.RustLosses++;
            Mark(log, day, 3, channel);
        }
        internal static void Mark(DevelopmentLog33 log,int day,int cause,int channel)
        {
            log.LastDay=day; log.LastCause=cause; log.LastChannel=channel;
        }
    }
}
