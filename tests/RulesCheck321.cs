using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Xml.Serialization;
using HockeyOffice;

internal static partial class RulesCheck321
{
    static int checks;
    static readonly XmlSerializer Xml=new XmlSerializer(typeof(PeriodGame));
    internal static void Check(bool test,string why)
    {
        checks++;
        if(!test) throw new Exception(why);
    }
    static PeriodGame Copy(PeriodGame g)
    {
        using(var m=new MemoryStream())
        {
            Xml.Serialize(m,g);
            m.Position=0;
            return (PeriodGame)Xml.Deserialize(m);
        }
    }
    static string Digest(PeriodGame g)
    {
        return Wire.Hash(string.Join("\n",g.Events)+"|"+Convert.ToBase64String(g.PositionFrames)+"|"+
            Wire.Json().Serialize(g.Rules)+"|"+Wire.Json().Serialize(g.ShotLog)+"|"+Wire.Json().Serialize(g.BoxVisits)+
            "|"+string.Join(",",g.Score)+"|"+string.Join(";",g.Squad.Select(p=>string.Join("/",p.Id,p.Goals,p.Assists,
            p.Shots,p.Saves,p.Against,p.Minutes,p.IceSeconds,p.DrawsTried,p.DrawsWon,p.PowerSeconds,p.KillSeconds))));
    }

    static void Stops(Career c)
    {
        Check(Enumerable.Range(0,9).Select(i=>Rules321.X(i)+"-"+Rules321.Y(i)).Distinct().Count()==9,"nine dots");
        Check(!Rules321.HandPass(0,14,29.99)&&Rules321.HandPass(0,14,30)&&!Rules321.HandPass(1,45,31),"79.2");
        Check(Rules321.Illegal(0,42,45,9)==5 && Rules321.Illegal(1,17,14,9)==3,"high stick mirror");
        Check(Rules321.Worse(1,3,7)==7 && Rules321.Worse(0,6,2)==2,"76.2");
        var g=Series321.Match(c,0);
        g.Rules=new State321();
        var skater=g.Squad.First();
        g.BoxVisits.Add(new PenaltyVisit{Start=0,Released=120,Side=0,Player=skater.Id});
        Check(g.Stop321(0,"сдвиг ворот защитой",1,0,skater.Id,0),"first whistle");
        for(int i=0;i<64;i++) Check(!g.Stop321(0,"гол",0),"repeated whistle");
        Check(g.ClockSeconds==0 && g.BoxVisits.Single().Released==120 && g.Score.Sum()==0 && g.ShotLog.Count==0 &&
            g.Rules.Calls.Count==1 && g.Rules.Locked==0 && g.Rules.Calls[0].Home==4,"stopped clock");
        var copy=Copy(g);
        g.Step(5,true); copy.Step(5,true);
        Check(Digest(g)==Digest(copy)&&g.ClockSeconds==5,"resume whistle");
        var sample=new HashSet<string>();
        for(int i=0;i<28;i++)
        {
            var game=Series321.Match(c,i);
            while(game.NextPeriod()) {}
            foreach(var e in game.Rules.Calls.Where(e=>e.Kind=="stop")) sample.Add(e.Text.Split('→')[0]);
        }
        foreach(string reason in new[]{"фиксация","за бортом","сдвиг","клюшка","рукой","гол","удаление","начало периода"})
            Check(sample.Any(e=>e.Contains(reason)),reason);
    }

    static MatchPlayer[][] Units(PeriodGame g)
    {
        return new[]{0,1}.Select(i=>g.Squad.Where(p=>p.Side==i&&!p.Goalie).Take(5).ToArray()).ToArray();
    }
    static void Draws(Career c)
    {
        var g=Series321.Match(c,0);
        g.Rules=new State321();
        var u=Units(g);
        var centre=u[0][0];
        g.Stop321(0,"начало периода",0);
        g.Warning321(0,centre);
        Check(g.Squad.Sum(x=>x.DrawsTried)==0 && g.DrawPending,"invalid draw");
        g.LegalDraw321(new Random(5),u);
        var first=g.Rules.Calls.Last();
        Check(first.Actor!=centre.Id && first.Other!=centre.Id && g.Carrier==first.Receiver,"replacement");
        for(int i=1;i<=200;i++)
        {
            g.Stop321(i*5,"фиксация вратарём",i%9);
            g.LegalDraw321(new Random(i),u);
            Check(g.Owner==g.Squad.Single(p=>p.Id==g.Rules.Calls.Last().Receiver).Side,"possession");
        }
        Check(g.Rules.Calls.Any(e=>e.Kind=="loose"&&e.Actor!=e.Receiver)&&g.Rules.Calls.Any(e=>e.Kind=="draw"),"loose and clean");
        Check(g.Squad.Sum(x=>x.DrawsTried)==402 && g.Squad.Sum(x=>x.DrawsWon)==201,"draw stats");
    }

    static void Modes(Career c)
    {
        int n=0;
        for(int i=0;i<240;i++)
        {
            var a=Series321.Match(c,i);
            var b=Series321.Match(c,i);
            var d=Series321.Match(c,i);
            while(a.Step(3600)) {}
            while(b.NextPeriod()) {}
            int guard=0;
            bool resumed=false;
            while(d.Step(5,true))
            {
                if(!resumed && d.DrawPending){ d=Copy(d); resumed=true; }
                if(++guard>6000)throw new Exception("hang");
            }
            if(Digest(a)!=Digest(d))
            {
                int first=a.PositionFrames.Zip(d.PositionFrames,(x,y)=>x==y).TakeWhile(x=>x).Count()/48;
                Console.WriteLine("First frame "+first+" at "+(first+1)*5+" boxes "+string.Join(";",a.BoxVisits.Select(v=>v.Player+":"+v.Start+"-"+v.Released))+"\n"+string.Join("\n",a.Events.Take(20)));
            }
            Check(resumed && Digest(a)==Digest(b) && Digest(b)==Digest(d),"fast/period/live seed "+a.Seed+
                " "+a.Events.Zip(d.Events,(x,y)=>x==y?"":x+" != "+y).FirstOrDefault(s=>s!=""));
            var p=a.Squad;
            int wins=p.Sum(x=>x.DrawsWon);
            Check(p.Sum(x=>x.DrawsTried)==wins*2 && wins==a.Rules.Calls.Count(e=>e.Kind=="draw"||e.Kind=="loose"),"team draws");
            var log=a.Rules.Calls;
            Check(log.Zip(log.Skip(1),(x,y)=>x.Time<=y.Time).All(equal=>equal),"event order "+a.Seed+" "+
                string.Join(",",log.Zip(log.Skip(1),(x,y)=>x.Time<=y.Time?"":x.Kind+x.Time+">"+y.Kind+y.Time).Where(v=>v!="")));
            Check(log.Where(e=>e.Kind=="stop" || e.Kind=="flag").All(e=>a.Events.Contains(MatchPlayer.Clock(e.Time/1000).PadLeft(5,'0')+"   "+e.Text)),
                "consistent whistle time "+a.Seed);
            Check(a.FrameCount*5==a.ClockSeconds && a.LooseSeconds+a.ControlSeconds.Sum()==a.ClockSeconds,"clock");
            Check(a.Score.Sum()==p.Sum(x=>x.Goals)+(a.Shootout?1:0) && p.Sum(x=>x.Shots)==p.Sum(x=>x.Saves+x.Goals),"totals");
            if(a.Stage>=2) Check(!a.Shootout,"playoff");
            Check(a.Squad.Sum(x=>x.Minutes)>=a.BoxVisits.Sum(v=>v.Minutes) &&
                a.Squad.Sum(x=>x.Against)+a.EmptyNetGoals.Sum()==a.Squad.Sum(x=>x.Goals),"penalties/goalies "+a.Seed);
            Check(a.Rules.Attempts.Count(x=>x.Series && x.Deciding)==(a.Shootout?1:0) &&
                a.Rules.Attempts.All(x=>x.Shooter!=null && x.Keeper!=null && x.Delay>0 && x.Target>=-1 && x.Target<=1),
                "duel trajectory and attribution "+a.Seed);
            var loaded=Saves.ReadOfficial41(Saves.PackOfficial41(a));
            Check(Digest(a)==Digest(loaded),"HS41 restore");
            n++;
        }
        Console.WriteLine("PASS "+n+" triples, replay, clock and scoring");
    }

    public static void Main(string[] args)
    {
        checks=0;
        var c=Career.New(0,42191);
        Stops(c);
        Draws(c);
        Lines(c); Icing(c); Penalties(c); Review(c);
        Attempt(c); Overtime(c); Series(c); Public321(c);
        Modes(c);
        Console.WriteLine("PASS rules checks="+checks);
    }
}
