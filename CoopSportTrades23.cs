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

        Answer ProposePackage231(Manager m,Order o,PackageQuote42 q)
        {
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
            var q=Decision231.Package23(game,r.Buyer,r.Bundle23.Give,r.Bundle23.Take,-r.Bundle23.Fee);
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
            var impact=Rules23.Find(o).Impact;
            bool movedPlayers=moved!=Data.Transfers.Count;
            if(movedPlayers || impact==Impact231.Roster)Expire23();
            if(Data.Version==before && movedPlayers && o.Kind=="offer")
            {
                var transfer=Data.Transfers.Last();
                var player=game.FindPro(transfer.Player);
                Publish((player?.Name??transfer.Player)+" переходит в «"+Hockey.Clubs[transfer.Buyer]+"» · № "+transfer.Id.Substring(0,8));
            }
            if(Data.Version==before && movedPlayers && o.Kind=="exchange")
                Publish("Обмен между «"+Hockey.Clubs[o.Club]+"» и «"+game.Inbox[o.Option].Sender+"».");
            if(Data.Version==before && (movedPlayers || impact!=Impact231.Private))Data.Version++;
        }
    }

    internal sealed partial class Response { public int Sale23; }
}
