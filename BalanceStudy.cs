using System;
using System.Linq;
using HockeyOffice;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;

internal static class BalanceStudy {
 static string[] roles={"Вратарь","Защитник","Нападающий"};
 static double Core(Career c,int team){
    int[] n={2,6,12};
    return roles.SelectMany((role,i)=>c.Players.Where(p=>p.Team==team&&p.Position==role).OrderByDescending(p=>p.Overall).Take(n[i])).Average(p=>p.Overall);
 }
 static void StaffPairs(int n){
    var c=Career.New(0);c.BargainingSeed=42191;
    int[] wins=new int[2],changes=new int[2],regroup=new int[2],pulls=new int[2],timing=new int[2],goals=new int[2],against=new int[2];
    int paired=0;
    for(int k=0;k<n;k++){
       int i=k%22,j=(i+1+(k/22)%21)%22;
       int prior=0;
       for(int a=0;a<2;a++){
          int skill=a==0?65:92;
          var staff=c.Staff[i];int pp=staff.PowerPlay,pk=staff.PenaltyKill,gk=staff.Goalkeeping;
          staff.PowerPlay=staff.PenaltyKill=staff.Goalkeeping=skill;
          var match=c.CreateMatch(i,j,new[]{c.SystemFor(i),c.SystemFor(j)},new Player[2],true,73000+k);
          staff.PowerPlay=pp;staff.PenaltyKill=pk;staff.Goalkeeping=gk;
          match.Stage=1;match.BenchSkill[0]=skill;
          while(match.NextPeriod()){}
          if(match.Score[0]>match.Score[1])wins[a]++;
          goals[a]+=match.Score[0];against[a]+=match.Score[1];
          if(match.Regrouped[0]!=0)regroup[a]++;
          if(match.Squad.Count(s=>s.Side==0&&s.Played&&s.Goalie)>1)changes[a]++;
          if(match.PullAt[0]>0){pulls[a]++;timing[a]+=3600-match.PullAt[0];}
          if(a==1&&prior!=match.Score[0]-match.Score[1])paired++;
          prior=match.Score[0]-match.Score[1];
       }
    }
    for(int a=0;a<2;a++)Console.WriteLine("staff {0}, games {1}, wins {2}, goals {3}:{4}, changes {5}, regroup {6}, pulls {7}, seconds {8}, margin changed {9}",a==0?65:92,n,wins[a],goals[a],against[a],changes[a],regroup[a],pulls[a],timing[a]/Math.Max(1,pulls[a]),paired);
 }
 public static void Main(string[] args){
    Thread.CurrentThread.CurrentCulture=CultureInfo.InvariantCulture;
    if(args.Length>0&&args[0]=="staff"){StaffPairs(924);return;}
    var c=Career.New(0);c.BargainingSeed=args.Length==0?42191:int.Parse(args[0]);
    c.AudienceSeed=c.BargainingSeed^12671;
    var rich=Hockey.Teams.OrderByDescending(t=>c.AnnualSupport(t)).Take(5).ToArray();
    var teams=Hockey.Teams.Where(t=>t!=c.Club).ToArray();
    var names=teams.Select(t=>c.HeadName(t)).ToArray();
    var players=c.Players.ToDictionary(p=>p.Id,p=>p.Team);
    Console.WriteLine("Year;Stars;RosterStars;Top5Stars;CoreGap;Buys;Swaps;FA;CoachChanges;Vacancies;GoaliesShort;DefendersShort;ForwardsShort;OverCapDays;MinCash;MedianCash;MaxCash;DeficitTeams;Games;Forfeits;Goals60;GoalsFinal;Attendance;Payroll;InDebtAtEnd;TicketsM;UnstaffedDays;BelowFloor;Free;Shots;Ties;MeanForecast;MeanCore;BottomClub;DebtM;StarsCash5;MinRosterG;MinRosterD;MinRosterF;BelowDays;WorstCash;OpeningStars;GoalsNoShootout;WinsTop5;CashTop5Mean;NetOperationsM;OutstandingDebt;DaysShort;GShortDays;DShortDays;FShortDays;FailureCause;AIEndNegative;AIMinCash");
    for(int year=2026;year<=2030;year++){
       int start=Career.August(year),end=Career.August(year+1);
       int changes=0,buys=0,sign=0,swaps=0,over=0,vac=0,below=0,worst=1000000,daysShort=0;
       int[] shortByRole=new int[3];string fail="none";
       int initial=c.Players.Count(p=>!p.Retired&&p.Overall>=86);
       var deficit=new HashSet<int>();
       while(c.Day<end-1){
         c.Advance();
         foreach(var g in c.Games.AsEnumerable().Reverse().TakeWhile(x=>x.Day==c.Day).Where(x=>x.Forfeit&&x.Stage==1)){
            fail=string.Join("/",new[]{g.Home,g.Visitors}.Select(t=>t+"-"+c.Players.Count(p=>p.Team==t&&p.Position=="Вратарь"&&p.ReturnDay<=c.Day)+"G-"+c.Players.Count(p=>p.Team==t&&p.Position!="Вратарь"&&p.ReturnDay<=c.Day)+"S"));
         }
         foreach(var active in c.Players.Where(x=>x.Team>=0&&!x.Retired).GroupBy(x=>x.Team)){
            if(active.Count(p=>p.Position=="Вратарь")<2||active.Count(p=>p.Position=="Защитник")<6||active.Count(p=>p.Position=="Нападающий")<12){
                daysShort++;for(int k=0;k<3;k++)if(active.Count(p=>p.Position==roles[k])<new[]{2,6,12}[k])shortByRole[k]++;
            }
         }
         var moves=new List<Tuple<int,int>>();
         foreach(var p in c.Players){
            int old;
            if(players.TryGetValue(p.Id,out old)&&p.Team>=0&&old!=p.Team){
               if(old<0)sign++;
               else moves.Add(Tuple.Create(old,p.Team));
            }
            players[p.Id]=p.Team;
         }
         int paired=moves.Count(m=>moves.Any(x=>m.Item1==x.Item2&&m.Item2==x.Item1))/2;
         swaps+=paired;buys+=moves.Count-2*paired;
         for(int i=0;i<teams.Length;i++){
            int t=teams[i];
            if(c.Cash[t]<0)deficit.Add(t);
            int wage=c.Payroll(t);
            if(wage>c.SalaryCap)over++;
            if(wage<c.SalaryFloor)below++;
            worst=Math.Min(worst,c.Cash[t]);
            string head=c.HeadName(t);
            if(head=="Исполняющий обязанности")vac++;
            else if(head!=names[i])changes++;
            names[i]=head;
         }
       }
       var roster=c.Players.Where(p=>!p.Retired&&p.Team>=0).ToArray();
       var stars=roster.Where(p=>p.Overall>=86).ToArray();
       var games=c.SeasonMatches(year).Where(g=>g.Stage==1).ToArray();
       var played=games.Where(g=>!g.Forfeit).ToArray();
       var gates=c.Accounts.SelectMany(b=>b.Journal).Where(e=>e.Day>=start&&e.Capacity>0&&games.Any(g=>g.Day==e.Day&&g.Visitors==e.Opponent)).ToArray();
       foreach(var t in Hockey.Teams){
          c.Reconcile(t);var b=c.Accounts[t];
          if(c.Money(t)!=b.OpeningMillions*1000000L+b.Journal.Sum(j=>j.Net))throw new Exception("Ledger "+t);
       }
       var minimum=roles.Select(role=>Hockey.Teams.Min(t=>roster.Count(p=>p.Team==t&&p.Position==role))).ToArray();
       var shortfall=roles.Select((role,i)=>Hockey.Teams.Count(t=>roster.Count(p=>p.Team==t&&p.Position==role)<new[]{2,6,12}[i])).ToArray();
       Console.WriteLine(string.Join(";",new object[]{year,c.Players.Count(p=>!p.Retired&&p.Overall>=86),stars.Length,stars.Count(p=>rich.Contains(p.Team)),
       (rich.Average(t=>Core(c,t))-Hockey.Teams.Except(rich).Average(t=>Core(c,t))).ToString("F2"),buys,swaps,sign,changes,teams.Count(t=>c.HeadName(t)=="Исполняющий обязанности"),
       shortfall[0],shortfall[1],shortfall[2],over,c.Cash.Min(),c.Cash.OrderBy(x=>x).ElementAt(11),c.Cash.Max(),deficit.Count,games.Length,games.Length-played.Length,
       played.Average(g=>g.Regulation.Sum()).ToString("F3"),played.Average(g=>g.Score.Sum()).ToString("F3"),gates.Average(e=>e.Crowd).ToString("F0"),teams.Average(t=>c.Payroll(t)).ToString("F1"),c.Cash.Count(m=>m<0),gates.Sum(g=>g.Tickets)/1000000,vac,teams.Count(t=>c.Payroll(t)<c.SalaryFloor),c.Players.Count(p=>p.Team<0&&!p.Retired),
       played.Average(g=>g.Squad.Sum(s=>s.Shots)).ToString("F1"),played.Count(g=>g.Regulation[0]==g.Regulation[1]),played.Average(g=>g.Rates.Sum()).ToString("F2"),Hockey.Teams.Average(t=>Core(c,t)).ToString("F2"),Hockey.Teams.OrderBy(t=>c.Cash[t]).First(),c.Accounts.Sum(b=>b.Debt)/1000000,Hockey.Teams.OrderByDescending(t=>c.Money(t)).Take(5).Sum(t=>stars.Count(p=>p.Team==t)),
       minimum[0],minimum[1],minimum[2],below,worst,initial,played.Average(g=>g.Score.Sum()-(g.Shootout?1:0)).ToString("F3"),
       played.Count(g=>rich.Contains(g.Score[0]>g.Score[1]?g.Home:g.Visitors)),Hockey.Teams.OrderByDescending(t=>c.Money(t)).Take(5).Average(t=>Core(c,t)).ToString("F2"),
       c.Accounts.SelectMany(b=>b.Journal).Where(e=>e.Day>=start).Sum(e=>e.Net+e.Investment-e.DebtFlow-e.Other+e.Interest)/1000000,
       c.Accounts.Count(b=>b.Debt>0),daysShort,shortByRole[0],shortByRole[1],shortByRole[2],fail,teams.Count(t=>c.Cash[t]<0),teams.Min(t=>c.Cash[t])}));
       if(year<2030)c.Advance();
    }
 }
}
