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

        bool YouthRoute9(Player p)=>game.Youth41.Contains(p) ||
            p.JuniorRights && !p.Signed && p.AffiliateId<0 && game.Farm.Contains(p) &&
            p.AgeIn(game.SeasonYear)<=23 && !Nhl82.Is(game.Club);

        internal string OfferIssue36(Player p)
        {
            if(p==null || game==null || p.Retired || p.Relief || p.Team==game.Club)
                return "Выберите игрока другого клуба или свободного агента.";
            if(YouthRoute9(p))
                return null; // Terms and permitted actions are resolved by the youth market.
            if(!game.Domestic82(game.Club,p))return InternationalIssue36(p);
            return game.Block87(p,game.Club) is string reason && game.ExchangeIssue87(p,game.Club)!=null ? reason : null;
        }

        bool ExchangeOnly87(Player p)=>p!=null && p.Team>=0 && p.Team!=game.Club &&
            game.Domestic82(game.Club,p) && !Nhl82.Is(p.Team) && game.DirectIssue87(p,game.Club)!=null &&
            game.ExchangeIssue87(p,game.Club)==null;

        string DealCaption36(Player p)
        {
            if(YouthRoute9(p))return "Рынок молодёжи";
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
            if(YouthRoute9(p)){OpenYouthMarket9(p.Id);return;}
            var issue=OfferIssue36(p);
            if(issue!=null){Desk14.Note(this,issue,p.Name);return;}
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
            if(YouthRoute9(p)){Desk14.Note(this,game.YouthTerms9(p),p.Name);return;}
            string quote=Nhl82.Is(p.Team) ? "Обмен с сохранением договора. "+game.ContractText41(p) :
                game.Desk73(p.Team,game.Club) ? game.Card73(p)+"\r\n"+game.ReportTerms(p) :
                Estimate231(Contract231(p,"offer",p.Team<0?Pay29.Input(wage):Math.Ceiling(wage.Value),2,1));
            Desk14.Note(this,quote,p.Name+" · условия перехода");
        }
    }
}
