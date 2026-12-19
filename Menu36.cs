using System;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal partial class Office
    {
        // G8.5 can plug in its host-projected availability and shared order
        // editor here. Neither a scouting report nor a contract quote is a bid.
        internal Func<Player,string> InternationalIssue36 { get; set; }
        internal Action<Player> InternationalEditor36 { get; set; }

        string OfferIssue36(Player p)
        {
            if(p==null || game==null || p.Retired || p.Relief || p.Team==game.Club)
                return "Выберите игрока другого клуба или свободного агента.";
            if(game.Youth41.Contains(p))
                return "Игрок выступает в МХЛ. Сначала нужно определить его права после выпуска.";
            if(game.Reserve82.Contains(p))
                return "Игрок в резерве НХЛ. Обмен доступен после вызова в заявку.";
            if(!game.Domestic82(game.Club,p))
            {
                if(InternationalEditor36==null || InternationalIssue36==null)
                    return "Международные переговоры пока недоступны. Можно изучить игрока и добавить его в наблюдение.";
                return InternationalIssue36(p);
            }
            if(Nhl82.Is(p.Team))return game.Players.Contains(p)?null:"Хоккеиста нет в заявке клуба.";
            if(game.World73 && p.Team>=0)
            {
                var block=game.Block73(p,p.Team);
                if(block!=null)return block;
                if(!game.Window73(p.Team,game.Club) && (!game.Rights73(p) || game.Cross73(p.Team,game.Club)))
                    return "Окно переходов между клубами закрыто.";
                if(game.Rights73(p) || game.Desk73(p.Team,game.Club))return null;
            }
            if(!game.Players.Contains(p) || p.JuniorRights || p.InSystem)
                return "Для сделки нужен действующий договор в основной команде или доступные права клуба.";
            if((Projection.Actions82(game,p) & PlayerOptions231.Offer)!=0)return null;
            if(!game.RegistrationWindow42(game.Club,game.Date))return "Регистрация в лиге закрыта.";
            var talk=game.Talks.FirstOrDefault(x=>x.PlayerId==p.Id && x.BlockedUntil>game.Day);
            if(talk!=null)return "Вернуться к переговорам можно "+game.DateOf(talk.BlockedUntil)+".";
            if(!game.CanRegister(game.Club,p))return "При нынешнем составе игрок не проходит ограничения заявки.";
            return "Проверьте срок регистрации и паузу после последнего перехода игрока.";
        }

        string DealCaption36(Player p)
        {
            if(!game.Domestic82(game.Club,p))return "Международные переговоры";
            if(Nhl82.Is(p.Team))return "Обмен НХЛ";
            if(game.Rights73(p))return "Приобрести права";
            if(p.Team<0)return "Предложить контракт";
            return game.Desk73(p.Team,game.Club)?"Покупка или обмен":"Начать переговоры";
        }

        void OpenNegotiation36(Player p)
        {
            if(p==null)return;
            var issue=OfferIssue36(p);
            if(issue!=null){MessageBox.Show(this,issue,p.Name);return;}
            if(!game.Domestic82(game.Club,p)){InternationalEditor36(p);return;}
            if(Nhl82.Is(p.Team)){OpenTrade82(p.Id);return;}
            if(game.Rights73(p) || game.Desk73(p.Team,game.Club)){OfferDesk73(p);return;}
            ApproachPlayer(p);
            Activate();
        }

        void QuotePlayer36(Player p)
        {
            if(p==null)return;
            // Read-only preflight, with no reset of the manager's market filters.
            string quote=Nhl82.Is(p.Team) ? "Обмен с сохранением договора. "+game.ContractText41(p) :
                game.Desk73(p.Team,game.Club) ? game.Card73(p)+"\r\n"+game.ReportTerms(p) :
                Estimate231(Contract231(p,"offer",Math.Max(1,(int)wage.Value),2,1));
            MessageBox.Show(this,quote,p.Name+" · условия перехода");
        }
    }
}
