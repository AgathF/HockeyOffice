using System;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        // Only the explicit "advance to date" operation pauses before the slate.
        // The match viewer and the automatic "next event" stop stay club-specific.
        internal bool DueFixtures86()
        {
            if(Schedule(SeasonYear).Any(f=>f.Day==Day) ||
               Series.Any(s=>s.Champion()<0 && s.NextDay()==Day) ||
               HasNhl82 && NhlToday82().Length>0)return true;
            if(!World73 || LastVhlDay41>=Day)return false;
            int day=Day-August(SeasonYear);
            var field=FieldFor7();
            if(field?.Custom!=true && DateTime.IsLeapYear(SeasonYear+1))
            {
                if(day==212)return false;
                if(day>212)day--;
            }
            if(day>=233 && day<=302)return CupPairs73(day).Any();
            return field?.Custom==true?field.Lower.Any(g=>g.Day==day):VhlSource41.ByDay[day].Any();
        }

        // Keep the public winner, runner-up, table and medals in the same archive
        // as the other senior leagues. The game log retains VHL affiliate IDs,
        // while Club5 and Prize5 always use office slots, including relegated clubs.
        void CloseLower86(VhlGame last)
        {
            int year=last.Year;
            if(last.A==last.B || Closed5(year,History5.V)!=null)return;
            var final=VhlGames.Where(g=>g.Year==year && g.Stage==4 && g.A!=g.B).ToArray();
            if(final.Count(g=>g.Winner==last.Winner)!=4)return;
            int winner=Registry7.VSlot(last.Winner);
            var table=VhlTable(year);
            var season=new Season5{Year=year,Day=Day,League=History5.V,Champion=winner,
                Runner=Registry7.VSlot(last.Winner==last.Home?last.Away:last.Home),
                First=table.Any(x=>x.Games>0)?Registry7.VSlot(table[0].Id):-1,Score="4:"+(final.Length-4)};
            foreach(var row in table)
            {
                int team=Registry7.VSlot(row.Id);
                season.Clubs.Add(new Club5{Team=team,Name=History5.Club(team),Rank=season.Clubs.Count+1});
            }
            foreach(var row in VhlStats.Where(x=>x.Year==year && x.Team==last.Winner && x.Stage==1 && x.Games>0))
                season.Prizes.Add(new Prize5{Code="cup-player",Title="Кубок Петрова",Id=row.Id,Name=row.Name,
                    Team=winner,Stage=2,Games=row.Games,Seconds=row.Minutes*60,Result=row.Games+" игр в плей-офф"});
            ForManagers(()=>{
                var office=season.Clubs.Find(x=>x.Team==Club);
                if(office!=null)office.Owner=Badges.Key;
            });
            Seasons5.Add(season);
            string summary="Кубок Петрова · "+season.Headline;
            Log("ВХЛ · "+SeasonName(year)+" · "+summary);
            ForManagers(()=>Receive("ВХЛ","Итоги сезона · "+SeasonName(year),summary,Day));
        }
    }
}
