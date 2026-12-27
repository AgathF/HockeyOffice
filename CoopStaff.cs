using System;
using System.Linq;

namespace HockeyOffice
{
    internal sealed partial class ClubBoard23
    {
        // Keep whole units in the original slot. Only the two domestic staff
        // forms use the third integer for a digit. Old whole offers still work.
        ClubField23[] RateFields30(decimal ask,ClubField23 other,bool renew)
        {
            var rate=Num("Оклад, млн ₽",(int)ask,renew?0:(int)ask,Math.Max((int)ask,Career.StaffMax232));
            if(Nhl82.Is(t))return renew?new[]{other}:new[]{rate,other};
            rate.Tenths30=true;
            var digit=Num("Десятые доли",StaffPay30.Digit(ask),0,9);
            return renew?new[]{other,rate,digit}:new[]{rate,other,digit};
        }

        void Staff()
        {
            Title(c.HeadName(t)+"   ·   "+Hockey.Styles[c.Style]+(actor.Member==null?"   ·   договоры и замены":"   ·   рынок закрывается при переходе дня"),
                "Должность / заявка|Специалист|До|Сумма, млн ₽|Статус");
            Row(c.StaffRoles41(),"Вклад штаба","Сводка");
            var board=c.Offices62.Find(o=>o.Team==t)?.Board17;
            if(board!=null && c.Post23(t,0)==null)
            {
                foreach(var d in c.StaffDeals.Where(x=>x.Club==t && (x.Role==1 || x.Role==2)))
                {
                    var offer=c.VacancyTrial232(actor,d,false);
                    if(!offer.Ok)continue;
                    var row=Row(offer.Text,"Назначить и. о.",d.Name,Date(offer.Until),"0 доплаты","6 игр");
                    Offer(row,"trial-"+Id(d.Name+"|"+d.Until),"Назначить и. о.",(v,apply)=>c.VacancyTrial232(actor,d,apply));
                }
            }
            if(board?.Interim?.ByManager==true)
            {
                string name=board.Interim.Name;
                var s=c.SnapshotFor62(t);
                var trial=board.Interim;
                var price=c.Promote18(actor,s,name,false);
                int deadline=trial.DecideBy>0?trial.DecideBy:board.ReviewDue;
                string progress=trial.DecideBy>0?"Проверка пройдена. Решение до "+Date(deadline)+".":
                    (trial.Passed?"Первая цель выполнена. Второй отрезок. ":"")+
                    $"За {Math.Max(0,s.Games-board.WarningGames)} из 6 игр набрано {Math.Max(0,s.Points-board.WarningPoints)} очк. Цель — {board.Required}.";
                string condition=trial.Passed?price.Text:"Утверждение откроется после выполнения задачи за шесть матчей.";
                var row=Row(Join(progress,condition),"Утверждение",name,Date(deadline),
                    price.Ok?StaffPay30.Text(price.Cost/1000000m):"",price.Ok?"Доступно":trial.Passed?"Недоступно":"Проверка");
                if(price.Ok)Offer(row,"promote-"+Id(name+"|"+board.Interim.Until),"Утвердить",
                    (v,apply)=>c.Promote18(actor,c.SnapshotFor62(t),name,apply));
            }
            int dialogue=c.Offices62.Where(x=>x.Team==t && x.Coach==c.HeadName(t)).Select(x=>x.Dialogue).FirstOrDefault();
            Row("Обращения тренера и конфликты доступны в разделе «Письма и ответы».","Взаимопонимание",c.HeadName(t),"","",(50+dialogue)+"/100");
            foreach(var b in c.StaffBids23.Where(x=>x.Team==t || x.Seller==t).ToArray())
            {
                bool mine=b.Team==t;
                var r=Row("Клуб "+Hockey.Clubs[b.Team]+" · компенсация "+ClubMoney86.Cash(t,Career.StaffCredit86(b.Team,t,b.Fee))+". Без согласия владельца переход невозможен.",
                    mine?"Моя заявка":"Запрос · "+Hockey.Clubs[b.Team],b.Name,Date(c.Day),mine?b.Salary.ToString():"—",
                    b.Accepted?"Согласовано":"Ожидание");
                if(mine)Offer(r,"cancel-"+b.Id,"Отозвать заявку",(v,apply)=>c.AnswerBid232(actor,b,null,apply));
                else Offer(r,"answer-"+b.Id,"Ответить",(v,apply)=>c.AnswerBid232(actor,b,v[0]==1,apply),
                    Choice("Решение",b.Accepted?1:0,"Отклонить","Разрешить переход"));
            }
            for(int i=0;i<StaffCandidate.Roles.Length;i++)
            {
                var d=c.Post23(t,i);
                if(board?.Interim?.Role==i)
                {
                    Row("Сотрудник вернётся на прежнее место после временной работы, если его не утвердят главным.",
                        StaffCandidate.Roles[i],board.Interim.Name,Date(board.ReviewDue),"","Место сохранено");
                    continue;
                }
                if(i==0 && board?.Interim!=null)
                {
                    var trial=board.Interim;
                    Row(Join(trial.Invited?"Оплата пробы зачтётся при утверждении. Иначе тренер вернётся на рынок.":
                        "Действует прежний договор помощника. За временную работу доплаты нет.",c.Development18(trial.Name,t)),
                        "И. о. главного",trial.Name,Date(trial.DecideBy>0?trial.DecideBy:board.ReviewDue),
                        trial.Invited?trial.Advance.ToString():"Без доплаты",
                        trial.DecideBy>0?"Ждёт решения":"Матч №"+board.DueGames);
                    continue;
                }
                if(d==null){Row("Откройте рынок штаба для назначения.",StaffCandidate.Roles[i],"Вакансия");continue;}
                var p=c.PeopleMarket.FirstOrDefault(x=>x.Name==d.Name);
                decimal price=c.Renewal232(d);
                var r=Row(Join(p==null?"":c.Evaluation(p),p==null?"":Career.SpecialtyNote41(p),
                    c.Development18(d.Name,t),c.Deputy18(d),
                    c.TwoRates30(d)?"С "+Date(d.Until-365)+" действует оплаченный оклад "+d.Salary+" млн ₽ в год.":"",
                    "Компенсация при увольнении "+c.Exit23(d)+" млн ₽. Продление на год от "+price+" млн ₽ доступно в последний год.",
                    "Годовой договор оплачивается при подписании. Средства не входят в лимиты игроков."),
                    StaffCandidate.Roles[i],d.Name,Date(d.Until),d.Salary>0?StaffPay30.Text(c.BaseStaff30(d)):"Стартовый",p==null?"":c.Grade(p)+"/100");
                if(d.Until<=c.Day)continue;
                bool canExtend=d.Until<=c.Day+365;
                var choice=Choice("Договор",canExtend?1:0,canExtend?
                    new[]{"Уволить · "+c.Exit23(d)+" млн ₽","Продлить · от "+price+" млн ₽"}:new[]{"Уволить · "+c.Exit23(d)+" млн ₽"});
                Offer(r,"contract-"+Id(d.Name+"|"+d.Until+"|"+StaffPay30.Cash(price)+"|"+StaffPay30.Cash(c.Exit23(d))),
                    "Подтвердить",(v,apply)=>c.Contract232(actor,d,v[0]==1,apply,
                        v[1]==0 && v[2]==0?(decimal?)null:v[1]+v[2]/10m),
                    canExtend?RateFields30(price,choice,true):new[]{choice});
            }
            foreach(var group in c.SchoolPayroll30().Where(j=>j.Slot==t).GroupBy(j=>j.School))
            {
                string detail=string.Join("\r\n",group.Select(j=>j.Title+" · "+j.Name+" · "+
                    StaffPay30.Text(j.SchoolPay30/10m)+" млн ₽ за сезон"));
                Row(detail+"\r\nОплачено в рамках программы школы. Дополнительного списания у клуба нет.",
                    "Наставники",group.First().Club,"Сезон",StaffPay30.Text(group.Sum(j=>j.SchoolPay30)/10m),
                    "Из "+StaffPay30.Text(group.First().SchoolLimit30/10m)+" млн ₽");
            }
            BoardDiaryV2();
            if(board!=null && c.Post23(t,0)==null)Invitations18();
        }

        // Private "Мой клуб / Штаб" page. A read never creates an office or changes a deadline.
        void BoardDiaryV2()
        {
            var office=c.Offices62.Find(o=>o.Team==t);
            if(office?.Board17==null)return;
            foreach(var e in office.History17.AsEnumerable().Reverse().Where(x=>x.Team==t && x.Year==year &&
                (x.Trigger=="задача" || x.Trigger=="спад" || x.Trigger=="обсуждение" || x.Trigger=="срок проверки" ||
                 x.Trigger=="вакансия" || x.Trigger=="утверждение" || x.Trigger=="возврат помощника" || x.Trigger=="конец пробы" ||
                 x.Trigger=="итог сезона" || x.Trigger=="назначение и. о." || x.Trigger=="итоги работы и. о." || x.Trigger=="продолжение работы и. о." ||
                 x.Trigger=="запасной вариант" || x.Trigger=="план комплектования" || x.Trigger=="смена тренера")).Take(8))
            {
                string who=e.Trigger=="задача" || e.Trigger=="вакансия" || e.Coach=="поручение"?"Правление":e.Trigger=="запасной вариант" ||
                    e.Trigger=="план комплектования"?"Генменеджер":e.Trigger=="итог сезона"?"Правление и штаб":"Главный тренер";
                bool recruitment=e.Trigger=="запасной вариант" || e.Trigger=="план комплектования";
                string due=recruitment?"после ответа":e.ReviewDue>0 && e.ReviewDue>=e.Day?Date(e.ReviewDue):"по итогам игр";
                string deadline=!recruitment && e.DueGames>0?$"К матчу №{e.DueGames} набрать {e.Required} очк. после игры №{e.Games}.":"";
                Row(Join(Date(e.Day)+" · "+e.Trigger+" · "+who,e.Reason,deadline,
                    "Срок на дату решения · "+due),
                    "Правление · "+Date(e.Day),who,due,"",e.Trigger);
            }
        }

        internal static string StaffKey231(Career c,StaffCandidate p,StaffContract source) =>
            "market/"+BidKey231(c,p,source,c.Post23(c.Club,p.Role));
        static string BidKey231(Career c,StaffCandidate p,StaffContract d,StaffContract old) =>
            "bid-"+Id(p.Name+"|"+p.Role+"|"+d?.Club+"|"+d?.Until+"|"+old?.Name+"|"+StaffPay30.Cash(c.Exit23(old)));

        void Market()
        {
            Title(actor.Member==null?"Поиск по словам «Пауза», «Свободен», «МХЛ». Временная работа — в разделе «Штаб» → «Договоры».":"Одна заявка на должность. При равном окладе важен стиль главного, затем жребий. Скауты — в составе.",
                "Специалист|Направление|Рейтинг|Клуб|Просит, млн ₽|Выкуп, млн ₽");
            foreach(var p in c.PeopleMarket.Where(x=>!x.Name.Contains(" · ") || x.Role==5)
                .GroupBy(x=>Career.PersonKey18(x.Name)).Select(g=>g.First())
                .OrderBy(x=>x.Role).ThenBy(x=>c.StaffDeals.Any(d=>d.Name==x.Name)?2:
                    x.Origin==null || c.MarketOrigin(x)=="Свободен" || c.MarketOrigin(x)==StaffPool18.Break?0:1)
                .ThenByDescending(x=>c.Grade(x)))
            {
                var d=c.StaffDeals.FirstOrDefault(x=>x.Name==p.Name);
                if(d?.Club==t)continue;
                decimal ask=c.Request23(p,d,t);
                int fee=c.Fee23(p,d,t);
                var old=c.Post23(t,p.Role);
                bool outside=d==null && p.Origin!=null;
                var r=Row(Join("Оклад за 365 дней оплачивается сразу. Условия перепроверяются перед списанием.",
                    old==null?"Должность свободна.":"Заменит "+old.Name+" · дополнительная компенсация "+c.Exit23(old)+" млн ₽.",
                    p.Role==0?"Совместимость со стилем "+p.StyleRating(c.Style)+"/100":Career.SpecialtyNote41(p),
                    outside?c.ExternalTerms(p):d!=null && c.Managed(d.Club)?"Переход требует согласия менеджера нынешнего клуба.":"",
                    StaffPool18.Background(p),c.Evaluation(p)),p.Name,StaffCandidate.Roles[p.Role],c.Grade(p),
                    d!=null?Hockey.Clubs[d.Club]:outside?c.MarketOrigin(p):"Свободен",ask,fee);
                if(c.StaffAvailability232(t,p,d) is string reason)
                {
                    r.Info="Найм недоступен. "+reason+"\r\n\r\n"+r.Info;
                    continue;
                }
                Offer(r,BidKey231(c,p,d,old),
                    actor.Member==null?"Назначить":"Подать заявку",(v,apply)=>c.Hire232(actor,p,d,v[0]+v[2]/10m,v[1],apply),
                    RateFields30(ask,Num("Выкуп, млн ₽",fee,d==null?fee:0,d==null?fee:Career.FeeMax232),false));
            }
        }

        static string LetterId232(ClubMessage m) => Id(string.Join("|",m.Day,m.Sender,m.Subject,m.Body,m.PlayerId,m.OfferedId,m.CoachAtIssue));

        void Mail()
        {
            Title("Запросы тренера и обращения игроков   ·   сделки остаются во «Входящих»",
                "Дата|От кого|Тема|Статус");
            foreach(var pair in c.Inbox.Select((m,i)=>new{m,i}).Reverse())
            {
                var m=pair.m;
                string[] options=Career.Replies232(m);
                bool pending=string.IsNullOrEmpty(m.Resolution);
                var r=Row(Join(m.Body,m.Resolution),Date(m.Day),m.Sender,m.Subject,
                    pending && options.Length>0?"Нужен ответ":m.Seen?"Прочитано":"Новое");
                if(options.Length>0 && pending)
                    Offer(r,"reply-"+pair.i+"-"+LetterId232(m),"Ответить",
                        (v,apply)=>c.Reply232(actor,m,options[v[0]],apply),Choice("Решение",0,options));
                else if(!m.Seen)Offer(r,"seen-"+pair.i+"-"+LetterId232(m),"Отметить прочитанным",
                    (v,apply)=>c.Seen232(actor,m,apply));
            }
        }
    }
}
