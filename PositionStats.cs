using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    internal static class PositionStats
    {
        internal static readonly ILookup<string,string[]> History=LeagueData.ReadRows("GoalieHistory.csv").ToLookup(r=>r[0]);
        internal static string[] Keeper(int shots,int saves,int against,int seconds){
            return new[]{shots.ToString(),saves.ToString(),against.ToString(),
                shots>0?(100.0*saves/shots).ToString("F2"):"—",seconds>0?(3600.0*against/seconds).ToString("F2"):"—",
                seconds>0?MatchPlayer.Clock(seconds):"—"};
        }
        internal static string KeeperLine(IEnumerable<MatchPlayer> players){
            var group=players.ToArray();
            int saves=group.Sum(x=>x.Saves),against=group.Sum(x=>x.Against);
            var cells=Keeper(saves+against,saves,against,group.All(x=>x.IceSeconds>0)?group.Sum(x=>x.IceSeconds):0);
            return saves+" сейв. из "+cells[0]+" · %ОБ "+cells[3]+" · КН "+cells[4];
        }
        internal static string Current(Career game,Player p){
            var g=game.SeasonMatches(game.SeasonYear).Where(m=>m.Stage==1 && m.Period==3 && !m.Forfeit)
                .SelectMany(m=>m.Squad).Where(x=>x.Played && x.Id==p.Id).ToArray();
            return "Регулярный чемпионат · "+g.Length+" игр · "+(p.Position=="Вратарь"?KeeperLine(g):
                g.Sum(x=>x.Goals)+" Г + "+g.Sum(x=>x.Assists)+" П = "+g.Sum(x=>x.Goals+x.Assists)+" О");
        }
    }
}