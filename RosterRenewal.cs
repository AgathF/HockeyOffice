using System;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        static readonly string[] AcademyFirst={"Артём","Михаил","Никита","Иван","Егор","Матвей","Семён","Фёдор","Даниил","Максим","Глеб","Александр"};
        static readonly string[] AcademyLast={"Зорин","Сафронов","Мельников","Белов","Дроздов","Чернов","Козин","Мартынов","Громов","Лукин","Шаров","Куликов","Рыбаков","Артемьев","Орехов","Соколов","Панов","Гаврилов","Кудрин","Баранов","Борисов","Светлов","Ильин","Демин"};
        void PromoteJunior(int club,string position,int sequence)
        {
            var rng=new Random(unchecked(BargainingSeed+SeasonYear*631+club*3911+sequence*27487));
            string id="academy-"+SeasonYear+"-"+club+"-"+sequence;
            int baseSkill=rng.Next(58,72);
            var skills=Enumerable.Range(0,6).Select(i=>baseSkill+rng.Next(-5,6)).ToArray();
            int rating=People.Rating(position,skills),salary=Math.Min(3,Math.Max(1,950-Payroll(club)));
            var p=new Player{Id=id,Name=AcademyFirst[rng.Next(AcademyFirst.Length)]+" "+AcademyLast[rng.Next(AcademyLast.Length)],
                Position=position,Team=club,Attributes=skills,BirthYear=SeasonYear-rng.Next(17,21),Overall=rating,
                Ceiling=Math.Min(96,rating+rng.Next(9,24)),Leadership=45,Discipline=55,Teamwork=54,FightTendency=40,
                Wage=salary,StartingMarketWage=salary,StartingMarketRating=rating,ClubEntryDay=Day,InjuryRisk=Health.Risk(id),
                Source="Воспитанник игровой академии "+Hockey.Clubs[club]+", выпуск "+SeasonYear+"."};
            Players.Add(p);AssignJersey(p,club);
            if(club==Club)Log(p.Source+" "+p.Name+" включён в состав.");
        }
        void RenewRosters()
        {
            int seq=0;
            foreach(var p in Players.Where(p=>!p.Retired).ToArray()){
                int age=p.AgeIn(SeasonYear);
                if(age<35)continue;
                double risk=.06*(age-35)-.007*(p.NaturalFitness-72)-.012*(p.Overall-76)+.025*p.RecoveryLoss;
                var rng=new Random(unchecked(BargainingSeed+SeasonYear*457+StringSeed(p.Id)));
                if(age<46 && rng.NextDouble()>=Math.Max(0,Math.Min(.92,risk)))continue;
                int club=p.Team;
                EndPlayerCommitments(p);p.Retired=true;p.Team=-1;p.Signed=false;p.Years=0;
                AgentOffers.RemoveAll(o=>o.PlayerId==p.Id);Talks.RemoveAll(o=>o.PlayerId==p.Id);
                Watchlist.Remove(p.Id);
                Log(p.Name+" завершил игровую карьеру.");
                if(club>=0)PromoteJunior(club,p.Position,seq++);
            }
            foreach(int team in Hockey.Teams)
            foreach(string pos in new[]{"Вратарь","Защитник","Нападающий"}){
                int minimum=pos=="Вратарь"?2:pos=="Защитник"?6:12;
                int missing=minimum-Players.Count(p=>p.Team==team&&p.Position==pos);
                for(int i=0;i<missing && Payroll(team)<950;i++)PromoteJunior(team,pos,seq++);
            }
            PrepareStyles();
        }
        static int StringSeed(string text)
        {
            int hash=17;
            unchecked{foreach(char c in text)hash=hash*31+c;}
            return hash;
        }
    }
}
