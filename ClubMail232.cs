using System;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        internal static string[] Replies232(ClubMessage m,bool includeStaff=true)
        {
            if(m==null || !string.IsNullOrEmpty(m.Resolution))return Array.Empty<string>();
            if(m.Staff64!=null)return includeStaff?StaffReplies64(m):Array.Empty<string>();
            switch(m.Subject)
            {
                case "Запрос на усиление":
                    if(includeStaff && !string.IsNullOrEmpty(m.CoachAtIssue))return Answers62.ToArray();
                    break;
                case "Разговор о работе с тренером":
                    return new[]{"Согласовать пробу на три матча","Поддержать решение штаба","Отстранить главного тренера"};
                case "Взаимопонимание в звене":return new[]{"Совместная тренировка"};
                case "Обещанная роль":return new[]{"Обсудить с тренером","Поддержать выбор тренера"};
            }
            return Array.Empty<string>();
        }

        internal ClubResult232 SeenAll231(ClubActor232 actor) =>
            Decide232(actor,true,t=>actor.Automatic ? Denied232("Письма недоступны.") :
                Plan232("Все сообщения отмечены прочитанными.",()=>{foreach(var m in Inbox)m.Seen=true;}));

        internal ClubResult232 Seen232(ClubActor232 actor,ClubMessage message,bool apply)
        {
            return Decide232(actor,apply,t=>actor.Automatic || message==null || !Inbox.Contains(message)
                ? Denied232("Письмо недоступно.") : Plan232("Прочитано · "+message.Subject,()=>message.Seen=true));
        }

        internal ClubResult232 Reply232(ClubActor232 actor,ClubMessage message,string choice,bool apply)
        {
            return Decide232(actor,apply,t=>{
                if(actor.Automatic || message==null || !Inbox.Contains(message) || !Replies232(message).Contains(choice))
                    return Denied232("Ответ уже недоступен.");
                if(message.Staff64!=null)return StaffAnswer64(message,choice);
                if(message.Subject=="Взаимопонимание в звене" && (!Players.Any(x=>x.Team==t && x.Id==message.PlayerId) ||
                    !Players.Any(x=>x.Team==t && x.Id==message.OfferedId)))return Denied232("Состав звена изменился.");
                if(choice=="Отстранить главного тренера")
                {
                    var d=Post23(t,0);
                    var player=Players.FirstOrDefault(x=>x.Team==t && x.Id==message.PlayerId);
                    if(player==null || d==null || d.Name!=message.CoachAtIssue)
                        return Denied232("Состав или штаб изменились.");
                    var contract=Contract232(actor,d,false,false);
                    if(!contract.Ok)return Denied232(contract.Text);
                    string note="По обращению "+player.Name+" отстранён "+d.Name+". "+contract.Text;
                    return Plan232(note,()=>{
                        Resolve(message,note);
                        Contract232(actor,d,false,true);
                        message.Seen=true;
                        Log("В клубе «"+Hockey.Clubs[t]+"» сменился главный тренер.");
                        Unlock(74);
                    },contract.Delta);
                }
                ClubPlan232 plan=null;
                plan=Plan232(choice,()=>{
                    plan.Result.Text=IsRequest62(message)?Reply62(message,choice):Respond(message,choice);
                    message.Seen=true;
                });
                return plan;
            });
        }
    }
}
