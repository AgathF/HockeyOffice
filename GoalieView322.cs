using System;
using System.Drawing;

namespace HockeyOffice
{
    public sealed partial class GoalieClip322
    {
        internal string Decision322(double second)
        {
            if(Move==Move322.Block) return "полевой заблокировал бросок";
            if(Lost) return Back>second*1000 || Back==0 ? "потеря · вратарь не успел вернуться" : "потеря · вратарь успел вернуться";
            switch(Move)
            {
                case Move322.Challenge:return "выход навстречу";
                case Move322.Retreat:return "отход в створ";
                case Move322.Slide:return "смещение к дальней штанге";
                case Move322.Post:return "ближняя штанга закрыта";
                case Move322.Low:return "перекрыт низ";
                case Move322.Stick:return "вратарь прервал передачу клюшкой";
                case Move322.Long:return "дальний пас вратаря";
                case Move322.Short:return "ближний пас вратаря";
                case Move322.Boards:return Icing?"выброс · проброс":"выброс по борту";
                case Move322.Leave:return "оставил шайбу партнёру";
                case Move322.Stay:return "вратарь остался в створе";
                case Move322.Return:return "возвращение в створ";
                default:return "удержание позиции";
            }
        }

        internal string Caption322(PeriodGame game,int ms,LocatedShot shot)
        {
            bool touch=Contact>0 && Move!=Move322.Stick;
            if(touch && ms<Contact) return "Вратарь · выход за шайбой";
            if(touch && ms<Release) return "Вратарь · остановка и обработка шайбы";
            bool sent=Release>0 && ms>=Release;
            if(Move==Move322.Stick && ms<Contact) return sent?"Поперечная передача":"Вратарь читает передачу";
            if(Move==Move322.Block && ms<Shot && !touch) return "Защитник перекрывает линию броска";
            if(touch && Arrival>0 && ms<Arrival)
                return Move==Move322.Leave?"Вратарь оставляет шайбу":Move==Move322.Long?"Дальний пас вратаря":"Первый пас вратаря";
            string text=Decision322(Shot*.001);
            if(touch && Arrival>0 && ms>=Arrival && Move!=Move322.Block)
            {
                if(Lost && (Shot==0 || ms<Shot)) text="Перехват соперника";
                else if(!Lost && game.PassOutcome(Frame)==3) text="Неточная передача · шайба свободна";
                else if(!Lost && Player>=0 && Player<game.Squad.Count) text+=" → №"+game.Squad[Player].Jersey;
            }
            if(Shot>0 && ms>=Shot && shot!=null)
            {
                if(ms<Impact) return "Бросок · "+text;
                return (shot.Goal?"Гол":shot.Frozen?"Фиксация":shot.Safe322?"Отвод к борту":"Опасный отскок")+
                    (shot.ScreenBy42==null?"":" · заслон")+" · "+text;
            }
            if(Back>0 && (sent || Move==Move322.Return) && !Icing && (!Stopped || ms<Impact))
                text+=ms>=Back?" · в створе":" · возврат";
            return text;
        }

        internal static PointF Pixel(Spot322 p) => new PointF(36f+(float)p.X*10.1f,70f+(float)p.Y*10.1f);

        // These are already host decisions. Sample by match time, never by
        // paint count, with the same coordinate system as the 48-byte frames.
        internal void Show(IceMotion motion,PeriodGame game,double ms)
        {
            if(Keeper<0 || Keeper>=motion.Players.Length || G.Count==0 || P.Count==0) return;
            var at=Sample(G,ms);
            motion.Players[Keeper]=new IceMotion.Marker { Point=Pixel(at),Visibility=1 };
            if(Player>=0 && Player<motion.Players.Length && Arrival>0 && Move!=Move322.Block && Move!=Move322.Stick)
            {
                var target=Sample(P,Arrival);
                if(ms>=Arrival)
                    motion.Players[Player]=new IceMotion.Marker {Point=Pixel(target),Visibility=1};
                else if(motion.Players[Player].Visibility>0)
                {
                    var p=motion.Players[Player].Point;
                    float f=(float)(ms/Arrival); f=f*f*(3-2*f);
                    var q=Pixel(target);
                    motion.Players[Player].Point=new PointF(p.X+(q.X-p.X)*f,p.Y+(q.Y-p.Y)*f);
                }
            }
            var disk=Sample(P,ms);
            motion.Puck=Pixel(disk);
            if(ms<200 && Frame>0 && game.FrameValue(Frame-1,2)!=255)
            {
                var prev=game.PlayAt322(Frame-1);
                int owner=game.FrameValue(Frame-1,2);
                float f=1-(float)ms/200;
                if(prev!=null && prev.Player==owner && prev.Arrival>0 && prev.Shot==0)
                {
                    motion.Puck.X+=(game.Squad[owner].Side==0?8:-8)*f;
                    motion.Puck.Y+=7*f;
                }
                else if(prev==null) { motion.Puck.X+=9*f; motion.Puck.Y+=9*f; }
            }
            if(Player>=0 && Arrival>0 && ms>Arrival && (Shot==0 || ms<Shot) && Move!=Move322.Block)
            {
                // Place the dot at the stick, not on top of the receiver's number.
                double f=Math.Min(1,(ms-Arrival)/90);
                if(Shot>0) f=Math.Min(f,(Shot-ms)/90);
                motion.Puck.X+=(float)(game.Squad[Player].Side==0?8:-8)*(float)f;
                motion.Puck.Y+=7*(float)f;
            }
            if(Contact>0 && ms>=Contact && ms<=Release)
            {
                // A short stick offset keeps the single disk visible on the jersey.
                float lead=(float)Math.Min(1,Math.Min(ms-Contact,Release-ms)/85);
                motion.Puck.Y+=(disk.Y<14?-7:7)*lead;
            }
        }

        internal static void MarkIce(Graphics g,PeriodGame game,Func<double,double,PointF> xy)
        {
            using(var line=new Pen(Color.FromArgb(211,148,147),1.25f))
            using(var post=new Pen(Color.FromArgb(177,64,69),2))
            using(var fill=new SolidBrush(Color.FromArgb(220,239,243)))
            for(int s=0;s<2;s++)
            {
                var ice=game.IceFor322(s);
                PointF Pt(double d,double l)
                {
                    var q=ice.At(d,l); return xy(q.X,q.Y);
                }
                var a=Pt(0,-.94); var b=Pt(-1.12,.94);
                float left=Math.Min(a.X,b.X);
                g.FillRectangle(fill,left,a.Y,Math.Abs(a.X-b.X),b.Y-a.Y);
                g.DrawLines(post,new[]{a,Pt(-1.12,-.94),b,Pt(0,.94)});
                for(int sign=-1;sign<=1;sign+=2)
                    g.DrawLine(line,Pt(0,sign*ice.AtLine),Pt(-3*ice.LengthScale,sign*ice.AtWall));
            }
        }
    }
}
