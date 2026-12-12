using System;
using System.Linq;
using System.Collections.Generic;

namespace HockeyOffice
{
    // Status follows the player ID through transfers, including saves made before 0.34.
    internal static class ForeignQuota
    {
        internal const int Limit=5;
        internal const string KeeperWarning="В основной команде уже есть вратарь-легионер. Допускается только один.";
        static readonly Dictionary<string,string[]> data=LeagueData.ReadRows("ForeignPlayers.csv").ToDictionary(r=>r[0]);
        internal static bool Applies(int team){return team>=0 && team!=8 && team!=9 && team!=21;}
        static string[] Record(Player p){
            string[] row;
            if(p!=null&&p.Id!=null&&AgentData.Rows.TryGetValue(p.Id,out row))return new[]{p.Id,p.Name,row[3],row[3]=="Россия"||row[3]=="Беларусь"?"0":"1","",""};
            return p!=null && p.Id!=null && data.TryGetValue(p.Id,out row)?row:null;
        }
        internal static bool Counts(Player p,int season){
            var row=Record(p);
            return row!=null && row[3]=="1" && (row[5]=="" || season<int.Parse(row[5]));
        }
        internal static string Country(Player p){var row=Record(p);return row==null?"":row[2];}
        internal static string Key(Player p){
            var row=Record(p);return row!=null && row[4]!=""?row[4]:p.Id;
        }
        internal static IEnumerable<Player> Unique(IEnumerable<Player> source){
            return source.GroupBy(Key).Select(g=>g.FirstOrDefault(p=>p.Id==g.Key)??g.First());
        }
    }

    internal sealed class MatchSelection
    {
        internal Player[] Forwards,Defenders,Keepers;
        internal IEnumerable<Player> Skaters {get{return Forwards.Concat(Defenders);}}
        internal IEnumerable<Player> All {get{return Skaters.Concat(Keepers);}}
    }

    public partial class Career
    {
        public bool IsForeign(Player p){return ForeignQuota.Counts(p,SeasonYear);}
        internal bool CanRegister(int club,Player p,Player leaving=null){
            return !ForeignQuota.Applies(club) || p.Position!="Вратарь" || !IsForeign(p) ||
                !Players.Any(x=>x!=leaving && x!=p && x.Team==club && !x.Retired && x.Position=="Вратарь" && IsForeign(x));
        }
        internal IEnumerable<Player> ClubForeign(){
            return Players.Where(p=>p.Team==Club && !p.Retired && IsForeign(p))
                .GroupBy(ForeignQuota.Key).Select(g=>g.OrderBy(p=>p.ReturnDay>Day).ThenBy(p=>p.Id!=g.Key).First());
        }
        internal MatchSelection ClubSelection(){
            return SelectSquad(Club,Style,NextStartingGoalie==null?null:Players.FirstOrDefault(p=>p.Id==NextStartingGoalie));
        }
        Player[] WithinLimit(Player[] ranked,int places,int limit){
            int used=0;
            return ranked.Where(p=>!IsForeign(p)||++used<=limit).Take(places).ToArray();
        }
        internal MatchSelection SelectSquad(int team,int style,Player starter){
            var pool=ForeignQuota.Unique(Players.Where(p=>p.Team==team && !p.Retired && p.ReturnDay<=Day)).ToArray();
            Func<string,Player[]> rank=pos=>ProjectUnit(team,pos,style,int.MaxValue,pool.Where(p=>p.Position==pos));
            bool limited=ForeignQuota.Applies(team);
            var order=rank("Вратарь").OrderByDescending(p=>p==starter).ToArray();
            var keepers=limited?WithinLimit(order,2,1):order.Take(2).ToArray();
            var forwards=rank("Нападающий");var defence=rank("Защитник");
            var result=new MatchSelection{Forwards=forwards.Take(12).ToArray(),Defenders=defence.Take(6).ToArray(),Keepers=keepers};
            if(!limited || result.All.Count(IsForeign)<=ForeignQuota.Limit)return result;

            // Prefer a complete bench, then the smallest departure from the coach's ranking.
            // A nominated starter always stays. A backup consumes a slot even if he never plays.
            int budget=ForeignQuota.Limit-keepers.Count(IsForeign);
            int bestSize=-1,bestCost=int.MaxValue;
            for(int n=0;n<=budget;n++){
                var f=WithinLimit(forwards,12,n);var d=WithinLimit(defence,6,budget-n);
                int size=f.Length+d.Length;
                int cost=f.Select((p,i)=>Array.IndexOf(forwards,p)-i).Sum()+d.Select((p,i)=>Array.IndexOf(defence,p)-i).Sum();
                if(size>bestSize || size==bestSize && cost<bestCost){
                    bestSize=size;bestCost=cost;result.Forwards=f;result.Defenders=d;
                }
            }
            // If four foreign skaters leave a vacancy, prefer an available local backup.
            if(keepers.Length==2 && IsForeign(keepers[1]) && bestSize<18){
                var local=order.Skip(1).FirstOrDefault(p=>!IsForeign(p));
                if(local!=null){
                    var f=WithinLimit(forwards,12,result.Forwards.Count(IsForeign)+1);
                    var d=WithinLimit(defence,6,result.Defenders.Count(IsForeign)+1);
                    if(f.Length>result.Forwards.Length || d.Length>result.Defenders.Length){
                        if(f.Length>result.Forwards.Length)result.Forwards=f;else result.Defenders=d;
                        result.Keepers[1]=local;
                    }
                }
            }
            return result;
        }
    }
}
