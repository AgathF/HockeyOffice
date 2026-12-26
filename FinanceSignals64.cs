using System;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        // A consultation can follow a transaction on the same day. Derive a fresh
        // budget with the G6.2 calculation, without resetting the AI's cache.
        Snapshot62 FinancePlan64(int t,Outlook41 forecast)
        {
            var s=new Snapshot62 {
                Team=t,Year=PayrollYear86(t),Balance=Money(t)/1e6,Debt=Accounts[t].Debt/1e6,
                Low=(forecast.Low-forecast.Bids)/1e6,
                Roster=Players.Where(p=>p.Team==t && !p.Relief && !p.Retired && !p.InSystem)
                    .OrderByDescending(p=>Estimate9(t,p)).ThenBy(p=>p.Id,StringComparer.Ordinal).ToArray(),
                Reserve=(Nhl82.Is(t)?Reserve82:Farm).Where(p=>p.Team==t && !p.Relief && !p.Retired).ToArray()
            };
            s.Horizon=Budget62(s,forecast);
            return s;
        }

        internal StaffPitch64 FinanceSignal64()
        {
            int t=Club;
            var actor=Room==null?Local232():Owner232(Room.Members.FirstOrDefault(x=>x.Club==t));
            if(!CanRead232(actor) || CurrentStaff41(t,5)?.Role!=5 || Accounts[t].Retail6==null)return null;
            var forecast=Forecast41(t);
            var s=FinancePlan64(t,forecast);
            var now=s.Horizon[0];
            var next=s.Horizon[1];
            string m(double v)=>ClubMoney86.Plan(t,v)+" "+ClubMoney86.Million(t);
            string cash(long v)=>ClubMoney86.Amount(t,v);
            string note="Бюджет "+cash(Money(t))+". По прогнозу до "+BudgetDate86(t)+
                " свободно "+cash(forecast.Free)+(forecast.Bids>0?" с учётом заявок на "+cash(forecast.Bids):"")+
                ". Без новых займов и дохода от плей-офф.\r\n"+
                SeasonName(s.Year)+" · выплаты "+m(now.Payroll)+". "+BudgetLabel73(t)+
                " · занято "+m(now.Cap)+" из "+m(now.Ceiling)+".\r\n"+
                SeasonName(next.Year)+" · выплаты по договорам "+m(next.Payroll)+
                ", запас до лимита "+m(next.Ceiling-next.Cap)+". На замены ориентировочно "+m(next.Replacements)+".";
            var pitch=new StaffPitch64 { Author="finance",Severity=1 };
            long minimum=forecast.Low-forecast.Bids;
            bool tight=minimum<0 || now.Cap>now.Ceiling || next.Space<-.05*next.Ceiling;
            int left=(PayrollEnd86(t,s.Year)-Date).Days;
            if(tight)
            {
                bool deficit=minimum<0;
                pitch.Key="finance-budget";
                pitch.Severity=deficit || now.Cap>now.Ceiling?3:2;
                pitch.Subject=deficit?"В бюджете может не хватить денег":now.Cap>now.Ceiling?
                    "Превышен лимит заявки":"На замены может не хватить лимита";
                pitch.Signature=s.Year+"/"+(deficit?"cash":now.Cap>now.Ceiling?"cap":"next")+
                    "/"+(Money(t)<0?"red":"plan");
                pitch.Body=(deficit?"Минимальный остаток бюджета "+cash(forecast.Low)+" на "+
                    forecast.LowDate.ToString("dd.MM")+(forecast.Bids>0?". Если пройдут все заявки, нужно покрыть "+
                    cash(-minimum):"")+".":now.Cap>now.Ceiling?"В заявке сверх лимита "+m(now.Cap-now.Ceiling)+
                    ". До новых подписаний проверьте состав.":"При текущей оценке замен в "+SeasonName(next.Year)+
                    " сверх лимита потребуется "+m(-next.Space)+". Это прогноз, условия ещё можно изменить.");
                if(deficit)
                {
                    var support=SponsorOption64(actor);
                    if(support!=null)pitch.Options.Add(support);
                    var relief=Support232(actor,false);
                    if(relief.Ok)
                        pitch.Options.Add(new StaffOption64 { Action="budget",Label="Проверить экстренную помощь",
                            Detail=Active65?HelpText65(t):"Доступно сейчас · учредитель может выделить "+cash(relief.Delta+relief.Cost)+
                                ". На долги игрокам уйдёт "+cash(relief.Cost)+", в бюджет поступит "+cash(relief.Delta)+
                                ". Повторный запрос в этом сезоне будет закрыт." });
                    else
                    {
                        var price=TicketOption64(actor,out _);
                        if(price!=null)pitch.Options.Add(price);
                    }
                }
                else pitch.Options.Add(new StaffOption64 { Action="lines",Label="Проверить глубину",
                    Detail="Сравнить варианты внутри клуба до выхода на рынок. Перестановка в звеньях стоит 0 "+
                        ClubMoney86.Unit(t)+" и сама по себе не снижает нагрузку на лимит." });
                if(left>0 && left<=90 && now.Expiring>0)
                    pitch.Body+=" К "+BudgetDate86(t)+" истекает договоров "+now.Expiring+
                        ". Сверьте запас на замены до новых обязательств.";
            }
            else if(left>0 && left<=90 && now.Expiring>=2 && RenewalOption64(pitch,s))
            {
                pitch.Severity=left<=30?2:1;
            }
            else
            {
                var test=TicketOption64(actor,out int matchDay);
                if(test!=null)
                {
                    pitch.Key="finance-gate";
                    pitch.GateDay=matchDay;
                    pitch.Subject="Проверим цену на ближайший домашний матч";
                    pitch.Body="Прогноз по проданным местам, спросу и расходам матча. При другом спросе результат изменится.";
                    pitch.Signature=s.Year+"/"+Accounts[t].Ticket;
                    pitch.Options.Add(test);
                }
                else if(!ProjectOption64(actor,pitch,s))return null;
            }
            pitch.Body+="\r\n"+note;
            pitch.Options.Add(new StaffOption64 { Action="budget",Label="Сверить бюджет",
                Detail="Без новых обязательств. "+(tight?"Отложить необязательные траты. Действующие платежи сохранятся.":
                    "Текущий план оставляет для новых расходов "+cash(forecast.Free)+".") });
            return pitch;
        }

        bool RenewalOption64(StaffPitch64 pitch,Snapshot62 s)
        {
            int t=s.Team;
            var p=s.Roster.Where(x=>x.ContractEnd41==s.Year+1 && x.NextWage41==0 &&
                x.WaiverUntil==0 && !x.JuniorRights && x.Cooldown41<=Day && !Refuses42(x) && !Reserved85(x.Id) &&
                RenewalWindow82(x)==null && RenewalRoster86(x)).OrderByDescending(x=>Estimate9(t,x)+Retain64(x)).FirstOrDefault();
            if(p==null)return false;
            int role=RenewalRole64(p);
            foreach(int years in new[]{1,2})
            {
                int wage=RenewalAsk41(p,years,role);
                if(RenewalIssue86(p,years,wage,role)!=null)continue;
                pitch.Options.Add(new StaffOption64 { Action="renew",PlayerId=p.Id,Years=years,Label=years==1?"На сезон":"На два сезона",
                    Detail="Доступно сейчас · "+Hockey.Roles[role]+". Агент просит "+ClubMoney86.Amount(t,wage*Million41)+
                        " за сезон"+(Nhl82.Is(t)?" (AAV)":"")+". "+
                        RenewPreview41(p,years,wage).Replace("под потолком",Lower7(t)?"в лимите клуба":"под потолком") });
            }
            if(pitch.Options.Count==0)return false;
            pitch.Key="finance-renew/"+p.Id;
            pitch.Signature=s.Year+"/"+p.Id+"/"+pitch.Options.Count;
            pitch.Subject="Срок продления · "+p.Name;
            pitch.Body="К "+BudgetDate86(t)+" истекает договоров "+s.Horizon[0].Expiring+
                ". Предлагаю начать с позиции «"+p.Position+"». "+
                "Новый оклад начнёт действовать в "+SeasonName(s.Year+1)+". При отсрочке есть риск потерять игрока.";
            return true;
        }

        StaffOption64 SponsorOption64(ClubActor232 actor)
        {
            int t=actor.Team;
            if(Accounts[t].Retail6.DelegateDeals)return null;
            double fill=Occupancy6(t,August(SeasonYear));
            if(fill<0)fill=100*Arena.All[t].Demand;
            var offer=Offers6(t).Where(d=>d.From==SeasonYear && d.Start==Day && d.Target<=fill)
                .OrderByDescending(d=>d.Annual).FirstOrDefault();
            if(offer==null || !Sponsor232(actor,offer,false).Ok)return null;
            return new StaffOption64 { Action="sponsors",Label="Сравнить спонсоров",
                Detail="Доступно сейчас · «"+offer.Name+"» до июля "+(offer.Until+1)+". "+(Active65?
                    ClubMoney86.Cash(t,offer.Annual)+" в год по графику":ClubMoney86.Cash(t,offer.Annual/12)+" в месяц, без аванса")+
                    ". Если заполнение ниже "+offer.Target+"%, возврат 22% за период." };
        }

        StaffOption64 TicketOption64(ClubActor232 actor,out int matchDay)
        {
            matchDay=-1;
            int t=actor.Team;
            var a=Accounts[t];
            if(a.PricePlan!=0 || a.Retail6.DelegatePrices || a.PassYear!=SeasonYear ||
                a.Journal.Count(x=>x.Day>=August(SeasonYear) && x.Day<=Day && x.Capacity>0)<3)return null;
            var home=HomeDates6(t).Where(x=>x.Item2>0 && x.Item1.Day>=a.Opened)
                .OrderBy(x=>x.Item1.Day).FirstOrDefault();
            if(home==null || home.Item1.Day>Day+14)return null;
            var f=home.Item1;
            matchDay=f.Day;
            ClubEntry preview(int price)
            {
                var terms=a.Preview63();
                terms.Ticket=price;
                var estimate=Preview6(t,f,home.Item2,price,terms:terms);
                // Compare the same physical stock, excluding unconfirmed purchases.
                var lines=estimate.Detail6.Lines;
                foreach(var line in lines)line.Quantity=Math.Min(line.Item.Stock,line.Demand);
                Trade6(estimate,lines,false);
                return estimate;
            }
            var current=preview(a.Ticket);
            var best=new[]{.85,.90,1.10,1.15}.Select(v=>25*(int)Math.Round(a.Ticket*v/25))
                .Where(price=>price>=Rates232.TicketMin && price<=Rates232.TicketMax)
                .Select(preview).OrderByDescending(Margin63).FirstOrDefault();
            if(best==null)return null;
            long gain=Margin63(best)-Margin63(current);
            if(gain<Math.Max(150000,Math.Abs(Margin63(current))*(FinanceSkill(t)>=85?.06:.10)) ||
                best.Net<=current.Net)return null;
            var rates=new Rates232(best.Price,a.Food,a.Drink,a.ParkingFee,a.PricePlan,a.Discount);
            if(!Prices232(actor,rates,false).Ok)return null;
            return new StaffOption64 { Action="tickets",Label="Проверить тариф",
                Detail="Доступно сейчас · "+DateOf(f.Day)+" · "+Hockey.Clubs[f.Away]+". Билет "+ClubMoney86.Cash(t,a.Ticket)+" → "+
                    ClubMoney86.Cash(t,best.Price)+", зрители "+current.Crowd+" → "+best.Crowd+
                    ". Прогноз дохода за матч +"+ClubMoney86.Cash(t,best.Net-current.Net)+
                    ", с учётом себестоимости мерча +"+ClubMoney86.Cash(t,gain)+
                    ". Проверьте цели спонсоров. Тариф сохранится до следующей правки." };
        }

        // The settlement records the forecast for the tariff actually used.
        // No assumption that the manager took the original recommendation.
        internal string GateReview64(StaffThread64 h)
        {
            if(h?.Key!="finance-gate" || h.GateDay<=0 || h.GateDay>Day)return "";
            var e=Accounts[Club].Journal.LastOrDefault(x=>x.Day==h.GateDay && x.Capacity>0 && x.Detail6!=null);
            if(e==null)return "";
            return "\r\nМатч "+DateOf(e.Day)+", фактический тариф "+ClubMoney86.Cash(Club,e.Price)+
                ". Прогноз на день матча и результат · зрители "+e.Detail6.Expected+" → "+e.Crowd+
                ", билеты "+ClubMoney86.Cash(Club,e.Detail6.ExpectedGate)+" → "+ClubMoney86.Cash(Club,e.Tickets)+".";
        }

        bool ProjectOption64(ClubActor232 actor,StaffPitch64 pitch,Snapshot62 s)
        {
            int t=s.Team;
            var a=Accounts[t];
            if(a.Work>=0 || Alternative7(t) || a.Journal.Count(x=>x.Day>=August(SeasonYear) &&
                x.Day<=Day && x.Capacity>0)<5)return false;
            long reserve=ProtectedFunds(t)*Million41;
            var q=Enumerable.Range(2,Plan63.Base-2).Where(k=>ProjectLimit(t,k)=="" &&
                    (k!=3 || Crowd63(t)>=.95*Physical63(t)))
                .Select(k=>EstimateWork63(t,k)).Where(x=>x.Contribution>0 && x.Payback<=4 &&
                    x.Value>0 && Stress63(t,x,s)>=reserve && Money(t)-x.Now>=reserve)
                .OrderByDescending(x=>x.Value).FirstOrDefault();
            if(q==null || !Project232(actor,q.Kind,false).Ok)return false;
            string cash(long v)=>ClubMoney86.Amount(t,v);
            pitch.Key="finance-project/"+q.Kind;
            pitch.Signature=s.Year+"/"+q.Kind+"/"+Stage63(t,q.Kind);
            pitch.Subject="Окупаемость · "+Projects[q.Kind];
            pitch.Body=Terms63(t)+". Аренда за матч "+cash(MatchRent(t))+
                ". При текущем спросе ожидаем "+cash(q.Contribution)+" в год после содержания и доли оператора. "+
                "Окупаемость около "+q.Payback.ToString("F1")+" года. При падении спроса срок вырастет.";
            pitch.Options.Add(new StaffOption64 { Action="projects",Label="Изучить смету",
                Detail="Доступно сейчас · "+Projects[q.Kind]+". Сейчас "+cash(q.Now)+", срок "+q.Days+
                    " дн., потеря дохода на время работ "+cash(q.Lost)+". В бюджете после оплаты "+cash(Money(t)-q.Now)+"." });
            return true;
        }
    }
}
