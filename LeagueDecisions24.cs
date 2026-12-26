using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    internal static partial class Rules23
    {
        static void Register24()
        {
            Add("dynamic24",o=>Only(o,"oc") && o.Confirm && (o.Option==0 || o.Option==1),d=>d.Dynamic24(),Impact231.Public);
            Add("vacancy16",o=>Only(o,"oc") && o.Confirm && o.Option>=0 && o.Option<Nhl82.First,d=>d.Job16());
            Add("license24",o=>Only(o,"tca") && o.Confirm && (o.Arg==null || Token(o.Arg)) &&
                new[]{"bid","support21","rent","reschedule","pay","economy","loan","advance"}.Contains(o.Target),d=>d.License24());
            Add("linkReply24",o=>Only(o,"tc") && Id(o.Target),d=>d.LinkReply24(),Impact231.Roster,Audience231.Participants);
            Add("exhibition24",o=>Only(o,"oc") && o.Confirm && Registry7.Slot(o.Option)>=0,d=>d.Exhibition24(),Impact231.Public);
        }
    }

    internal sealed partial class Decision231
    {
        internal Answer Dynamic24()
        {
            if(people!=null && (people.Member.Slot!=0 || !game.World73))return Answer.No("Менять состав лиг может хост новой карьеры.");
            if(game.Dynamic7==(k==1))return invalid;
            if(game.Review7Now?.Stage>0)return Answer.No("Комиссия уже начала текущий цикл.");
            game.Enable7(k==1);
            return Answer.Yes(game.Dynamic7?"Динамика включена. Приём заявок до 1 марта.":"Приём в КХЛ выключен. Санкции за провал санации действуют.");
        }
        internal Answer Job16()
        {
            if(people!=null || game.Room!=null || !game.Vacancies7().Any(j=>j.Team==k))return invalid;
            var text=game.AcceptJob7(k);
            return game.Club==k?Answer.Yes(text):Answer.No(text);
        }
        internal Answer License24()
        {
            if(Nhl82.Is(club))return Answer.No("Лицензирование КХЛ доступно только клубам КХЛ и ВХЛ.");
            if(game.Leagues==null || (!game.Dynamic7 && !game.Active65) || game.Review7Now?.Stage==4 || game.Review7Now==null && game.Date>new DateTime(game.SeasonYear+1,3,1))
                return Answer.No("Динамика выключена или приём документов завершён.");
            if(o.Arg!=null && o.Arg!=game.LicenseKey16(club))return Answer.No("Данные изменились. Откройте решение ещё раз.");
            if(o.Target=="advance")return o.Arg==null?invalid:ClubAnswer231(game.Accelerate16(Actor,true));
            var f=game.File7(club);
            if(o.Target=="bid" || o.Target=="support21")
            {
                if(game.Case20(club)!=null)return Answer.No(game.Status20(club));
                if(!game.Dynamic7)return Answer.No("Приём в КХЛ выключен.");
                bool paused=game.Suspended16(club);
                if((!game.Lower7(club) && !paused) || game.Date>new DateTime(game.SeasonYear+1,3,1))return Answer.No("Подать заявку может клуб ВХЛ до 1 марта.");
                if(!f.Wants && (!f.Independent || game.LinkFor73(club)!=null))return Answer.No("Сначала завершите соглашение и подтвердите самостоятельность.");
                if(o.Target=="support21")
                {
                    if(o.Arg==null || !game.Active65 || paused || !game.Rating21(club) || !f.Independent || game.LinkFor73(club)!=null)
                        return Answer.No("Нужны самостоятельный клуб ВХЛ и рейтинг от 75 за завершённые сезоны.");
                    f.Support21=!f.Support21;f.Wants=true;
                    return Answer.Yes(f.Support21?"Заявка на повышение с поддержкой подана.":"Заявка сохранена без поддержки.");
                }
                f.Wants=!f.Wants;f.Support21=false;
                if(paused)return Answer.Yes(f.Wants?"Подана заявка на восстановление в ВХЛ.":"Заявка отозвана.");
                return Answer.Yes(f.Wants?"Заявка на вступление в КХЛ подана.":"Клуб отказался от повышения.");
            }
            return ClubAnswer231(o.Target=="loan"?game.Borrow232(Actor,true):
                o.Target=="pay" && game.Accounts[club].Unpaid73>0?game.Arrears232(Actor,true):game.Relief232(Actor,f,o.Target,true));
        }
        internal Answer LinkReply24()=>game.AnswerLink24(o.Target,o.Confirm);
        internal Answer Exhibition24()=>game.Exhibition24(Registry7.Slot(k));
    }

    public sealed class Pact24
    {
        public string Id;
        public int From,To,Limit,Years,Until;
        public bool Friendly;
    }
    public partial class Career
    {
        public List<Pact24> Pacts24=new List<Pact24>();
        public bool ShouldSerializePacts24()=>Pacts24.Count>0;
        internal Answer RequestLink24(int parent,int limit,int years,bool end)
        {
            var old=LinkFor73(Club);
            if(end)
            {
                string text=Agreement73(parent,limit,years,true);
                if(old==null || LinkFor73(Club)!=null)return Answer.No(text);
                Pacts24.RemoveAll(x=>!x.Friendly && x.From==Club);
                MailTo(old.Parent,"Соглашение",Hockey.Clubs[Club]+" завершает партнёрство","Игроки возвращены в резерв. Договоры остаются у вас.",Day);
                return Answer.Yes(text);
            }
            var issue=Agreement73(parent,limit,years,false,true);
            if(issue!=null)return Answer.No(issue);
            if(!Managed(parent))return Answer.Yes(Agreement73(parent,limit,years,false));
            Pacts24.RemoveAll(x=>!x.Friendly && x.From==Club);
            Pacts24.Add(new Pact24{Id=Wire.NewId(),From=Club,To=parent,Limit=limit,Years=years,Until=Day+5});
            MailTo(parent,"Соглашение",Hockey.Clubs[Club]+" предлагает партнёрство",
                limit+" мест на "+years+" сез. Ответьте на вкладке «Лиги» до "+DateOf(Day+5)+".",Day);
            return Answer.Yes("Предложение направлено менеджеру КХЛ. Действующие условия пока сохраняются.");
        }
        internal Answer AnswerLink24(string id,bool accept)
        {
            var offer=Pacts24.FirstOrDefault(x=>x.To==Club && !x.Friendly && x.Id==id && x.Until>=Day);
            if(offer==null)return Answer.No("Предложение устарело.");
            string text="Предложение отклонено.",issue=null;
            if(accept)AsManager(offer.From,()=>{
                issue=Agreement73(offer.To,offer.Limit,offer.Years,false,true);
                if(issue==null)text=Agreement73(offer.To,offer.Limit,offer.Years,false);
            });
            if(issue!=null)return Answer.No(issue);
            Pacts24.Remove(offer);
            MailTo(offer.From,Hockey.Clubs[Club],"Ответ на предложение о партнёрстве",text,Day);
            return Answer.Yes(text);
        }
        internal Answer Exhibition24(int rival)
        {
            if(Nhl82.Is(Club) || Nhl82.Is(rival))
                return Answer.No("Четыре предсезонных матча НХЛ уже назначены календарём лиги.");
            if(!World73 || Suspended16(Club) || Suspended16(rival) || rival==Club || !Offices7.Contains(rival) || Lower7(rival)!=Lower7(Club) || PendingFixtures ||
                Played24(Club) || Played24(rival) || MatchDays.Contains(Day) || Managed(rival) && Desk(rival).Dates.Contains(Day) ||
                !CanPlay(Club,rival))return Answer.No("Нужны два свободных клуба одной лиги и доступные составы. Проверьте протоколы дня.");
            var prior=Pacts24.FirstOrDefault(x=>x.Friendly && x.From==rival && x.To==Club && x.Until==Day);
            if(Managed(rival) && prior==null)
            {
                if(Pacts24.Any(x=>x.Friendly && x.From==Club && x.Until==Day))return Answer.No("Приглашение на сегодня уже отправлено.");
                Pacts24.Add(new Pact24{Id=Wire.NewId(),Friendly=true,From=Club,To=rival,Until=Day});
                MailTo(rival,Hockey.Clubs[Club],"Товарищеский матч сегодня","Чтобы согласиться, выберите пригласивший клуб на вкладке «Лиги» и нажмите «Сыграть».",Day);
                return Answer.Yes("Приглашение действует до смены дня.");
            }
            int home=prior?.From??Club,away=prior?.To??rival;
            var game=CreateMatch(home,away,new[]{SystemFor(home),SystemFor(away)},
                new[]{ManagerGoalie(home),ManagerGoalie(away)},true,BargainingSeed+Day*7919+home*193+away*499);
            if(!PlayPeriod(game))return Answer.No("Матч сейчас недоступен.");
            while(game.Period<3)if(!PlayPeriod(game))throw new InvalidOperationException("Прерван контрольный матч.");
            if(Room!=null)FinishManagerGame(game);
            NextStartingGoalie=null;
            Pacts24.RemoveAll(x=>x.Friendly && (x.From==home || x.To==home || x.From==away || x.To==away));
            string score=Hockey.Clubs[home]+" "+game.Score[0]+":"+game.Score[1]+" "+Hockey.Clubs[away];
            MailTo(rival,"Контрольная игра",score,"Протокол открыт в разделе матчей.",Day);
            return Answer.Yes(score);
        }
    }
}
