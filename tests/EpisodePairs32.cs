using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using HockeyOffice;

internal static class EpisodePairs32
{
    // Reset each scenario from one roster. Only synthetic changes in memory are made here.
    sealed class Sample
    {
        internal readonly MatchPlayer Passer, Receiver, Keeper, Check;
        internal readonly EpisodeModel32 M;
        internal readonly PeriodGame G;
        internal readonly MatchPlayer[] Unit;
        internal Sample(Career c,string hand="L",string glove="L",string map="3?0???",
            int receive=75,int passing=75,int freeze=75,int lateral=75,int faceoff=75,int rebound=75,string passerHand="L")
        {
            G=Series321.Match(c,0);
            Unit=G.Squad.Where(p=>p.Side==0 && !p.Goalie && !p.Defender).Take(3)
                .Concat(G.Squad.Where(p=>p.Side==0 && p.Defender).Take(2)).ToArray();
            Passer=Unit[0]; Receiver=Unit[1];
            Check=G.Squad.First(p=>p.Side==1 && p.Defender);
            Keeper=G.Squad.First(p=>p.Side==1 && p.Goalie);
            foreach(var p in G.Squad)
            {
                var player=c.Players.Single(x=>x.Id==p.Id);
                var v=player.Profile31;
                v.Points=Enumerable.Repeat((byte)75,p.Goalie?20:28).ToArray();
                v.PriorMask=0;
                if(p.Goalie) v.Catches=glove;
                else v.Shoots=p==Receiver?hand:p==Passer?passerHand:"L";
                if(p==Receiver)
                {
                    v.Map=map; v.Points[v.Find("reception").Index]=(byte)receive; v.Points[v.Find("faceoff").Index]=(byte)faceoff;
                    p.FaceoffRating=faceoff;
                }
                if(p==Passer) v.Points[v.Find("passing").Index]=(byte)passing;
                if(p==Keeper)
                {
                    v.Points[0]=91; v.Points[1]=59;
                    v.Points[5]=(byte)rebound; v.Points[6]=(byte)freeze; v.Points[v.Find("g_lateral").Index]=(byte)lateral;
                }
                p.PassSkill=p.Support=75;
                p.LaneReading=p.Skating=p.Strength=p.DefenceSkill=p.PuckControl=75;
                p.Wear=0;
            }
            M=new EpisodeModel32(c,G,true);
            M.Counts[0]=M.Counts[1]=5;
            if(M[Receiver].Hand!=hand || M[Keeper].Hand!=glove) throw new Exception("side not available for fixture");
        }
        internal double Pass(int slot=0,bool weight=false,bool mirror=false)
        {
            Passer.X=42;
            Passer.Y=mirror?4:24;
            double select;
            double completion=M.Pass(Passer,Receiver,Check,48,mirror?24:4,.4,false,slot,.8,out select);
            return weight?select:completion;
        }
        internal ShotEstimate32 Shot(bool mirror=false,bool afterPass=true)
        {
            return M.Shot(Receiver,Keeper,48,mirror?24:4,1,mirror?4:24,afterPass,false,.09,75,75);
        }
        internal double Draw(double y)
        {
            return M.DrawPower(Receiver,y,PeriodGame.DrawPower321(Receiver,y<14));
        }
    }

    internal static void Run(string dir)
    {
        var c=Career.New(0,42191); c.CompareOnly418=true;
        var a=new Sample(c);
        var b=new Sample(c,hand:"R");
        var mirror=new Sample(c,hand:"R",glove:"R",map:"0?3???",passerHand:"R");
        var other=new Sample(c,glove:"R");
        var universal=new Sample(c,map:"3?3???");
        using(var file=new StreamWriter(Path.Combine(dir,"pairs.csv"),false,new UTF8Encoding(false)))
        {
            file.WriteLine("case;first;second;secondMinusFirst;expected");
            void Pair(string key,double x,double y,int sign)
            {
                if(sign==0?Math.Abs(x-y)>1e-10:sign*(y-x)<=0) throw new Exception(key+" "+x+" / "+y);
                file.WriteLine(string.Join(";",key,x.ToString("F8",CultureInfo.InvariantCulture),
                    y.ToString("F8",CultureInfo.InvariantCulture),(y-x).ToString("F8",CultureInfo.InvariantCulture),sign));
            }
            Pair("wall_R_L",b.Pass(),a.Pass(),1);
            Pair("one_timer_weight_L_R",a.Pass(0,true),b.Pass(0,true),1);
            Pair("one_timer_chance_L_R",a.Shot().Adjusted,b.Shot().Adjusted,1);
            Pair("no_pass_L_R",a.Shot(false,false).Adjusted,b.Shot(false,false).Adjusted,0);
            Pair("xg_same_location_L_R",a.Shot().Xg,b.Shot().Xg,0);
            Pair("mirrored_pass",a.Pass(),mirror.Pass(2,false,true),0);
            Pair("mirrored_shot",a.Shot().Adjusted,mirror.Shot(true).Adjusted,0);
            Pair("glove_L_R",a.Shot().Adjusted,other.Shot().Adjusted,-1);
            Pair("centre_dot",a.Draw(14),b.Draw(14),0);
            Pair("side_dot",a.Draw(7),b.Draw(7),-1);
            Pair("mirrored_dot",a.Draw(7),b.Draw(21),0);
            Pair("unfamiliar_natural",a.Pass(2),a.Pass(0),1);
            Pair("universal",universal.Pass(0),universal.Pass(2),0);
            Pair("passing_60_90",new Sample(c,passing:60).Pass(),new Sample(c,passing:90).Pass(),1);
            Pair("reception_60_90",new Sample(c,receive:60).Pass(),new Sample(c,receive:90).Pass(),1);
            Pair("draw_60_90",new Sample(c,faceoff:60).Draw(14),new Sample(c,faceoff:90).Draw(14),1);
            Pair("lateral_60_90",new Sample(c,lateral:60).Shot().Adjusted,new Sample(c,lateral:90).Shot().Adjusted,-1);
            var low=new Sample(c,freeze:60,rebound:60);
            var high=new Sample(c,freeze:90,rebound:90);
            Pair("freeze_60_90",low.M.Freeze(low.Keeper,.4),high.M.Freeze(high.Keeper,.4),1);
            Pair("deflect_60_90",low.M.Deflect(low.Keeper,.4),high.M.Deflect(high.Keeper,.4),1);
            var two=a.Unit.Where(p=>p.Defender).ToArray();
            if(two.Any(p=>a.M[p].Hand!="L")) throw new Exception("left pair");
            Pair("two_left_defenders",SpecialPlan32.Job(a.M[two[0]],3,5,true,true,0),
                SpecialPlan32.Job(a.M[two[1]],4,5,true,true,0),0);
            foreach(bool power in new[]{true,false}) foreach(bool overload in new[]{true,false})
            foreach(int n in power ? new[]{4,5}:new[]{3,4})
            {
                var unit=a.Unit.Take(n-2).Concat(two).ToArray();
                var plan=SpecialPlan32.Best(a.M,unit,power,overload);
                if(!plan.OrderBy(p=>p.Id).SequenceEqual(unit.OrderBy(p=>p.Id)) ||
                   plan.Where((p,i)=>p.Defender!=unit[i].Defender).Any())
                    throw new Exception("PP/PK roster changed");
            }
            var invalid=new LocatedShot{Side=0,Goal=true};
            a.M.Forecasts.Add(invalid,a.Shot());
            a.G.ShotLog.Add(new LocatedShot{Side=0,Goal=true,Empty=true});
            a.M.Finish();
            if(a.M.Totals.Cast<EpisodeTotals32>().Sum(t=>t.Shots)!=0) throw new Exception("excluded shots");
        }
        Console.WriteLine("PASS 20 paired cases, 8 special units and excluded shots");
    }
}
