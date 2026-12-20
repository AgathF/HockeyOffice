using System;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal partial class Office
    {
        MarketRow85 InternationalRow36(Player p) => game.OnInternationalMarket85(p,game.Club)
            ? game.InternationalRow85(p,game.Club) : null;

        internal string InternationalIssue36(Player p) => MarketRow85.Issue36(InternationalRow36(p));
        void InternationalEditor36(Player p) => OpenInternational85(p.Id);

        internal string OfferIssue36(Player p)
        {
            if(p==null || game==null || p.Retired || p.Relief || p.Team==game.Club)
                return "Выберите игрока другого клуба или свободного агента.";
            if(game.Youth41.Contains(p))
                return "Игрок выступает в МХЛ. Сначала нужно определить его права после выпуска.";
            if(!game.Domestic82(game.Club,p))return InternationalIssue36(p);
            return game.Block87(p,game.Club) is string reason && game.ExchangeIssue87(p,game.Club)!=null ? reason : null;
        }

        bool ExchangeOnly87(Player p)=>p!=null && p.Team>=0 && p.Team!=game.Club &&
            game.Domestic82(game.Club,p) && !Nhl82.Is(p.Team) && game.DirectIssue87(p,game.Club)!=null &&
            game.ExchangeIssue87(p,game.Club)==null;

        string DealCaption36(Player p)
        {
            if(!game.Domestic82(game.Club,p))return InternationalRow36(p)?.Caption36??"Международный рынок";
            if(Nhl82.Is(p.Team))return "Обмен НХЛ";
            if(ExchangeOnly87(p))return "Предложить обмен";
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
            if(ExchangeOnly87(p)){OpenSwap(p);return;}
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
