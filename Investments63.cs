using System;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        void ReviewWorks63(int t)
        {
            if(Managed(t)) return;
            var a=Accounts[t]; var f=a.Site63;
            if(Nhl82.Is(t) && Day-August(SeasonYear)==2 && SchoolSpent41[t]==0 &&
                Reserve82.Any(p=>p.Team==t && !p.Retired && p.AgeIn(SeasonYear)<23))
            {
                var s=SnapshotFor62(t);
                Revisit62(s);
                var course=Office62(t).Course;
                double free=Math.Min(s.Low,s.Balance-ProtectedFunds(t));
                if(course!=Direction62.Recovery && free>=45)
                    Academy232(Computer232(t),free>110 && (course==Direction62.Rebuild || course==Direction62.Youth)?15:6,true);
            }
            if(a.Work>=0 || Day-f.LastReview<60 || Day-f.LastOrder<235) return;
            int offset=Health.Risk("work/"+BargainingSeed+"/"+t);
            if((Day+offset)%86!=0) return;
            Decide63(t);
        }

        internal int Decide63(int t)
        {
            if(Managed(t) || Accounts[t].Work>=0 || SiteData63(t).LastReview==Day) return -1;
            var a=Accounts[t]; var f=a.Site63;
            f.LastReview=Day;
            var plan=Office62(t); var gm=plan.Manager;
            var s=SnapshotFor62(t);
            if(Nhl82.Is(t))Revisit62(s);
            bool recovery=plan.Course==Direction62.Recovery;
            bool youth=plan.Course==Direction62.Youth || plan.Course==Direction62.Rebuild;
            bool win=plan.Course==Direction62.Cup || plan.Course==Direction62.Playoffs;
            double reserve=Reserve(t)+s.Debt*.3+12+gm.Thrift*.13;
            double room=Math.Min(s.Balance-reserve,Math.Min(s.Low,s.Horizon.Min(y=>y.FreeCash)));
            if(s.Cash17.Calendar!=null)room=Math.Min(room,s.Cash17.Calendar.Free/1e6);
            int pick=-1;
            double best=7+gm.Thrift*.08-gm.Risk*.035;
            string reason="недостаточно свободных средств на три года";
            if(room>8 && !s.Cash17.Danger && s.Cash17.Gap<=Math.Max(0,room*1e6))
            {
                double load=Crowd63(t)/Physical63(t);
                reason="нет выгодного проекта";
                for(int k=0;k<Projects.Length;k++)
                {
                    if(ProjectLimit(t,k)!="" || k==1 && load<.94) continue;
                    if((k==3 || k==Plan63.Build || k==Plan63.Lease) && load<.94) continue;
                    var q=EstimateWork63(t,k);
                    double exposure=(q.Cost+q.Lost+Math.Max(0,q.Monthly)*36)/1e6;
                    if(exposure>room*(.46+.004*gm.Risk)) continue;
                    double value=Math.Min(21,q.Value/5e6)+Math.Min(9,q.Contribution/1e6);
                    int page=Plan63.All[k].Page;
                    if(k==0 && Building(t).Condition<79) value+=2*(83-Building(t).Condition);
                    if(k==1 && a.Plots==a.UsedPlots && load>=.97 && Stage63(t,3)<4) value=14;
                    if(page>=2)
                    {
                        if(recovery) continue;
                        double sport=page==4 ? (youth?29:9)+gm.Youth*.13-14*f.Pipeline :
                            page==3 ? (win?19:11)+s.Injured*3 : (win?23:14)+s.Shallow;
                        value=sport/(1+.85*Stage63(t,k))-exposure*.17;
                        if(page==4 && youth || page==2 && win) value+=6;
                    }
                    if(recovery && (q.Value<=0 || q.Payback>4)) continue;
                    double personal=(Health.Risk("site/"+t+"/"+BargainingSeed+"/"+k)-50)*.16;
                    double score=value+personal;
                    if(score<=best) continue;
                    best=score; pick=k;
                    reason=Projects[k]+" · "+new[]{"стабильность","Кубок","плей-офф","молодёжь","перестройка","оздоровление"}[(int)plan.Course]+" · загрузка "+load.ToString("P0")+
                        " · нагрузка "+ClubMoney86.Plan(t,exposure)+" "+ClubMoney86.Million(t)+" за 3 года";
                }
            }
            if(pick>=0 && !Project232(Computer232(t),pick,true).Applied) return -1;
            if(pick>=0)Record17(t,"проект",reason,Projects[pick]);
            Trace62(t,"Инфраструктура · "+reason);
            return pick;
        }

        // Stress case: reserve all contracted capital during the three-year horizon.
        internal long Stress63(int t,Estimate63 q,Snapshot62 s)
        {
            double baseline=Math.Min(s.Low,s.Horizon.Min(x=>x.FreeCash));
            return (long)(baseline*1e6)-q.Cost-q.Lost-Math.Max(0,q.Monthly)*Math.Max(0,36-q.Days/30);
        }
        internal string Advice63(int t,Estimate63 q,Snapshot62 s)
        {
            if(Stress63(t,q,s)<0) return "Риск нехватки средств. Отложите проект или сократите другие обязательства.";
            if(q.Kind==3 && Crowd63(t)<Physical63(t)*.95) return "Свободных мест хватает. Сначала проверьте спрос и тариф.";
            if(Plan63.All[q.Kind].Page>=2) return "Спортивный эффект. Прямой выручки нет, сохраняйте резерв на содержание.";
            if(q.Value<0) return "За 10 лет затраты могут не вернуться. Проверьте стоимость эксплуатации и спрос.";
            return "При текущем спросе проект покрывает затраты. Снижение посещаемости удлинит окупаемость.";
        }
    }
}
