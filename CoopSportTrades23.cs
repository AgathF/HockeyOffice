using System;
using System.Linq;

namespace HockeyOffice
{
    internal sealed partial class Session
    {
        bool CurrentDraft23(Manager m, Order o)
        {
            return o.Room==Data.Id && o.Club==m.Club && o.Day==game.Day && !m.Ready &&
                o.Revision==Data.Version && o.Number==m.Receipts.Count+1 && !m.Receipts.Any(r=>r.Id==o.Id);
        }

        Answer PreviewContract23(Manager m, Order draft, CardInfo card)
        {
            var p=Projection.Visible23(game,m.Club,draft.Target);
            if(card==null || p==null || p.Team!=draft.Seller || (draft.Kind=="offer")!=(p.Team!=m.Club) ||
               draft.Kind!="renew" && !game.Players.Contains(p) || p.JuniorRights ||
               draft.Kind=="renew" && draft.Role!=draft.Option || p.Team<0 && draft.Fee!=0)
                return Answer.No("Проверьте вид переговоров, клуб и игрока.");
            bool allowed;
            card.Request=draft.Kind=="role" ? game.RoleAnswer42(p,draft.Role,false,out allowed)
                : game.OfferPreview42(p,draft.Amount,draft.Years,draft.Role,draft.Fee);
            return Answer.Yes("Предварительный ответ. Раунд не потрачен.");
        }

        PackageQuote42 Package23(int partner,string[] take,string[] give,int fee)
        {
            Player Resolve(string id) => game.Players.Find(x=>x.Id==id);
            return game.Quote42(partner,take.Select(Resolve).ToArray(),give.Select(Resolve).ToArray(),fee);
        }

        Answer Preview23(Manager m,Order o,Response response)
        {
            if(o.Kind=="package")
            {
                var q=Package23(o.Seller,o.Take,o.Give,o.Fee);
                if(q.Issue!=null) return Answer.No(q.Issue);
                string their=game.Managed(q.Partner) ? "Окончательное решение примет второй менеджер." :
                    q.Accepted ? "Клуб согласен." : q.Them.Need+" Встречные условия · "+Career.Payment42(q.Minimum);
                response.Preview="Получаем · "+string.Join(", ",q.Take.Select(p=>p.Name))+
                    "\r\nОтдаём · "+string.Join(", ",q.Give.Select(p=>p.Name))+"\r\n"+Career.Payment42(q.Fee)+
                    "\r\nНаша касса после обмена · "+Career.Amount41(q.Us.Money)+" млн ₽.\r\n"+
                    (game.Managed(q.Partner) ? "Условия регистрации соблюдены." :
                        "Под потолком · "+Career.Amount41(game.SalaryCap*1000000L-q.Us.After.Cap)+" млн ₽.")+"\r\n"+their;
                return q.Accepted ? Answer.Yes("Предварительный расчёт.") : Answer.No(response.Preview);
            }
            var who=game.Players.Find(p=>p.Id==o.Target && p.Team==m.Club && !p.Relief && !p.Retired);
            if(who==null)return Answer.No("Хоккеист недоступен.");
            if(o.Kind=="sell")
            {
                if(!Hockey.Teams.Contains(o.Seller) || game.Managed(o.Seller) || !game.Available42(who,m.Club))
                    return Answer.No("Выберите клуб ИИ и доступного игрока.");
                var bid=game.BuyingPrice(who,o.Seller);
                if(!bid.Available)return Answer.No(bid.Reason);
                response.Preview=who.Name+" → "+Hockey.Clubs[o.Seller]+" · "+bid.Value+" млн ₽. Договор сохраняется.";
                // A quoted fee must travel back in the confirmed command. Never mutate the client's draft.
                response.Sale23=bid.Value;
            }
            else
            {
                var release=game.ReleaseTerms42(who,o.Role==1,o.Option);
                if(release.Issue!=null)return Answer.No(release.Issue);
                response.Preview=who.Name+" · "+release.Terms+"\r\nК выплате сейчас "+Career.Amount41(release.Now)+
                    " млн ₽. Остаток в кассе "+Career.Amount41(release.Cash)+" млн ₽.";
            }
            return Answer.Yes("Предварительный расчёт.");
        }

        Answer OfferPackage23(Manager m,Order o)
        {
            if(!o.Confirm)return Answer.No("Подтвердите состав обмена.");
            var q=Package23(o.Seller,o.Take,o.Give,o.Fee);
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
                string result=game.Execute42(q,letter);
                return q.Take.All(x=>x.Team==m.Club) ? Answer.Yes(result) : Answer.No(result);
            }
            if(o.Ref23!=null)
            {
                var old=Data.Requests.Find(r=>r.Id==o.Ref23 && r.Bundle23!=null && r.Buyer==q.Partner &&
                    r.Seller==m.Club && r.Until>=game.Day);
                if(old==null)return Answer.No("Обновите исходную заявку.");
                CloseBid(old,"Вместо прежнего пакета поступили встречные условия.");
            }
            var request=new TransferRequest {Id=Wire.NewId(), Buyer=m.Club,Seller=q.Partner,Player=o.Take[0],
                Fee=q.Fee,Until=game.Day+5,Bundle23=new PackageBid42{Take=o.Take.ToArray(),Give=o.Give.ToArray(),Fee=q.Fee}};
            Data.Requests.Add(request);
            Notify23(request,"Обмен · вам предлагают "+string.Join(", ",q.Give.Select(p=>p.Name))+
                " за "+string.Join(", ",q.Take.Select(p=>p.Name))+". "+Career.Payment42(-q.Fee)+".");
            return Answer.Yes("Пакет передан второму менеджеру до "+game.DateOf(request.Until)+".");
        }

        void Notify23(TransferRequest r,string message)
        {
            var recipient=Data.Members.Single(x=>x.Club==r.Recipient23);
            var body=message+" Ответьте в разделе «Заявки» до "+game.DateOf(r.Until)+".";
            Mailbox(recipient).Add(new ClubMessage{Day=game.Day,Sender=Hockey.Clubs[r.Sender23],Subject="Условия сделки",Body=body});
            Personal(recipient,body);
        }

        Answer AcceptPackage23(TransferRequest r)
        {
            var q=Package23(r.Buyer,r.Bundle23.Give,r.Bundle23.Take,-r.Bundle23.Fee);
            if(q.Issue!=null)return Answer.No(q.Issue);
            var reply=game.Execute42(q,consent23:r);
            if(!q.Take.All(x=>x.Team==r.Seller))return Answer.No(reply);
            CloseBid(r,"Обмен зарегистрирован.");
            Publish("Обмен между «"+Hockey.Clubs[r.Buyer]+"» и «"+Hockey.Clubs[r.Seller]+"».");
            return Answer.Yes(reply);
        }

        Answer Counter23(Manager m,Order o)
        {
            var r=Data.Requests.Find(x=>x.Id==o.Target && x.Recipient23==m.Club && x.Bundle23==null && x.Until>=game.Day);
            if(r==null || o.Fee==r.Fee)return Answer.No("Проверьте заявку и измените сумму.");
            var p=game.Players.Find(x=>x.Id==r.Player && x.Team==r.Seller);
            if(p==null || !game.Available42(p,r.Seller))return Answer.No("Игрок уже недоступен.");
            if(m.Club==r.Buyer && game.BuyingIssue(p,r.Buyer,r.Seller,r.Salary,r.Term,r.Role,o.Fee,0)!=null)
                return Answer.No("Невозможно зарегистрировать встречное предложение.");
            r.Counter23=!r.Counter23;
            r.Id=Wire.NewId(); // an acceptance of the former price must no longer match
            r.Fee=o.Fee;
            Notify23(r,p.Name+" · встречная компенсация "+r.Fee+" млн ₽.");
            return Answer.Yes("Встречная цена отправлена. Срок и договор игрока прежние.");
        }

        void Expire23()
        {
            foreach(var r in Data.Requests.ToArray())
            {
                bool Own(string id,int club)=>game.Players.Any(p=>p.Team==club && p.Id==id && !p.Retired && !p.InSystem && !p.Relief);
                if(r.Until<game.Day || (r.Bundle23==null ? !Own(r.Player,r.Seller) :
                    r.Bundle23.Take.Any(x=>!Own(x,r.Seller)) || r.Bundle23.Give.Any(x=>!Own(x,r.Buyer))))
                    CloseBid(r,"Заявка истекла или состав изменился.");
            }
        }

        void AfterSport23(Order o,long before,int moved)
        {
            // Do not announce private negotiations, reports or assignments to the rest of the room.
            bool roster=moved!=Data.Transfers.Count || o.Kind=="down" || o.Kind=="rehab" || o.Kind=="promote" ||
                o.Kind=="graduate" || o.Kind=="release" || o.Kind=="draft";
            if(roster) Expire23();
            if(Data.Version==before && (roster || o.Kind=="list" || o.Kind=="number"))Data.Version++;
        }
    }

    internal sealed partial class Response { public int Sale23; }
}
