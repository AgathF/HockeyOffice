using System;
using System.Collections.Generic;
using System.Linq;
namespace HockeyOffice
{
    public partial class Player {
        public int FoulRisk{get{return Math.Max(5,Math.Min(95,(int)(.64*(100-Discipline)+.28*FightTendency+.32*Health.Risk("foul"+Id))));}}
    }
    public partial class MatchPlayer {public bool Dismissed;public int FoulRisk,Temper;public double Wear;}
    public class PenaltyVisit {
        public string Player,Reason;public int Side,Start,Released,Minutes=2,Misconduct;
        public int NextEnd{get{return Minutes==4&&Released==Start+240?Start+120:Released;}}
    }
    public partial class PeriodGame
    {
        public List<PenaltyVisit> BoxVisits=new List<PenaltyVisit>();
        internal PenaltyVisit[] Serving(int side,int time){
            return BoxVisits.Where(v=>v.Side==side && v.Start<=time && time<v.Released).OrderBy(v=>v.Released).ToArray();
        }
        static readonly string[] Fouls={
            "Подножка • соперник сбит с ног","Задержка клюшкой • зацеп при погоне","Задержка • соперника придержали рукой",
            "Блокировка • помеха игроку без шайбы","Удар клюшкой • удар по рукам соперника",
            "Грубость • лишняя стычка после борьбы","Высокая клюшка • контакт выше плеч",
            "Толчок клюшкой • давление двумя руками","Задержка игры • шайба выброшена за стекло",
            "Атака на борт • опасный толчок у борта","Атака коленом • выставленное колено",
            "Удар локтем • опасный контакт","Неправильная атака • силовой приём с разбега",
            "Задержка клюшки соперника • захват рукой","Нарушение численного состава • ошибка при смене",
            "Атака сзади • соперник не видел контакт","Атака в голову • опасный силовой приём",
            "Неспортивное поведение • спор с судьёй","Помеха вратарю • контакт в площади ворот",
            "Удар концом клюшки • опасное движение","Колющее движение • опасная игра крюком",
            "Драка • продолжение стычки после свистка","Подсечка • удар ногой сзади","Игра сломанной клюшкой • инвентарь не отброшен",
            "Игра рукой • шайба зажата в ладони","Бросок клюшки • помеха сопернику","Удар головой • опасный контакт",
            "Атака игрока без шайбы • запоздалый силовой приём","Нарушение процедуры вбрасывания • повторная ошибка",
            "Умышленный сдвиг ворот • остановка атаки","Захват маски • опасная стычка","Удар ногой • опасный контакт"
        };
        double FoulChance(int t){
            var risk=Squad.Where(x=>!x.Goalie).Select(p=>p.FoulRisk+.12*p.Wear).DefaultIfEmpty(50).Average();
            return .0093*(.76+.005*risk)*(t>=3300&&Math.Abs(Score[0]-Score[1])<=1?1.12:1);
        }
        void AddMinor(int time,Random rng,MatchPlayer[] eligible,int side){
            if(eligible.Length<=1)return;
            var p=Pick(rng,eligible,s=>Math.Max(5,(int)(s.FoulRisk+.14*s.Wear+.006*s.IceSeconds+
                (s.Defender&&Owner!=side?12:0)+(Length(PuckX-s.X,PuckY-s.Y)<4?15:0))));
            bool defending=Owner==1-side,boards=p.Y<4||p.Y>24,slot=Forward(side,p.X)>52;
            int heat=(p.Temper+20)/10+(time>3000?4:0);
            int[] weight={defending?30:14,defending?22:7,boards?22:12,Owner==side?16:10,11,heat,9,slot?11:5,
                Forward(side,PuckX)<20?8:0,boards?7:0,1,2,2,4,3,boards?1:0,1,2,slot?6:0,1,1,
                (p.Temper>=60?5:p.FoulRisk>=55?2:1),1,1,1,1,1,2,Owner==-1?2:0,Forward(side,PuckX)<7?1:0,1,1};
            // Low-frequency incidents share a small tail of the distribution.
            if(rng.Next(5)!=0)for(int j=19;j<weight.Length;j++)weight[j]=0;
            int ticket=rng.Next(weight.Sum()),k=0;
            while((ticket-=weight[k])>=0)k++;
            int minutes=(k==15||k==16||(k>=19&&k<=22)||k==26||k>=30||(k==9&&rng.Next(5)==0))?5:k==6&&rng.Next(4)==0?4:2;
            int misconduct=minutes==5 && Squad.Count(x=>x.Side==side&&!x.Goalie&&!x.Dismissed)>6?20:0;
            if(misconduct>0)p.Dismissed=true;
            InBox=p.Id;PenaltyEnd=time+60*minutes;
            BoxVisits.Add(new PenaltyVisit{Player=p.Id,Side=side,Start=time,Released=PenaltyEnd,Minutes=minutes,Misconduct=misconduct,Reason=Fouls[k]});
            Penalties[side]++;p.Minutes+=minutes+misconduct;Possession(-1);
            Event(time,Club(side)+" · удаление "+(misconduct>0?"5+20 мин, до конца матча":minutes==4?"2+2 мин":minutes+" мин")+" · "+p.Name+" · "+Fouls[k]);
        }
        static string Occupant(PenaltyVisit[] visits,int i){return i<visits.Length?visits[i].Player:null;}
        internal void ReleasePenalty(int second,int side){
            if(UnitMovement){
                var active=Serving(side,second-1);
                var first=active.Where(v=>v.Minutes!=5).OrderBy(v=>v.NextEnd).FirstOrDefault();
                if(first!=null)first.Released=first.NextEnd<first.Released && second<=first.NextEnd?second+120:second;
                InBox=null;return;
            }
            var visit=BoxVisits.LastOrDefault();
            if(visit!=null&&visit.Player==InBox)visit.Released=second;
            InBox=null;
        }
        internal PenaltyVisit BoxAt(int side,int second){
            var v=BoxVisits.LastOrDefault(x=>x.Side==side&&x.Start<second&&second<x.Released);
            if(v==null&&second==ClockSeconds&&second<PenaltyEnd&&Squad.Any(p=>p.Side==side&&p.Id==InBox))
                v=new PenaltyVisit{Side=side,Player=InBox,Start=PenaltyEnd-120,Released=PenaltyEnd};
            return v;
        }
    }
}
