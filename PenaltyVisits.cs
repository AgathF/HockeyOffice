using System;
using System.Collections.Generic;
using System.Linq;
namespace HockeyOffice
{
    public partial class Player {
        public int FoulRisk{get{return Math.Max(5,Math.Min(95,(int)(1.08*(100-Discipline)+.30*Roughness+.12*FightTendency)));}}
    }
    public partial class MatchPlayer {public bool Dismissed;public int FoulRisk,Temper,BodyChecks;public double Wear;}
    public class PenaltyVisit {
        public string Player,Reason,Opponent;
        public int Impact;
        public bool Confrontation,TimeLoss,Coincidental;
        public int Side,Start,Released,Minutes=2,Misconduct;
        public int NextEnd{get{return Minutes==4&&Released==Start+240?Start+120:Released;}}
    }
    public partial class PeriodGame
    {
        public List<PenaltyVisit> BoxVisits=new List<PenaltyVisit>();
        internal PenaltyVisit[] Serving(int side,int time){
            return BoxVisits.Where(v=>!v.Coincidental&&v.Side==side && v.Start<=time && time<v.Released).OrderBy(v=>v.Released).ToArray();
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
            "Грубость • стычка после свистка","Подсечка • удар ногой сзади","Игра сломанной клюшкой • инвентарь не отброшен",
            "Игра рукой • шайба зажата в ладони","Бросок клюшки • помеха сопернику","Удар головой • опасный контакт",
            "Атака игрока без шайбы • запоздалый силовой приём","Нарушение процедуры вбрасывания • повторная ошибка",
            "Умышленный сдвиг ворот • остановка атаки","Захват маски • опасная стычка","Удар ногой • опасный контакт"
        };
        // Thin a fixed-rate clock using only the players exposed on this shift.
        internal static double PenaltyWeight(MatchPlayer p){
            return Math.Max(6,p.FoulRisk+.09*p.Wear+.002*p.IceSeconds);
        }
        internal void CheckContact(int time,Random rng,MatchPlayer[] eligible,int side,MatchPlayer[] opponents){
            if(eligible.Length<=1 || opponents.Length==0 || time==0)return;
            double late=time>=3300&&Math.Abs(Score[0]-Score[1])<=1?1.12:1;
            if(rng.NextDouble()>=eligible.Average(x=>PenaltyWeight(x))*late*Restraint(side,time,eligible,opponents)/126)return;
            var p=Pick(rng,eligible,s=>(int)(PenaltyWeight(s)*(s.Defender&&Owner!=side?1.12:1)*(Length(PuckX-s.X,PuckY-s.Y)<4?1.17:1)));
            var target=opponents.OrderBy(q=>Length(q.X-p.X,q.Y-p.Y)).ThenBy(q=>q.Order).First();
            bool defending=Owner==1-side,boards=p.Y<4||p.Y>24,slot=Forward(side,p.X)>52;
            int heat=(p.Temper+20)/10+(time>3000?4:0);
            int[] weight={defending?30:14,defending?22:7,boards?22:12,Owner==side?16:10,11,heat,9,slot?11:5,
                Forward(side,PuckX)<20?8:0,boards?7:0,1,2,2,4,3,boards?1:0,1,2,slot?6:0,1,1,
                (p.Temper>=60?5:p.FoulRisk>=55?2:1),1,1,1,1,1,2,Owner==-1?2:0,Forward(side,PuckX)<7?1:0,1,1};
            // High contact volume alone is not evidence of dangerous play.
            if(rng.NextDouble()>.13)for(int j=19;j<weight.Length;j++)weight[j]=0;
            // Preserve fractional weights for rare infractions.
            for(int j=0;j<weight.Length;j++)weight[j]*=10;
            double rough=Math.Max(.14,Math.Pow(p.Roughness/34.0,1.55));
            foreach(int j in new[]{5,7,9,10,11,12,15,16,19,20,22,26,27,30,31})weight[j]=(int)Math.Round(weight[j]*rough);
            weight[21]=(int)Math.Round((p.Temper+target.Temper*.4)*.7);
            int ticket=rng.Next(weight.Sum()),k=0;
            while((ticket-=weight[k])>=0)k++;
            if((k==21||k==5&&p.Temper>=65)&&Fight(time,rng,p,target))return;
            int minutes=(k==15||k==16||(k==19||k==20||k==22)||k==26||k>=30||((k==5||k==9||k==11||k==12)&&rng.NextDouble()<.14+p.Roughness*.005))?5:k==6&&rng.Next(4)==0?4:2;
            int misconduct=minutes==5 && (k==15 || k==16 || rng.NextDouble()<.06+p.Roughness*.001) && Squad.Count(x=>x.Side==side&&!x.Goalie&&!x.Dismissed)>6?20:0;
            if(misconduct>0)p.Dismissed=true;
            InBox=p.Id;PenaltyEnd=time+60*minutes;
            bool clash=k==21 || (k==5 || k==17) && rng.NextDouble()<(p.Temper+target.Temper)/190.0;
            bool contact=k!=1 && k!=2 && k!=8 && k!=13 && k!=14 && k!=17 && k!=18 && k!=23 && k!=24 && k!=25 && k!=28 && k!=29;
            int force=!contact?0:minutes==5?3:minutes==4 || k==9 || k==10 || k==11 || k==12 || k==27?2:1;
            BoxVisits.Add(new PenaltyVisit{Player=p.Id,Side=side,Start=time,Released=PenaltyEnd,Minutes=minutes,Misconduct=misconduct,Reason=Fouls[k],
                Opponent=contact||clash?target.Id:null,Impact=force,Confrontation=clash});
            Penalties[side]++;p.Minutes+=minutes+misconduct;Possession(-1);
            Event(time,Club(side)+" · удаление "+(misconduct>0?"5+20 мин, до конца матча":minutes==4?"2+2 мин":minutes+" мин")+" · "+p.Name+" · "+Fouls[k]+(contact||clash?" · соперник "+target.Name:""));
            if(clash)Event(time,"Стычка · "+p.Name+" и "+target.Name+" · судьи развели игроков");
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
            var v=BoxVisits.LastOrDefault(x=>!x.Coincidental&&x.Side==side&&x.Start<second&&second<x.Released);
            if(v==null&&second==ClockSeconds&&second<PenaltyEnd&&Squad.Any(p=>p.Side==side&&p.Id==InBox))
                v=new PenaltyVisit{Side=side,Player=InBox,Start=PenaltyEnd-120,Released=PenaltyEnd};
            return v;
        }
    }
}
