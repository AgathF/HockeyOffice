using System;
using System.Linq;
using HockeyOffice;

internal static partial class RulesCheck321
{
    static void Lines(Career c)
    {
        double f=Rules321.Edge+Rules321.PuckRadius;
        foreach(int side in new[]{0,1})
        {
            Func<double,double> flip=x=>side==0?x:60-x;
            Func<double,double> norm=x=>side==0?x:60-x;
            Func<double,bool> late=boot=>Rules321.Early(norm(flip(f-10)),norm(flip(f+10)),norm(flip(boot-2)),
                norm(flip(boot+2)),norm(flip(boot-1)),norm(flip(boot+3)),false,false);
            Check(!late(37.49) && !late(37.5) && late(37.51),"both skates, line plane");
            Check(!Rules321.Early(11,58,40,44,41,45,true,false),"backwards control");
            Check(!Rules321.Early(11,58,40,44,41,45,false,true),"deliberate defensive play");
            Check(Rules321.Early(11,58,40,44,41,45,false,false),"deflection");
            var g=Series321.Match(c,0);
            g.Rules=new State321 {Delayed=side,Origin=Rules321.Neutral(side,7)};
            Check(!g.DelayedLine321(5,true,false,false,false) && g.Rules.Delayed<0,"zone empty");
            Check(!g.DelayedLine321(10,false,true,false,false),"successful re-entry");
            g.Rules.Delayed=side;
            var copy=Copy(g);
            Check(copy.DelayedLine321(15,false,true,false,false) && copy.DrawPending,"early touch");
            Check(g.DelayedLine321(15,false,false,false,true)&&g.Score.Sum()==0,"no goal");
        }
    }

    static void Icing(Career c)
    {
        Check(Rules321.Ice(8,58,false,false,false,false,false,5,4),"fast clear");
        Check(Rules321.Ice(29.99,58,false,false,false,false,false,4,4),"tie");
        Check(!Rules321.Ice(30,58,false,false,false,false,false,5,4),"red");
        Check(!Rules321.Ice(8,57,false,false,false,false,false,5,4),"not fully across");
        for(int i=0;i<6;i++) Check(!Rules321.Ice(8,58,i==0,i==1,i==2,i==3,i==4,i==5?3:5,4),"wave "+i);
        var g=Series321.Match(c,4);
        g.Step(45,true);
        g.DrawPending=false;
        var ids=g.HomeIceIds.OrderBy(x=>x).ToArray();
        g.Stop321(45,"проброс",2,0,null,0);
        g.Step(5,true);
        Check(ids.SequenceEqual(g.HomeIceIds.OrderBy(x=>x)) && !g.DrawPending,"icing locks the previous unit");
    }

    static void Penalties(Career c)
    {
        var g=Series321.Match(c,4);
        g.Rules=new State321();
        var u=Units(g);
        Func<int,int,PenaltyVisit> foul=(s,i)=>new PenaltyVisit{Player=u[s][i].Id,Side=s,Reason="подножка"};
        g.Signal321(foul(1,0),10);
        g.Settle321(15,true);
        Check(g.BoxVisits.Count==0 && g.Penalties.Sum()==0 && g.Rules.Pending==null,"delayed goal");
        g.Assess321(foul(1,0),20);
        g.Signal321(foul(1,1),30);
        g.Settle321(35,true);
        g.ReleasePenalty(35,1);
        Check(g.Serving(1,35).Single().Player==u[1][1].Id,"release old minor only");
        g.Assess321(foul(1,2),40);
        g.Assess321(foul(1,3),45);
        Check(g.Serving(1,45).Length==2 && g.BoxVisits.Last().Start==155,"delayed third");
        g.ReleasePenalty(50,1);
        Check(g.BoxVisits.Last().Start==50 && g.Serving(1,50).Length==2,"queue follows release");
        g.Coincide321(60,foul(0,0),foul(1,4));
        Check(!g.Serving(0,60).Any() && g.Serving(1,60).Length==2,"offset pair");
        g.Coincide321(300,foul(0,1),foul(1,1));
        Check(g.Serving(0,300).Length==1 && g.Serving(1,300).Length==1,"4x4");
        // Simultaneous claims for one stoppage must not produce an icing lock plus a second restart.
        var simultaneous=Series321.Match(c,0);
        simultaneous.Rules=new State321();
        simultaneous.Signal321(new PenaltyVisit {Side=1,Player=Units(simultaneous)[1][1].Id,Reason="зацеп"},20);
        simultaneous.Stop321(25,"проброс",1,0,Units(simultaneous)[0][0].Id,0);
        Check(simultaneous.Rules.Locked<0 && simultaneous.Rules.Dot>=7 && simultaneous.Rules.Calls.Count(e=>e.Kind=="stop")==1
            && simultaneous.Rules.Calls.Last().Away==4 && !simultaneous.Stop321(25,"гол",0),"penalty priority over icing");
        var live=Series321.Match(c,3);
        live.Step(5,true);
        int other=1-live.Owner;
        live.Signal321(new PenaltyVisit{Side=other,Player=Units(live)[other][0].Id,Reason="зацеп"},5);
        var copy=Copy(live);
        live.Step(10,true);
        copy.Step(10,true);
        Check(live.ExtraSeconds.Sum()>=5 && Digest(live)==Digest(copy),"6th player and restart");
    }

    static void Review(Career c)
    {
        Check(Rules321.Review(1199999,1200000,false,false,false,false)==null,"before horn");
        Check(Rules321.Review(1200000,1200000,false,false,false,false)!=null &&
            Rules321.Review(1200001,1200000,false,false,false,false)!=null,"horn or later");
        for(int i=0;i<4;i++)
        {
            var g=Series321.Match(c,3);
            g.Rules=new State321();
            var p=g.Squad.First();
            p.Shots++;
            g.ShotLog.Add(new LocatedShot{Shooter=p.Id,Goal=true});
            Check(!g.Review321(15,14300,1200000,p,i==0,i==1,i==2,i==3),"review "+i);
            Check(g.Score.Sum()==0 && p.Shots==0 && !g.ShotLog.Any() && g.Rules.Calls.Single().Time==14300 &&
                g.Rules.Dot==5+(g.PuckY>=14?1:0),"single decision");
        }
    }
}
