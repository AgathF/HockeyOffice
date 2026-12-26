using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // Fee is signed from the perspective of the manager. A negative fee is paid by the other club.
    public sealed class PackageBid42
    {
        public string[] Take, Give;
        public int Fee;
        [XmlIgnore] public IEnumerable<string> Ids => Take.Concat(Give);
    }

    internal sealed class PackageSide42
    {
        internal int Team;
        internal Limit41 After;
        internal Outlook41 Budget;
        internal long Money;
        internal double Required;
        internal string Need, Issue;
    }

    internal sealed class PackageQuote42
    {
        internal Player[] Take, Give;
        internal int Partner, Day, Fee, Minimum;
        internal string Issue;
        internal PackageSide42 Us, Them;
        internal bool Accepted => Issue == null && Fee >= Minimum;
    }

    public partial class Career
    {
        internal bool Available42(Player player, int team)
        {
            return player != null && player.Team == team && Players.Contains(player) && !player.Relief && !player.Called9 &&
                !player.Retired && !player.InSystem && !player.JuniorRights && player.WaiverUntil == 0 && !Reserved85(player.Id) &&
                player.ContractEnd41 > FinanceYear41 && !Cooling41(player);
        }

        long FuturePackage42(int team, int year, Player[] leaving, Player[] joining)
        {
            return FutureCap41(team,year) - leaving.Sum(p=>Committed42(team,p,year))
                + joining.Sum(p=>Committed42(team,p,year));
        }

        string CheckSide42(PackageSide42 side, Player[] leaving, Player[] joining, int fee)
        {
            int t = side.Team;
            var roster = Players.Where(p=>p.Team==t && !p.Retired && !p.Relief).Except(leaving).Concat(joining).ToArray();
            if (fee>0 && Accounts[t].Unpaid73>0)return "Сначала погасите задержанные зарплаты.";
            if (FarmRoles.Any(pos=>!roster.Any(p=>p.Position==pos))) return "В составе не останется игроков одного из амплуа.";
            if (ForeignQuota.Applies(t) && roster.Count(p=>p.Position=="Вратарь" && CountsAt64(t,p))>1)
                return ForeignQuota.KeeperWarning;
            var now = Limits41(t,leaving:leaving,joining:joining);
            if(OverPlan29(t,now.Payroll))return "ВХЛ · клуб не подтверждает бюджет обмена.";
            if(Limited20(t))
            {
                long paid=Math.Max(0,fee)*Million41;
                if(Room20(t,now.Payroll,joining.Sum(p=>Pay29.Rub(p.Wage,p.Cut29))+paid,paid)!=null)
                    return "Обмен превышает лимит санации одной из сторон.";
            }
            var baseline = Limits41(t,registered:true);
            long ceiling = SalaryCap*Million41;
            // The five-player KHL limit is applied when selecting the match squad.
            if (now.Cap>ceiling || side.After.Cap>ceiling) return "Не хватает места под потолком при регистрации.";
            if (side.After.Floor<Minimum41(t) && side.After.Floor<baseline.Floor)
                return "Зарплаты опустятся ниже 90% пола.";
            if (!Managed(t) && side.After.Floor<Floor7(t)*Million41 && side.After.Floor<baseline.Floor)
                return "Клуб хочет сохранить запас до годового пола. Добавьте договор с большей зарплатой.";
            int end = joining.Max(p=>p.ContractEnd41+p.NextTerm41);
            for (int year=FinanceYear41+1; year<end; year++)
                if (FuturePackage42(t,year,leaving,joining)>KhlRules41.Ceiling(year)*Million41)
                    return "Превышен потолок будущего сезона "+year+"/"+(year+1)+".";
            if (fee>0 && Available14(t)<fee*Million41) return "Недостаточно денег на доплату.";
            if (!Managed(t))
            {
                if (fee>0 && side.Money<ProtectedFunds(t)*Million41) return "Доплата затронет резерв клуба.";
                var before=Forecast41(t);
                if (side.Budget.Low-side.Budget.Bids<Math.Min(0,before.Low-before.Bids))
                    return "Условия усугубляют дефицит. Снизьте расходы принимающей стороны.";
            }
            return null;
        }

        PackageSide42 Side42(int team, Player[] leaving, Player[] joining, int fee)
        {
            var limit = Limits41(team,registered:true,leaving:leaving,joining:joining);
            var side = new PackageSide42 { Team=team, After=limit, Money=Money(team)-fee*Million41,
                Budget=Forecast41(team,limit.Payroll-AnnualWages(team),fee,leaving,joining) };
            side.Issue=CheckSide42(side,leaving,joining,fee);
            var plan=Plan419(team);
            double scale=(1.34+.67*plan.Win-.22*plan.Budget)*(.50+.50*Remaining419());
            double worst=0;
            side.Need="Ротация укомплектована.";
            foreach (var pos in FarmRoles)
            {
                var lost=leaving.Where(p=>p.Position==pos).ToArray();
                var added=joining.Where(p=>p.Position==pos).OrderByDescending(p=>Rank419(p,team)).ToArray();
                if (lost.Length+added.Length==0) continue;
                var before=Players.Where(p=>p.Team==team && p.Position==pos && !p.Relief && !p.Retired).ToArray();
                var group=before.Except(lost).ToList();
                double score=Unit419(team,pos,group.ToArray());
                foreach (var p in added)
                {
                    group.Add(p);
                    double next=Unit419(team,pos,group.ToArray());
                    var price=PriceG41(p,team,!Managed(team));
                    // A fourth winger cannot be valued as a second first-line winger.
                    // Keep the entire negative contract value even if he will sit.
                    double minutes=Measurements.Bound((next-score)/Math.Max(4,Estimate9(team,p)-62),0,1);
                    double use=.14+.86*minutes;
                    double value=price.Club-.30*price.Fair*Remaining419();
                    side.Required-=Math.Min(0,value)+use*Math.Max(0,value);
                    score=next;
                }
                foreach (var p in lost)
                {
                    var price=PriceG41(p,team);
                    double drop=Unit419(team,pos,before)-Unit419(team,pos,before.Where(x=>x!=p).ToArray());
                    double use=.14+.86*Measurements.Bound(drop/Math.Max(4,Estimate9(team,p)-62),0,1);
                    double value=price.Club-.30*price.Fair*Remaining419();
                    side.Required+=Math.Min(0,value)+use*Math.Max(0,value);
                }
                double depth=scale*(Unit419(team,pos,before)-score);
                if (depth>0 && lost.Length>0)
                {
                    Player key=lost.OrderByDescending(p=>Estimate9(team,p)).First();
                    string option;
                    depth=Alternative419(team,key,null,group.ToArray(),score,depth,scale,out option,leaving,joining);
                    if (depth>worst)
                    {
                        side.Need="Нужна замена на позиции «"+Role419(key,Map419(key,team))+"».";
                        if (option!=null) side.Need+=" Частично поможет "+option+".";
                        worst=depth;
                    }
                }
                side.Required+=depth;
            }
            if (worst==0 && side.Required>0) side.Need="Клуб выше оценивает свои договоры и перспективы игроков.";
            return side;
        }

        internal PackageQuote42 Quote42(int partner, Player[] take, Player[] give, int fee)
        {
            var q=new PackageQuote42 {Partner=partner, Take=take, Give=give, Fee=fee, Day=Day};
            if (partner<0 || !Offices7.Contains(partner) || partner==Club || Nhl82.Is(Club) || Nhl82.Is(partner))
                q.Issue="Выберите другой клуб КХЛ.";
            else if(Desk73(partner,Club))q.Issue="Для ВХЛ откройте «Рынок лиг» и согласуйте оба контракта.";
            else if (!WindowG41(Date)) q.Issue="Окно обменов закрыто до 1 июня.";
            else if (take==null || give==null || take.Length==0 || give.Length==0)
                q.Issue="Отметьте хотя бы одного игрока с каждой стороны.";
            else if (Math.Abs((long)fee)>10000) q.Issue="Проверьте размер доплаты.";
            else if (take.Any(p=>!Available42(p,partner)) || give.Any(p=>!Available42(p,Club)))
                q.Issue="Состав изменился или игрок недоступен. После перехода действует игровая пауза 28 дней.";
            else if (take.Concat(give).Select(p=>p.Id).Distinct().Count()!=take.Length+give.Length)
                q.Issue="Игрок указан дважды.";
            if (q.Issue!=null) return q;
            q.Issue=Protection42(partner,take,give);
            if(q.Issue!=null)return q;
            q.Us=Side42(Club,give,take,fee);
            q.Them=Side42(partner,take,give,-fee);
            // A manager negotiates the price. Both registrations and the signed payment still have to pass.
            if(Managed(partner))
            {
                q.Minimum=fee;
                q.Issue=q.Us.Issue ?? (q.Them.Issue==null ? null : "Второй клуб не может зарегистрировать сделку.");
                return q;
            }
            double uncertainty=(100-FinanceSkill(partner))*.0018;
            double error=uncertainty*(Health.Risk(partner+"/"+SeasonYear+"/"+take.OrderBy(p=>p.Id).First().Id)-50)/50;
            q.Minimum=(int)Math.Ceiling(q.Them.Required*(1+error))+take.Max(p=>RivalPremium(p,Club));
            q.Minimum=Math.Max(q.Minimum,-Math.Max(0,Cash[partner]-ProtectedFunds(partner)));
            if (q.Us.Issue!=null) q.Issue="Наш клуб · "+q.Us.Issue;
            else if (q.Them.Issue!=null) q.Issue=Hockey.Clubs[partner]+" · "+q.Them.Issue;
            return q;
        }

        internal static string Payment42(int fee)
        {
            if (fee==0) return "Без доплаты";
            return (fee>0 ? "Мы доплачиваем " : "Нам доплачивают ")+Math.Abs(fee)+" млн ₽";
        }

        void ClearNegotiations42(Player[] group)
        {
            var ids=new HashSet<string>(group.Select(p=>p.Id));
            Talks.RemoveAll(t=>ids.Contains(t.PlayerId));
            SwapTalks.RemoveAll(t=>t.PlayerId!=null && t.PlayerId.Split('/').Any(ids.Contains));
            AgentOffers.RemoveAll(o=>ids.Contains(o.PlayerId));
            if (ids.Contains(NextStartingGoalie)) NextStartingGoalie=null;
            foreach (var m in Inbox.Where(x=>x.Subject=="Предложение обмена" && string.IsNullOrEmpty(x.Resolution)))
                if (ids.Contains(m.PlayerId) || ids.Contains(m.OfferedId) || m.Package42?.Ids.Any(ids.Contains)==true)
                    Resolve(m,"Состав изменился");
        }

        internal string Execute42(PackageQuote42 offer, ClubMessage letter=null, LeagueBid24 approved42=null)
        {
            lock (Transactions41)
            {
                if (offer==null || offer.Day!=Day) return "День изменился. Обновите предложение.";
                if (letter!=null && (!Inbox.Contains(letter) || Day>letter.Day+5 || !string.IsNullOrEmpty(letter.Resolution)
                    || letter.Sender!=History5.Club(offer.Partner))) return "Срок предложения истёк.";
                var q=Quote42(offer.Partner,offer.Take,offer.Give,offer.Fee);
                if (q.Issue!=null) return q.Issue;
                if (Room!=null && approved42!=null && (!LeagueBids24.Contains(approved42) ||
                    !approved42.Covers42(q,Club) || approved42.Until<Day))return "Условия заявки больше не действуют.";
                if (Managed(q.Partner) && approved42==null) return "Нет согласия второго клуба.";
                if (!q.Accepted) return q.Them.Need+" Встречные условия · "+Payment42(q.Minimum)+".";
                if (offer.Us==null || !offer.Accepted || q.Us.After.Cap!=offer.Us.After.Cap || q.Us.Money!=offer.Us.Money ||
                    q.Us.After.Payroll!=offer.Us.After.Payroll) return "Условия изменились. Проверьте расчёт.";
                if(Room!=null && approved42==null)return QueueExchange42(q,letter).Text;
                var record=Begin41("обмен",q.Take[0],Club,q.Fee,other:q.Give[0]);
                if (Transactions41.Any(x=>x.Id==record.Id)) return "Обмен уже зарегистрирован.";
                Asset5 Asset(Player p) => new Asset5 { Player=p.Id, Name=p.Name, Reverse=p.Team==Club, Kind="игрок" };
                PackageAssets5(record,q.Take.Skip(1).Concat(q.Give.Skip(1)).Select(Asset).ToArray());
                var group=q.Take.Concat(q.Give).ToArray();
                try { SettlePackage42(q,record,group); }
                catch (InvalidOperationException e) when (Room==null) { return e.Message; }
                if (letter!=null) Resolve(letter,"Обмен принят");
                ClearNegotiations42(group);
                foreach (var p in group)
                {
                    EndPlayerCommitments(p);
                    p.AppearanceDays.Clear();
                    p.TrustCoach=p.TrustOwner=50;
                    p.ReviewFrom=Day;
                    p.RoleReview=null;
                }
                foreach (var p in q.Take) Acquisition(p,34);
                string result="Обмен "+record.Id+" · "+Names42(q.Take)+" ⇄ "+Names42(q.Give)+". "+Payment42(q.Fee)+".";
                Log(result);
                return result;
            }
        }

        static string Names42(IEnumerable<Player> players) => string.Join(", ",players.Select(p=>p.Name));

        internal PackageQuote42 FromLetter42(ClubMessage m)
        {
            var bid=m.Package42;
            Player Lookup(string id) => Players.FirstOrDefault(p=>p.Id==id);
            return Quote42(Array.IndexOf(Hockey.Clubs,m.Sender),bid.Take.Select(Lookup).ToArray(),
                bid.Give.Select(Lookup).ToArray(),bid.Fee);
        }

        string AcceptPackage42(ClubMessage m)
        {
            var q=FromLetter42(m);
            if (!q.Accepted || Day>m.Day+5)
            {
                Resolve(m,q.Issue ?? "Условия обмена потеряли силу.");
                return m.Resolution;
            }
            return Execute42(q,m);
        }

        internal bool OfferPackage42()
        {
            if (!WindowG41(Date) || Inbox.Any(m=>m.Package42!=null && Day-m.Day<=5)) return false;
            var own=Players.Where(p=>p.Team==Club && Available42(p,Club) && p.ReturnDay<=Day && Ad87(p)==null).ToList();
            foreach (int t in Playing16.Where(i=>!Nhl82.Is(i) && !Nhl82.Is(Club) && !Managed(i) && !Desk73(i,Club)).OrderBy(i=>(i+Day/14)%Accounts.Length))
            {
                var theirs=Players.Where(p=>p.Team==t && Available42(p,t) && p.ReturnDay<=Day).ToList();
                var depth=theirs.GroupBy(p=>p.Position).Where(g=>g.Count()>RoleSlots(g.Key)+1)
                    .Select(g=>g.OrderByDescending(p=>Rank419(p,t)).Skip(RoleSlots(g.Key)).First())
                    .OrderByDescending(p=>Rank419(p,Club)).FirstOrDefault();
                if (depth==null) continue;
                var wanted=own.Where(p=>p.Position!=depth.Position).OrderByDescending(Listed42).ThenByDescending(p=>Rank419(p,t)
                    -theirs.Count(x=>x.Position==p.Position)+RoleSlots(p.Position)).FirstOrDefault();
                if (wanted==null) continue;
                var give=theirs.Where(p=>p.Position==wanted.Position && RivalPremium(p,Club)==0)
                    .OrderBy(p=>Math.Abs(Rank419(wanted,t)-Rank419(p,t)-2)).FirstOrDefault();
                if (give==null) continue;
                var q=Quote42(t,new[]{give,depth},new[]{wanted},0);
                if (q.Them==null || q.Minimum>40 || q.Minimum+q.Us.Required>17) continue;
                int fee=Math.Max(-40,q.Minimum);
                q=Quote42(t,q.Take,q.Give,fee);
                if (!q.Accepted) continue;
                Receive(Hockey.Clubs[t],"Предложение обмена","Предлагаем "+Names42(q.Take)+" за "+wanted.Name+
                    ". "+(fee==0 ? "Без доплаты." : (fee>0 ? "Ваша доплата " : "Наша доплата ")+Math.Abs(fee)+" млн ₽.")+
                    " Ждём ответа до "+DateOf(Day+5)+".",Day);
                var m=Inbox.Last();
                m.PlayerId=wanted.Id;
                m.OfferedId=give.Id;
                m.Package42=new PackageBid42 { Take=new[]{give.Id,depth.Id}, Give=new[]{wanted.Id}, Fee=fee };
                return true;
            }
            return false;
        }
    }
}
