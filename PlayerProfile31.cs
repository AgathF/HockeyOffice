using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    internal sealed class Skill31
    {
        internal readonly string Key, Name, Group;
        internal readonly int Index, Channel;
        readonly string[] inputs;
        internal Skill31(int index, string key, string name, string group, int channel, string legacy)
        {
            Index=index; Key=key; Name=name; Group=group; Channel=channel; inputs=legacy.Split(' ');
        }

        internal int Project(Player p, out bool prior)
        {
            prior=false;
            int sum=0;
            foreach(string input in inputs)
            {
                int n;
                switch(input)
                {
                    case "discipline": n=p.Discipline; break;
                    case "teamwork": n=p.Teamwork; break;
                    case "hockey_sense": n=p.HockeySense; break;
                    case "natural_fitness": n=p.NaturalFitness; break;
                    case "contact": n=p.Contact; break;
                    case "faceoff": n=p.FaceoffRating; break;
                    default: n=p.Attributes[input[1]-'0']; break;
                }
                if(n<=0) { n=input=="faceoff" ? 75 : Math.Max(1,p.Overall); prior=true; }
                sum+=n;
            }
            return Math.Max(1,Math.Min(99,(sum+inputs.Length/2)/inputs.Length));
        }
    }

    internal sealed class Role31
    {
        internal readonly string Key, Name;
        internal readonly bool Goalie;
        internal readonly int Total344;
        readonly string positions;
        readonly KeyValuePair<int,int>[] weights;
        internal IEnumerable<KeyValuePair<int,int>> FactorsV2 => weights.OrderByDescending(x=>x.Value);
        internal Role31(string key,string name,string spec,string positions,int denominator)
        {
            Key=key; Name=name; this.positions=positions; Goalie=positions=="G";
            var set=Skills31.For(Goalie);
            weights=spec.Split(' ').Select(term=>{
                var kv=term.Split('=');
                return new KeyValuePair<int,int>(set.Single(d=>d.Key==kv[0]).Index,int.Parse(kv[1]));
            }).ToArray();
            Total344=weights.Sum(k=>k.Value);
            if(Total344<=0 || Total344!=denominator || weights.Select(k=>k.Key).Distinct().Count()!=weights.Length ||
                weights.Any(k=>k.Value<=0)) throw new InvalidDataException("Ошибка весов роли "+key);
        }
        internal bool Applies344(string position)
        {
            switch(position)
            {
                case "Нападающий": case "F": return positions.Contains("F");
                case "Защитник": case "D": return positions.Contains("D");
                case "Вратарь": case "G": return Goalie;
                default: return false;
            }
        }
        internal string Percent344(int numerator) => (100.0*numerator/Total344).ToString("0.#")+"%";
        // Raw numerator only. For a paid step compare the two rounded scores.
        internal int Cost343(int index) => weights.FirstOrDefault(x=>x.Key==index).Value;
        int Sum(byte[] points)
        {
            if(points==null || points.Length!=Skills31.For(Goalie).Length)
                throw new InvalidDataException("Несовместимый профиль для роли "+Key);
            int sum=0;
            foreach(var pair in weights) sum+=points[pair.Key]*pair.Value;
            return sum;
        }
        // Positive half-up at hundredths for the game, at 4 decimals for Profiles6.tactic6.
        internal int Score(byte[] points) => (200*Sum(points)+Total344)/(2*Total344);
        internal int Rank344(byte[] points) => (20000*Sum(points)+Total344)/(2*Total344);
    }

    internal static partial class Skills31
    {
        internal const string Hold="mhl1073868196";
        internal static readonly string[] Slots={"LW","C","RW","LD","RD","G"};
        internal static Skill31[] For(bool goalie) { return goalie ? Goalies : Skaters; }
        static readonly string[] field={"speed","long_shot","passing","dribbling","positioning","strength"};
        static readonly string[] net={"g_lateral","g_reaction","g_stick","g_rebound_control","g_positioning","g_breakaway"};
        internal static string Main(bool goalie,int channel)
        {
            return channel<0 ? null : (goalie ? net : field)[channel];
        }
        internal static bool Hand(string s) { return string.IsNullOrEmpty(s) || s=="L" || s=="R"; }
        internal static bool ValidMap(string s)
        {
            return s!=null && s.Length==6 && s.All(ch=>ch=='?' || (ch>='0' && ch<='3'));
        }
    }

    // One provenance record covers the compact vector. PriorMask marks the
    // individual missing inputs. No XML dictionary or repeated key per player.
    public sealed class PlayerProfileV1
    {
        [XmlAttribute] public int Schema, Day;
        [XmlAttribute] public string Model, Kind, Source, Confidence, Focus;
        [XmlAttribute] public byte[] Points, Original;
        [XmlAttribute] public long PriorMask;
        public SkillOrigin341 Origin341;
        [XmlAttribute] public int Aggression342=50, Decisiveness342=50, Communication342;
        // Private physiology lives only on the host. Day dates the source of the value.
        [XmlAttribute] public int Recovery344;
        [XmlAttribute] public string RecoveryGrade344;
        internal int Mark(string key) => key==(Goalie?"g_recovery":"recovery") ? Recovery344 : Points[Find(key).Index];
        // E is an explicit group estimate in v3. In legacy profiles a missing measurement
        // was a placeholder, and must still yield zero contrast in a replay.
        internal long Missing341 => Origin341==null && Model!="generated-3" ? PriorMask : 0;
        [XmlAttribute] public string Map, Shoots, Catches, PositionSource;
        internal bool Goalie { get { return Kind=="G"; } }
        internal Skill31[] Keys { get { return Skills31.For(Goalie); } }
        internal Skill31 Find(string key) { return Keys.Single(d=>d.Key==key); }
        internal string Method(string key) { return (PriorMask & (1L<<Find(key).Index))!=0 ? "prior" : "estimated"; }
        // Only a legacy slot without detailed skills, or an isolated historical comparison,
        // may construct this low-confidence profile. Production starts use the pack or simulation.
        internal static PlayerProfileV1 From(Player p,int day)
        {
            if(p.Attributes==null || p.Attributes.Length!=6 || p.TrainingFocus < -1 || p.TrainingFocus>5)
                throw new InvalidDataException("Неверные исходные навыки или цель тренировки у "+p.Id);
            var v=new PlayerProfileV1 { Schema=3,Day=day,Recovery344=Skills341.Round(Math.Max(1,p.NaturalFitness)),RecoveryGrade344="E",Kind=p.Position=="Вратарь"?"G":"S",
                Model="projection-1",Source="career-0.41",Confidence="low",Map="??????",
                Aggression342=Skills341.Round(p.Contact),
                Original=p.Attributes.Select(n=>(byte)Math.Min(100,Math.Max(0,n))).ToArray() };
            v.Points=new byte[v.Keys.Length];
            foreach(var d in v.Keys)
            {
                bool prior;
                v.Points[d.Index]=(byte)d.Project(p,out prior);
                if(prior) v.PriorMask|=1L<<d.Index;
            }
            v.Focus=Skills31.Main(v.Goalie,p.TrainingFocus);
            return v;
        }
        internal void Check(Player p,int day)
        {
            bool detailed=Origin341!=null;
            bool valid=detailed ? Confidence=="per-skill" && Model==OpeningSkills341.Schema &&
                    Source==(Origin341.Selection=="v6"?"PlayerSkills-v6":"PlayerSkills-v5.1/bridge") :
                Confidence=="low" && ((Model=="projection-1" && Source=="career-0.41") ||
                    (Model=="generated-3" && Source=="simulation"));
            if(Schema!=3 || !valid || Recovery344<1 || Recovery344>99 || RecoveryGrade344==null ||
                RecoveryGrade344.Length!=1 || !"ABCDE".Contains(RecoveryGrade344) || Aggression342<1 || Aggression342>99 || Decisiveness342<1 || Decisiveness342>99 ||
                Communication342<0 || Communication342>99 || Kind!=(p.Position=="Вратарь"?"G":"S") || Day<0 || Day>day ||
                Points==null || Points.Length!=Keys.Length ||
                Points.Any(n=>n<1 || n>99) || Original==null || Original.Length!=6 || PriorMask<0 ||
                (PriorMask>>Keys.Length)!=0 || !Skills31.ValidMap(Map) || !Skills31.Hand(Shoots) || !Skills31.Hand(Catches) ||
                !string.IsNullOrEmpty(Goalie ? Shoots : Catches) || (Goalie ? Map.Take(5).Any(ch=>ch>='1' && ch!='?') : Map[5]>='1' && Map[5]!='?') || (!string.IsNullOrEmpty(Focus) &&
                    !Keys.Any(k=>k.Key==Focus && k.Channel==p.TrainingFocus)) ||
                (String.IsNullOrEmpty(Focus) && p.TrainingFocus!=-1))
                throw new InvalidDataException("Неизвестная версия или неверные поля профиля "+p.Id+". Откройте резервную копию.");
            Origin341?.Check(p,this);
        }
    }

    public partial class Player
    {
        public PlayerProfileV1 Profile31;
        internal void Initialize31(int day)
        {
            if(Id==Skills31.Hold || Profile31!=null) return;
            Profile31=PlayerProfileV1.From(this,day);
            Skills341.Refresh(this);
        }
        internal void Focus31(string key)
        {
            if(Profile31==null) throw new InvalidOperationException("Профиль пока недоступен.");
            TrainingFocus=key==null ? -1 : Profile31.Find(key).Channel;
            Profile31.Focus=key;
        }
        internal void LegacyFocus31(int index)
        {
            TrainingFocus=index;
            if(Profile31!=null) Profile31.Focus=Skills31.Main(Profile31.Goalie,index);
        }
        // The old engine still consumes exactly one change in its original
        // channel. Only one named skill receives that change, never the group.
        internal void Adjust31(int channel,int delta,bool practice=false)
        {
            var v=Profile31;
            if(v==null || delta==0) return;
            var key=practice && TrainingFocus==channel && v.Focus!=null ? v.Focus : Skills31.Main(v.Goalie,channel);
            int i=v.Find(key).Index;
            if(delta>0 && Uses343)
            {
                for(int n=0;n<delta && Gain343(i);n++) { }
                return;
            }
            v.Points[i]=(byte)Math.Max(1,Math.Min(practice?Math.Min(99,Math.Max(v.Points[i],Ceiling+3)):99,v.Points[i]+delta));
        }
        internal void ApplySeason31(int[] next)
        {
            for(int i=0;i<6;i++) Adjust31(i,next[i]-Attributes[i]);
            if(Profile31!=null) Skills341.Refresh(this);
            else Attributes=next;
        }
    }

    public partial class Career
    {
        [XmlAttribute] public int ProfileSchema31;
        [XmlIgnore] internal string PreviousSlot31;
        internal IEnumerable<Player> Everyone31()
        {
            return Players.Concat(Farm).Concat(Independent41).Concat(Youth41);
        }
        internal void StartProfiles31()
        {
            if(ProfileSchema31!=0) throw new InvalidDataException("Профили уже существуют.");
            var reserve=new Random(3422026);
            foreach(var p in Everyone31())
            {
                if(HasSkills341 && Day==0 && p.Profile31==null && p.Id!=Skills31.Hold &&
                   p.Id.StartsWith("free-",StringComparison.Ordinal))
                    OpeningSkills341.TryApply(p,"NHL",p.Id);
                if(OpeningSkills341.Modern(SkillsVersion341) && p.Profile31==null && p.Id!=Skills31.Hold)
                {
                    GeneratedSkills342.Create(p,Day,reserve.Next(70,79),reserve);
                }
                p.Initialize31(Day);
            }
            CheckSkills341();
            ProfileSchema31=3;
            ReportProfiles31(true);
        }
        internal void ValidateProfiles31()
        {
            if(OpeningHash31!=null && OpeningHash31!=Dated31 && OpeningHash31!=Archive31 && !TrialV2)
                throw new InvalidDataException("Неизвестный срез позиций.");
            if(ProfileSchema31!=3) throw new InvalidDataException("Эта версия профилей не поддерживается. Нужна соответствующая сборка игры.");
            if(Special418!=null && !Valid418(Special418.Groups)) throw new InvalidDataException("Повреждены составы спецбригад.");
            ReportProfiles31(false);
            CheckSkills341();
            var ids=new HashSet<string>(StringComparer.Ordinal);
            foreach(var p in Everyone31())
            {
                if(p==null || string.IsNullOrEmpty(p.Id) || !ids.Add(p.Id) || (p.Id==Skills31.Hold)!=(p.Profile31==null))
                    throw new InvalidDataException("Повтор ID, отсутствует профиль или нарушен HOLD для "+p?.Id);
                if(p.Profile31!=null) p.Profile31.Check(p,Day);
                p.Progress33?.Check(Day);
                if(p.Intensity418< -1 || p.Intensity418>3) throw new InvalidDataException("Неверная интенсивность занятий.");
                string source=p.Profile31?.PositionSource;
                if(source!=null && source.StartsWith("G31-start-v2/",StringComparison.Ordinal) &&
                    (!TrialV2 || source!=(OpeningHash31==StrictV2?"G31-start-v2/strict":"G31-start-v2/archive")))
                    throw new InvalidDataException("Профиль не соответствует срезу позиций.");
            }
        }
    }
}
