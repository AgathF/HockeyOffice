using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    // Save object only. A second manager sees only the contracts they will pay.
    public sealed class Leg24
    {
        public string Id;
        public int Wage, Years, Role;
        internal Player Resolve(Career c)=>c.Players.FirstOrDefault(p=>p.Id==Id)??c.Farm.FirstOrDefault(p=>p.Id==Id);
        internal string Text(Career c,bool terms)
        {
            string name=Resolve(c)?.Name??Id;
            return !terms || Years==0?name:name+" · "+Wage+" млн ₽ × "+Years+" · "+Hockey.Roles[Role];
        }
    }

    public sealed partial class LeagueBid24
    {
        public string Id;
        public int Buyer,Seller,Fee,Until;
        public bool Rights,Counter,Approved;
        public Leg24[] Take,Give;
        // The AI has no manager desk. Only the host planner sets this due day.
        [System.Xml.Serialization.XmlAttribute] public int Registration18;
        public bool ShouldSerializeRegistration18()=>Registration18!=0;
        internal bool Has(int t)=>Buyer==t || Seller==t;
        internal int Sender=>Counter?Seller:Desk42;
        internal IEnumerable<Leg24> All=>Take.Concat(Give);
        internal Proposal73 Single(Career c)
        {
            var a=Take[0];var b=Give.FirstOrDefault();
            return new Proposal73{Buyer=Buyer,Seller=Seller,Take=a.Resolve(c),Give=b?.Resolve(c),Fee=Fee,
                Wage=a.Wage,Years=a.Years,Role=a.Role,Rights=Rights,ReturnWage=b?.Wage??0,ReturnYears=b?.Years??0,ReturnRole=b?.Role??0};
        }
        internal bool Matches(Proposal73 d)=>d.Buyer==Buyer && d.Seller==Seller && d.Fee==Fee && d.Rights==Rights &&
            Take.Length==1 && Take[0].Id==d.Take?.Id && Take[0].Wage==d.Wage && Take[0].Years==d.Years && Take[0].Role==d.Role &&
            (Give.Length==0?d.Give==null:Give.Length==1 && Give[0].Id==d.Give?.Id && Give[0].Wage==d.ReturnWage &&
             Give[0].Years==d.ReturnYears && Give[0].Role==d.ReturnRole);
        internal string Description(Career c,int t,bool pending=true)
        {
            string side(Leg24[] group,int club)=>Hockey.Clubs[club]+" получает "+(Rights?"права на ":"")+
                string.Join(", ",group.Select(x=>x.Text(c,t==club)));
            string payment=Fee<0?"Доплата покупателю · "+(-Fee)+" млн ₽.":"Компенсация продавцу · "+Fee+" млн ₽.";
            string status=Rights?" Только права без договора и места в составе.":
                Kind42==TermsKind42.Exchange?" Договоры остаются в силе.":
                Kind42==TermsKind42.Sale?" Условия продажи будут проверены повторно.":" Новые договоры требуют согласия игроков.";
            return side(Take,Buyer)+(Give.Length>0?"\r\n"+side(Give,Seller):"")+"\r\n"+payment+(pending?status:Rights?" Переданы только права.":"")+
                (pending && Approved?"\r\nПроверка и регистрация при переходе дня.":"");
        }
        internal BidInfo View(Career c,int t)=>new BidInfo{Id=Id,Buyer=Buyer,Seller=Seller,Player=Take[0].Id,
            Fee=Fee,Until=Until,Counter=Counter || Kind42==TermsKind42.Sale,Details24=Description(c,t),Approved24=Approved,
            Take=Take.Select(x=>x.Id).ToArray(),Give=Give.Select(x=>x.Id).ToArray()};
    }
    internal sealed partial class BidInfo { public string Details24; public bool Approved24; }

    internal static partial class Rules23
    {
        static bool LeagueShape24(Order o)=>Only(o,"tswyrfocpg") && o.Seller>=0 && o.Fee>=0 && o.Fee<=10000 &&
            (o.Take==null || o.Take.Length>0 && o.Take.Length<=3 && o.Take[0]==o.Target) && (o.Give==null || o.Give.Length>0 && o.Give.Length<=3) &&
            (o.Option==1?o.Give==null && o.Take==null && o.Amount==0 && o.Role==0 && o.Years==0:
            o.Option==0 && o.Role>=0 && o.Role<=2 && (o.Amount==0 && o.Role==0 && o.Years==0 ||
                o.Amount>=1 && o.Amount<=250 && o.Years>=1 && o.Years<=4));
    }
    internal sealed partial class Decision231
    {
        internal Answer LeagueTrade(Response preview=null)
        {
            var source=reviewed?.League;
            if(!game.World73 || source!=null && (people!=null || source.Buyer!=club) || source==null && o.Target==null)return invalid;
            int seller=source?.Seller??o.Seller;
            bool rights=source?.Rights??(o.Kind=="leagueTrade" && o.Option==1);
            if(!game.Offices7.Contains(seller) || seller==club || !game.Desk73(club,seller) && !rights && source==null)return invalid;
            var bid=new LeagueBid24{Buyer=club,Seller=seller,Fee=source?.Fee??o.Fee,Until=game.Day+5,Rights=rights};
            Leg24 build(string id,bool back)
            {
                var player=Projection.Visible23(game,club,id);
                int from=back?club:seller, to=back?seller:club;
                if(player==null || game.Block73(player,from)!=null || game.Rights73(player)!=rights)return null;
                if(rights)return new Leg24{Id=id};
                if(source!=null)return new Leg24{Id=id,Wage=back?source.ReturnWage:source.Wage,
                    Years=back?source.ReturnYears:source.Years,Role=back?source.ReturnRole:source.Role};
                if(!back && id==o.Target && o.Amount>0)return new Leg24{Id=id,Wage=o.Amount,Years=o.Years,Role=o.Role};
                int role=game.CredibleRole42(player,to);
                return new Leg24{Id=id,Role=role,Years=2,Wage=game.Wage73(player,to,2,role)};
            }
            bid.Take=(o.Take??new[]{source?.Take?.Id??o.Target}).Select(id=>build(id,false)).ToArray();
            bid.Give=(o.Give??(source?.Give==null?Array.Empty<string>():new[]{source.Give.Id})).Select(id=>build(id,true)).ToArray();
            if(bid.All.Any(x=>x==null))return Answer.No("Проверьте владельца, паузу после перехода, договор и статус командирования. Права покупаются отдельно.");
            return game.Submit24(bid,preview);
        }
    }

    public partial class Career
    {
        public List<LeagueBid24> LeagueBids24=new List<LeagueBid24>();
        public bool ShouldSerializeLeagueBids24()=>LeagueBids24.Count>0;
        internal Answer Submit24(LeagueBid24 bid,Response preview)
        {
            if(bid.Buyer!=Club || !World73 || bid.Registration18!=0)return Answer.No("Нет права подачи заявки.");
            var issue=VerifyDeal24(bid);
            if(issue!=null)return Answer.No(issue);
            bool person=Managed(bid.Seller);
            string description=bid.Description(this,Club)+(person?"\r\nРешение за вторым менеджером.":"\r\nСравнение заявок при переходе дня.");
            if(Active65 && Lower7(Club) && !bid.Rights)
            {
                var wages=bid.Take.ToDictionary(x=>x.Id,x=>x.Wage);
                long payroll=Limits41(Club,leaving:bid.Give.Select(x=>x.Resolve(this)).ToArray(),
                    joining:bid.Take.Select(x=>x.Resolve(this)).ToArray(),agreed24:p=>wages[p.Id]).Payroll;
                description=BudgetRisk14(Club,payroll,bid.Fee)+description;
            }
            if(preview!=null){preview.Preview=description;return Answer.Yes(description);}
            var old=LeagueBids24.Find(x=>x.Buyer==Club && x.Take.Any(p=>bid.Take.Any(t=>t.Id==p.Id)));
            if(old!=null)return Answer.No("Уже есть заявка на этого игрока. Сначала отзовите её или дождитесь регистрации.");
            if(!person && PromisedElsewhere42(bid))return Answer.No("Игрок встречного пакета уже участвует в согласованной сделке.");
            bid.Id=Wire.NewId();bid.Approved=!person;
            LeagueBids24.Add(bid);
            if(person)Notify24(bid,bid.Seller,"Новые условия · ответьте на вкладке «Заявки»");
            if(Room!=null)Room.Version++;
            return Answer.Yes(description);
        }

        string VerifyDeal24(LeagueBid24 b)
            => ValidateLeague18(b,false);

        string ValidateLeague18(LeagueBid24 b,bool automatic)
        {
            if(!World73 || b.Buyer==b.Seller || !Offices7.Contains(b.Buyer) || !Offices7.Contains(b.Seller) ||
                (automatic ? Managed(b.Buyer) || Managed(b.Seller) || !Cross73(b.Buyer,b.Seller) && !RecoveryBid20(b) || b.Rights ||
                    !b.Approved || b.Kind42!=TermsKind42.League || b.Registration18<Day || b.Registration18>Day+1 :
                    b.Buyer!=Club || b.Registration18!=0) ||
                b.Take.Length==0 || b.Take.Length>3 || b.Give.Length>3 || Day>b.Until || b.Fee<0 || b.Fee>10000 ||
                b.All.Select(x=>x.Id).Distinct().Count()!=b.All.Count() || b.Take.Any(x=>x.Resolve(this)?.Team!=b.Seller) ||
                b.Give.Any(x=>x.Resolve(this)?.Team!=b.Buyer))return "Истёк срок, изменился состав или игрок указан дважды.";
            if(automatic){
                string issue=Terms18(b);
                if(issue!=null)return issue;
            }
            if(b.Take.Length==1 && b.Give.Length<=1)return Check73(b.Single(this),automatic).Reason;
            if(b.Rights || !Window73(b.Seller,b.Buyer) || b.Give.Length==0)return "Проверьте окно обменов и состав пакета.";
            if(Available14(b.Buyer)<b.Fee*Million41 || Accounts[b.Buyer].Unpaid73>0)return "Не хватает средств на компенсацию или осталась просрочка.";

            foreach(var leg in b.All)
            {
                var player=leg.Resolve(this);
                int t=player.Team==b.Buyer?b.Seller:b.Buyer;
                if(Block73(player,player.Team)!=null || Reserved85(player.Id) || Rights73(player) || leg.Wage<1 || leg.Wage>250 ||
                    leg.Years<1 || leg.Years>4 || leg.Role<0 || leg.Role>2 ||
                    !Lower7(t) && player.AgeIn(FinanceYear41)>=22 && leg.Wage<3)return "Недопустимый статус или договор в пакете.";
                var consent=Consent73(player,t,leg.Wage,leg.Years,leg.Role,Wage73(player,t,leg.Years,leg.Role));
                if(consent!=null)return t==Club?consent:"Нет согласия на встречный переход.";
            }
            string reason=SellerIssue42(b);
            if(reason!=null)return reason;
            if(!Managed(b.Seller))
            {
                int price=LeaguePrice42(b);
                if(b.Fee<price)return "Клуб просит "+price+" млн ₽. Учитываются место в звеньях, зарплата и срок каждого договора.";
            }
            foreach(int team in new[]{b.Buyer,b.Seller})
            {
                bool buyer=team==b.Buyer;
                var terms=(buyer?b.Take:b.Give).ToDictionary(x=>x.Id);
                var added=terms.Values.Select(x=>x.Resolve(this)).ToArray();
                var lost=(buyer?b.Give:b.Take).Select(x=>x.Resolve(this)).ToArray();
                var pool=Roster18(team).Where(p=>!p.Relief && !p.JuniorRights)
                    .Except(lost).Concat(added).ToArray();
                if(FarmRoles.Any(pos=>pool.Count(p=>p.Position==pos)<MinimumSide15(pos)))
                    return "Нельзя оставить клуб без глубины на позиции.";
                if(Lower7(team))
                {
                    var issue=RosterLimits24(team,pool.Except(added).ToArray(),added);
                    if(issue!=null)return issue;
                }
                else if(ForeignQuota.Applies(team) && pool.Count(p=>Keeper42(p) && CountsAt64(team,p))>1)return ForeignQuota.KeeperWarning;
                foreach(bool registered in new[]{true,false})
                {
                    var cap=Limits41(team,registered:registered,leaving:lost,joining:added,agreed24:p=>terms[p.Id].Wage);
                    if(registered && Limited20(team))
                    {
                        long spent=buyer?b.Fee*Million41:0;
                        if(Room20(team,cap.Payroll,terms.Values.Sum(l=>(long)l.Wage)*Million41+spent,spent)!=null)
                            return "Пакет превышает лимит санации одной из сторон.";
                    }
                    if(registered && Active65 && Lower7(team) && cap.Payroll>ReferencePay15(team)*120/100 &&
                        cap.Payroll>AnnualWages(team) && !Managed(team))
                        return "ВХЛ · пакет увеличивает неподъёмную ведомость.";
                    if(cap.Cap>Cap73(team)*Million41 && (!Active65 || !Lower7(team) || cap.Cap>=Limits41(team,registered:registered).Cap) || cap.Floor<Minimum41(team) && cap.Floor<Limits41(team,registered:registered).Floor)
                        return "Пакет нарушает финансовые лимиты.";
                    if(!Managed(team) && registered && Forecast41(team,cap.Payroll-AnnualWages(team),buyer?b.Fee:-b.Fee,lost,added).Low<Math.Min(0,Forecast41(team).Low))
                        return "Второй клуб не подтверждает бюджет.";
                }
                for(int y=FinanceYear41+1;y<FinanceYear41+terms.Values.Max(l=>l.Years);y++)
                {
                    long next=FutureCap41(team,y)-lost.Sum(p=>Committed42(team,p,y))+
                        added.Sum(p=>FutureCap41(team,y,p,null,terms[p.Id].Wage,terms[p.Id].Years)-FutureCap41(team,y));
                    if(next>Cap73(team,y)*Million41)return "Пакет превышает лимит будущего сезона.";
                }
            }
            return null;
        }

        void Notify24(LeagueBid24 b,int team,string subject,bool pending=true)=>
            MailTo(team,"Рынок лиг",subject,b.Description(this,team,pending),Day,b.Take[0].Id);
        internal Answer Reply24(Order o)
        {
            var b=LeagueBids24.FirstOrDefault(x=>x.Id==o.Target && x.Has(Club));
            if(b==null || b.Until<Day || b.Approved && (o.Kind!="recall" || b.Desk42!=Club) ||
                !b.Approved && (o.Kind=="recall")!=(Club==b.Sender))return Answer.No("Решение недоступно.");
            int other=b.Buyer==Club?b.Seller:b.Buyer;
            if(o.Kind=="counter")
            {
                if(b.Fee==o.Fee)return Answer.No("Измените компенсацию.");
                b.Counter=!b.Counter;b.Id=Wire.NewId();b.Fee=o.Fee;
                Notify24(b,other,"Встречная цена · вкладка «Заявки»");
            }
            else if(o.Kind=="accept")
            {
                string issue=null;
                AsManager(b.Buyer,()=>issue=VerifyDeal24(b));
                if(issue!=null)return Answer.No("Условия больше не выполняются. Предложите новую сделку.");
                if(PromisedElsewhere42(b))return Answer.No("Игрок уже участвует в согласованной сделке. Измените состав заявки.");
                b.Approved=true;b.Counter=false;
                Notify24(b,other,"Согласовано · проверка при смене дня");
            }
            else
            {
                LeagueBids24.Remove(b);Changed62(b.Buyer);Changed62(b.Seller);Notify24(b,other,"Предложение снято");
            }
            Room.Version++;
            return Answer.Yes(o.Kind=="counter"?"Новая цена отправлена.":o.Kind=="accept"?"Передано на регистрацию.":"Заявка закрыта.");
        }

        internal void SettleLeague24()=>SettleBatch18(false);

        void SettleBatch18(bool automatic)
        {
            if(!LeagueBids24.Any(x=>(x.Registration18!=0)==automatic && x.Registration18<=Day))return;
            // One locked pass before the calendar changes. Every later package is
            // rechecked against the new ledger, even when only one leg overlaps.
            var occupied=new HashSet<string>();
            foreach(var b in Ordered42().Where(x=>(x.Registration18!=0)==automatic && x.Registration18<=Day).ToArray())
            {
                bool lost=b.All.Any(x=>occupied.Contains(x.Id));
                bool stale=lost || automatic && (!b.Approved || b.Kind42!=TermsKind42.League || b.Registration18!=Day) ||
                    Day>=b.Until && !b.Approved || Day>b.Until ||
                    b.Take.Any(x=>x.Resolve(this)?.Team!=b.Seller) || b.Give.Any(x=>x.Resolve(this)?.Team!=b.Buyer);
                if(!b.Approved && !stale)continue;
                bool success=false;
                string failure=lost?"Выбрана другая заявка или участник пакета уже перешёл.":
                    Day>=b.Until?"Истёк срок согласования.":"Изменился владелец. Пересогласуйте сделку.";
                void Register()
                {
                    failure=SettlementIssue87(b);
                    if(failure!=null)return;
                    if(b.Kind42!=TermsKind42.League)
                    {
                        failure=RegisterDomestic42(b);
                        success=failure==null;
                        if(success)foreach(int t in new[]{b.Buyer,b.Seller})Notify24(b,t,"Сделка зарегистрирована",false);
                        return;
                    }
                    failure=ValidateLeague18(b,automatic);
                    if(failure!=null)return;
                    if(b.Take.Length==1 && b.Give.Length<=1)
                    {
                        var d=b.Single(this);
                        failure=CloseDeal73(d,ai:automatic,approval:b);
                        success=d.Take.Team==b.Buyer;
                    }
                    else
                    {
                        ClearNegotiations42(b.All.Select(x=>x.Resolve(this)).ToArray());
                        foreach(var leg in b.All)
                        {
                            var p=leg.Resolve(this);
                            int dest=p.Team==b.Buyer?b.Seller:b.Buyer;
                            var deal=Begin41("обмен",p,dest,leg==b.Take[0]?b.Fee:0,automatic:automatic,captureIntent:false);
                            deal.Role17=leg.Role;
                            Sign73(p,dest,leg.Wage,leg.Years,leg.Role);
                            deal.Public5.Conditions="Пакет "+b.Id.Substring(0,8)+" · согласие получено";
                            PayFee41(deal);Finish41(deal,p,hire:!automatic);
                        }
                        if(!automatic)foreach(int t in new[]{b.Buyer,b.Seller})Notify24(b,t,"Пакет зарегистрирован",false);
                        success=true;
                    }
                }
                if(!stale){
                    if(automatic)Register();else AsManager(b.Desk42,Register);
                }
                if(automatic)Trace62(b.Buyer,"Центр регистрации · "+b.Key42+" · "+
                    (success?"исполнено · "+b.Fee+" млн ₽":failure+" Пересмотр "+DateOf(Day+1)));
                if(success)occupied.UnionWith(b.All.Select(x=>x.Id));
                else foreach(int t in new[]{b.Buyer,b.Seller})
                {
                    if(!Managed(t))continue;
                    string reason=stale || !Managed(b.Seller) || !Managed(b.Buyer) ? failure :
                        "После повторной проверки состав или финансовые условия не подтверждены. Запросите новую заявку.";
                    MailTo(t,"Рынок","Сделка закрыта",reason+"\r\n"+b.Description(this,t).Split('\r')[0],Day,b.Take[0].Id);
                }
                LeagueBids24.Remove(b);Changed62(b.Buyer);Changed62(b.Seller);
            }
        }
    }
}
