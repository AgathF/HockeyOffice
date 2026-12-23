using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    internal static partial class Rules321
    {
        internal const int Rounds=3, RegularEnd=3900, PlayoffPeriod=1200;
        internal const double Premature=.007, EarlyKeeper=.016, BreakawayFoul=.26;
        internal static bool Decided(int a,int b,int x,int y)
        {
            if(x>=Rounds && y>=Rounds) return x==y && a!=b;
            return a>b+Rounds-y || b>a+Rounds-x;
        }
        internal static int NextSide(int first,int count)
        {
            return (first+count+(count>=Rounds*2?1:0))%2;
        }
        internal static string Outcome321(double shot,double chance,bool early,bool keeper,int errors)
        {
            if(early)return "ранний старт";
            if(shot<chance)return "гол";
            if(keeper)return errors>=2?"присуждён гол":"ранний выход";
            double miss=(shot-chance)/(1-chance);
            return miss<.68?"сейв":miss<.84?"мимо":miss<.94?"каркас":"потеря";
        }
    }

    public partial class MatchPlayer
    {
        [XmlAttribute, System.ComponentModel.DefaultValue(0)] public int Duel321,Read321;
    }

    // Public trail for the in-game opportunity and for the post-game series.
    public sealed class Attempt321
    {
        internal double ShotChance;
        [XmlAttribute] public bool Series,Voided,Goal,Deciding;
        [XmlAttribute] public int Time,Side,Round,A,B,ShotX,Lane,Target,Delay;
        [XmlAttribute] public string Shooter,Keeper,Move,Reply,Result;
    }

    public sealed partial class State321
    {
        public List<Attempt321> Attempts=new List<Attempt321>();
        [XmlAttribute] public int First=-1,HomeOT,AwayOT,PrevH,PrevA;
    }

    public partial class PeriodGame
    {
        private void OffsetOT321(int t)
        {
            foreach(var a in Serving(0,t).Where(v=>v.Minutes==2))
            {
                var b=Serving(1,t).FirstOrDefault(v=>v.Minutes==2 && v.Start==a.Start);
                if(b==null)continue;
                a.Coincidental=b.Coincidental=true;
                foreach(var p in Squad.Where(p=>p.Id==a.Player || p.Id==b.Player))
                    p.FightUntil=Math.Max(p.FightUntil,a.Released);
            }
        }

        internal void StrengthOT321(int t,int a,int b,bool stop)
        {
            if(Stage>=2)
            {
                rules.HomeOT=5-a;
                rules.AwayOT=5-b;
            }
            else if(t==3600 || stop || rules.HomeOT==0)
            {
                rules.HomeOT=3+Math.Max(0,b-a);
                rules.AwayOT=3+Math.Max(0,a-b);
            }
            else
            {
                rules.HomeOT=Math.Min(5,rules.HomeOT+Math.Max(0,rules.PrevH-a));
                rules.AwayOT=Math.Min(5,rules.AwayOT+Math.Max(0,rules.PrevA-b));
            }
            rules.PrevH=a;
            rules.PrevA=b;
        }

        internal bool Eligible321(MatchPlayer p,int t)
        {
            return !p.Dismissed && p.FightUntil<=t && !BoxVisits.Any(v=>v.Player==p.Id && v.Released>t);
        }

        internal MatchPlayer Choose321(int side,int time,bool series,bool keeper)
        {
            bool north=series && Nhl82.Is(Home);
            if(north && !keeper)return Shooter82(side,time);
            var pool=Squad.Where(p=>p.Side==side && p.Goalie==keeper &&
                (north?EligibleShootout82(p,time):Eligible321(p,time)));
            if(north && keeper)
            {
                var previous=rules.Attempts.LastOrDefault(a=>a.Series && a.Side!=side);
                var retained=previous==null?null:pool.FirstOrDefault(p=>p.Id==previous.Keeper);
                if(retained!=null)return retained;
                // Forced removal only. Keep the substitute for subsequent shots.
            }
            if(series && !keeper)
            {
                var used=rules.Attempts.Where(a=>a.Series && !a.Voided && a.Side==side).Select(a=>a.Shooter).ToList();
                if(used.Count<Rules321.Rounds)pool=pool.Where(p=>!used.Contains(p.Id));
            }
            if(keeper && !series)return pool.LastOrDefault(p=>p.Played)??pool.FirstOrDefault();
            return pool.OrderByDescending(p=>p.Goalie?p.KeeperRating*.45+p.Duel321*.55:
                p.AttackSkill*.4+p.Duel321*.55+p.PuckControl*.05-.05*p.Wear)
                .ThenBy(p=>p.Id,StringComparer.Ordinal).FirstOrDefault();
        }

        internal static Attempt321 Try321(Random rng,MatchPlayer p,MatchPlayer k,int t,int round,bool series,int errors,bool warned,
            EpisodeModel32 model=null)
        {
            int lane=rng.Next(3)-1, target=rng.Next(3)-1;
            double technique=p.Duel321>0?p.Duel321:p.AttackSkill;
            double keeping=k.Duel321>0?k.Duel321:k.KeeperRating;
            int delay=rng.Next(900,1850);
            int shotX=rng.Next(49,56);
            double decisive=series?keeping: k.Read321>0?k.Read321:keeping;
            double chance=Math.Max(.08,Math.Min(.72,.32+.005*(technique-decisive)+.002*(p.PuckControl-k.Positioning)
                +.0015*(p.Release-k.KeeperRating)+.004*(shotX-52)-.00002*(delay-1300)));
            if(model!=null) chance=model.Solo(p,k,series,target,chance,technique,decisive);
            bool early=!warned && rng.NextDouble()<Rules321.Premature;
            bool outEarly=rng.NextDouble()<Rules321.EarlyKeeper;
            string result=Rules321.Outcome321(rng.NextDouble(),chance,early,outEarly,errors);
            bool anticipates=rng.NextDouble()<Math.Max(.12,Math.Min(.85,.45+.009*(decisive-75)));
            string move=lane<0?"финт влево":lane>0?"финт вправо":"прямой выход";
            bool glove=((p.Side==0?target:-target)>0)==(k.Grip321=="L");
            string reply=outEarly?"покинул площадь рано":anticipates?(target==0?"сводит щитки":
                k.Grip321!="L" && k.Grip321!="R"?"закрывает угол":
                glove?"ловушка":"блин"):"выкат навстречу";
            return new Attempt321 { ShotChance=chance,Series=series,Time=t,Side=p.Side,Shooter=p.Id,Keeper=k.Id,
                Round=round,Move=move,Reply=reply,Result=result,Delay=delay,ShotX=shotX,Lane=lane,Target=target,
                Goal=result=="гол"||result=="присуждён гол",Voided=result=="ранний старт"||result=="ранний выход" };
        }

        internal string Caption321(Attempt321 a)
        {
            string target=a.Target==0?"между щитками":a.Target<0?"левый угол":"правый угол";
            string title=a.Series?"Б"+a.Round:"Штрафной бросок";
            return (a.Voided?"Повтор · ":"")+title+" · "+Club(a.Side)+" · "+
                Squad.First(p=>p.Id==a.Shooter).Name+" — "+a.Result+" · "+a.Move+" · "+target+
                " · "+Squad.First(p=>p.Id==a.Keeper).Name+" · "+a.Reply+
                (a.Series?" ("+a.A+":"+a.B+")":"");
        }

        internal void Post321(Attempt321 a,MatchPlayer p,MatchPlayer k)
        {
            var last=rules.Attempts.LastOrDefault(v=>v.Series);
            a.A=last==null?0:last.A;
            a.B=last==null?0:last.B;
            rules.Attempts.Add(a);
            if(a.Series && a.Goal && !a.Voided)
            {
                if(a.Side==0)a.A++; else a.B++;
            }
            if(a.Series) Events.Add(Caption321(a));
            else Event(a.Time,Caption321(a));
            var e=Note321(a.Voided?"repeat":a.Series?"series":"penaltyShot",a.Time,null,a.Side,p.Id,k.Id);
            e.Text=Caption321(a);
            e.X=(int)Forward(a.Side,a.ShotX)*100;
            e.Y=1400+a.Lane*260;
            if(a.Voided || a.Series)return;
            p.Played=k.Played=true;
            if(a.Goal || a.Result=="сейв")
            {
                p.Shots++;
                ShotLog.Add(new LocatedShot { Side=a.Side,Second=a.Time,Shooter=p.Id,Keeper=k.Id,
                    X=e.X/100.0,Y=e.Y/100.0,Zone=2,Goal=a.Goal,Chance=a.ShotChance });
                if(a.Goal)
                {
                    p.Goals++; k.Against++; Score[a.Side]++;
                    Event(a.Time,Score[0]+":"+Score[1]+"   "+Club(a.Side)+" · "+p.Name+" · со штрафного");
                }
                else k.Saves++;
            }
            Stop321(a.Time,a.Goal?"гол":"штрафной не реализован",
                a.Goal?(a.Time>=3600?-1:0):End321(1-a.Side),a.Side,p.Id);
            e.Dot=rules.Dot;
        }

        enum AttemptResult14 { Completed, NoShooter, NoKeeper }

        private AttemptResult14 Attempt321At(int side,int t,int round,bool series,Random rng)
        {
            var p=Choose321(side,t,series,false);
            if(p==null)return AttemptResult14.NoShooter;
            var k=Choose321(1-side,t,series,true);
            if(k==null)return AttemptResult14.NoKeeper;
            bool north=series && Nhl82.Is(Home);
            var previous=north?rules.Attempts.LastOrDefault(a=>a.Series && a.Side==side):null;
            if(previous!=null && previous.Keeper!=k.Id)Substitution14(k,previous.Keeper,t);
            int errors=0;
            bool warned=false;
            while(true)
            {
                var a=Try321(rng,p,k,t,round,series,errors,warned,Experiment32?Episodes32:null);
                if(north && a.Result=="присуждён гол")
                {
                    // NHL 24.4 / 84.4: repeat this shot against the alternate.
                    a.Voided=true;a.Goal=false;a.Result="третий ранний выход";
                    Post321(a,p,k);
                    k.Minutes+=20;k.Dismissed=true;
                    Note321("ejectionSO",t,"Третий ранний выход · "+k.Name+" удалён до конца матча",k.Side,k.Id);
                    var next=Choose321(k.Side,t,true,true);
                    if(next==null)return AttemptResult14.NoKeeper;
                    Substitution14(next,k.Id,t);
                    k=next;errors=0;
                    continue;
                }
                Post321(a,p,k);
                if(a.Result=="ранний старт")warned=true;
                else if(a.Result=="ранний выход")
                {
                    if(++errors==2)
                    {
                        k.Minutes+=10; Event(t,"Вратарь · второе нарушение · 10 мин");
                        if(north)
                        {
                            var server=Squad.Where(q=>q.Side==k.Side && !q.Goalie && EligibleShootout82(q,t) &&
                                !rules.Attempts.Any(s=>s.Series && s.Shooter==q.Id))
                                .OrderBy(q=>q.Duel321).ThenBy(q=>q.Id,StringComparer.Ordinal).FirstOrDefault();
                            if(server!=null)Note321("serveSO",t,server.Name+" отбывает штраф вратаря",k.Side,server.Id,k.Id);
                        }
                    }
                }
                else
                {
                    if(a.Result=="присуждён гол"){k.Minutes+=20;k.Dismissed=true;}
                    return AttemptResult14.Completed;
                }
            }
        }

        void Substitution14(MatchPlayer next,string previous,int t)
        {
            Note321("keeperSO",t,Club(next.Side)+" · вынужденная замена вратаря · "+next.Name,
                next.Side,next.Id,previous);
        }

        internal bool Breakaway321(int t,int side,string offender,Random rng)
        {
            if(Choose321(side,t,false,false)==null || Choose321(1-side,t,false,true)==null)return false;
            Note321("award",t,"Свисток · срыв выхода один на один → штрафной бросок",side,Carrier,offender);
            return Attempt321At(side,t,1,false,rng)==AttemptResult14.Completed;
        }

        internal bool ResolveShootout()
        {
            if(Stage>=2)throw new InvalidOperationException("Серия в плей-офф запрещена");
            if(!Shootout)
            {
                Shootout=true;
                if(Nhl82.Is(Home))
                {
                    rules.First=BenchProfile[0]==1?1:0;
                    Events.Add("Серия · выбор хозяев · начинает "+Club(rules.First)+" · по три попытки");
                }
                else
                {
                    int coin=Interval(3900).Next(2);
                    rules.First=BenchSkill[coin]>=65?coin:1-coin;
                    Events.Add("Серия · жребий у "+Club(coin)+" · начинает "+Club(rules.First)+" · по три попытки");
                }
            }
            int[] n={0,0};
            foreach(var a in rules.Attempts) if(a.Series && !a.Voided)n[a.Side]++;
            int count=n[0]+n[1];
            int side=Nhl82.Is(Home)?(rules.First+count)%2:Rules321.NextSide(rules.First,count);
            var result=Attempt321At(side,3900,1+count/2,true,Interval(3905+count*5));
            if(result!=AttemptResult14.Completed)
            {
                // No eligible participant at all, not a miss or one declined shot.
                bool shooter=result==AttemptResult14.NoShooter;
                int loser=shooter?side:1-side;
                Forfeit=true;
                Score[1-loser]++;
                Note321("forfeitSO",3900,"Технический результат · "+Club(loser)+
                    (shooter?" · нет допущенного исполнителя":" · нет допущенного вратаря"),loser);
                return true;
            }
            n[side]++;
            var last=rules.Attempts.Last();
            if(!Rules321.Decided(last.A,last.B,n[0],n[1]))return false;
            int winner=last.A>last.B?0:1;
            var decision=rules.Attempts.Last(a=>a.Series && a.Goal && !a.Voided && a.Side==winner);
            decision.Deciding=true;
            var scorer=Squad.Single(p=>p.Id==decision.Shooter);
            scorer.WinningShootout=true;
            DecidingShooter=scorer.Id;
            Score[winner]++;
            Events.Add("Решающий буллит · "+scorer.Name+" · Б"+decision.Round+" · серия "+last.A+":"+last.B);
            return true;
        }
    }
}
