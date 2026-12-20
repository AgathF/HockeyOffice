using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    internal sealed class Advice62
    {
        internal string Topic, Body, Id;
        internal double Priority;
    }

    public partial class Career
    {
        internal static readonly string[] Answers62={"Согласиться","Отложить на 14 дней","Отказаться"};
        internal bool IsRequest62(ClubMessage m) => m?.Subject=="Запрос на усиление" &&
            !string.IsNullOrEmpty(m.CoachAtIssue);
        int Dialogue62()
        {
            var a=Offices62.Find(o=>o.Team==Club);
            return a?.Coach==HeadName(Club) ? a.Dialogue : 0;
        }

        IEnumerable<Advice62> AdviceFor62(Snapshot62 s)
        {
            var n=s.Needs;
            if(n.Filled[1]<4)
                yield return new Advice62 {Topic="центр",Priority=7+4-n.Filled[1],
                    Body="Нужен центральный нападающий. Без совмещения позиций можем закрыть "+
                    n.Filled[1]+" из 4 мест в центре. Проверьте резерв и игроков с опытом вбрасываний."};
            int blue=s.Roster.Count(p=>p.Position=="Защитник" && p.ReturnDay<=Day);
            if(blue<7)
                yield return new Advice62 {Topic="защита", Priority=blue<6?13:6,
                    Body="Нужна глубина в защите. Здоровых защитников — "+blue+
                    ". На три пары нужно шестеро. Ещё один позволит проводить ротацию."};
            if(n.Power>=2.5)
                yield return new Advice62 {Topic="большинство",Priority=5+n.Power*.4,
                    Body="Нужно усилить большинство. Пятёрка по оценке навыков розыгрыша уступает нашему ориентиру на "+
                        n.Power.ToString("F1")+" балла. Рассмотрите специалиста по передачам и завершению."};
            var prospect=Internal62(s).FirstOrDefault(p=>p.AgeIn(SeasonYear)<=23);
            if(prospect!=null)
                yield return new Advice62 {Topic="молодёжь",Id=prospect.Id,Priority=8,
                    Body=prospect.Name+" готов конкурировать за место в основе. Сейчас он "+(Youth41.Contains(prospect)?
                        "в молодёжной команде. Сначала оформите выпуск в резерв.":Nhl82.Is(Club)?
                        "в резерве НХЛ. Проверьте стоимость вызова в ведомости.":"в фарме. Рассмотрите вызов на ближайшие матчи.")};
            var idle=s.Roster.FirstOrDefault(p=>p.ReturnDay<=Day && p.RehabDays==0 && Misses42(p)>0);
            if(idle!=null)
                yield return new Advice62 {Topic="практика",Id=idle.Id,Priority=10,
                    Body=idle.Name+" получает меньше практики, чем договорились. Окон с нехваткой времени подряд — "+
                        Misses42(idle)+". Проверьте звенья и обсудите роль с игроком."};
            int role=Enumerable.Range(1,4).OrderByDescending(i=>Department62(s,i)+78-StaffValue(i,Club)).First();
            if(StaffValue(role,Club)<75 || Department62(s,role)>=4 && StaffValue(role,Club)<80)
                yield return new Advice62 {Topic="штаб",Priority=6,
                    Body="Нужен профильный ассистент. Направление «"+StaffCandidate.Roles[role]+"» сейчас оценено на "+
                        StaffValue(role,Club)+"/100. Проверьте доступных специалистов в разделе штаба."};
            if(n.Mismatch>=4)
                yield return new Advice62 {Topic="система",Priority=7,
                    Body="Система «"+Hockey.Styles[Style]+"» плохо подходит части состава. У "+n.Mismatch+
                        " полевых игроков оценка совместимости ниже рейтинга минимум на четыре балла. Предлагаю обсудить стиль."};
        }

        internal void CoachMail62()
        {
            var a=Office62(Club);
            string coach=HeadName(Club);
            var prior=Inbox.LastOrDefault(m=>IsRequest62(m) && string.IsNullOrEmpty(m.Resolution));
            if(a.Coach!=coach)
            {
                a.Coach=coach; a.Dialogue=0; a.Deferred=null; a.DeferCount=0; a.Topic=null;
                if(prior!=null) Resolve(prior,"Сменился главный тренер.");
            }
            if(World73)
            {
                if(prior!=null && string.IsNullOrEmpty(prior.Resolution))
                    Resolve(prior,"Штаб сверяет обращения по текущей заявке. Новые варианты доступны в консультации.");
                StaffMail64();
                return;
            }
            if(prior!=null && string.IsNullOrEmpty(prior.Resolution))
            {
                if(Day-prior.Day<28) return;
                Resolve(prior,"Штаб пересмотрел рекомендации.");
            }
            bool deferred=a.Deferred!=null;
            if(deferred ? Day<a.DeferUntil : Day-a.RequestDay<24 || Day%9!=3) return;
            Changed62(Club);
            var list=AdviceFor62(SnapshotFor62(Club)).OrderByDescending(x=>x.Priority);
            var next=deferred ? list.FirstOrDefault(x=>x.Topic==a.Deferred && x.Id==a.DeferredPlayer) :
                list.FirstOrDefault(x=>x.Topic!=a.Topic || Day-a.RequestDay>=72);
            a.Deferred=null;
            if(next==null) return;
            if(!deferred) a.DeferCount=0;
            a.RequestDay=Day; a.Topic=next.Topic;
            string link=next.Topic=="центр" || next.Topic=="защита" || next.Topic=="молодёжь" ?
                "\r\nСравните кандидатов и расходы в разделе "+(Room==null?"«Тренерский штаб» → «Обсудить кандидата».":"«Скаутинг» → «Совет штаба»."):"";
            Receive(coach,"Запрос на усиление",next.Body+link+"\r\n\r\nСогласие подтвердит приоритет. Решение о сделке или перестановке остаётся за вами."+
                "\r\nВзаимопонимание с тренером · "+(50+a.Dialogue)+"/100.",Day);
            var letter=Inbox.Last();
            letter.CoachAtIssue=coach; letter.PlayerId=next.Id;
        }

        internal string Reply62(ClubMessage m,string choice)
        {
            var a=Office62(Club);
            if(m.CoachAtIssue!=HeadName(Club)) Resolve(m,"Главный тренер сменился.");
            else if(choice==Answers62[1])
            {
                if(a.DeferCount==0)
                {
                    a.DeferUntil=Day+14; a.Deferred=a.Topic; a.DeferredPlayer=m.PlayerId; a.DeferCount++;
                    Resolve(m,"Проверим актуальность просьбы "+DateOf(a.DeferUntil)+".");
                }
                else Resolve(m,"Отложено. Повторных напоминаний не будет.");
            }
            else if(choice==Answers62[0] || choice==Answers62[2])
            {
                int change=choice==Answers62[0]?2:HeadDialogue(Club)>=80?-1:-2;
                a.Dialogue=Math.Max(-15,Math.Min(15,a.Dialogue+change));
                Resolve(m,choice+". Взаимопонимание с тренером · "+(50+a.Dialogue)+"/100.");
            }
            return m.Resolution??"Выберите ответ тренеру.";
        }
    }
}
