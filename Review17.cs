using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    internal sealed class Form17
    {
        internal int Day, Rival, Points;
        internal bool Lost, Technical;
    }

    public partial class Career
    {
        IEnumerable<Form17> Form17For(int t)
        {
            if(Lower7(t))
            {
                int id=Registry7.VId(t);
                foreach(var m in VhlGames.AsEnumerable().Reverse().Where(x=>x.Year==SeasonYear && x.Stage==0 &&
                    x.Day<=Day && (x.Home==id || x.Away==id)))
                    yield return new Form17{Day=m.Day,Rival=Registry7.VSlot(m.Home==id?m.Away:m.Home),
                        Points=m.Winner==id?2:m.Extra?1:0,Lost=m.Winner!=id,Technical=m.Forfeit24};
                yield break;
            }
            foreach(var m in Games.AsEnumerable().Reverse().TakeWhile(x=>x.Day>=August(SeasonYear))
                .Where(x=>x.Day<=Day && x.Stage==1 && x.MatchPoints!=null && (x.Home==t || x.Visitors==t)))
            {
                int side=m.Home==t?0:1;
                yield return new Form17{Day=m.Day,Rival=m.TeamAt(1-side),Points=m.MatchPoints[side],
                    Lost=m.Score[side]<=m.Score[1-side],Technical=m.Forfeit};
            }
        }

        // Match completion precedes both agents' decisions and the next roster cycle.
        void Evening17()
        {
            var played=new HashSet<int>();
            foreach(var m in MatchesOn(Day).Where(x=>x.Stage>0 && x.Period==3))
            {
                played.Add(m.Home);played.Add(m.Visitors);
                if(!m.Forfeit)
                    for(int side=0;side<2;side++)
                    {
                        int t=m.TeamAt(side);
                        var b=Offices62.Find(o=>o.Team==t)?.Board17;
                        if(b==null || b.Closed)continue;
                        foreach(var hire in b.Additions.Where(x=>x.Day<Day && x.Purpose=="усиление"))
                        {
                            var line=m.Squad?.FirstOrDefault(p=>p.Id==hire.Player && p.Side==side && p.Played);
                            if(line!=null){hire.Starts++;hire.Minutes+=line.IceSeconds/60;}
                            if(line!=null || Players.Any(p=>p.Team==t && p.Id==hire.Player && p.ReturnDay<=Day))hire.Available++;
                        }
                    }
            }
            if(World73)foreach(var m in VhlGames.AsEnumerable().Reverse().TakeWhile(x=>x.Day==Day))
            {
                played.Add(Registry7.VSlot(m.Home));played.Add(Registry7.VSlot(m.Away));
                if(m.Forfeit24)continue;
                PublicSkater[] sheet=null;
                foreach(int id in new[]{m.Home,m.Away})
                {
                    int t=Registry7.VSlot(id);
                    var b=Offices62.Find(o=>o.Team==t)?.Board17;
                    if(b==null || b.Closed)continue;
                    foreach(var h in b.Additions.Where(x=>x.Day<Day && x.Purpose=="усиление"))
                    {
                        // Both simple VHL games and full cards publish their ice in Sheet24.
                        if(sheet==null)sheet=Sheets24.Unpack(m.Sheet24);
                        int side=id==m.Home?0:1;
                        var line=sheet.FirstOrDefault(x=>x.Id==h.Player && x.Side==side && x.Ice>0);
                        if(line!=null){h.Starts++;h.Minutes+=line.Ice/60;}
                        if(line!=null || Players.Any(p=>p.Id==h.Player && p.Team==t && p.ReturnDay<=Day))h.Available++;
                    }
                }
            }
            if(played.Count==0)return;
            var table=Standings();
            TableRow[] north=null;
            var lower=World73?VhlTable(SeasonYear).Select(x=>new TableRow{Club=Registry7.VSlot(x.Id),
                Points=x.Points,Played=x.Games}).ToArray():Array.Empty<TableRow>();
            foreach(int t in Playing16)
            {
                var a=Office62(t);var b=a.Board17;
                if(b==null || b.Closed)continue;
                bool v=Lower7(t),nhl=Nhl82.Is(t);
                bool today=played.Contains(t);
                if(!today && (nhl || Day-August(SeasonYear)<140))continue;
                var rows=v?lower:nhl?(north??(north=NhlStandings82())):table;
                var row=rows.First(x=>x.Club==t);
                if(row.Played==0)continue;
                int rival=-1,wins=0;
                int reached=Result17(t,rows,row,out rival,out wins);
                if(reached>=0)
                {
                    FinishSeason17(SnapshotFor62(t,rows),reached,rival,wins);
                    continue;
                }
                if(!today || b.LastGame>=Day)continue;
                var recent=Form17For(t).TakeWhile(x=>x.Day>Accounts[t].LastBoardReview).Take(12).ToArray();
                if(recent.Length==0 || recent[0].Day!=Day)continue;
                bool check=b.DueGames>0 && row.Played>=b.DueGames;
                if(!check && (b.DueGames>0 || row.Played-b.LastDiscussion<4))continue;
                bool streak=recent.TakeWhile(x=>x.Lost).Count()>=5;
                bool slide=recent.Length>=10 && recent.Take(10).Sum(x=>x.Points)<=7;
                if(check || streak || slide)HeadReview62(SnapshotFor62(t,rows),true);
            }
        }

        // -1 = still alive, 0 = miss, 1 = berth, 2..5 = won series + 1.
        int Result17(int t,TableRow[] rows,TableRow row,out int rival,out int wins)
        {
            rival=-1;wins=0;
            bool v=Lower7(t),nhl=Nhl82.Is(t);
            if(v)
            {
                int id=Registry7.VId(t);
                var last=VhlGames.LastOrDefault(x=>x.Year==SeasonYear && x.Stage>0 && (x.Home==id || x.Away==id));
                if(last!=null)
                {
                    var games=VhlGames.Where(x=>x.Year==SeasonYear && x.Stage==last.Stage && (x.Home==id || x.Away==id)).ToArray();
                    int opponent=last.Home==id?last.Away:last.Home;
                    rival=Registry7.VSlot(opponent);wins=games.Count(x=>x.Winner==id);
                    return games.Count(x=>x.Winner==opponent)==4?last.Stage:last.Stage==4 && wins==4?5:-1;
                }
            }
            else
            {
                var all=nhl?NhlBracket82(SeasonYear):Series;
                if(all.Count>0)
                {
                    var last=all.LastOrDefault(x=>x.Home==t || x.Away==t);
                    if(last==null)return 0;
                    if(last.Champion()<0 || last.Champion()==t && last.Stage<5)return -1;
                    rival=last.Home==t?last.Away:last.Home;wins=last.Wins(t);
                    return last.Champion()==t?5:1+all.Count(x=>x.Champion()==t);
                }
            }
            if(nhl || row.Played<32)return -1;
            var dates=Fixtures7(t,SeasonYear);
            int left=dates.Count(g=>g.Day>Day && (g.Home==t || g.Away==t));
            int places=v?16:Calendar7.PerSide16(rows.Length);
            if(rows.Count(r=>(v || West7(r.Club)==West7(t)) && r.Points>row.Points+2*left)>=places)return 0;
            return v && left==0 && Array.IndexOf(rows,row)>=places?0:-1;
        }

        void FinishSeason17(Snapshot62 s,int reached,int rival,int wins)
        {
            int t=s.Team;var a=Office62(t);var b=a.Board17;
            if(b==null || b.Closed)return;
            b.Closed=true;b.LastGame=Day;b.DueGames=b.Required=0;a.Warnings=0;
            var additions=b.Additions.Where(x=>x.Purpose=="усиление").ToArray();
            long commitment=additions.Sum(x=>Math.Max(0,x.Cost)+Math.Max(0,x.Annual));
            int unused=additions.Count(x=>x.Available>=4 && x.Starts*2<x.Available);
            bool expensive=commitment>=Math.Max(12*Million41,AnnualWages(t)/19) ||
                additions.Count(x=>x.Sent!=null)>=2;
            bool strong=rival>=0 && (ProfileFor(rival).Target+2<=s.Target ||
                Players.Where(p=>p.Team==rival && !p.Relief && !p.Retired).Select(p=>MarketRating36(t,p))
                    .OrderByDescending(rating=>rating).Take(12).DefaultIfEmpty().Average()>=s.Strength+1);
            bool miss=reached<b.Cup || s.Rank>s.Target+3 && reached<Math.Max(2,b.Cup);
            bool explained=s.Injured>=3 || wins>=3 && strong;
            if(!b.Late && !Managed(t))
                b.Failures=miss && additions.Length>0?(b.PreviousBet==b.Bet?b.Failures+1:1):0;
            bool reset=miss && !b.Late && (!explained || b.Failures>=2) &&
                (expensive || b.Failures>=2 || s.Rank>s.Target+6 || b.Cup-reached>=2 && wins<2);
            var next=a.Course;
            if(reset)
            {
                next=b.Crisis?Direction62.Recovery:s.Young>=3 && a.Manager.Youth>=45?Direction62.Youth:
                    s.Age>=29 || s.Expiring>=6 || b.Failures>=2?Direction62.Rebuild:Direction62.Stable;
                b.CutRentals=true;
            }
            b.HoldUntil=August(SeasonYear+1)+(reset?60:28);
            b.ReviewDue=b.HoldUntil;
            b.Outcome=$"место {s.Rank} при цели {s.Target}, кубок {reached} из {b.Cup}, побед в серии {wins}, "+
                $"сильный соперник {(strong?"да":"нет")}, потери {s.Injured}, усилений {additions.Length}, нагрузка {commitment}, без практики {unused}";
            b.Decision=reset && (unused>0 || s.Injured==0 && s.Shallow==0 && wins<=1)?"поиск":"поддержка";
            if(b.Late)b.Outcome+=". Цель в кубке до загрузки неизвестна";
            Adopt17(s,next,"итог сезона",b.Outcome);
            if(!Managed(t) && b.Decision=="поиск")
                Replace17(s,Post23(t,0),Math.Min(8,3+unused*2+b.Failures),false);
            Recheck17(t);
        }

        void ChangeCoach17(int t)
        {
            var a=Office62(t);var b=a.Board17;
            a.Warnings=0;a.Urgent=!Managed(t);
            Changed62(t);
            if(b==null || Suspended16(t))return;
            b.Coach=HeadName(t);b.Style=ClubStyle(t);b.LastGame=Day;b.LastDiscussion=-100;
            b.DueGames=b.Required=b.WarningGames=b.WarningPoints=0;
            b.Decision="смена тренера";
            if(!b.Closed)b.ReviewDue=Day+21;
            var s=SnapshotFor62(t);
            Record17(t,"смена тренера",Hockey.Styles[b.Style]+" · "+Need62.Names[s.Needs.Main]);
            Recheck17(t);
        }
    }
}
