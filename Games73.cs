using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace HockeyOffice
{
    public partial class Career
    {
        // The match runs on the same roster objects. An assigned player's
        // Team continues to point to his employer throughout the game.
        internal IEnumerable<Player> MatchPool73(int t)=>World73 && Lower7(t)?
            Players.Concat(Farm.Where(p=>p.AffiliateId>0 && !p.Retired)):Players;
        internal IEnumerable<Player> Eligible73(int t)
        {
            int age25=0,age29=0,imports=0,own=0,count=0;
            var pool=LowerRoster7(Registry7.VId(t)).Where(x=>!x.Retired && x.WaiverUntil==0 && !x.JuniorRights)
                .OrderBy(x=>x.ReturnDay>Day).ThenByDescending(x=>x.Overall).ThenBy(x=>x.Id,StringComparer.Ordinal);
            foreach(var p in pool)
            {
                int age=p.AgeIn(SeasonYear);bool foreign=IsForeign(p);
                if(count>=42 || p.Team==t && own>=32 || (foreign && (Keeper42(p) || imports>=5)) ||
                    (age>=25 && age25>=17) || (age>=29 && age29>=7))continue;
                count++;if(p.Team==t)own++;if(foreign)imports++;if(age>=25)age25++;if(age>=29)age29++;
                yield return p;
            }
        }
        internal string Registration73(int t,Player add,Player drop=null)
        {
            if(!World73 || !Lower7(t) || add==null)return null;
            var pool=LowerRoster7(Registry7.VId(t)).Where(p=>p!=drop && p!=add && !p.JuniorRights).ToArray();
            if(pool.Length>=42 || pool.Count(p=>p.Team==t)>=32)return "ВХЛ · заняты места в заявке (32 своих, 42 с командированными).";
            if(IsForeign(add) && (Keeper42(add)||pool.Count(IsForeign)>=5))return "ВХЛ · до пяти легионеров, вратарь-легионер недоступен.";
            foreach(int age in new[]{25,29})
                if(add.AgeIn(SeasonYear)>=age && pool.Count(p=>p.AgeIn(SeasonYear)>=age)>=(age==25?17:7))
                    return "ВХЛ · исчерпан лимит для возраста "+age+"+.";
            return null;
        }
        VhlGame pending73;
        async Task LowerEvening73(OfficialViewer viewer)
        {
            pending73=null;
            FarmEvening();
            var card=pending73;pending73=null;
            if(card==null)return;
            int home=Registry7.VSlot(card.Home),away=Registry7.VSlot(card.Away);
            bool[] ready=new[]{home,away}.Select(t=>{
                var pool=Eligible73(t).Where(p=>p.ReturnDay<=Day && p.LastFarmGame!=Day && p.AssignedDay<Day);
                return pool.Any(Keeper42) && pool.Count(p=>!Keeper42(p))>=2;
            }).ToArray();
            if(!ready.All(x=>x))
            {
                card.A=ready[0]?5:0;card.B=ready[1]?5:0;
                Log("ВХЛ · технический результат. Проверьте допуск и здоровых вратарей.");
            }
            else
            {
                Func<string,PeriodGame> lineup=id=>{
                    var gks=new Player[2];gks[home==Club?0:1]=Eligible73(Club).FirstOrDefault(p=>p.Id==id && Keeper42(p));
                    var m=CreateMatch(home,away,new[]{SystemFor(home),SystemFor(away)},gks,true,
                        BargainingSeed+Day*13007+card.Home*173+card.Away);
                    m.Stage=card.Stage+1;
                    return m;
                };
                var game=viewer==null?lineup(NextStartingGoalie):await viewer(lineup);
                Arrive(game);
                while(game.NextPeriod()){}
                card.A=game.Score[0];card.B=game.Score[1];card.Extra=game.Regulation[0]==game.Regulation[1];
                FinishPlayedMatch(game);
                foreach(var sk in game.Squad.Where(s=>s.Played || s.IceSeconds>0))
                {
                    int t=game.TeamAt(sk.Side);
                    var p=LowerRoster7(Registry7.VId(t)).First(x=>x.Id==sk.Id);
                    var v=VhlRecord41(p,Registry7.VId(t),card.Stage);
                    v.Games++;v.Minutes+=(int)Math.Round(sk.IceSeconds/60.0);v.Goals+=sk.Goals;v.Assists+=sk.Assists;
                    if(sk.Goalie)
                    {
                        v.Shots+=sk.Saves+sk.Against;v.Against+=sk.Against;
                        GoalieLog5.Record(ref v.Decisions5,game.Score[sk.Side]>game.Score[1-sk.Side],sk.Against);
                    }
                    else v.Shots+=sk.Shots;
                    p.LastFarmGame=Day;
                    if(p.Team!=t)LoadAndLearn33(p,sk.IceSeconds/60.0,League33.Vhl,69,sk.WorkFactor42);
                }
            }
            NextStartingGoalie=null;
            VhlGames.Add(card);
            FinishLower7(card);
        }
    }
}
