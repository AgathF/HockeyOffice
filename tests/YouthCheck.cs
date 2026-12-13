using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Xml.Serialization;
using HockeyOffice;

namespace HockeyOffice
{
    // Focused MHL run. Exercises the MHL calendar, roster turnover and VHL handoff
    // without advancing the other leagues or their finances.
    public partial class Career
    {
        private static void YouthExpect41(bool ok,string detail)
        {
            if(!ok) throw new Exception(detail);
        }
        internal void CheckAcademy41()
        {
            if(Youth41.Count==0) SeedAcademies41();
            Console.WriteLine("Initial MHL "+Youth41.Count+" VHL "+(Farm.Count+Independent41.Count));
            for(int year=2026;year<2036;year++)
            {
                if(year>2026)
                {
                    SeasonYear=year;
                    Day=August(year);
                    AcademyYear41();
                }
                var byTeam=Youth41.GroupBy(p=>p.AffiliateId).ToArray();
                YouthExpect41(byTeam.Length==34,"34 clubs");
                YouthExpect41(Youth41.All(p=>p.AgeIn(year)>=16 && p.AgeIn(year)<=20),"Age");
                YouthExpect41(Youth41.Select(p=>p.Id).Distinct().Count()==Youth41.Count,"Duplicate IDs");
                var ids=new HashSet<string>(Players.Concat(Farm).Concat(Independent41).Select(p=>p.Id));
                YouthExpect41(!Youth41.Any(p=>ids.Contains(p.Id)),"Duplicate KHL/VHL/MHL ID");
                int[] depth=new[]{"Вратарь","Защитник","Нападающий"}.Select(pos=>byTeam.Min(g=>g.Count(p=>p.Position==pos))).ToArray();
                var start=Youth41.ToDictionary(p=>p.Id,p=>p.Overall);
                for(;Day<August(year+1);Day++)
                {
                    YouthDay41();
                    YouthDay41();
                }
                var all=JuniorGames41.Where(g=>g.Year==year).ToArray();
                var regular=all.Where(g=>g.Stage==0).ToArray();
                YouthExpect41(regular.Length==918,"Regular-season length");
                foreach(int id in Enumerable.Range(1,34)) YouthExpect41(regular.Count(g=>g.Home==id)==27&&regular.Count(g=>g.Away==id)==27,"Home/away split");
                YouthExpect41(all.GroupBy(g=>g.Day).All(d=>d.SelectMany(g=>new[]{g.Home,g.Away}).Distinct().Count()==2*d.Count()),"Twice a day");
                int[] targets={0,6,8,4,2,1};
                for(int stage=1;stage<=5;stage++)
                    YouthExpect41(JuniorWinners41(all,stage).Count==targets[stage],year+" stage "+stage);
                var stats=JuniorStats41.Where(s=>s.Year==year).ToArray();
                int goals=all.Sum(g=>g.A+g.B-(g.Extra==2?1:0));
                YouthExpect41(stats.All(s=>s.Minutes>s.Games*10),"Ice time");
                YouthExpect41(stats.Sum(s=>s.Goals)==goals,"Skater goals");
                YouthExpect41(stats.Sum(s=>s.Against)==goals,"Goalie goals");
                int promoted=Farm.Concat(Independent41).Count(p=>p.JuniorClub41>0);
                Console.WriteLine(year+" players "+Youth41.Count+" min depth "+string.Join("/",depth)+" games "+all.Length+" goals "+goals+" development "+Youth41.Average(p=>p.Overall-start[p.Id]).ToString("F2")+" VHL graduates "+promoted+" champion "+JuniorWinners41(all,5).First());
            }
        }
        internal void CheckLegacy41()
        {
            if(Youth41.Count==0) SeedAcademies41();
            YouthStartDay41=150;
            for(Day=0;Day<365;Day++) YouthDay41();
            YouthExpect41(JuniorGames41.Count==374 && JuniorGames41.All(g=>g.Day>=150 && g.Stage==0),"Legacy date");
            var p=Youth41.First(x=>x.Team==Club && x.AgeIn(SeasonYear)>=18);
            string result=Graduate41(p);
            YouthExpect41(!Youth41.Contains(p) && Farm.Contains(p),"Promotion");
            YouthExpect41(!Youth41.Contains(p) && Farm.Count(x=>x.Id==p.Id)==1,"Multiple promotions");
            Console.WriteLine("Legacy, promotion OK");
        }
    }
}

public static class TestYouth
{
    public static void Main()
    {
        var c=Career.New(0,5126);
        c.CheckAcademy41();
        Career.New(0,5126).CheckLegacy41();
    }
}
