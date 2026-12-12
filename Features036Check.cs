using System;
using System.Linq;

namespace HockeyOffice
{
    static partial class Check
    {
        static void Check036(){
            var career=Career.New(0);
            var unique=ForeignQuota.Unique(career.Players.Where(x=>x.Team>=0)).ToArray();
            Expect(career.Players.Count==unique.Length+AgentData.Rows.Count(r=>r.Value[13]=="0") && unique.Length==557 && unique.Count(x=>PlayerModel.Stats.Contains(x.Id))==550,"unique statistical coverage");
            Expect(PlayerModel.Stats.SelectMany(g=>g).All(r=>r.Length==24 && int.Parse(r[2])>0),"season fields");
            Expect(PlayerModel.Stats.All(g=>g.Select(r=>r[1]).Distinct().Count()==g.Count() && g.Select(r=>r[12]).Distinct().Count()==1),"unambiguous player seasons");
            Expect(PlayerModel.Notes.All(g=>unique.Any(p=>p.Id==g.Key)&&g.All(r=>r.Length==4&&r[3].StartsWith("https://"))),"traceable player notes");
            foreach(var p in unique){
                Expect(p.Overall==People.Rating(p.Position,p.Attributes)&&p.Ceiling>=p.Overall,"skill consistency "+p.Name);
                Expect(PlayerModel.Stats.Contains(p.Id)||PlayerModel.Notes[p.Id].Any(x=>x[1]=="reserve"),"explicit fallback "+p.Name);
            }
            Expect(unique.GroupBy(p=>p.Position).All(g=>g.Any(p=>p.Overall>=86)&&g.Any(p=>p.Overall<75)),"positional spread");
            Expect(unique.Select(p=>p.Discipline).Distinct().Count()>30 && unique.Select(p=>p.Contact).Distinct().Count()>55,"individuality");
            Expect(career.Players.Single(p=>p.Id=="lis").Leadership>=80,"leadership evidence");
            Expect(career.Players.Where(x=>x.Team<0).Select(p=>p.Contact).Distinct().Count()>=5 && career.Players.Where(p=>p.Team<0).All(p=>AgentData.Rows.ContainsKey(p.Id)),"real agent profiles");
            var rng=new Random(7204);
            var counts=new int[2];var major=new int[2];var minutes=new int[2];var cases=new int[2];var days=new int[2];
            for(int i=0;i<2;i++){
                var skaters=Enumerable.Range(1,5).Select(n=>new MatchPlayer{Id="p"+n,Name="p"+n,Side=0,
                    FoulRisk=50,Contact=55,Roughness=i==0?18:75,Temper=35}).ToArray();
                var target=new MatchPlayer{Id="target",Name="target",Side=1};
                var m=new PeriodGame{Home=0,Away=1};m.Squad.AddRange(skaters);m.Squad.Add(target);
                var rivals=new[]{target};
                for(int trial=0;trial<25000;trial++){
                    m.CheckContact(120,rng,skaters,0,rivals);
                    if(m.BoxVisits.Count>0){
                        var visit=m.BoxVisits.Single();counts[i]++;minutes[i]+=visit.Minutes+visit.Misconduct;
                        if(visit.Minutes==5)major[i]++;
                        Expect(visit.Impact==0||visit.Opponent==target.Id,"opposing side");
                        m.BoxVisits.Clear();m.Events.Clear();
                    }
                    var incident=new PenaltyVisit{Opponent=target.Id,Player="p1",Start=120,Impact=3,Reason="Test"};
                    var injury=Health.ContactDraw(rng,incident,skaters[0].Roughness,50,0);
                    if(injury!=null){cases[i]++;days[i]+=injury.ReturnDay-1;Expect(injury.OpponentId=="p1"&&injury.IncidentSecond==120,"injury trail");}
                }
            }
            Expect(major[1]>major[0]&&minutes[1]>minutes[0]&&cases[1]>cases[0]&&days[1]>days[0],"rough contact effects");
            Expect(Health.ContactProbability(0,95,95)==0 && Health.ContactProbability(3,50,50)>Health.ContactProbability(1,50,50),"danger tiers");
            Expect(new Player{Discipline=90,Roughness=22,FightTendency=20}.FoulRisk<new Player{Discipline=30,Roughness=22,FightTendency=20}.FoulRisk,"discipline impact");
            Console.WriteLine("0.36: 25000 attempts each, low/high roughness. Calls {0}/{1}, majors {2}/{3}, PIM {4}/{5}. Matched major contacts: injuries {6}/{7}, absence days {8}/{9}.",
                counts[0],counts[1],major[0],major[1],minutes[0],minutes[1],cases[0],cases[1],days[0],days[1]);
            var before=career.Players.First(x=>x.Id=="aim");before.Attributes[1]++;int value=before.Attributes[1];
            career.ApplyPlayerModel();Expect(before.Attributes[1]==value,"no double upgrade");
        }
    }
}
