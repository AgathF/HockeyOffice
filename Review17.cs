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
                        var rows=m.Squad?.Where(x=>x.Side==side).ToArray()??Array.Empty<MatchPlayer>();
                        SheetV2(t,m.TeamAt(1-side),m.Stage,side,m.MatchPoints?[side]??(m.Score[side]>m.Score[1-side]?2:0),rows,null);
                    }
            }
            if(World73)foreach(var m in VhlGames.AsEnumerable().Reverse().TakeWhile(x=>x.Day==Day))
            {
                played.Add(Registry7.VSlot(m.Home));played.Add(Registry7.VSlot(m.Away));
                if(m.Forfeit24)continue;
                var sheet=Sheets24.Unpack(m.Sheet24);
                for(int side=0;side<2;side++)
                {
                    int id=side==0?m.Home:m.Away;
                    SheetV2(Registry7.VSlot(id),Registry7.VSlot(side==0?m.Away:m.Home),m.Stage+1,side,
                        m.Winner==id?2:m.Extra?1:0,null,sheet.Where(x=>x.Side==side).ToArray());
                }
            }
            slateV2.Clear();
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
            CloseInterimV2(s);
            b.Closed=true;b.LastGame=Day;b.DueGames=b.Required=0;a.Warnings=0;
            var additions=b.Additions.Where(x=>x.Purpose=="усиление").ToArray();
            long commitment=additions.Sum(x=>Math.Max(0,x.Cost)+Math.Max(0,x.Annual));
            int unused=0,poorRecruiting=0;
            foreach(var addition in additions)
            {
                var player=s.Roster.FirstOrDefault(q=>q.Id==addition.Player);
                if(player==null)continue;
                if(BadReplacementV2(t,addition,player))poorRecruiting++;
                else if(UnusedV2(addition))unused++;
            }
            bool expensive=commitment>=Math.Max(12*Million41,AnnualWages(t)/19) ||
                additions.Count(x=>x.Sent!=null)>=2;
            bool strong=rival>=0 && (ProfileFor(rival).Target+2<=b.Target ||
                Players.Where(p=>p.Team==rival && !p.Relief && !p.Retired).Select(p=>MarketRating36(t,p))
                    .OrderByDescending(rating=>rating).Take(12).DefaultIfEmpty().Average()>=s.Strength+1);
            bool miss=reached<b.Cup || s.Rank>b.Target+3 && reached<Math.Max(2,b.Cup);
            var sample=b.ResultsV2.Where(x=>rival<0?x.Stage==1:x.Stage>1 && x.Rival==rival).ToArray();
            // The final medical snapshot alone cannot describe a whole series.
            bool injury=sample.Length<3?s.Injured>=3:
                sample.Average(x=>x.Missing+(x.StarOut?1.0:0))>=1.5;
            bool thin=sample.Length>=3 && sample.Count(x=>x.Vacant>=2)*2>=sample.Length;
            bool explained=injury || wins>=3 && strong;
            if(!b.Late && !Managed(t))
                b.Failures=miss && additions.Length>0?(b.PreviousBet==b.Bet?b.Failures+1:1):0;
            bool reset=miss && !b.Late && (!explained || b.Failures>=2) &&
                (expensive || b.Failures>=2 || s.Rank>b.Target+6 || b.Cup-reached>=2 && wins<2);
            bool keep=reset && reached>=1 && a.Course==Direction62.Cup && RetainCoreV2(s,b);
            if(keep)reset=false;
            var next=a.Course;
            if(reset)
            {
                next=b.Crisis?Direction62.Recovery:s.Young>=3 && a.Manager.Youth>=45?Direction62.Youth:
                    IceAgeV2(b,s)>=29 || s.Expiring>=6 || b.Failures>=2?Direction62.Rebuild:Direction62.Stable;
                b.CutRentals=true;
            }
            b.HoldUntil=August(SeasonYear+1)+(reset || keep?60:28);
            if(keep || miss && (thin || poorRecruiting>0))FocusV2(s,b.HoldUntil);
            b.ReviewDue=b.HoldUntil;
            b.Outcome=$"место {s.Rank} при цели {b.Target}, кубок {reached} из {b.Cup}, побед в серии {wins}, "+
                $"сильный соперник {(strong?"да":"нет")}, потери {s.Injured}, усилений {additions.Length}, нагрузка {commitment}, без практики {unused}";
            if(sample.Length>0)b.Outcome+=$", пропусков у ядра {sample.Sum(x=>x.Missing)} за {sample.Length} игр";
            if(b.IceV2>0)b.Outcome+=$", возраст по минутам {IceAgeV2(b,s):F1}";
            if(keep)b.Outcome+=". Сохранить ядро, усилить "+Need62.Names[s.Needs.Main];
            if(poorRecruiting>0 || thin)b.Outcome+=". Пересмотреть работу селекции";
            if(unused>0)b.Outcome+=". Проверить работу тренера с новичками";
            bool coachIssue=unused>0 || reset && !thin && !injury && poorRecruiting==0 && s.Shallow==0 && wins<=1 &&
                (sample.Length==0?s.Injured==0:sample.Length>=3 && sample.Average(x=>x.Points/2.0-x.Expect/1000.0)<-.10);
            b.Decision=miss && !b.Late && coachIssue?"поиск":"поддержка";
            if(miss && !b.Late && !reset && !keep)
                b.Outcome+=injury?". Учитываем потери ядра":wins>=3 && strong?
                    ". Учитываем равную серию с сильным соперником":". Недостаточно оснований менять курс";
            if(Post23(t,0)==null)
            {
                b.Decision="поручение";
                b.Outcome+=". Пост свободен. Генменеджеру сверить кандидатов и покрытие";
            }
            if(b.Late)b.Outcome+=". Цель в кубке до загрузки неизвестна";
            Adopt17(s,next,"итог сезона",b.Outcome);
            if(!Managed(t) && (b.Decision=="поиск" || Post23(t,0)==null))
                Replace17(s,Post23(t,0),Math.Min(8,3+unused*2+b.Failures),false);
            Recheck17(t);
        }

        void ChangeCoach17(int t)
        {
            var a=Office62(t);var b=a.Board17;
            a.Warnings=0;a.Urgent=!Managed(t);
            Changed62(t);
            if(b==null || Suspended16(t))return;
            if(Post23(t,0)!=null && b.Interim==null)b.Vacancy18=null;
            b.Coach=HeadName(t);b.Style=ClubStyle(t);b.LastGame=Day;b.LastDiscussion=-100;
            b.DueGames=b.Required=b.WarningGames=b.WarningPoints=0;
            b.Decision="смена тренера";
            foreach(var h in b.Additions)
            {
                // Career totals and the quoted role survive, personal coaching evidence restarts.
                h.PracticeV2=null;h.DetailV2=0;h.TrialUntilV2=-1;
            }
            if(!b.Closed)b.ReviewDue=Day+21;
            if(b.Alternative!=null && b.Alternative.Style!=b.Style)b.Alternative=null;
            if(b.FocusUntilV2>=Day)b.FocusV2=SnapshotFor62(t).Needs.Main;
            var s=SnapshotFor62(t);
            Record17(t,"смена тренера",Hockey.Styles[b.Style]+" · "+Need62.Names[s.Needs.Main]);
            Recheck17(t);
        }
    }
}
