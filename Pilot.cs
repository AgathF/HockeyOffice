using System;
using System.Linq;
using System.Collections.Generic;

namespace HockeyOffice
{
    // July club list. Numeric profiles and the distributed payroll are design estimates.
    public static class PilotRoster
    {
        const string F = "Нападающий", D = "Защитник", G = "Вратарь";
        static readonly int[][] Templates = {
            new[]{4,1,0,3,-5,-3}, new[]{0,5,0,2,-4,-2}, new[]{1,-1,5,4,-2,-3},
            new[]{0,-1,-1,0,4,4}, new[]{-1,-4,0,-2,6,4}, new[]{2,1,5,2,0,-3},
            new[]{1,4,-9,0,3,2}
        };
        static Player Row(string id,string name,string position,int level,int profile,int weight)
        {
            int[] skills=Templates[profile].Select(v=>level+v).ToArray();
            int rating=People.Rating(position,skills);
            return new Player{Id=id,Name=name,Position=position,Attributes=skills,Overall=rating,
                Ceiling=Math.Min(99,rating+5),Wage=weight,Leadership=50,Discipline=50,Teamwork=50,FightTendency=50,
                Source="Июльский список клуба. Оклад, навыки и потенциал — игровые оценки."};
        }
        static Player[] Additions(int team)
        {
            if(team==0)return new[]{
                Row("ivanov","Сергей Иванов",G,81,6,33),Row("pleshkov","Артемий Плешков",G,79,6,25),
                Row("maklyukov","Алексей Маклюков",D,78,4,40),Row("semin","Владислав Сёмин",D,77,4,37),
                Row("zaitsev","Никита И. Зайцев",D,81,4,75),Row("murphy","Тревор Мерфи",D,83,5,75),
                Row("pedan","Андрей Педан",D,78,4,55),Row("sapego","Сергей Сапего",D,78,5,50),
                Row("galenyuk","Данила Галенюк",D,75,4,18),
                Row("weiss","Линус Вайссбак",F,79,2,30),Row("glotov","Василий Глотов",F,80,0,25),
                Row("chebykin","Николай Чебыкин",F,77,3,40),Row("goldobin","Николай Голдобин",F,84,2,40),
                Row("grimaldi","Рокко Гримальди",F,83,1,92),Row("dish","Никита Дишковский",F,76,0,15),
                Row("zykov","Валентин Зыков",F,80,3,45),Row("korotky","Матвей Короткий",F,74,0,12),
                Row("nedop","Никита Недопёкин",F,73,0,10),Row("plotnikov","Сергей Плотников",F,80,3,60),
                Row("romanov","Владислав Ю. Романов",F,75,2,15),Row("wilson","Скотт Уилсон",F,79,1,60)
            };
            return new[]{
                Row("korolev","Тимофей Королёв",G,72,6,8),Row("skotnikov","Всеволод Скотников",G,78,6,18),
                Row("gusev","Максим Гусев",D,73,4,12),Row("burenov","Николай Буренов",D,76,4,16),
                Row("grudinin","Владимир Грудинин",D,80,5,20),Row("davydov","Тимофей Давыдов",D,77,4,16),
                Row("zhukov","Артем Жуков",D,74,4,12),Row("kaldis","Иоаннис Калдис",D,81,5,35),
                Row("artamonov","Никита Артамонов",F,80,0,15),Row("graf","Егор Граф",F,76,2,16),
                Row("tankov","Кирилл Танков",F,76,2,16),Row("yan","Денис Ян",F,80,1,25),
                Row("abrosimov","Руслан Абросимов",F,78,3,23),Row("veryaev","Данил Веряев",F,76,3,20),
                Row("dumbadze","Давид Думбадзе",F,77,3,20),Row("ivantsov","Илья Иванцов",F,77,2,20),
                Row("kazulaev","Даниил Казулаев",F,70,0,8),Row("kvochko","Илья Квочко",F,75,0,15),
                Row("okunev","Иван Окунев",F,71,0,8),Row("podshivalov","Иван Подшивалов",F,78,3,22),
                Row("pyanov","Эмиль Пьянов",F,72,1,10)
            };
        }
        public static void Expand(Career career)
        {
            if(career.PilotVersion>=1)return;
            for(int team=0;team<2;team++){
                var additions=Additions(team);
                int pool=career.OtherPayroll[team], total=additions.Sum(p=>p.Wage);
                int allocated=0,weight=0;
                foreach(var p in additions){
                    weight+=p.Wage;
                    int cumulative=(int)Math.Round((double)pool*weight/total);
                    p.Wage=cumulative-allocated;allocated=cumulative;
                    p.Team=team;p.ClubEntryDay=0;
                    career.Players.Add(p);
                }
                career.OtherPayroll[team]-=allocated;
            }
            career.PilotVersion=1;
        }
    }
    public partial class Career
    {
        public int PilotVersion;
        internal static int StyleLimit(Player p,int style)
        {
            // Deterministic small individual variation, independent from process and locale.
            int hash=style+1;
            foreach(char c in p.Id)hash=(hash*31+c)%997;
            return Math.Max(40,Math.Min(99,Hockey.Fit(p,style)+hash%13-6));
        }
        internal void PrepareStyles()
        {
            foreach(var p in Players.Where(x=>x.Familiarity==null || x.Familiarity.Length!=4)){
                p.Familiarity=new double[4];
                for(int i=0;i<4;i++)
                    p.Familiarity[i]=StyleLimit(p,i)*(p.Team<0?.58:i==ClubStyle(p.Team)?.85:.62);
            }
        }
        internal double StyleLearning(int t){
            return Measurements.Bound(1+.012*(HeadCommunication(t)-75)+.009*(Staff[t].Psychology-75)+.005*(HeadDialogue(t)-75),.55,1.52);
        }
        void TrainStyles()
        {
            var adaptability=Hockey.Teams.Select(StyleLearning).ToArray();
            foreach(var p in Players.Where(x=>x.Team>=0)){
                int current=ClubStyle(p.Team);
                for(int i=0;i<4;i++){
                    double limit=StyleLimit(p,i);
                    double change=i==current?(p.AppearanceDays.Contains(Day)?1.8:.65)*adaptability[p.Team]:-.28;
                    p.Familiarity[i]=Math.Min(limit,Math.Max(.35*limit,p.Familiarity[i]+change));
                }
            }
        }
        public string FamiliarityText(Player p,int style)
        {
            if(p.Team!=Club)return "нет наблюдений";
            return VisibleAttribute(p,(int)Math.Round(p.Familiarity[style]));
        }
    }
}
