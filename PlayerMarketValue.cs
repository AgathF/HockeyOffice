using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    public partial class Player
    {
        public int StartingMarketRating,StartingMarketWage,MarketAdjustmentAtSigning;
    }

    internal sealed class MarketRecord
    {
        internal int Games,Points,Saves,Against,KillSeconds;
        internal double Performance(Player p){
            if(p.Position=="Вратарь")
                return Math.Max(-4,Math.Min(10,(Saves-.915*(Saves+Against))*.36));
            double contribution=Points-Games*(p.Position=="Защитник"?.22:.35);
            return Math.Max(-4,Math.Min(12,.32*contribution+Math.Min(3,KillSeconds/2400.0)));
        }
    }

    public partial class Career
    {
        static readonly ILookup<string,int> StartingCups=LeagueData.ReadRows("CupWinners.csv")
            .ToLookup(r=>r[0],r=>int.Parse(r[1]));
        internal static readonly Dictionary<string,string[]> PreviousRegular=LeagueData.ReadRows("PreviousRegular.csv").ToDictionary(r=>r[0]);
        static readonly Dictionary<string,MarketRecord> PreviousKeepers=PositionStats.History
            .SelectMany(group=>group.Where(r=>r[1]=="2025/2026" && r[3]=="РЧ")).GroupBy(r=>r[0])
            .ToDictionary(g=>g.Key,g=>new MarketRecord{Games=g.Sum(r=>int.Parse(r[4])),Saves=g.Sum(r=>int.Parse(r[6])),
                Against=g.Sum(r=>int.Parse(r[5])-int.Parse(r[6]))});
        readonly Dictionary<string,MarketRecord> marketRecords=new Dictionary<string,MarketRecord>();
        readonly Dictionary<int,HashSet<string>> playoffParticipants=new Dictionary<int,HashSet<string>>();
        int countedSheets;
        internal void PrepareMarketOrigins(Career starting){
            var seeds=starting.Players.ToDictionary(p=>p.Id);
            foreach(var p in Players.Where(p=>p.StartingMarketRating==0)){
                Player seed;
                if(!seeds.TryGetValue(p.Id,out seed))seed=p;
                p.StartingMarketRating=seed.Overall;p.StartingMarketWage=seed.Wage;
                if(p.Signed)p.MarketAdjustmentAtSigning=MarketAdjustment(p);
            }
        }
        void ResetMarketSeason(){
            countedSheets=0;marketRecords.Clear();playoffParticipants.Clear();
        }
        void ReadNewMarketResults(){
            // Completed official sheets are append-only. The cache is rebuilt from the save on first use.
            while(countedSheets<Games.Count){
                var match=Games[countedSheets++];
                if(match.Day<August(SeasonYear) || match.Stage==0 || match.Period<3 || match.Forfeit)continue;
                foreach(var sk in match.Squad.Where(s=>s.Played)){
                    MarketRecord r;
                    if(!marketRecords.TryGetValue(sk.Id,out r))marketRecords[sk.Id]=r=new MarketRecord();
                    r.Games++;r.Points+=sk.Goals+sk.Assists;r.Saves+=sk.Saves;r.Against+=sk.Against;r.KillSeconds+=sk.KillSeconds;
                    if(match.Stage>=2){
                        int team=match.TeamAt(sk.Side);HashSet<string> ids;
                        if(!playoffParticipants.TryGetValue(team,out ids))playoffParticipants[team]=ids=new HashSet<string>();
                        ids.Add(sk.Id);
                    }
                }
            }
        }
        int[] CupYears(Player p){
            var years=StartingCups[p.Id].Concat(p.CareerCups);
            var final=Series.FirstOrDefault(s=>s.Stage==5);
            HashSet<string> ids;
            if(final!=null && playoffParticipants.TryGetValue(final.Champion(),out ids) && ids.Contains(p.Id))
                years=years.Concat(new[]{SeasonYear+1});
            return years.Distinct().ToArray();
        }
        double MarketReputation(Player p){
            ReadNewMarketResults();
            MarketRecord record;
            marketRecords.TryGetValue(p.Id,out record);
            double last=0;
            MarketRecord keeper;
            string[] previous;
            if(p.Position=="Вратарь" && PreviousKeepers.TryGetValue(p.Id,out keeper))last=keeper.Performance(p);
            else if(p.Position!="Вратарь" && PreviousRegular.TryGetValue(p.Id,out previous))
                last=new MarketRecord{Games=int.Parse(previous[7]),Points=int.Parse(previous[4])}.Performance(p);
            else if(SeasonReview.For(p.Id)!=null)last=SeasonReview.For(p.Id).PreviousPerformance(p);
            double leadership=SeasonReview.ScoringPremium(p.Id);
            if(leadership>0)last=Math.Max(last,leadership);
            if(SeasonYear>2026)last=p.LastSeasonPerformance;
            int games=record==null?0:record.Games;
            return last*(1-.5*Math.Min(1,games/60.0))+(record==null?0:record.Performance(p))
                +CupYears(p).Sum(year=>year>=2026?2.0:year==2025?1.5:1);
        }
        int MarketAdjustment(Player p){
            int growth=p.StartingMarketRating==0?0:p.Overall-p.StartingMarketRating;
            return (int)Math.Round(2*growth+1.6*MarketReputation(p));
        }
        internal int MarketWage(Player p){
            int baseline=p.StartingMarketRating==0?p.Wage:p.StartingMarketWage;
            return Math.Max(1,Math.Max(baseline,p.Wage-p.MarketAdjustmentAtSigning)+MarketAdjustment(p));
        }
        internal string MarketSummary(Player p){
            ReadNewMarketResults();
            var years=CupYears(p);MarketRecord record;
            string results=marketRecords.TryGetValue(p.Id,out record)?" · в сезоне "+record.Games+" игр, "+
                (p.Position=="Вратарь"?record.Saves+" сейвов":record.Points+" очк."):"";
            return (years.Length==0?"":"Учтённые Кубки Гагарина: "+string.Join(", ",years.OrderBy(y=>y))+"\r\n")+
                "Ориентир оклада "+MarketWage(p)+" млн ₽/сезон"+(p.Team<0?"":" · оценка перехода "+ClubFee(p)+" млн ₽")+results;
        }
    }
}


