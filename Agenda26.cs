using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    internal sealed class AgendaItem26
    {
        public string Title, Detail, When, Route, Target, Button;
        public int Due, Mail=-1;
        public bool Notice, Today;
    }

    public partial class Career
    {
        internal AgendaItem26[] Agenda26()
        {
            var list=new List<AgendaItem26>();
            void Add(string route,string title,string detail,string action,int due=int.MaxValue,
                string target=null,int mail=-1,bool notice=false)
            {
                if(due<Day)return;
                list.Add(new AgendaItem26{Route=route,Title=title,Detail=detail,Button=action,Due=due,
                    Target=target,Mail=mail,Notice=notice,Today=due==Day,
                    When=due==int.MaxValue?(notice?"К сведению":"Ждёт ответа"):
                        due==Day?"Сегодня":due==Day+1?"Завтра":(notice?"":"До ")+DateOf(due).Substring(0,5)});
            }

            if(Nhl82.Is(Club) && RegistrationForAdvance15(Club) is string issue)
                Add("cap","Исправить заявку НХЛ",issue,"Открыть заявку",Day);
            if(Draft84?.Turn?.Owner==Club)
                Add("draft","Выбор на драфте","Проверьте очередной выбор своего клуба.","К драфту",Day);

            foreach(var m in Decisions().Concat(Inbox.Where(x=>x.Staff64!=null &&
                string.IsNullOrEmpty(x.Resolution) && x.Staff64.Until>=Day)).Distinct())
            {
                bool deal=m.Subject=="Предложение обмена";
                int due=deal?m.Day+5:m.Subject=="Конкуренция за игрока"?Day:m.Staff64?.Until??int.MaxValue;
                string detail=m.Sender;
                if(deal)detail+=" · Без ответа предложение закроется после "+DateOf(due)+".";
                else if(m.Staff64!=null)detail+=" · Рекомендация действует по "+DateOf(due)+".";
                Add("mail",deal?"Рассмотреть обмен":m.Subject,detail,deal?"Открыть обмен":"К письму",due,mail:Inbox.IndexOf(m));
            }
            if(Room!=null)
                foreach(var bid in Room.Requests.Where(x=>x.Recipient23==Club))
                    Add("bid","Ответить на заявку",Hockey.Clubs[bid.Sender23]+" · Срок ответа "+DateOf(bid.Until),
                        "К заявке",bid.Until,bid.Id);

            var next=NextClubGame();
            if(next!=null && next.Day>=Day && next.Day<=Day+2)
            {
                var outPlayers=Players.Where(p=>p.Team==Club && !p.InSystem && !p.Retired && !p.Relief &&
                    p.ReturnDay>next.Day).ToArray();
                var squad=ClubSelection();
                bool shortTeam=squad.Keepers.Length<2 || squad.Defenders.Length<6 || squad.Forwards.Length<12;
                if(shortTeam || outPlayers.Length>0)
                {
                    var pair=CurrentAgreement(true);
                    bool missing=pair?.Accepted==true && outPlayers.Any(p=>pair.Ids.Contains(p.Id));
                    string why=shortTeam?"Не хватает игроков на полный состав. ":"";
                    if(outPlayers.Length>0)why+="Не успевают восстановиться к матчу · "+string.Join(", ",outPlayers.Select(p=>p.Name))+".";
                    Add("lines",missing?"Проверить пару защиты":"Проверить состав",why+" Сочетания подберёт тренер.",
                        "К звеньям",next.Day);
                }
            }

            var account=Accounts[Club];
            if(account.Unpaid73>0)Add("budget","Долг по зарплате","Осталось выплатить "+
                ClubMoney86.Amount(Club,account.Unpaid73)+". Проверьте средства клуба.","К бюджету",Day);
            int monthEnd=Day+DateTime.DaysInMonth(Date.Year,Date.Month)-Date.Day;
            if(account.Debt>0 && monthEnd<=Day+7 && account.LastMonth<monthEnd)
                Add("budget","Платёж по кредиту","Списание в конце месяца. Проверьте остаток в бюджете.",
                    "К бюджету",monthEnd,notice:true);
            foreach(var p in Players.Where(p=>p.Team==Club && !p.Retired && !p.InSystem && !p.Relief && !p.JuniorRights))
            {
                int end=End26(p);
                if(end>=Day && end<=Day+60 && Projection.Actions231(this,p).HasFlag(PlayerOptions231.Renew))
                    Add("renew","Договор · "+p.Name,"Срок договора до "+ContractText41(p)+". Обсудите продление, если хотите оставить игрока.",
                        "К продлению",end,p.Id);
            }
            foreach(var r in Reports.Where(r=>r.ReadyDay>Day && r.ReadyDay<=Day+7 && Projection.PrivateReport9(this,r)))
            {
                var p=ScoutTarget36(r.PlayerId);
                if(p!=null && !p.Retired)Add("report","Отчёт · "+p.Name,"Скаут "+r.Author+" готовит отчёт к "+DateOf(r.ReadyDay)+
                    ". Сейчас ничего делать не нужно.","К наблюдению",r.ReadyDay,p.Id,notice:true);
            }
            int unread=Favorites26.Count(x=>x.Unread);
            if(unread>0)Add("stars","Изменения в избранном","Игроков с новостями · "+unread+".","К избранным",notice:true);
            foreach(var m in Inbox.Where(m=>!m.Seen && m.Sender=="Правление" && m.Subject=="План на сезон"))
                Add("mail","Цель на сезон","Правление прислало план клуба.","К письму",mail:Inbox.IndexOf(m),notice:true);
            return list.OrderBy(x=>x.Notice).ThenBy(x=>x.Due).ToArray();
        }
    }
}
