using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // Private application estimate. Only the August registration books any cash.
    public sealed class Entry21
    {
        [XmlAttribute] public long Total,Media,Base,Gate;
        [XmlAttribute] public bool Requested,Approved;
        [XmlAttribute] public string Reason;
        public long[] Net,Stress;
        internal long Region=>Total*40/100;
        internal long Loan=>Total/4;
        internal long Owner=>Total-Region-Loan;
    }

    public partial class Career
    {
        internal const string Terms21="Для поддержки нужен индекс от 75. Спорт даёт 20%, включая сыгранные сезоны до старта карьеры. "+
            "За сезон в КХЛ принимают не больше одного клуба. При нехватке гарантий регион покроет 40%, владелец 35%. "+
            "Остальные 25% — заём КХЛ до 250 млн ₽ под 0%. Четыре платежа в июле со второго по пятый сезон. "+
            "Расчёт обновится 1 августа. До регистрации деньги не поступят.";

        internal static bool Rating21(Verdict7 v)=>v.Seasons72>0 && v.Index72>=75;

        bool Eligible21(Verdict7 v,bool allowWithdrawal)
        {
            int t=v.Team;
            if(!Active65 || !Dynamic7 || !Lower7(t) || Suspended16(t) || Case20(t)!=null)return false;
            var f=File7(t);
            // The opening rating can fall before the deadline. Keep withdrawal available.
            return allowWithdrawal && f.Support21 || f.Independent && LinkFor73(t)==null && Rating21(v);
        }

        internal bool CanChangeSupport23(Verdict7 v)=>Review7Now?.Stage!=4 &&
            Date<=new DateTime(SeasonYear+1,3,1) && Eligible21(v,true);

        void ApplyAI21(Verdict7 v)
        {
            if(Managed(v.Team) || !Eligible21(v,false))return;
            var f=File7(v.Team);
            v.Offered=f.Wants=f.Support21=true;
        }

        static long Market21(int t)=>t<Registry7.First?Terms65.All[t].Core:Registry7.Budget(t)*Million;
        // A separate regional advertising contract with a demand-based ceiling. Existing adverts stay intact.
        static long Media21(int potential)=>Math.Min(120*Million,Math.Max(0,potential)*16000L);
        static int Maturity21(int year,int index)=>Terms65.Due(year+1+index,11,15);

        Entry21 Forecast21(Verdict7 v,bool requested)
        {
            int t=v.Team;
            var p=Terms65.All[t];
            var x=v.Finance16;
            var q=new Entry21{Requested=requested};
            if(v.Funds>=v.Plan){q.Reason="План уже покрыт. Заём не нужен.";return q;}
            if(!Rating21(v))
            {
                q.Reason=v.Seasons72==0?"Для поддержки нужен хотя бы один сыгранный сезон за последние три года.":"Для поддержки нужен индекс от 75.";
                return q;
            }
            if(FundDebt16(t)>0 || x.Late>0 || x.Crisis || !x.PlanOk || Case20(t)!=null)
            {
                q.Reason="Сначала закройте просрочки, прежний заём и урегулируйте финансовые нарушения.";
                return q;
            }
            int y=SeasonYear+1;
            q.Base=Market21(t);
            q.Media=Media21(v.Potential);
            // Do not count ticket projections as guaranteed receipts. Apply
            // the downside to all turnover, excluding opening cash and capital.
            q.Gate=Math.Min(v.Receipts,Math.Max(0,v.Potential)*(long)p.Ticket*34*65/100);
            long turnover=v.Funds-x.Carry+q.Media+q.Gate;
            // The new ad contract only starts after admission. Size the request
            // against today's documented gap, never against a failed stress test.
            q.Total=v.Plan-v.Funds;
            q.Net=new long[3];q.Stress=new long[3];
            q.Net[0]=x.Carry+turnover+q.Total-v.Plan;
            q.Stress[0]=x.Carry+turnover*80/100+q.Total-v.Plan;
            // After the transition year the ordinary backing replaces the VHL
            // amount. No opening cash, grants or unsigned sponsorship renewals.
            for(int i=1;i<3;i++)
            {
                var schedule=p.Plan(y+i,false,-1,Enumerable.Empty<Terms65>(),q.Base-p.Region);
                SplitLeague16(schedule);
                foreach(var d in Accounts[t].Retail6.Deals)Terms65.Sponsor(schedule,t,y+i,d);
                long revenue=schedule.Where(b=>b.Value>0).Sum(b=>b.Value)+q.Media+q.Gate;
                long committed=OtherPayroll[t]*Million+ContractsOf41(t).Sum(player=>Rate18(player,y+i));
                long payroll=Math.Max(committed,Math.Max(KhlRules41.Floor(y+i)*Million,KhlRules41.Ceiling(y+i)*55*Million/100));
                long current=Math.Max(v.Future,Math.Max(v.Floor,KhlRules41.Ceiling(y)*55*Million/100));
                long siteDelta=AnnualSiteCost63(t,August(y+i),August(y+i+1))-AnnualSiteCost63(t,August(y),August(y+1));
                long cost=v.Plan-x.Next+siteDelta+(payroll-current)*(10000+p.Bps)/10000+Terms65.Part(q.Loan,4,i-1);
                if(committed>KhlRules41.Ceiling(y+i)*Million)q.Reason="Будущие оклады превышают потолок КХЛ.";
                q.Net[i]=revenue-cost;q.Stress[i]=revenue*80/100-cost;
            }
            if(q.Loan<=0)q.Reason="Недостаточная сумма для займа.";
            else if(q.Loan>FundMax16 || q.Loan>Fund16.Free)q.Reason="Для займа недостаточно свободного лимита фонда КХЛ.";
            else if(q.Region+q.Owner>q.Base*3/4)q.Reason="Запрос превышает возможности региона и владельца.";
            else if(q.Net.Any(z=>z<0))q.Reason="После перехода доходы не покрывают расходы и возврат займа.";
            else if(q.Stress.Any(z=>z<0))q.Reason="При падении выручки на 20% прогнозируется дефицит.";
            return q;
        }

        void Consider21(Verdict7 v,Application7 f,bool sportingReady,List<string> issues,List<string> action)
        {
            if(!Active65 || !Dynamic7 || !Lower7(v.Team) || v.Finance16==null)return;
            var q=v.Entry=Forecast21(v,f.Wants && f.Support21);
            if(!q.Requested || v.Ready)return;
            if(q.Reason!=null){issues.Add(q.Reason.TrimEnd('.'));return;}
            if(!sportingReady || !IndependentReady73(v.Team))
            {
                issues.Add("поддержка не отменяет требования к клубу, арене и собственному составу");
                return;
            }
            q.Approved=true;v.Ready=true;v.Conditional=false;
            issues.Clear();action.Clear();
            issues.Add("пройдена проверка с поддержкой перехода");
            action.Add("Сохраните самостоятельность, состав и финансовое покрытие до 1 августа");
        }

        // Re-evaluate the exact field before closing the old year. Never rely
        // on a preview made by the UI and never charge an unsuccessful bid.
        bool Confirm21(Review7 r,int t)
        {
            var v=r.Cases.FirstOrDefault(z=>z.Team==t);
            if(Case20(t)!=null)return false;
            if(v?.Entry?.Approved!=true)return true;
            var live=Evaluate7(t);
            if(!live.Ready || !live.Offered || !File7(t).Support21)return false;
            v.Entry=live.Entry;
            return true;
        }

        void Register21(int t,Review7 prior)
        {
            var q=prior?.Cases.FirstOrDefault(v=>v.Team==t)?.Entry;
            if(q?.Approved!=true || !Active65 || !Member16(t))return;
            var r=new FundRequest16{Team=t,Year=SeasonYear,Day=Day,Decision=Day,PayDay=Day,IssuedOn=Day,
                Asked=q.Loan,Gap=q.Total,Approved=q.Loan,Issued=q.Loan,Entry=q,Reason="Переход из ВХЛ в КХЛ"};
            if(Fund16.Requests.Any(d=>d.Contract==r.Contract))return;
            if(q.Loan<=0 || q.Loan>Fund16.Free || q.Loan>FundMax16)throw new InvalidOperationException("Проверьте сумму займа на переход.");
            for(int i=0;i<4;i++)r.Parts.Add(new FundPart16{Due=Maturity21(SeasonYear,i),Amount=Terms65.Part(q.Loan,4,i)});
            Fund16.Requests.Add(r);
            void Grant(string name,long amount,bool region)
            {
                Post(t,new ClubEntry{Day=Day,Founder=region?0:amount,Region=region?amount:0,Description=name+" · переход в КХЛ",
                    Trace65=new Bill65{Contract=r.Contract,Source="grant21",Accrued=Day,Due=Day,From=name,To=Terms65.Club(t)}});
            }
            Grant("Регион",q.Region,true);Grant("Владелец",q.Owner,false);
            Transfer16(t,"issue21",r.Contract,"Беспроцентный заём КХЛ на переход",Day,-q.Loan);
            FundMail16(t,"Финансирование перехода в КХЛ",Details21(q)+" График в разделе «Стабилизационный фонд КХЛ».");
        }

        // An agreement runs only during uninterrupted participation in the KHL.
        // Demotion ends the commercial rights but cannot cancel the debt.
        FundRequest16 Agreement21(int t)
        {
            if(!Member16(t))return null;
            var r=Loans16(t).LastOrDefault(z=>z.Entry!=null);
            return r!=null && !Leagues.Seasons.Any(s=>s.Year>=r.Year && !s.K.Contains(t))?r:null;
        }

        long External21(int t,int year,long value)
        {
            var r=Agreement21(t);
            return r!=null && year==r.Year+1?r.Entry.Base-Terms65.All[t].Region:value;
        }

        void Rights21(List<Bill65> bills,int t,int year)
        {
            var r=Agreement21(t);
            if(r!=null)Terms65.Split(bills,year,t,"ad",r.Entry.Media,4,3,0,28,party:"Региональная реклама КХЛ");
        }

        static long Grant21(ClubEntry e)=>e.Trace65?.Source=="grant21"?e.Net:0;
        static long Capital21(ClubEntry e)=>Grant21(e)+(e.Trace65?.Source=="issue21"?e.FundFlow16:0);
        internal static string Details21(Entry21 q)
        {
            if(q.Net==null)return q.Reason;
            string Series(long[] a)=>string.Join(" / ",a.Select(z=>(z/1e6).ToString("+0.0;-0.0;0.0")));
            return "Пакет "+Rub16(q.Total)+" · регион "+Rub16(q.Region)+", владелец "+Rub16(q.Owner)+", заём КХЛ "+Rub16(q.Loan)+
                " под 0%. Первый сезон без выплат, затем четыре платежа в июле.\r\n"+
                "Реклама КХЛ "+Rub16(q.Media)+" в год, билеты по прогнозу "+Rub16(q.Gate)+". Со второго сезона общий бюджет учредителя и региона "+Rub16(q.Base)+
                ".\r\nСальдо за 1-й / 2-й / 3-й сезон, млн ₽   "+Series(q.Net)+". При выручке −20%   "+Series(q.Stress)+". "+q.Reason;
        }
    }
}
