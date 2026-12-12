using System;
using System.Linq;
using System.Collections.Generic;

namespace HockeyOffice
{
    public partial class Player {
        public int Contact=45,Roughness=30;
    }

    // One row per athlete and regular season, never a sum of the club and total lines.
    internal static class PlayerModel
    {
        internal static readonly ILookup<string,string[]> Stats=LeagueData.ReadRows("PlayerRates.csv").ToLookup(r=>r[0]);
        internal static readonly ILookup<string,string[]> Notes=LeagueData.ReadRows("PlayerContext.csv").ToLookup(r=>r[0]);
        static double Num(string s){return s.Length==0?0:LeagueData.Number(s);}
        static double Limit(double n,double lo,double hi){return Math.Max(lo,Math.Min(hi,n));}
        static int Trait(double n){return (int)Math.Round(Limit(n,5,96));}
        static int Skill(double n){return (int)Math.Round(Limit(n,50,98));}
        static readonly Dictionary<string,int[]> Reserves=new Dictionary<string,int[]>{
            {"korolev",new[]{72,76,63,70,75,74}},{"gusev",new[]{75,70,76,72,80,78}},
            {"khl40252",new[]{74,75,63,70,72,74}},{"khl43020",new[]{75,70,74,72,74,72}},
            {"sim100321",new[]{75,77,66,70,73,75}},{"sim100364",new[]{77,80,65,74,78,79}},
            {"sim100386",new[]{80,74,72,77,64,62}}
        };
        internal static void Prospect(Player p){
            bool g=p.Position=="Вратарь";
            p.Contact=g?9:Trait(42+1.6*(p.Attributes[5]-70)+.25*(Health.Risk(p.Id+"contact")-50));
            p.Discipline=Trait(65+.56*(Health.Risk(p.Id+"discipline")-50));
            p.Roughness=g?8:Trait(12+.42*p.Contact+.38*(54-p.Discipline));
            p.FightTendency=g?5:Trait(.45*p.Roughness+.30*(Health.Risk(p.Id+"fight")-36));
            p.Leadership=Trait(44+.56*(Health.Risk(p.Id+"lead")-50));
            p.Teamwork=Trait(55+.5*(Health.Risk(p.Id+"team")-50));
        }
        internal static void Rate(Player p){
            if(p.Id.StartsWith("rookie-")){Prospect(p);return;}
            if(p.Id.StartsWith("free")){
                if(p.Id=="free1"){p.Contact=27;p.Roughness=17;p.Attributes=new[]{90,69,79,75,65,61};}
                if(p.Id=="free2"){p.Contact=87;p.Roughness=52;p.Attributes=new[]{68,63,74,67,91,93};}
                if(p.Id=="free3"){p.Contact=21;p.Roughness=13;p.Attributes=new[]{79,87,93,90,65,57};}
                Finish(p);return;
            }
            string key=ForeignQuota.Key(p);
            var rows=Stats[key].ToArray();var notes=Notes[key].ToArray();
            bool goalie=p.Position=="Вратарь",d=p.Position=="Защитник";
            int[] skills=p.Attributes;
            if(rows.Length==0){
                int[] fallback;
                if(Reserves.TryGetValue(key,out fallback))p.Attributes=(int[])fallback.Clone();
                p.Contact=goalie?9:d?50:34;p.Roughness=goalie?8:28;p.FightTendency=goalie?5:15;
                p.Leadership=45;p.Teamwork=55;p.Discipline=64;Finish(p);return;
            }
            Func<int,double> sum=i=>rows.Sum(r=>Num(r[i])*(r[1]=="2025"?.75:1));
            double gp=sum(2),mins=sum(7)/60,shots=sum(5),hits=sum(8),blocks=sum(9);
            double sample=mins/(mins+330);
            double avg=mins/gp;
            double usage=Limit((avg-(d?17:14))*gp/(gp+12),-8,8);
            Func<int,double,double> per60=(col,prior)=>(60*sum(col)+prior*360)/(mins+360);
            if(goalie){
                double sv=(sum(6)+450*.918)/(shots+450);
                double work=Limit((gp/rows.Length-21)/12,-1.3,1.7);
                double grade=77.5+610*(sv-.918)+2.4*work;
                double clean=(sum(23)+2)/(gp+25);
                double[] targets={grade-1,grade+2,skills[2],grade-1,grade+16*(clean-.07),grade+1};
                for(int i=0;i<6;i++)skills[i]=Skill(.25*skills[i]+.75*targets[i]);
            }else{
                double goal=per60(3,d?.21:.73),pass=per60(4,d?.68:1.04),volume=per60(5,d?5.0:7.3);
                double stop=per60(9,d?4.05:1.75),body=per60(8,d?3.5:3.1);
                double ev=per60(19,d?.16:.53),pm=Limit(per60(21,0),-1.25,1.25);
                double finish=(sum(3)+(d?3:7))/(shots+65);
                double scoring=goal-(d?.21:.73),creation=pass-(d?.68:1.04);
                double attack=Limit(6.6*scoring+5.3*creation+2.6*(ev-(d?.16:.53)),-9,15);
                double workload=usage*1.12;
                double quality=Limit(.82*workload+.43*attack+1.5*pm,-8,10);
                double[] targets={
                    77+.71*quality+.45*attack,
                    (d?72:76)+11.5*scoring+1.45*(volume-(d?5:7.3))+40*(finish-(d?.046:.108))+.62*quality,
                    76+12.8*creation+.84*quality,
                    77+attack+.78*quality,
                    (d?78:73)+1.08*workload+2.0*(stop-(d?4.05:1.75))+2.25*pm+.14*attack,
                    70+2.8*body+.32*workload
                };
                double[] blend={.41,.84,.83,.68,.69,.76};
                for(int i=0;i<6;i++){
                    double confidence=blend[i]*Math.Min(1,sample*1.35);
                    skills[i]=Skill(skills[i]+confidence*(Limit(targets[i],54,98)-skills[i]));
                }
                if(sum(10)>0)p.FaceoffRating=Skill(75+115*((sum(11)+40)/(sum(10)+80)-.5));
            }
            // Expand differences around a regular KHL skater (77). Keep weak areas and
            // cap the effect on low-minute call-ups. No individual star overrides.
            double index=People.RawRating(p.Position,skills)-77;
            double offset=Limit(index*(goalie?.79:d?.72:.51),-3.5,Math.Max(2,5.5-.67*Math.Max(0,index-8)))*Math.Min(1,goalie?shots/600:mins/600);
            for(int i=0;i<6;i++)skills[i]=Skill(skills[i]+offset*(goalie && i==2?.4:1));
            // PIM include misconduct and coincidental calls. Estimate incident frequency separately.
            double exposure=goalie?gp*50:mins;
            double minor=(60*sum(15)+520*(goalie?.08:.72))/(exposure+520);
            double big=(60*sum(16)+800*.023)/(exposure+800);
            double penalties=(sum(17)+sum(18))*60/(exposure+900);
            int fights=notes.Count(x=>x[1]=="fight"),danger=notes.Count(x=>x[1]=="contact");
            int conduct=notes.Count(x=>x[1]=="conduct");
            double frequency=(hits*60+280*(d?3.5:3.1))/(mins+280);
            p.Contact=goalie?9:Trait(15+7.7*frequency);
            p.Discipline=Trait(66-31*(minor-(goalie?.08:.72))-80*big-80*penalties-3*conduct);
            p.Roughness=goalie?8:Trait(17+10*minor+118*big+82*penalties+10*danger);
            p.FightTendency=goalie?5:Trait(6+.18*p.Contact+105*big+15*Math.Min(2,fights));
            p.Leadership=Trait(48+Math.Min(11,gp/7)+(goalie?0:usage)+
                (notes.Any(x=>x[1]=="captain")?31:notes.Any(x=>x[1]=="alternate")?19:0));
            p.Teamwork=Trait(54+Math.Min(12,gp/8)+(goalie?0:4*(per60(4,d?.68:1.04)-.8)+2*(per60(9,d?4:2)-(d?4:2)))+.18*(p.Discipline-60));
            Finish(p);
        }
        static void Finish(Player p){
            p.Overall=People.Rating(p.Position,p.Attributes);
            p.Ceiling=Math.Max(p.Overall,p.Ceiling);
        }
        internal static string Report(Player p){
            if(p.Id.StartsWith("free"))return "Вымышленный свободный агент · "+(p.Id=="free1"?"скоростной крайний, развивает атаку с хода":p.Id=="free2"?"силовой защитник, полезен на пятаке и в меньшинстве":"диспетчер большинства, избегает силовой борьбы")+".";
            if(p.Id.StartsWith("rookie-"))return "Игровой профиль новичка драфта.";
            string key=ForeignQuota.Key(p);var rows=Stats[key].ToArray();
            int games=rows.Sum(r=>(int)Num(r[2]));
            var lines=new List<string>();
            if(games>0){
                lines.Add("СЭ · "+string.Join(" + ",rows.Select(r=>r[1]+"/"+((int.Parse(r[1])+1)%100)+" ("+r[2]+" игр)"))+" · "+
                    (p.Position=="Вратарь"?"отражено "+rows.Sum(r=>Num(r[6]))+" из "+rows.Sum(r=>Num(r[5])):
                     "голы "+rows.Sum(r=>Num(r[3]))+" · передачи "+rows.Sum(r=>Num(r[4]))+" · силовые "+rows.Sum(r=>Num(r[8]))+" · блоки "+rows.Sum(r=>Num(r[9])))+
                     " · штраф "+rows.Sum(r=>Num(r[14]))+" мин ("+(rows.Sum(r=>Num(r[14]))/games).ToString("F2")+" за матч)");
                if(p.Position!="Вратарь")lines.Add("Малые штрафы "+rows.Sum(r=>Num(r[15]))+" · большие "+rows.Sum(r=>Num(r[16]))+" · оценка по времени на льду");
                if(games<15)lines.Add("Малая выборка. Оценка предварительная.");
                if(p.Position=="Вратарь")lines.Add("Качество бросков не учтено. Оценки техники по общей статистике приблизительны.");
                else if(games>=15){
                    double minutes=rows.Sum(r=>Num(r[7]))/60;
                    Func<int,double> rate=i=>60*rows.Sum(r=>Num(r[i]))/minutes;
                    var roles=new List<string>();
                    if(rate(3)>=.95 && rate(5)>=7)roles.Add("завершение атак");
                    if(rate(4)>=1.35)roles.Add("создание моментов");
                    if(rate(8)>=5.5)roles.Add("активная силовая игра");
                    if(rate(9)>=4.5)roles.Add("блокировка бросков");
                    if(rate(10)>=25 && rate(11)>.526*rate(10))roles.Add("вбрасывания");
                    if(roles.Count>0)lines.Add("По статистике выделяются "+string.Join(", ",roles)+".");
                    lines.Add("За 60 мин · броски "+rate(5).ToString("F1")+" · силовые "+rate(8).ToString("F1")+" · штраф "+rate(14).ToString("F2")+" мин");
                }
            }else lines.Add("Мало данных КХЛ. Предварительная оценка.");
            lines.AddRange(Notes[key].Select(r=>r[2]));
            lines.Add("Поведение — игровая модель. Силовые приёмы и нарушения оцениваются отдельно.");
            return string.Join("\r\n",lines);
        }
    }

    public partial class Career
    {
        public bool PlayerModel036;
        internal void ApplyPlayerModel(bool fresh=false){
            if(PlayerModel036)return;
            if(fresh){foreach(var p in Players)PlayerModel.Rate(p);}
            else{
                // Apply the difference between the two baselines once, preserving development and transfers.
                var basis=OpeningBase(0).Players.ToDictionary(p=>p.Id);
                foreach(var p in Players){
                    Player b;
                    if(!basis.TryGetValue(p.Id,out b)){if(p.Id.StartsWith("rookie-"))PlayerModel.Prospect(p);continue;}
                    var old=(int[])b.Attributes.Clone();int before=b.Overall;
                    PlayerModel.Rate(b);
                    for(int i=0;i<6;i++)p.Attributes[i]=Math.Max(1,Math.Min(99,p.Attributes[i]+b.Attributes[i]-old[i]));
                    if(p.HockeySense>0)p.HockeySense=Math.Max(1,Math.Min(99,p.HockeySense+b.Attributes[4]-old[4]));
                    p.Overall=People.Rating(p.Position,p.Attributes);p.Ceiling=Math.Max(p.Overall,p.Ceiling);
                    if(p.StartingMarketRating>0)p.StartingMarketRating=Math.Max(1,Math.Min(99,p.StartingMarketRating+b.Overall-before));
                    if(p.FaceoffRating==0)p.FaceoffRating=b.FaceoffRating;
                    p.Contact=b.Contact;p.Roughness=b.Roughness;p.FightTendency=b.FightTendency;
                    p.Discipline=b.Discipline;p.Teamwork=b.Teamwork;
                    p.Leadership=Math.Max(1,Math.Min(99,p.Leadership+b.Leadership-(p.Id.StartsWith("free")?b.Leadership:50)));
                }
            }
            PlayerModel036=true;
        }
    }
}
