using System;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    // Presenters create the same payload. Only the transport binds a room/sequence.
    internal static class DeskCommands231
    {
        internal static string Notice(Answer a)=>(a.Repeat?"Решение уже учтено. ":"")+a.Text;

        internal static Query Request(Order order,bool preview=false)
        {
            var route=preview?Rules23.Find(order)?.Route:"act";
            if(route==null)throw new InvalidOperationException("Для этого решения нет предварительного расчёта.");
            return new Query{Kind=route,Command=order,Target=route=="card"?order.Target:null};
        }

        internal static bool Confirm(IWin32Window owner,string title,string text)=>
            MessageBox.Show(owner,text,title,MessageBoxButtons.YesNo,MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2)==DialogResult.Yes;

        internal static string Cost21(Order order)
        {
            bool nhl=Nhl82.Is(order.Club);
            string money(decimal n)=>nhl?(n/10m).ToString("0.#")+" млн USD":n.ToString("0.#")+" млн ₽";
            string pay="Оклад за весь срок "+money(Pay29.Value(order.Amount,order.Cut29)*order.Years);
            if(order.Kind=="offer" && !nhl)
                pay+=order.Seller<0 || order.Fee==0?"   ·   Без компенсации клубу":"   ·   Клубу разово "+money(order.Fee);
            return pay;
        }

        internal static string OfferText(Order order,string preview=null)
        {
            string terms=Hockey.Roles[order.Role]+" · "+(Nhl82.Is(order.Club)?(order.Amount/10m).ToString("N1")+" млн USD":Pay29.Text(order.Amount,order.Cut29)+" млн ₽")+" за сезон × "+order.Years;
            return (String.IsNullOrEmpty(preview)?"":preview+"\r\n\r\n")+terms+"\r\n"+Cost21(order)+"\r\nОтправить предложение?";
        }

        internal static void PlayerAction(Form owner,string key,string name,PlayerOptions231 options,Action<string,bool> send)
        {
            bool flag=false;
            string question=null;
            switch(key)
            {
                case "coachRoles":question=CoachQuestion;break;
                case "captain64":question="Назначить капитаном вместо действующего? Условия договора сохраняются.";break;
                case "alternate64":question="Назначить ассистентом капитана? Доступно два места.";break;
                case "removeLetter64":question="Вывести игрока из капитанской группы? Условия договора сохраняются.";break;
                case "list":
                    flag=(options & PlayerOptions231.InList)==0;
                    question=flag?"Предложить игрока другим клубам на 28 дней? Вы сами решите, принимать ли предложения.":"Снять с обмена?";break;
                case "graduate":question="Перевести воспитанника в резерв клуба?";break;
                case "withdraw":question="Отозвать предложение?";break;
                case "watch":flag=(options & PlayerOptions231.Watch)==0;break;
                case "goalie":case "psychology":case "discuss":break;
                default:throw new ArgumentException(key);
            }
            if(question==null)send(key,flag);
            else Desk14.Ask(owner,name,question,()=>send(key,flag));
        }

        internal static string[] Feedback=>new[]{"Похвалить за форму","Поддержать после спада","Вместе разобрать спад"};
        internal const string CoachRoles="Вернуть все роли тренеру";
        internal const string CoachQuestion="Передать тренеру выбор тактики в равных составах, большинстве и меньшинстве? Обещанная роль по контракту сохранится.";
    }

    internal sealed partial class CoopDesk
    {
        void Preview231(Order order)=>Fetch(DeskCommands231.Request(order,true));
    }

    internal partial class Office
    {
        Order NewOrder231(string kind,Player p=null,int option=0,bool confirm=false,string arg=null)=>
            Order.Local(game,kind,p?.Id).With(option,confirm,arg);

        string Decide231(Order order,Reviewed231 review=null)
        {
            if(!Writable14())return Busy14;
            var result=Decision231.Local(game,order,review);
            string notice=DeskCommands231.Notice(result);
            if(result.Ok && !result.Repeat)return Change(()=>notice);
            reply.Text=notice;
            return notice;
        }

        void Training231(Player player,Order order)
        {
            if(!Writable14() || Resolve42(player.Id)!=player)return;
            var result=Decision231.SaveTraining(game,player,order,()=>Saves.Write(game,activeSave));
            if(!result.Ok)Desk14.Note(this,result.Text,"Тренировка и тактика");
            else if(order.Kind=="tactic"){Sync14(Selected?.Id);return;}
            RefreshDesks();
        }

        Order Contract231(Player p,string kind,decimal amount,int duration,int promise,int price=0)=>
            Order.Local(game,kind,p.Id).Salary29(p.Team,amount,duration,promise,price);

        string Estimate231(Order order)
        {
            string text=Estimate231(order,out var issue);
            return issue==null?text:issue+"\r\n\r\n"+text;
        }

        string Estimate231(Order order,out string issue)
        {
            var estimate=Decision231.Estimate(game,order);
            issue=estimate.Result.Ok?estimate.Card.SigningIssue:estimate.Result.Text;
            return estimate.Result.Ok ? estimate.Card.Request : "";
        }

        string HireScout231(ScoutProfile scout)=>
            Decide231(NewOrder231("hire",option:Array.IndexOf(ScoutProfile.Market,scout)));
        string RenewScout36(ScoutProfile scout)=>
            Decide231(NewOrder231("scoutRenew",option:Array.IndexOf(ScoutProfile.Market,scout)));
        string FireScout36(ScoutProfile scout)=>
            Decide231(NewOrder231("scoutFire",option:Array.IndexOf(ScoutProfile.Market,scout)));
        string Scout231(ScoutProfile scout,Player p)=>Scout231(scout,p,false);
        string Scout231(ScoutProfile scout,Player p,bool deep)=>
            Decide231(NewOrder231(deep?"scoutDeep":"scout",p,Array.IndexOf(ScoutProfile.Market,scout)));

        Order Mail231(ClubMessage letter,string kind,int? choice=null,bool accept=false)
        {
            int index=game.Inbox.IndexOf(letter);
            return Order.Local(game,kind,Projection.LetterKey23(letter,index)).With(choice??index,accept);
        }

        string Answer231(ClubMessage letter,string choice)
        {
            if(letter.Subject=="Предложение обмена")
                return Decide231(Mail231(letter,"exchange",accept:choice=="Принять обмен"));
            return Decide231(Mail231(letter,"reply",Array.IndexOf(Projection.Replies23(letter),choice)));
        }

        Order Package231(int seller,Player[] take,Player[] give,int payment,ClubMessage mail=null)
        {
            string key=mail==null?null:Projection.LetterKey23(mail,game.Inbox.IndexOf(mail));
            return Order.Local(game,"package").Trade(seller,take.Select(p=>p.Id).ToArray(),
                give.Select(p=>p.Id).ToArray(),payment,key);
        }

        void Confirm231(Player p,string message,Order order)
        {
            string key="ask/"+order.Kind+"/"+p.Id;
            int version=edits14.TryGetValue(key,out var prior)?prior:0;
            int team=p.Team,location=p.AffiliateId,until=p.ContractEnd41,basePay=p.Wage,baseCut=p.Cut29;
            bool rights=p.JuniorRights;
            Desk14.Ask(this,"Подтверждение",p.Name+"\r\n\r\n"+message,()=>{
                // A second confirmation of this action must be reviewed again even if
                // the first attempt was a rejected round of contract negotiations.
                edits14[key]=version+1;
                string text=Decide231(order);
                if(!String.IsNullOrEmpty(text))Desk14.Note(this,text,p.Name);
            },()=>Resolve42(p.Id)==p && team==p.Team && location==p.AffiliateId && rights==p.JuniorRights &&
                until==p.ContractEnd41 && basePay==p.Wage && baseCut==p.Cut29 && (!edits14.TryGetValue(key,out var next) || next==version) &&
                (order.Kind!="offer" || Selected!=p || (Pay29.Input(wage)==Pay29.Value(order.Amount,order.Cut29) && (int)years.Value==order.Years &&
                    role.SelectedIndex==order.Role && (int)fee.Value==order.Fee)));
        }
    }

    internal sealed partial class Order
    {
        internal Order Confirmed()
        {
            Confirm=true;
            return this;
        }
    }
}
