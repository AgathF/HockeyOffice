using System;
using System.Linq;
using System.Collections.Generic;

namespace HockeyOffice
{
    internal sealed class FundQuote16
    {
        internal int Team,PayDay,Age,Count;
        internal long Asked,Gap,Payroll,Receipts,Cash,Costs,Backing,Amount;
        internal long LaterFarm,ExpectedOwner;
        internal bool Cuts;
        internal string Denial;
    }

    public partial class Career
    {
        // Only signed current-year owner, regional and advertising contracts count
        // towards backing. Future renewals and possible ticket sales are not guarantees.
        long Capacity16(int t,bool repeat)
        {
            var b=Finance65[t];
            long gross=b.Bills.Where(x=>x.Year==b.Year &&
                (x.Source=="owner" || x.Source=="region" || x.Source=="ad")).Sum(x=>x.Value);
            var p=Terms65.All[t];
            return Math.Max(0,gross-p.Staff-p.Operations-b.Affiliate-12*MonthlyUpkeep(t))/(repeat?5:4);
        }

        internal long Required16(int t)=>Requests16(t).Where(x=>x.Active).Sum(r=>
            r.Reserved>0?LastPart16(r.Reserved):r.Parts.Max(p=>p.Left));
        static long LastPart16(long value)=>Terms65.Part(value,3,2);

        internal bool Economy16(int t)
        {
            var a=Accounts[t];
            return a.Transport==1 && (a.CampYear==SeasonYear || a.CampMode==0);
        }

        // Available even without a G7 application or dynamic relegation. Do not
        // touch payroll, scouting rights, minimum roster signings or paid camps.
        internal ClubResult232 Economy16(ClubActor232 actor,bool apply)=>Decide232(actor,apply,t=>{
            if(!Member16(t) || Economy16(t))return Denied232("Проверьте участие в КХЛ. Доступные меры уже приняты.");
            var a=Accounts[t];
            bool camp=a.CampYear!=SeasonYear && a.CampMode!=0;
            return Plan232("Экономичный маршрут"+(camp?" и сборы на своей базе.":". Оплаченные сборы сохранены."),()=>{
                Travel232(actor,1,true);
                if(camp)Camp232(actor,0,true);
            });
        });

        internal bool Attempted16(int t)=>Requests16(t).Any(x=>x.Year==SeasonYear);
        static long Limit16(long asked,long gap,long free)=>Math.Min(Math.Min(asked,gap),Math.Min(FundMax16,free));

        // A mature 30-day claim is a current need. Otherwise prove the uncovered
        // payroll only through the next maturity. Do not borrow for a cash deficit.
        void Gap16(FundQuote16 q)
        {
            int t=q.Team;
            var a=Accounts[t];var b=Finance65[t];
            int oldest=b.Bills.Where(x=>x.Source=="pay" && x.Remaining<0)
                .Select(x=>x.Due).DefaultIfEmpty(Day).Min();
            q.Age=Day-oldest;
            q.Cash=Money(t);
            q.PayDay=Day;
            if(q.Age>=30 || a.Unpaid73>0 && a.LastMonth==Day)
            {
                q.Payroll=a.Unpaid73;
                q.Gap=Math.Max(0,q.Payroll-Math.Max(0,q.Cash));
                return;
            }
            var end=new DateTime(Date.Year,Date.Month,1).AddMonths(1).AddDays(-1);
            if(a.LastMonth==Day)end=end.AddDays(1).AddMonths(1).AddDays(-1);
            q.PayDay=(end-Fixture.Start).Days;
            if(q.PayDay-Day>30 || q.PayDay<=Day)return;
            int y=KhlRules41.Year(end),days=KhlRules41.Days(y);
            int last=(end-KhlRules41.Start(y)).Days;
            int elapsed=last+1-(q.PayDay-Day);
            long portion(long rate)=>rate*(last+1)/days-rate*elapsed/days;
            q.Payroll=a.Accrued+portion(OtherPayroll[t]*Million41)+
                ContractsOf41(t).Sum(p=>portion(Package41.Read(p,p.InSystem).Club));
            q.Receipts=b.Bills.Where(x=>x.Remaining>0 && x.Due<=q.PayDay &&
                (x.Source=="owner" || x.Source=="region" || x.Source=="ad" || x.Source=="league")).Sum(x=>x.Remaining);
            // Payroll and ring-fenced farm payments have precedence over optional expenses.
            // Neither old loans nor arrears on sanctions justify refinancing.
            // Only a matured farm transfer can precede this payroll in Payments65.
            // The rest remains protected from discretionary spending (Available14, Calendar18).
            q.LaterFarm=-b.Bills.Where(x=>x.Source=="farm" && x.Remaining<0 && x.Due>q.PayDay).Sum(x=>x.Remaining);
            q.Costs=a.Unpaid73+Reserved14(t)-q.LaterFarm+Charge65(t,q.Payroll)+FutureUpkeep63(t,q.PayDay)+
                Math.Min(a.Debt,Principal7(t))+Interest14(a.Debt,q.Cash)+
                b.Bills.Where(x=>x.Remaining<0 && x.Source!="pay" && x.Source!="farm" && x.Due<=q.PayDay).Sum(x=>-x.Remaining);
            if(Date.Month==8 && Date.Day<8 && a.CampYear!=SeasonYear)q.Costs+=CampCost(t,a.CampMode);
            for(int d=Day+1;d<=q.PayDay;d++)q.Costs+=Due63(t,d);
            q.Gap=Math.Max(0,q.Payroll-Math.Max(0,q.Cash+q.Receipts-q.Costs));
            // FinanceDay attempts the existing line after ordinary wages, before Release16.
            // An estimate for automatic filing only. No credit to cash or loan backing.
            if(!Managed(t) && PayingParent14(t)<0)
                q.ExpectedOwner=Math.Min(q.Gap,b.Left(a.Trust));
        }

        internal FundQuote16 QuoteFund16(int t,long asked)
        {
            var q=new FundQuote16{Team=t,Asked=asked,PayDay=Day,Count=FundPlaces18(t,SeasonYear)};
            if(!Member16(t)){q.Denial="Только для действующих клубов КХЛ.";return q;}
            q.Cuts=Economy16(t);
            Gap16(q);
            q.Backing=Capacity16(t,q.Count>0);
            long amount=Limit16(asked,q.Gap,Fund16.Free);
            if(asked<=0)q.Denial="Введите положительную сумму в рублях.";
            else if(q.Count>=2)q.Denial="Два одобрения за четыре сезона. Договоритесь о финансировании с учредителем или партнёрами.";
            else if(q.Gap<=0)q.Denial="Нет просрочки от 30 дней или подтверждённого разрыва до ближайшей зарплаты в пределах 30 дней.";
            else if(Fund16.Free<=0)q.Denial="Свободных средств нет. Проверьте фонд после поступлений.";
            else if(!q.Cuts)q.Denial="Примите план экономии на поездках и сборах.";
            else if(FundPastDue16(t)>0)q.Denial="Погасите просроченные платежи по прежнему займу.";
            else if(q.Backing<Required16(t)+LastPart16(amount))
                q.Denial="Не хватает покрытия платежей. Подпишите рекламу в разделе «Реклама и спонсоры» или уменьшите запрос.";
            else q.Amount=amount;
            return q;
        }

        internal string Explain16(FundQuote16 q)
        {
            string result=q.Denial??("Предварительно до "+Rub16(q.Amount)+". Оплата "+DateOf(q.PayDay)+".");
            return result+"\r\nСтарейшая задержка "+q.Age+" дн. Разрыв "+Rub16(q.Gap)+
                ". Ведомость "+Rub16(q.Payroll)+", касса "+Rub16(q.Cash)+
                ", поступления до срока "+Rub16(q.Receipts)+", защищённые суммы и расходы "+Rub16(q.Costs)+
                ". Резерв фарма после ведомости "+Rub16(q.LaterFarm)+
                ".\r\nПокрытие в год "+Rub16(q.Backing)+", занято "+Rub16(Required16(q.Team))+
                ". Экономия "+(q.Cuts?"соблюдается.":"ещё доступна.");
        }

        // Submission only records consent. Allocation happens once, with all
        // managers present, under the same lock as other club decisions.
        internal ClubResult232 ApplyFund16(ClubActor232 actor,int asked,bool apply)=>Decide232(actor,apply,t=>{
            if(!Member16(t) || asked<=0 || Attempted16(t))return Denied232("Проверьте сумму, участие клуба и число обращений.");
            var q=QuoteFund16(t,asked);
            if(actor.Automatic && q.Amount==0)return Denied232(q.Denial);
            return Plan232("Заявка на "+Rub16(asked)+" будет рассмотрена при переходе дня. Попытка сезона использована. "+
                Explain16(q),()=>Fund16.Requests.Add(new FundRequest16{Team=t,Year=SeasonYear,Day=Day,Asked=asked}),pending:true);
        });

        // Joint queue. The ordering is independent of the order of submission,
        // computer/human control, roster ordering and names.
        void DecideFundDay16()
        {
            if(!Active65)return;
            lock(Transactions41)
            {
                SettleFundDay16();
                var queue=new List<FundQuote16>();
                foreach(int t in Khl7())
                {
                    var existing=Requests16(t).SingleOrDefault(r=>r.Year==SeasonYear);
                    if(existing!=null)
                    {
                        if(existing.Decision<0)queue.Add(QuoteFund16(t,existing.Asked));
                        continue;
                    }
                    if(Managed(t) || Fund16.Free==0 || FundPlaces18(t,SeasonYear)>=2)continue;
                    // AI waits until the eve of payday or a material arrear.
                    if(Accounts[t].Unpaid73==0 && Date.AddDays(2).Month==Date.Month)continue;
                    var offer=QuoteFund16(t,FundMax16);
                    long needed=offer.Gap-offer.ExpectedOwner;
                    if(needed<=0 || offer.PayDay>Day+1)continue;
                    if(!offer.Cuts)
                    {
                        Economy16(Computer232(t),true);
                    }
                    // Same queue and eligibility as a manager. If relief failed, the actual
                    // arrear can still be submitted at the close of the payroll day.
                    offer=QuoteFund16(t,Math.Min(needed,FundMax16));
                    if(offer.Amount>0)queue.Add(offer);
                }
                foreach(var candidate in queue.OrderByDescending(x=>x.Age).ThenByDescending(x=>x.Gap)
                    .ThenBy(x=>Terms65.All[x.Team].Key))
                {
                    int t=candidate.Team;
                    if(!Attempted16(t) && !ApplyFund16(Computer232(t),(int)candidate.Asked,true).Applied)continue;
                    var r=Requests16(t).Single(x=>x.Year==SeasonYear);
                    var q=QuoteFund16(t,r.Asked);
                    r.Decision=Day;r.PayDay=q.PayDay;r.Gap=q.Gap;r.Backing=q.Backing;r.Repeat=q.Count>0;
                    r.Reserved=r.Approved=q.Amount;
                    r.Reason=q.Denial??"Зарезервировано до "+DateOf(q.PayDay);
                    Changed62(t);
                    if(q.Amount==0){FundMail16(t,"Отказ фонда КХЛ",r.Reason+" Попытка сезона использована.");continue;}
                    FundMail16(t,r.Repeat?"Повторное одобрение · усиленный контроль":"Первое одобрение фонда",
                        Rub16(q.Amount)+". "+r.Reason+". Только на зарплаты. "+(r.Repeat?
                            "Третья помощь в этом окне недоступна. Покрытие ограничено 20% базы.":"Соблюдайте план экономии."));
                    Release16(r);
                }
            }
        }
    }
}
