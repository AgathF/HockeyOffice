using System;
using System.Linq;

namespace HockeyOffice
{
    // Regular season 2025/26, available at the start of the career.
    // hawk.ru/match-center/17936/player/24977/ and /18145/player/19514/
    internal sealed class DefenceReview
    {
        internal string Id;
        internal int Games,Seconds,Blocks,Takeaways,Intercepts,Original;
        internal static readonly DefenceReview[] Reviewed={
            new DefenceReview{Id="sim100005",Games=60,Seconds=1081,Blocks=42,Takeaways=25,Intercepts=26,Original=70},
            new DefenceReview{Id="sim100010",Games=58,Seconds=806,Blocks=12,Takeaways=12,Intercepts=18,Original=73}
        };
        internal int Estimate(){
            double per60=3600.0/(Games*Seconds);
            return (int)Math.Round(Math.Min(90,65+4*per60*(.5*Blocks+Takeaways+.75*Intercepts)));
        }
        internal string Note(){
            return string.Format("Основание оценки обороны · регулярный чемпионат 2025/26. Матчи {0}, среднее время {1}, блоки {2}, отборы {3}, перехваты {4}. Источник — матч-центр ХК «Авангард».",Games,MatchPlayer.Clock(Seconds),Blocks,Takeaways,Intercepts);
        }
    }
    public partial class Career
    {
        public bool DefenceReviewed;
        internal void ReviewStartingDefence(){
            if(DefenceReviewed)return;
            foreach(var row in DefenceReview.Reviewed){
                var p=Players.Find(x=>x.Id==row.Id);
                if(p==null)continue;
                p.Attributes[4]=Math.Max(1,Math.Min(99,p.Attributes[4]+row.Estimate()-row.Original));
                p.Overall=People.Rating(p.Position,p.Attributes);p.Ceiling=Math.Max(p.Overall,p.Ceiling);
            }
            DefenceReviewed=true;
        }
    }
}
