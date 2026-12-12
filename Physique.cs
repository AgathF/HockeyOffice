using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    internal static class Measurements
    {
        internal static readonly Dictionary<string,string[]> Profiles =
            LeagueData.ReadRows("PlayerMeasurements.csv").ToDictionary(r=>r[0]);

        // Role references rounded from the 557 registered players, independent of the save.
        internal static int Height(Player p){return p.Position=="Нападающий"?183:186;}
        internal static int Weight(Player p){return p.Position=="Защитник"?89:85;}
        internal static double Bound(double value,double low,double high){return Math.Max(low,Math.Min(high,value));}
    }

    public partial class Player
    {
        [XmlAttribute] public int HeightCm, BaseWeightKg, LowLoadDays;
        // Only simulated changes from the published total, never an estimate of actual body composition.
        [XmlAttribute] public double MuscleChangeKg, FatChangeKg;
        internal double WeightKg {get{return BaseWeightKg+MuscleChangeKg+FatChangeKg;}}
        internal bool HasMeasurements {get{return AgentData.Rows.ContainsKey(Id??"")||(Id??"").StartsWith("vhl")||Measurements.Profiles.ContainsKey(ForeignQuota.Key(this)??"");}}
        internal void PreparePhysique()
        {
            if(HeightCm>0 && BaseWeightKg>0)return;
            string[] row;
            if(Measurements.Profiles.TryGetValue(ForeignQuota.Key(this)??"",out row)){
                HeightCm=int.Parse(row[2]);BaseWeightKg=int.Parse(row[3]);
            }else{
                // Independent stable draws keep the career RNG (and the draft order) intact.
                int heightOffset=(Health.Risk(Id+"height")+Health.Risk(Id+"frame")-100)/5;
                HeightCm=Measurements.Height(this)+heightOffset;
                BaseWeightKg=Measurements.Weight(this)+(int)Math.Round(.72*heightOffset)
                    +(Health.Risk(Id+"mass")-50)/5-((Id??"").StartsWith("rookie-")?4:0);
            }
        }
        internal BodyEffect Body {get{return new BodyEffect(this);}}
        internal void ConditionBody(bool played,bool injured,int load)
        {
            bool idle=injured||(!played&&(load==0||load==1&&Rhythm<43));
            LowLoadDays=idle?Math.Min(120,LowLoadDays+1):Math.Max(0,LowLoadDays-(played?5:3));
            double fitness=Measurements.Bound((NaturalFitness-70)/40.0,-.8,.7);
            double fat=FatChangeKg,muscle=MuscleChangeKg;
            if(idle){
                // Rest days between games and short absences are neutral.
                if(LowLoadDays<=9 || (!injured && Rhythm>=43))return;
                double risk=(1-.32*fitness)*(1+(Health.Risk(Id+"idle")-50)*.009);
                double excess=(injured?1:load==0?.86:.40)*risk;
                fat+=.037*excess*(1-fat/5);
                muscle-=.014*excess*Math.Max(0,1+muscle/2);
            }else{
                bool strength=Position!="Вратарь"&&TrainingFocus==5;
                double work=(played?1:load==3?1.18:load==2?1:.50)*(Fatigue>70?.55:1)*(RehabDays>0?.6:1);
                fat-=work*(TrainingFocus==0?.043:.032)*(1+.18*fitness);
                double target=strength?2.8:.65;
                if(muscle<0)muscle+=work*.025*(1+.2*fitness);
                else if(muscle<target)muscle+=work*(strength?.014:.004)*(1-muscle/target);
                else muscle-=.002*work*(muscle-target);
            }
            FatChangeKg=Math.Round(Measurements.Bound(fat,0,5),4);
            MuscleChangeKg=Math.Round(Measurements.Bound(muscle,-2,2.8),4);
        }
        internal string MeasurementsText(){
            PreparePhysique();
            return HeightCm+" см  ·  "+WeightKg.ToString("0.#")+" кг"+(HasMeasurements?"":" (модель)");
        }
        internal static string SignedBody(double kg){return Math.Abs(kg)<.05?"0":kg.ToString("+0.0;−0.0;0");}
        internal string BodyReport(){
            var b=Body;
            return "Физическая форма  ·  база "+BaseWeightKg+" кг  →  сейчас "+WeightKg.ToString("F1")+" кг"+
                "\r\nМодель карьеры  ·  мышцы "+SignedBody(MuscleChangeKg)+" кг  ·  жир "+SignedBody(FatChangeKg)+" кг"+
                "\r\nВ матче  ·  "+(Position=="Вратарь"?"перемещение ":"катание ")+SignedBody(b.Skating)+
                (Position=="Вратарь"?"  ·  игра вблизи ":"  ·  борьба ")+SignedBody(b.Strength)+
                (Position=="Вратарь"?"  ·  перекрытие ворот "+SignedBody(b.Coverage):"  ·  досягаемость "+SignedBody(b.Reach*100)+" см")+
                "  ·  усталость "+SignedBody(100*(b.Load-1))+"%"+
                "\r\n"+(LowLoadDays>9?"Долгий простой. После допуска возвращайте нагрузку постепенно.":
                "Регулярная нагрузка поддерживает форму. "+(Position=="Вратарь"?"Акцент на перемещении ускоряет возврат веса.":"Акцент на силовой борьбе помогает набрать мышцы."));
        }
    }

    // Temporary, bounded modifiers. Do not feed these back into attributes, pay or development.
    internal struct BodyEffect
    {
        internal readonly double Skating,Strength,Reach,Acceleration,Load,Coverage;
        internal BodyEffect(Player p){
            p.PreparePhysique();
            double cm=p.HeightCm-Measurements.Height(p);
            double kg=p.BaseWeightKg-Measurements.Weight(p);
            double muscle=p.MuscleChangeKg,fat=p.FatChangeKg;
            bool goalie=p.Position=="Вратарь";
            Strength=Measurements.Bound(.14*kg+.035*cm+.86*muscle,-4.5,5);
            Skating=Measurements.Bound(-.034*kg+.31*muscle-.83*fat,-6,2);
            Reach=goalie?0:Measurements.Bound(.004*cm,-.07,.07);
            Acceleration=Measurements.Bound(-.0022*kg+.009*muscle-.013*fat,-.13,.07);
            Load=1+Measurements.Bound(.0012*kg-.006*muscle+.023*fat,-.04,.17);
            Coverage=goalie?Measurements.Bound(.13*cm,-1.5,1.8):0;
        }
        internal double Weighted(int[] weights){
            return (Skating*weights[0]+Strength*weights[5]+Coverage*weights[4])/weights.Sum();
        }
    }
    public partial class MatchPlayer
    {
        // Zero is neutral for a match already in progress when a 0.39 save is loaded.
        [XmlAttribute] public double ReachBonus,AccelerationBonus;
    }
}
