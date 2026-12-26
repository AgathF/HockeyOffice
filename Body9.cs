using System;
using System.ComponentModel;
using System.Xml.Serialization;
using System.Web.Script.Serialization;

namespace HockeyOffice
{
    // One deterministic curve per player. Both the domestic pool and the
    // international draft use it. A transfer never resamples the parameters.
    internal struct Frame9
    {
        readonly double rise, finish, fill, reserve, burst;
        readonly int height, mass;
        static double Unit(ref uint state)
        {
            state=unchecked(state*1664525u+1013904223u);
            return (state+.5)/4294967296.0;
        }
        static double Normal(ref uint state) =>
            Math.Sqrt(-2*Math.Log(Unit(ref state)))*Math.Cos(2*Math.PI*Unit(ref state));
        static int Round(double n) => (int)Math.Round(n,MidpointRounding.AwayFromZero);
        static double Smooth(double x)
        {
            x=Measurements.Bound(x,0,1);
            return x*x*(3-2*x);
        }
        internal Frame9(Player p,bool overseas)
        {
            uint state=2166136261u;
            foreach(char c in "frame-g9/"+p.Id)state=unchecked((state^c)*16777619u);
            bool g=p.Position=="Вратарь", d=p.Position=="Защитник";
            int mature=p.Mature9>=17 && p.Mature9<=23 ? p.Mature9 : 20;
            double size=Measurements.Bound(Normal(ref state),-3.7,3.7);
            double build=Measurements.Bound(Normal(ref state),-3.3,3.3);
            double center=overseas ? (g?190:d?188:185) : (g?186:d?185.7:183);
            double kg=overseas ? (g?90:d?91:88) : (g?86:d?89:86);
            double r=g?(overseas?.55:.39):overseas?.70:.63;
            height=Round(center+(g?4.8:5.8)*size);
            mass=Round(Measurements.Bound(kg+(g?6.9:7.6)*(r*size+Math.Sqrt(1-r*r)*build),
                Math.Max(63,.75*(height-183)+67),Math.Min(125,1.05*(height-183)+109)));

            // Individual timing and amplitude. Height growth stops at 22.
            finish=Math.Min(22,mature-.9+1.6*(Unit(ref state)-.5));
            rise=.4+6.6*Math.Pow(Unit(ref state),2);
            fill=mature+4+2*Unit(ref state);
            reserve=(overseas ? 7.4 : g ? 9.5 : 10.3)+3.6*(Unit(ref state)-.5);
            burst=reserve*.64*Math.Pow(Unit(ref state),2);
        }
        double Left(double age) => rise*Smooth((finish-age)/2.4);
        internal int Height(double age) => Math.Max(160,Round(height-Left(age)));
        internal int Weight(double age)
        {
            double deficit=(reserve-burst)*Smooth((fill-age)/7)+burst*Smooth((finish+2.3-age)/2.5)+.53*Left(age);
            return Math.Max(59,Round(mass-deficit));
        }
    }

    public partial class Player
    {
        [ScriptIgnore,XmlAttribute,DefaultValue(0)] public int BodyYear9;
        // Observation date and date of measurement are different. Unknown day = 0.
        [ScriptIgnore,XmlAttribute,DefaultValue(0)] public int MeasuredCm9,MeasuredKg9,MeasuredAt9,BodySourceYear9;
        [ScriptIgnore,XmlAttribute,DefaultValue(false)] public bool OverseasFrame9;

        internal void Body9(int seasonYear,bool overseas=false,bool preserve=false)
        {
            if(seasonYear<=BodyYear9 || BirthYear<=0 || string.IsNullOrEmpty(Id))return;
            if(Id==Mammoth9.Id){BodyYear9=seasonYear;return;}
            double now=Age9(new DateTime(seasonYear,8,1));
            if(BodyYear9==0)
            {
                OverseasFrame9=overseas || !string.IsNullOrEmpty(NhlId82);
                bool pair=HeightCm>0 && BaseWeightKg>0;
                bool measured=pair && HasMeasurements;
                if(measured)
                {
                    MeasuredCm9=HeightCm;
                    MeasuredKg9=BaseWeightKg;
                    BodySourceYear9=seasonYear;
                }
                else if(!pair || !preserve && ModelBirth9)
                {
                    var first=new Frame9(this,OverseasFrame9);
                    HeightCm=first.Height(now);
                    BaseWeightKg=first.Weight(now);
                }
            }
            else
            {
                double then=Age9(new DateTime(BodyYear9,8,1));
                if(then<30)
                {
                    var curve=new Frame9(this,OverseasFrame9);
                    // Apply only growth since the last update, including skipped seasons.
                    // An observed body keeps its own baseline; do not reset daily conditioning.
                    HeightCm+=Math.Max(0,Math.Min(215-HeightCm,curve.Height(now)-curve.Height(then)));
                    BaseWeightKg+=Math.Max(0,Math.Min(130-BaseWeightKg,curve.Weight(now)-curve.Weight(then)));
                }
            }
            BodyYear9=seasonYear;
        }

        internal string BodyLabel9
        {
            get
            {
                if(MeasuredCm9==0 && !HasMeasurements)return "модель";
                string source=MeasuredAt9>0 ? "замер "+(MeasuredAt9%100).ToString("00")+"."+
                    (MeasuredAt9/100%100).ToString("00")+"."+MeasuredAt9/10000 : "анкета без даты замера";
                if(MeasuredCm9>0 && (MeasuredCm9!=HeightCm || MeasuredKg9!=BaseWeightKg) ||
                    Math.Abs(WeightKg-BaseWeightKg)>=.05)return "модель · исходно "+source;
                return source;
            }
        }
        internal string BodyHistory9()
        {
            if(MeasuredCm9==0)return BodyLabel9;
            return BodyLabel9+" · "+MeasuredCm9+" см, "+MeasuredKg9+" кг · запись сезона "+BodySourceYear9;
        }
    }
}
