using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;

namespace HockeyOffice
{
    // Optional additive projection on a permitted game response. Deliberately cannot
    // restore a simulation: no pending sanctions, fatigue, coefficients or abilities.
    internal sealed class PublicMatch321
    {
        public int Version;
        public Call321[] Log;
        public Attempt321[] Attempts;
        internal static PublicMatch321 From(PeriodGame game)
        {
            if(game.SummaryOnly || game.Rules==null || game.FrameCount==0 || game.Period!=3)return null;
            return new PublicMatch321{Version=1,Log=game.Rules.Calls.ToArray(),Attempts=game.Rules.Attempts.ToArray()};
        }
        internal string Winner()
        {
            return Version==1 ? Attempts?.FirstOrDefault(a=>a.Series && a.Deciding)?.Shooter : null;
        }
        internal State321 ForBoard()
        {
            if(Version!=1 || Log==null || Attempts==null)return null;
            return new State321{Calls=Log.ToList(),Attempts=Attempts.ToList()};
        }
    }

    public partial class PeriodGame
    {
        // Extra slides do not add seconds, change the HS41 frame stride, or count as shifts.
        internal int Playback321 { get { return FrameCount+(Rules==null?0:Rules.Attempts.Count(a=>a.Series)); } }
        internal Call321 At321(int frame)
        {
            if(Rules==null)return null;
            int edge=5000*(frame+1);
            return Rules.Calls.LastOrDefault(e=>e.Time<=edge && e.Time>edge-5000 &&
                (e.Kind=="stop" || e.Kind=="horn" || e.Kind=="signal" || e.Kind=="flag" || e.Kind=="clear" || e.Kind=="wave"))
                ??Rules.Calls.LastOrDefault(e=>e.Time==edge-5000 && (e.Kind=="draw" || e.Kind=="loose"));
        }
    }

    internal sealed partial class RinkBoard
    {
        private static void DrawDuel321(Graphics g,PeriodGame m,Attempt321 a,Func<double,double,PointF> map,bool last)
        {
            var p=m.Squad.First(x=>x.Id==a.Shooter);
            var keeper=m.Squad.First(x=>x.Id==a.Keeper);
            Func<double,double,double> along=(s,x)=>s==0?x:60-x;
            double offset=a.Result=="мимо"?2.1:a.Result=="каркас"?.92:.57;
            var start=map(30,14);
            var release=map(along(a.Side,a.ShotX),14+2.6*a.Lane);
            var goal=map(along(a.Side,57),14+offset*(a.Target==0 && offset>.6?1:a.Target));
            var net=map(along(a.Side,a.Reply=="выкат навстречу"?54.6:55.8),14+.34*a.Target);
            Color team=a.Side==0?HomeColor:AwayColor;
            using(var pen=new Pen(team,3.8f))
            {
                g.DrawBezier(pen,start,map(along(a.Side,37),14),map(along(a.Side,43),14+a.Lane*6),release);
                pen.Color=a.Goal?Color.SeaGreen:Color.DarkOrange;
                pen.EndCap=LineCap.ArrowAnchor;
                if(a.Result!="потеря" && a.Result!="ранний старт")g.DrawLine(pen,release,a.Result=="сейв"?net:goal);
            }
            Action<PointF,MatchPlayer> disc=(pt,skater)=>{
                using(var brush=new SolidBrush(skater.Side==0?HomeColor:AwayColor))
                    g.FillEllipse(brush,pt.X-14,pt.Y-14,28,28);
                Label(g,skater.Jersey.ToString(),13,pt.X-8,pt.Y-9,Color.White,FontStyle.Bold);
            };
            // Number markers sit to either side of the route, even on a short release.
            // Keep the puck and the end of its path at their recorded coordinates.
            var skaterMark=release;
            var goalieMark=net;
            float offsetY=release.Y<net.Y?-17:17;
            skaterMark.Y+=offsetY;
            goalieMark.Y-=offsetY;
            disc(goalieMark,keeper); disc(skaterMark,p);
            var puck=a.Result=="сейв"?net:a.Result=="потеря" || a.Result=="ранний старт"?release:goal;
            g.FillEllipse(Brushes.Black,puck.X-3,puck.Y-3,6,6);
            string result=(a.Voided?"Повтор · ":"")+a.Result;
            Label(g,(a.Series?"СЕРИЯ   "+a.A+" : "+a.B+"    /    Пара "+a.Round:"ШТРАФНОЙ БРОСОК")+"     ·     "+result,
                20,18,358,a.Goal?Color.SeaGreen:Ink,FontStyle.Bold);
            Label(g,p.Name+"    ·    "+a.Move+"    ·    "+(a.Target<0?"левый угол":a.Target>0?"правый угол":"между щитками")+
                "    ·    "+(a.Delay/1000.0).ToString("F2")+" с",16,18,390,team,FontStyle.Regular);
            Label(g,keeper.Name+"    ·    "+a.Reply,16,18,417,a.Side==0?AwayColor:HomeColor,FontStyle.Regular);
            if(last && a.Series && m.DecidingShooter!=null)
                Label(g,"Решающий буллит   ·   "+m.Squad.Single(x=>x.Id==m.DecidingShooter).Name,16,18,445,Ink,FontStyle.Bold);
            else if(!a.Series && !a.Voided)
                Label(g,"Далее   ·   "+Rules321.Dot(m.Rules.Calls.Last(x=>x.Kind=="penaltyShot" && x.Time==a.Time*1000).Dot),
                    15,18,445,Ink,FontStyle.Bold);
        }
    }
}
