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
            Players.Concat(Farm.Where(p=>p.AffiliateId>0 && !p.Retired)):starting88==null?(IEnumerable<Player>)Players:Players.Concat(starting88);
        internal IEnumerable<Player> Eligible73(int t)
            => EligibleOn18(t,LowerRoster7(Registry7.VId(t)),Day);

        IEnumerable<Player> EligibleOn18(int t,IEnumerable<Player> roster,int day)
        {
            bool readyToday(Player p)=>AvailableOn18(p,day);
            int age25=0,age29=0,imports=0,importKeepers=0,own=0,count=0;
            int keeperLimit=KeeperLimit64(t);
            var pool=roster.Where(x=>!x.Retired && x.WaiverUntil==0 &&
                (!x.JuniorRights || x.Team==t && x.Relief))
                .OrderBy(x=>x.ReturnDay>day).ThenBy(x=>x.LastFarmGame==day || x.AffiliateId>0 && x.AssignedDay>=day)
                .ThenByDescending(x=>Estimate9(t,x)).ThenBy(x=>x.Id,StringComparer.Ordinal);
            // Protect both goalies and the minimum lines before spending age and
            // import slots on extra forwards. Keep the existing ranking within a role.
            var ranked=pool.GroupBy(ForeignQuota.Key).Select(g=>g.FirstOrDefault(p=>p.Id==g.Key && readyToday(p)) ??
                g.FirstOrDefault(readyToday) ?? g.First()).ToArray();
            var ready=ranked.Where(readyToday).ToArray();
            var first=FarmRoles.SelectMany(pos=>ready.Where(p=>p.Position==pos).Take(MinimumSide15(pos))).ToArray();
            // If the best 17 compete for a limited slot, prefer a legal complete
            // group to an extra veteran on an already covered position.
            if(first.Count(p=>p.AgeIn(SeasonYear)>=29)>7 || first.Count(p=>CountsAt64(t,p))>ForeignQuota.Limit ||
                first.Count(p=>Keeper42(p) && CountsAt64(t,p))>keeperLimit)
                first=FarmRoles.SelectMany(pos=>ready.Where(p=>p.Position==pos)
                    .OrderBy(p=>CountsAt64(t,p)).ThenBy(p=>p.AgeIn(SeasonYear)>=29)
                    .Take(MinimumSide15(pos))).ToArray();
            foreach(var p in first.Concat(ranked.Except(first)))
            {
                int age=p.AgeIn(SeasonYear);bool foreign=CountsAt64(t,p);
                if(count>=42 || (p.Team==t || p.AffiliateId<=0) && own>=32 || (foreign && (Keeper42(p) && importKeepers>=keeperLimit || imports>=ForeignQuota.Limit)) ||
                    (age>=25 && age25>=17) || (age>=29 && age29>=7))continue;
                if(foreign && Keeper42(p))importKeepers++;
                count++;if(p.Team==t || p.AffiliateId<=0)own++;if(foreign)imports++;if(age>=25)age25++;if(age>=29)age29++;
                yield return p;
            }
        }
        internal string Registration73(int t,Player add,Player drop=null,bool loan=false)
        {
            if(!World73 || !Lower7(t) || add==null)return null;
            if(loan && !Lower7(add.Team) && CountsAt64(add.Team,add))
                return "КХЛ · российский клуб не может включить легионера в лист «Командированные».";
            return RosterLimits24(t,LowerRoster7(Registry7.VId(t)).Where(p=>p!=drop && p!=add && (!p.JuniorRights || p.Relief)).ToArray(),new[]{add},loan);
        }
        internal string RosterLimits24(int t,Player[] existing,Player[] incoming,bool loan=false)
        {
            if(existing.Length+incoming.Length>42 || existing.Count(p=>p.Team==t)+(loan?0:incoming.Length)>32)
                return "ВХЛ · заняты места в заявке (32 своих, 42 с командированными).";
            int foreign=incoming.Count(p=>CountsAt64(t,p));
            if(foreign>0)
            {
                int keepers=incoming.Count(p=>Keeper42(p) && CountsAt64(t,p));
                if(keepers>0 && existing.Count(p=>Keeper42(p) && CountsAt64(t,p))+keepers>KeeperLimit64(t))
                    return KeeperLimit64(t)==0?"ВХЛ · вратарь-легионер недоступен.":"ВХЛ · допускается один вратарь-легионер.";
                if(existing.Count(p=>CountsAt64(t,p))+foreign>ForeignQuota.Limit)
                    return "ВХЛ · до пяти легионеров в клубе с учётом командированных.";
            }
            foreach(int age in new[]{25,29})
            {
                int count=incoming.Count(p=>p.AgeIn(SeasonYear)>=age);
                if(count>0 && existing.Count(p=>p.AgeIn(SeasonYear)>=age)+count>(age==25?17:7))
                    return "ВХЛ · исчерпан лимит для возраста "+age+"+.";
            }
            return null;
        }
        readonly List<VhlGame> pending73=new List<VhlGame>();
        async Task LowerEvening73(OfficialViewer viewer)
        {
            pending73.Clear();
            FarmEvening();
            foreach(var item in pending73)await PlayLower24(item,viewer);
            pending73.Clear();
        }
        async Task PlayLower24(VhlGame card,OfficialViewer viewer)
        {
            int home=Registry7.VSlot(card.Home),away=Registry7.VSlot(card.Away);
            if(LowerStart15(card))
            {
                Func<string,PeriodGame> lineup=id=>{
                    var gks=new[]{home,away}.Select(t=>{
                        if(!Managed(t))return null;
                        string pick=t==Club?id:Desk(t).Goalie;
                        return LowerPool15(t).FirstOrDefault(p=>p.Id==pick && Keeper42(p));
                    }).ToArray();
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
                CaptureLower64(game);
                card.Full24=true;card.Box=Box21.Create(LowerNames21,Projection.Squad24(game));
                if(Room!=null)FinishManagerGame(game);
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
                }
            }
            if(home==Club || away==Club)NextStartingGoalie=null;
            VhlGames.Add(card);
            FinishLower7(card);
        }
    }
}
