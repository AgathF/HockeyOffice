using System;
using System.Linq;

namespace HockeyOffice
{
    internal sealed partial class CardInfo
    {
        // Only populated for the requesting manager's draft, never in the player directory.
        public string SigningIssue;
    }

    internal sealed partial class Decision231
    {
        internal Answer PreviewContract(CardInfo card)
        {
            var p=Projection.Visible23(game,club,o.Target);
            if(card==null || p==null || p.Team!=o.Seller || (o.Kind=="offer")!=(p.Team!=club) ||
               o.Kind!="renew" && !game.Players.Contains(p) || p.JuniorRights ||
               o.Kind=="renew" && o.Role!=o.Option || p.Team<0 && o.Fee!=0)
                return Answer.No("Проверьте вид переговоров, клуб и игрока.");
            if(o.Kind=="offer" && game.Desk73(club,o.Seller))
            {
                var r=new Response();var a=LeagueTrade(r);card.Request=r.Preview??a.Text;return a;
            }
            bool allowed=true;
            if(o.Kind=="renew")
                card.SigningIssue=game.RenewalIssue86(p,o.Years,o.Amount,o.Role,o.Cut29);
            else if(o.Kind=="offer" && game.Domestic82(club,p))
                card.SigningIssue=game.BuyingIssue(p,club,o.Seller,o.Amount,o.Years,o.Role,o.Fee,o.Bonus,o.Cut29);
            card.Request=o.Kind=="role" ? game.RoleAnswer42(p,o.Role,false,out allowed)
                : game.OfferPreview42(p,o.Amount,o.Years,o.Role,o.Fee,o.Cut29);
            return allowed ? Answer.Yes("Предварительный ответ. Раунд не потрачен.") : Answer.No(card.Request);
        }

        internal static ClubBid SalePrice(Career c,Player player,int buyer)
        {
            if(player?.Team!=c.Club || !c.Offices7.Contains(buyer) || c.Managed(buyer) || !c.Available42(player,c.Club))
                return new ClubBid{Buyer=buyer,Reason="Выберите клуб ИИ и доступного игрока."};
            if(c.Ad87(player)!=null)
                return new ClubBid{Buyer=buyer,Reason="Выберите отклик в объявлении или сначала снимите его."};
            return c.BuyingPrice(player,buyer);
        }

        internal static ReleaseQuote42 ReleaseTerms(Career c,Player player,bool mutual,int percent)
        {
            if(player?.Team!=c.Club)return new ReleaseQuote42{Issue="Игрок сменил клуб.",Team=-1};
            return c.ReleaseTerms42(player,mutual,percent);
        }

        internal static PackageQuote42 Package23(Career game,int partner,string[] take,string[] give,int fee)
        {
            Player Resolve(string id) => game.Players.Find(x=>x.Id==id);
            return game.Quote42(partner,take.Select(Resolve).ToArray(),give.Select(Resolve).ToArray(),fee);
        }

        internal Answer PreviewTrade(Response response)
        {
            if(o.Kind=="package")
            {
                var q=Package23(game,o.Seller,o.Take,o.Give,o.Fee);
                if(q.Issue!=null) return Answer.No(q.Issue);
                string their=game.Managed(q.Partner) ? "Окончательное решение примет второй менеджер." :
                    q.Accepted ? "Клуб согласен." : q.Them.Need+" Встречные условия · "+Career.Payment42(q.Minimum);
                response.Preview="Получаем · "+string.Join(", ",q.Take.Select(p=>p.Name))+
                    "\r\nОтдаём · "+string.Join(", ",q.Give.Select(p=>p.Name))+"\r\n"+Career.Payment42(q.Fee)+
                    "\r\nНаш бюджет после обмена · "+Career.Amount41(q.Us.Money)+" млн ₽.\r\n"+
                    (game.Managed(q.Partner) ? "Условия регистрации соблюдены." :
                        "Под потолком · "+Career.Amount41(game.SalaryCap*1000000L-q.Us.After.Cap)+" млн ₽.")+"\r\n"+their;
                return q.Accepted ? Answer.Yes("Предварительный расчёт.") : Answer.No(response.Preview);
            }
            var who=game.Players.Find(p=>p.Id==o.Target && p.Team==club && !p.Relief && !p.Retired);
            if(who==null)return Answer.No("Хоккеист недоступен.");
            if(o.Kind=="sell")
            {
                var bid=SalePrice(game,who,o.Seller);
                if(!bid.Available)return Answer.No(bid.Reason);
                response.Preview=who.Name+" → "+Hockey.Clubs[o.Seller]+" · "+bid.Value+" млн ₽."+
                    (game.Desk73(club,o.Seller)?" Клуб и игрок должны согласовать договор.":" Договор сохраняется.")+
                    (game.Room==null?"":" Проверка и регистрация при смене дня.");
                // Confirm the displayed fee without mutating the draft.
                response.Sale23=bid.Value;
            }
            else
            {
                var release=ReleaseTerms(game,who,o.Role==1,o.Option);
                if(release.Issue!=null)return Answer.No(release.Issue);
                response.Preview=who.Name+" · "+release.Terms+"\r\nК выплате сейчас "+Career.Amount41(release.Now)+
                    " млн ₽. Остаток в бюджете "+Career.Amount41(release.Cash)+" млн ₽.";
            }
            return Answer.Yes("Предварительный расчёт.");
        }

        internal Answer Package()
        {
            if(!o.Confirm)return Answer.No("Подтвердите состав обмена.");
            var q=Package23(game,o.Seller,o.Take,o.Give,o.Fee);
            if(q.Issue!=null)return Answer.No(q.Issue);
            if(!game.Managed(q.Partner))
            {
                ClubMessage letter=null;
                if(o.Ref23!=null)
                {
                    letter=game.Inbox.Where((x,i)=>x.Subject=="Предложение обмена" && String.IsNullOrEmpty(x.Resolution) &&
                        game.Day<=x.Day+5 && x.Sender==Hockey.Clubs[q.Partner] && Projection.LetterKey23(x,i)==o.Ref23).FirstOrDefault();
                    if(letter==null)return Answer.No("Проверьте исходную заявку.");
                    if(letter.Package42==null && q.Take.Length==1 && q.Give.Length==1)
                        return Answer.Yes(game.CounterTrade(letter,q.Take[0],q.Give[0],q.Fee));
                }
                var submitted=reviewed?.Package??q;
                if(submitted.Partner!=q.Partner || submitted.Fee!=q.Fee || submitted.Day!=q.Day ||
                    !submitted.Take.SequenceEqual(q.Take) || !submitted.Give.SequenceEqual(q.Give))return invalid;
                if(game.Room!=null)return game.QueueExchange42(q,letter);
                string result=game.Execute42(submitted,letter);
                return q.Take.All(x=>x.Team==club) ? Answer.Yes(result) : Answer.No(result);
            }
            return people==null ? invalid : people.ProposePackage(q);
        }
    }
}
