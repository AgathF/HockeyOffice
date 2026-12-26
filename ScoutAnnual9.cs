using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

namespace HockeyOffice
{
    public partial class Career
    {
        internal void CheckOffice9()
        {
            if(Departments9.Any(d=>d==null || d.Team<0 || d.Team>=Accounts.Length || d.Mode<0 || d.Mode>1 ||
                d.Level<0 || d.Level>3 || d.Plant<d.Level || d.Plant>3 || d.Year>SeasonYear || d.Year<2026 ||
                d.Area<0 || d.Area>=Areas9.Length || d.Investment<0 || d.Running<0 ||
                d.Targets==null || d.Targets.Count>Reach9(3) || d.Targets.Distinct().Count()!=d.Targets.Count ||
                (d.Scout!=null)!=(d.Targets.Count>0) || d.Scout!=null &&
                    (!ScoutDirectory36.ContainsKey(d.Scout) || d.Through<Day || d.Through>Day+20)) ||
                Departments9.GroupBy(x=>x.Team).Any(g=>g.Count()!=1))
                throw new InvalidDataException("Проверьте программы и поручения скаутского отдела.");
        }

        internal void StartOffice9()
        {
            foreach(int t in Offices7)
            {
                var d=OfficeIntel9(t);
                if(d.Year!=SeasonYear)
                {
                    d.Year=SeasonYear;
                    d.Level=d.Trips=d.Completed=0;
                    d.Running=d.Investment=0;
                    d.Seen.Clear();
                    d.Projected.Clear();
                }
                if(d.Projected.Count==0)
                {
                    // Freeze the forecast once before games. It is tested against minutes, never a hidden ceiling.
                    foreach(var pos in FarmRoles)
                        d.Projected.AddRange(Youth41.Where(p=>p.Team==t && p.Position==pos && p.Registered9)
                            .OrderByDescending(p=>Estimate9(t,p)).ThenBy(x=>x.Id,StringComparer.Ordinal)
                            .Take(pos=="Вратарь"?1:pos=="Защитник"?2:3).Select(x=>x.Id));
                }
            }
        }

        internal void EndOffice9()
        {
            var ice=JuniorStats41.Where(x=>x.Year==SeasonYear).ToLookup(x=>x.Team);
            var active=Players.Concat(Farm).Concat(Reserve82).Where(x=>x.JuniorClub41>0 && !x.Retired &&
                x.AgeIn(SeasonYear)<=24 && x.Team>=0).ToLookup(p=>p.JuniorClub41);
            foreach(var d in Departments9)
            {
                var schools=JuniorData41.Clubs.Where(x=>int.Parse(x.Value[2])==d.Team).Select(x=>x.Key).ToList();
                var intake=Schools9.Where(x=>x.LastClass==SeasonYear && schools.Contains(x.School)).ToList();
                var lines=schools.SelectMany(id=>ice[id]).ToList();
                var pros=schools.SelectMany(id=>active[id]).Where(x=>x.AppearanceDays.Any(day=>day>=August(SeasonYear)) ||
                    VhlStats.Any(v=>v.Id==x.Id && v.Year==SeasonYear && v.Games>0)).Select(x=>x.Id).Distinct().ToList();
                var mentors=Jobs9.Where(x=>schools.Contains(x.School) && x.Year==SeasonYear && x.Alumni>0).ToList();
                var regular=new HashSet<string>(lines.GroupBy(x=>x.Id).Where(g=>g.Sum(x=>x.Minutes)>=200).Select(g=>g.Key));
                d.Previous=d.Annual;
                d.Annual=SeasonName(SeasonYear)+" · охват обзоров "+d.Seen.Count+" · потрачено на программу "+
                    ClubMoney86.Cash(d.Team,d.Investment+d.Running)+" · кандидаты "+intake.Sum(x=>x.Candidates)+
                    ", приняты "+intake.Sum(x=>x.Selected)+" · МХЛ "+lines.Sum(x=>x.Minutes)+" мин, до 24 лет в старших лигах "+pros.Count+
                    ". Прогноз практики, от 200 мин МХЛ или выход в старшей лиге "+
                    d.Projected.Count(id=>regular.Contains(id) || pros.Contains(id))+"/"+d.Projected.Count+
                    (mentors.Count==0?".":". Наставники · "+string.Join(", ",mentors.Select(x=>x.Name+" ("+x.Alumni+")"))+".");
            }
        }
    }
}
