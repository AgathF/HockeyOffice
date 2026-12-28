using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // One current posterior per observer plus one dated comparison, never a
    // history of random samples. These rows stay on the authoritative player.
    public sealed class Sight9
    {
        [XmlAttribute] public int T,D,N,Q,R,First,Low,High;
        [XmlAttribute,DefaultValue(0)] public int ForecastDay;
        [XmlAttribute] public byte B,F,W;
        [XmlAttribute] public byte[] V;
        [XmlAttribute] public string M;
    }

    public partial class Player
    {
        [XmlAttribute,ScriptIgnore] public byte[] Press9;
        [XmlAttribute,ScriptIgnore,DefaultValue(0)] public int PressDay9,ContactDay9;
        [XmlElement("Obs9"),ScriptIgnore] public List<Sight9> Sights9;
    }

    public partial class Career
    {
        [XmlAttribute,DefaultValue(0),ScriptIgnore] public int IntelVersion9;
        [XmlAttribute,DefaultValue(-1),ScriptIgnore] public int IntelDay9=-1;
        const int offset9=7;
        static readonly string[] markKeys9=Skills31.Skaters.Concat(Skills31.Goalies)
            .Select(d=>"intel/skill/"+d.Key).ToArray();

        static readonly Dictionary<string,Skill31> intelKeys9=Skills31.Skaters.Concat(Skills31.Goalies)
            .ToDictionary(x=>x.Key,StringComparer.Ordinal);

        static Sight9 KnownTo9(int t,Player p)
        {
            if(t<0 || p.Sights9==null)return null;
            for(int i=0;i<p.Sights9.Count;i++)if(p.Sights9[i].T==t)return p.Sights9[i];
            return null;
        }

        static int RoleCode9(Player p)
        {
            unchecked
            {
                int code=p.AffiliateId*101+1;
                if(p.Role!=null)foreach(char c in p.Role)code=code*31+c;
                return code;
            }
        }

        static int Activity9(Player p)=>p.Team<0?0:
            (p.Team+1)*1000000+((p.Progress33?.Year??0)%100)*4096+
                (p.Progress33?.Practices??0)+3*(p.Progress33?.Appearances??0);
        static byte LimitIntel9(double x)=>(byte)Math.Min(99,Math.Max(1,Math.Round(x)));
        int Neutral9(Player p)=>p.BirthYear>0 && SeasonYear-p.BirthYear<20?60:70;
        static double DevNoise9(Random r)=>(r.NextDouble()+r.NextDouble()+r.NextDouble()-1.5)*2;

        // Only this event handler measures latent skills. The private deterministic
        // stream never consumes a match draw. Persistent systematic error is shared
        // across visits so repeated reports cannot average it away.
        byte[] Capture9(Player p,int t,double scatter,Sight9 before,double gain)
        {
            bool g=Keeper42(p);
            var keys=Skills31.For(g);
            var marks=new byte[keys.Length];
            int seed=unchecked(BargainingSeed+Day*15859+t*51199);
            var random=new Random((int)(Development33.Sample(p.Id,seed,"intel/visit")*int.MaxValue));
            double blind=(Development33.Sample(p.Id,BargainingSeed,"intel/common")-.5)*3.1;
            double local=(Development33.Sample(p.Id,unchecked(BargainingSeed+51199*t),"intel/club")-.5)*2.1;
            double bias=blind+local+scatter*DevNoise9(random);
            var data=new byte[offset9+keys.Length];
            for(int i=0;i<keys.Length;i++)
            {
                int trueValue=p.Profile31?.Points[i]??(p.Attributes?.Length==6?p.Attributes[keys[i].Channel]:
                    p.Overall>0?p.Overall:Neutral9(p));
                double fixedError=(Development33.Sample(p.Id,BargainingSeed,markKeys9[i+(g?Skills31.Skaters.Length:0)])-.5)*4;
                double observed=trueValue+bias+fixedError+.94*scatter*DevNoise9(random);
                double old=before?.V[offset9+i]??0;
                marks[i]=data[i+offset9]=LimitIntel9(old+gain*(observed-old));
            }
            int[] bars=Skills341.Channels(g,marks);
            for(int i=0;i<6;i++)data[i+1]=(byte)bars[i];
            data[0]=(byte)Skills341.Round(Skills341.Role(g?"G":p.Position=="Защитник"?"D":"F").Score(marks)/100.0);
            return data;
        }

        internal void PublicIntel9(Player p)
        {
            if(p==null || p.Press9!=null || string.IsNullOrEmpty(p.Id))return;
            p.Press9=Capture9(p,-1,5.6,null,1);
            p.PressDay9=Day;
        }

        int AgePad9(Player p,Sight9 obs)
        {
            int age=Day-(obs?.D??p.PressDay9);
            int pad=Math.Min(10,Math.Max(0,age)/(p.BirthYear>SeasonYear-23?42:75));
            if(p.ReturnDay>Day || p.RehabDays>0)pad+=2;
            if(obs!=null && obs.R!=RoleCode9(p))pad+=2;
            return pad;
        }

        static int Radius9(Sight9 obs)=>obs==null?10:Math.Max(2,(int)Math.Round(
            1.65*Math.Sqrt(1.45+obs.Q*obs.Q/10000.0)));
        static void Bounds9(int center,int radius,out int lo,out int hi)
        {
            lo=Math.Max(1,center-radius);
            hi=Math.Min(99,center+radius);
            if(hi-lo<4){if(lo==1)hi=5;else lo=95;}
        }

        internal int Estimate9(int t,Player p)
        {
            var v=KnownTo9(t,p)?.V??p.Press9;
            return v==null?Neutral9(p):v[0];
        }
        internal int Attribute9(int t,Player p,int index)
        {
            if(index<0 || index>5)throw new ArgumentOutOfRangeException(nameof(index));
            var v=KnownTo9(t,p)?.V??p.Press9;
            return v==null?Neutral9(p):v[1+index];
        }
        internal void Band9(int t,Player p,out int lo,out int hi)
        {
            var obs=KnownTo9(t,p);
            var v=obs?.V??p.Press9;
            Bounds9(v==null?Neutral9(p):v[0],v==null?16:Radius9(obs)+AgePad9(p,obs),out lo,out hi);
        }
        internal void MarkBand9(int t,Player p,string key,out int lo,out int hi)
        {
            if(key==null || !intelKeys9.TryGetValue(key,out var d) || Keeper42(p)!=key.StartsWith("g_",StringComparison.Ordinal))
                {lo=1;hi=99;return;}
            var obs=KnownTo9(t,p);
            var v=obs?.V??p.Press9;
            Bounds9(v==null?Neutral9(p):v[d.Index+offset9],
                v==null?20:Radius9(obs)*3/2+AgePad9(p,obs),out lo,out hi);
        }
        internal string IntelMap9(int t,Player p)=>KnownTo9(t,p)?.M??"??????";
        internal byte[] IntelMarks9(int t,Player p)
        {
            var obs=KnownTo9(t,p);
            byte[] data=obs?.V??p.Press9;
            byte[] result=new byte[Skills31.For(Keeper42(p)).Length];
            int radius=data==null?20:Radius9(obs)*3/2+AgePad9(p,obs);
            for(int i=0;i<result.Length;i++)
            {
                Bounds9(data==null?Neutral9(p):data[offset9+i],radius,out int a,out int b);
                result[i]=(byte)((a+b)/2);
            }
            return result;
        }
        internal int IntelAge9(int t,Player p)
        {
            var obs=KnownTo9(t,p);
            return obs==null?-1:Math.Max(0,Day-obs.D);
        }

        internal bool PriorBand9(int t,Player p,out int day,out int low,out int high)
        {
            var obs=KnownTo9(t,p);
            day=obs?.First??-1;low=obs?.Low??0;high=obs?.High??0;
            return obs!=null && obs.First<obs.D;
        }

        internal void LearnClub9(int t,Player p,int strength)=>LearnClub9(t,p,strength,0);
        void LearnClub9(int t,Player p,int strength,int quality)
        {
            if(t<0 || p==null || p.Retired || string.IsNullOrEmpty(p.Id))return;
            var obs=KnownTo9(t,p);
            if(obs!=null && obs.D>=Day)return;
            PublicIntel9(p);
            int dept=Math.Max(0,Math.Min(3,Department9(t)));
            double baseError=strength>=3?2.05:strength==2?3.05:strength==1?4.1:3.55;
            double shortSample=strength>0 && PublicGames36(p)<8?1.13:1;
            double scatter=baseError*shortSample*(1-.112*dept)*Measurements.Bound(1-.009*quality,.8,1.22);
            if(p.ReturnDay>Day || p.RehabDays>0)scatter*=1.24;
            double gain=1;
            if(obs!=null)
            {
                double drift=Math.Min(7,(Day-obs.D)*(p.BirthYear>SeasonYear-23?.028:.014));
                if(obs.R!=RoleCode9(p))drift+=1.3;
                double prior=obs.Q*obs.Q/10000.0+drift*drift+.08;
                gain=Math.Max(.08,prior/(prior+scatter*scatter));
            }
            var next=Capture9(p,t,scatter,obs,gain);
            if(obs==null)
            {
                obs=new Sight9{T=t};
                if(p.Sights9==null)p.Sights9=new List<Sight9>();
                p.Sights9.Add(obs);
            }
            bool first=obs.N==0 || obs.D<August(SeasonYear);
            double diff=obs.N==0?0:Math.Abs(obs.V[0]-next[0]);
            double noise=Math.Sqrt(gain)*scatter;
            if(!first && diff>2)noise=Math.Max(noise,Math.Min(5,.6*diff));
            obs.Q=(int)Math.Round(100*noise);
            Changed62(t);
            obs.N=Math.Min(999,obs.N+1);
            obs.D=Day;
            obs.R=RoleCode9(p);
            obs.V=next;
            if(p.Profile31!=null)
            {
                obs.M=PublicPositions32.Recorded(this,p);
                obs.B=Visible31.Behavior(p.Profile31);
            }
            if(first)
            {
                obs.First=Day;
                Band9(t,p,out obs.Low,out obs.High);
            }
            if(strength>0 && t!=p.Team && Managed(t) && !AiScouts36.Any(x=>x.Club==t && x.Reports==Reports))
                AsManager(t,()=>Sample428(p));
        }

        IEnumerable<Player> IntelPool9()
        {
            var all=Everyone31().Concat(Reserve82).Concat(DeferredAgents84).Concat(Outside9);
            return Draft84==null?all:all.Concat(Draft84.Unsigned);
        }

        internal void KnowDay9()
        {
            if(IntelDay9>=Day && IntelVersion9==1)return;
            bool initial=IntelVersion9==0;
            foreach(var p in IntelPool9())
            {
                if(p.Retired || string.IsNullOrEmpty(p.Id))continue;
                PublicIntel9(p);
                // Public evidence can be renewed on a real appearance, never on a read.
                if(Day-p.PressDay9>=180 && p.Progress33?.LastGame==Day-1 && p.Progress33.Appearances>=8)
                {
                    p.Press9=Capture9(p,-1,5.6,null,1);
                    p.PressDay9=Day;
                    board62=null;
                    snapshots62.Clear();
                }
                int previous=p.ContactDay9;
                p.ContactDay9=Activity9(p);
                int t=p.Team;
                if(t<0)continue;
                var obs=KnownTo9(t,p);
                if(initial && obs==null){LearnClub9(t,p,0);continue;}
                if(p.Progress33==null || p.ReturnDay>Day ||
                   previous/1000000!=t+1 || previous==p.ContactDay9 ||
                   (obs!=null && Day-obs.D<14) ||
                   p.Progress33.Year!=SeasonYear || p.Progress33.Practices+p.Progress33.Appearances==0 ||
                   Math.Max(p.ClubEntryDay,p.AssignedDay)>=Day-1)continue;
                if(p.Progress33.LastGame!=Day-1 && p.Progress33.LastRest!=Day-1)continue;
                // A scheduled report has priority over routine team observation.
                var reports=t==Club?Reports:AiDeskFor36(t)?.Reports??Room?.Members.Find(m=>m.Club==t)?.Private?.Reports;
                if(reports!=null && reports.Any(r=>r.PlayerId==p.Id && r.ReadyDay==Day))continue;
                LearnClub9(t,p,0);
            }
            IntelDay9=Day;
            IntelVersion9=1;
        }
    }
}
