using System;
using System.Linq;
using System.Collections.Generic;

namespace HockeyOffice
{
    // Regular season ending before the career start. Empty cells mean unavailable.
    internal sealed class SeasonReview
    {
        static readonly Dictionary<string,SeasonReview> Rows=LeagueData.ReadRows("SeasonReview.csv")
            .ToDictionary(r=>r[0],r=>new SeasonReview(r));
        readonly string league,source;
        readonly int games,ice,goals,assists,shots,hits,blocks,takeaways,intercepts,saves;
        readonly int[] prior;
        SeasonReview(string[] r)
        {
            league=r[2];games=int.Parse(r[3]);ice=int.Parse(r[4]);
            goals=Stat(r[5]);assists=Stat(r[6]);shots=Stat(r[7]);hits=Stat(r[8]);
            blocks=Stat(r[9]);takeaways=Stat(r[10]);intercepts=Stat(r[11]);saves=Stat(r[12]);
            prior=r[13].Split(',').Select(int.Parse).ToArray();source=r[14];
        }
        static int Stat(string value){return value.Length==0?-1:int.Parse(value);}
        internal static double LaneReading(Player p){
            var row=For(p.Id);
            if(row==null || row.intercepts<0)return p.Attributes[4];
            // 300 minutes of the player's defensive grade temper sparse interception counts.
            double minutes=row.ice/60.0;
            double observed=65+7*row.intercepts*60/minutes-(row.league=="МХЛ"?9:0);
            return (minutes*Bound(observed)+300*p.Attributes[4])/(minutes+300);
        }
        internal static SeasonReview For(string id){
            SeasonReview row;return Rows.TryGetValue(id,out row)?row:null;
        }
        // All starting clubs use the same 2025/26 league scoring table (33+ points).
        static readonly Dictionary<string,int> LeaderPoints=LeagueData.ReadRows("ScoringLeaders.csv")
            .ToDictionary(r=>r[0],r=>int.Parse(r[1]));
        internal static double ScoringPremium(string id){
            int points;
            return LeaderPoints.TryGetValue(id,out points)?Math.Min(12,(points-32)*.28):0;
        }
        internal double PreviousPerformance(Player p){
            if(league!="КХЛ")return 0;
            return new MarketRecord{Games=games,Points=goals+assists,Saves=saves,Against=shots-saves}.Performance(p);
        }
        internal void Apply(Player player)
        {
            var target=(int[])prior.Clone();
            if(saves>=0){
                // 350 shots of prior exposure keep short goalie spells close to league level.
                double pct=(saves+350*.915)/(shots+350);
                int stopping=Bound(78+(pct-.915)*530);
                foreach(int i in new[]{1,3,4})target[i]=stopping;
            }else{
                double per60=3600.0/ice;
                double confidence=Math.Min(1,ice/(300.0*60));
                double level=league=="МХЛ"?9:league=="SHL"?2:0;
                Func<double,int> estimate=v=>Bound(74+confidence*(v-74-level));
                // Volume, conversion and assists reward different offensive profiles.
                double accuracy=(goals+4.0)/(shots+45);
                target[1]=estimate(65+1.05*shots*per60+55*accuracy+4*goals*per60);
                target[2]=estimate(68+12*assists*per60);
                if(hits>=0)target[5]=estimate(68+3.5*hits*per60);
                if(blocks>=0 && takeaways>=0 && intercepts>=0)
                    target[4]=estimate(Math.Min(90,65+4*per60*(.5*blocks+takeaways+.75*intercepts)));
            }
            for(int i=0;i<prior.Length;i++)
                player.Attributes[i]=Math.Max(1,Math.Min(100,player.Attributes[i]+target[i]-prior[i]));
            player.Overall=People.Rating(player.Position,player.Attributes);
            player.Ceiling=Math.Max(player.Ceiling,player.Overall);
        }
        static int Bound(double v){return (int)Math.Round(Math.Max(55,Math.Min(96,v)));}
        internal string Note(){
            string numbers=saves>=0?"Сейвы "+saves+" из "+shots+" ("+(100.0*saves/shots).ToString("F1")+"%). Общая оценка игры в воротах применена к реакции, позиции и отскокам.":
                "Голы "+goals+", передачи "+assists+", броски "+shots+", среднее время "+MatchPlayer.Clock((int)Math.Round(ice/(double)games))+
                ", силовые "+hits+", блоки "+blocks+(intercepts<0?". Отборы и перехваты отсутствуют, оборона по шаблону.":", отборы "+takeaways+", перехваты "+intercepts+".");
            return "Регулярный сезон 2025/26 · "+league+" · "+games+" игр. "+numbers+" Источник: "+source;
        }
    }
    public partial class Career
    {
        public bool Season2025Reviewed;
        internal void ReviewStartingSkills(){
            ReviewStartingDefence();
            if(Season2025Reviewed)return;
            foreach(var p in Players){
                var row=SeasonReview.For(p.Id);
                if(row!=null)row.Apply(p);
            }
            Season2025Reviewed=true;
        }
    }
}
