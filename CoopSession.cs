using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace HockeyOffice
{
    internal sealed class Registration
    {
        internal string Name, Pin;
        internal int Club;
    }

    // Created by the host after authentication, never deserialized from a request.
    internal sealed class Authority
    {
        internal readonly string Room;
        internal readonly int Slot;
        internal Authority(string room, int slot) { Room=room; Slot=slot; }
    }

    internal sealed class Query
    {
        public int Protocol=Wire.Protocol;
        public string Kind, Target, Name;
        public int Club, After, Year;
        public long Version=-1;
        public Order Command;
    }
    internal sealed partial class Response
    {
        public int Protocol=Wire.Protocol;
        public Answer Result;
        public SeatInfo[] Lobby;
        public Overview View;
        public BroadcastData Broadcast;
        public CardInfo Card;
        public CardInfo[] Comparison;
        public SeasonData Year;
        public ClubPage23 Club23;
        public string[] Online;
        public string Preview;
    }

    internal sealed partial class Session : IDisposable
    {
        readonly object gate=new object();
        readonly string file;
        FileStream lease;
        Career game;
        bool fault;
        readonly Dictionary<int,DateTime> seen=new Dictionary<int,DateTime>();
        RoomData Data { get { return game.Room; } }
        internal Career Model { get { return game; } } // host diagnostics, never part of a client interface
        internal static string DirectoryPath
        {
            get { return Path.Combine(Path.GetDirectoryName(Saves.LegacyFileFor(0)), "G2"); }
        }
        internal string PathName { get { return file; } }
        internal bool Lan { get { return Data.Lan; } }
        internal int Capacity { get { return Data.Capacity; } }
        internal SeatInfo[] Roster() { lock(gate) return Projection.Seats(Data); }

        Session(string path)
        {
            file=Path.GetFullPath(path);
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            lease=new FileStream(file+".lock",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None,
                                 1, FileOptions.DeleteOnClose);
        }
        static string PinKey(string pin, string salt)
        {
            if (string.IsNullOrWhiteSpace(pin) || pin.Length < 4 || pin.Length > 40)
                throw new ArgumentException("Код участника должен содержать от 4 до 40 знаков.");
            using(var k = new Rfc2898DeriveBytes(pin,Encoding.UTF8.GetBytes(salt),100000,HashAlgorithmName.SHA256))
                return Convert.ToBase64String(k.GetBytes(32));
        }
        internal static Session Create(string path, int capacity, bool lan, Registration[] people, int? seed=null, bool direct=false)
        {
            if (direct && !lan) throw new ArgumentException("Для IP требуется сетевой режим.");
            if (capacity<2 || capacity>4 || people.Length!=(lan ? 1 : capacity))
                throw new ArgumentException("Нужно от двух до четырёх менеджеров.");
            var s=new Session(path);
            try
            {
                if (File.Exists(s.file)) throw new IOException("Такая партия уже существует.");
                if (!Hockey.Teams.Contains(people[0].Club)) throw new ArgumentException("Выберите клуб.");
                s.game=Career.NewOffice31(people[0].Club,seed,forming23:true);
                s.game.Room=new RoomData { Id=Wire.NewId(), Format=1, Capacity=capacity, Lan=lan,
                    ClubOrder=Wire.Hash(string.Join("|",Hockey.OpeningClubs)) };
                for(int i=0; i<people.Length; i++)
                {
                    if (people.Take(i).Any(x=>x.Pin==people[i].Pin)) throw new ArgumentException("Выберите разные личные коды.");
                    s.Register(i,people[i],null);
                }
                if (lan)
                {
                    if(direct)
                    {
                        s.Data.Format=IpRoomFormat;
                        s.Data.Direct=Enumerable.Range(1,capacity-1).Select(i=>new IpSeat()).ToList();
                    }
                    else for(int i=1;i<capacity;i++) s.Data.Invitations.Add(Wire.Token());
                    s.Data.Key=Wire.Token();
                }
                s.Persist();
                return s;
            }
            catch { s.Dispose(); throw; }
        }
        internal static Session Load(string file)
        {
            var s=new Session(file);
            try { s.Restore(); return s; }
            catch { s.Dispose(); throw; }
        }
        void Restore()
        {
            game=Saves.Read(file);
            var d=Data;
            if (d==null || !ValidRoom(d) || d.Capacity<2 || d.Capacity>4 ||
                d.Members.Count<1 || d.Members.Count>d.Capacity || (!d.Lan && d.Members.Count!=d.Capacity) ||
                d.Members[0].Slot!=0 || game.Club!=d.Members[0].Club ||
                d.ClubOrder!=Wire.Hash(string.Join("|",Hockey.OpeningClubs)) ||
                d.Members.Any(m=>m.Slot<0 || m.Slot>=d.Capacity || !Hockey.Teams.Contains(m.Club) ||
                    (m.Slot>0 && m.Private==null) || string.IsNullOrEmpty(m.Credential)) ||
                d.Members.Select(m=>m.Club).Distinct().Count()!=d.Members.Count ||
                d.Members.Select(m=>m.Slot).Distinct().Count()!=d.Members.Count ||
                (d.Lan && !Direct && d.Invitations.Count!=d.Capacity-1))
                throw new InvalidDataException("Партия другого формата или нарушены права на клубы.");
            game.PrepareClub23();
        }
        void Register(int slot, Registration p, string token)
        {
            string name=(p.Name??"").Trim();
            if (name.Length==0 || name.Length>24 || name.Any(char.IsControl) ||
                Data.Members.Any(x=>string.Equals(x.Name,name,StringComparison.OrdinalIgnoreCase)))
                throw new ArgumentException("Укажите уникальное имя длиной до 24 знаков.");
            if (!Hockey.Teams.Contains(p.Club) || Data.Members.Any(x=>x.Club==p.Club || x.Slot==slot))
                throw new ArgumentException("Клуб или место уже занято.");
            var m=new Manager { Slot=slot, Club=p.Club, Name=name, Id=Wire.NewId() };
            m.Credential=token==null ? PinKey(p.Pin,m.Id) : Wire.Hash(token);
            if (slot>0)
            {
                m.Private=new ManagerDesk { Style=Hockey.StartingStyle[p.Club] };
                var scout=ScoutProfile.Market[p.Club==0 ? 3 : 0];
                m.Private.Scouts.Add(new ScoutContract { Name=scout.Name, ThroughDay=game.Day+30 });
                m.Private.Mail.Add(new ClubMessage { Day=game.Day, Sender=game.HeadName(p.Club),
                    Subject="План на сборы", Body="Оцените состав, выберите игровую систему и стартового вратаря." });
            }
            Data.Members.Add(m);
            game.PrepareClub23();
            Publish(name+" берёт «"+Hockey.OpeningClubs[m.Club]+"».");
        }
        internal Authority Enter(int slot, string pin)
        {
            lock(gate)
            {
                var m=Data.Members.Find(x=>x.Slot==slot);
                if (m==null || (Data.Lan && slot!=0) || PinKey(pin,m.Id)!=m.Credential)
                    throw new UnauthorizedAccessException("Неверный код участника.");
                return new Authority(Data.Id,slot);
            }
        }
        internal Authority Identify(string token)
        {
            lock(gate)
            {
                if (Direct || !Data.Lan || token==null || token.Length!=32) return null;
                int index=Data.Invitations.IndexOf(token);
                if (index<0) return null;
                var m=Data.Members.Find(x=>x.Slot==index+1);
                if (m!=null && Wire.Hash(token)!=m.Credential) return null;
                var auth=new Authority(Data.Id,index+1);
                online[auth.Slot]=auth;
                return auth;
            }
        }
        internal void Left(Authority a)
        {
            lock(gate)
            {
                if(a==null || (Lan && !Current(a)))return;
                if(Lan)online.Remove(a.Slot);
                seen.Remove(a.Slot);
            }
        }

        void Persist()
        {
            if (game.Club!=Data.Members[0].Club || Data.Members[0].Private!=null)
                throw new InvalidOperationException("Не завершена передача управления.");
            Saves.Write(game,file);
        }
        void Publish(string message)
        {
            Data.Version++;
            foreach(var m in Data.Members) Personal(m,message);
        }
        void Personal(Manager m, string message)
        {
            m.Feed.Add(game.DateOf(game.Day)+"  ·  "+message);
        }
        Response Fail(string message) { return new Response { Result=Answer.No(message) }; }

        internal Response Handle(Authority a, Query q)
        {
            lock(gate)
            {
                if(lease==null || fault || Closed) throw new IOException("Партия остановлена.");
                if(q==null || q.Protocol!=Wire.Protocol) return Fail("Нужна такая же версия протокола.");
                if(a==null || a.Room!=Data.Id || (Lan && !Current(a))) return Fail("Нет доступа к партии.");
                if(!Rules23.Valid(q))return Fail("Неизвестный запрос или недопустимые параметры.");
                var m=Data.Members.Find(x=>x.Slot==a.Slot);
                if(Lan && m!=null && q.Kind=="join")return Fail("Место уже закреплено за клубом. Вернитесь по своему приглашению.");
                try
                {
                    if (m==null)
                    {
                        if (q.Kind!="join") return new Response { Lobby=Projection.Seats(Data), Result=Answer.Yes("Выберите клуб.") };
                        if (!Lan || a.Slot<=0 || a.Slot>=Capacity || Data.Members.Count>=Capacity)
                            return Fail(new LanFault("full").Message);
                        try { Register(a.Slot,new Registration { Name=q.Name,Club=q.Club },Direct ? Data.Direct[a.Slot-1].ReturnHash : Data.Invitations[a.Slot-1]); }
                        catch(ArgumentException e) { return new Response { Result=Answer.No(e.Message),Lobby=Projection.Seats(Data) }; }
                        Persist();
                        m=Data.Members.Last();
                    }
                    seen[m.Slot]=DateTime.UtcNow;
                    var r=new Response { Result=Answer.Yes("Подключено") };
                    if(q.Command!=null && q.Kind!="act" && !CurrentDraft23(m,q.Command))
                        return new Response { Result=Answer.No("Обновите условия предложения."), View=Projection.Personal(game,m,q.After) };
                    switch(q.Kind)
                    {
                        case "act": r.Result=Execute(m,q.Command); break;
                        case "quote":
                            game.AsManager(m.Club,()=>r.Result=Preview23(m,q.Command,r));
                            break;
                        case "club23": r.Result=ReadClub23(m,q,r); break;
                        case "card":
                            r.Card=Projection.Card(game,m,q.Target);
                            if(q.Command!=null)
                                game.AsManager(m.Club,()=>r.Result=PreviewContract23(m,q.Command,r.Card));
                            break;
                        case "compare":
                            var selected=Projection.Visible23(game,m.Club,q.Target);
                            if(selected==null) return Fail("Выберите игрока.");
                            game.AsManager(m.Club,()=>r.Comparison=Projection.Pool23(game,m.Club)
                                .Where(x=>(x.Position=="Вратарь")== (selected.Position=="Вратарь")).Select(x=>Projection.Compare23(game,x)).ToArray());
                            break;
                        case "season":
                            if(q.Year<2026 || q.Year>game.SeasonYear) return Fail("Нет такого сезона.");
                            r.Year=Projection.Year(game,q.Year); break;
                        case "game": r.Broadcast=Projection.Replay(game,q.Target); break;
                        case "join": case "sync": break;
                        default: return Fail("Неизвестный запрос.");
                    }
                    if(q.Kind=="act" || q.Kind=="join" || q.Version!=Data.Version || q.After!=m.Feed.Count)
                        r.View=Projection.Personal(game,m,q.After);
                    r.Online=Data.Members.Where(x=>!Lan || x.Slot==0 ||
                        (seen.ContainsKey(x.Slot) && (DateTime.UtcNow-seen[x.Slot]).TotalSeconds<10))
                        .Select(x=>x.Name).ToArray();
                    return r;
                }
                catch
                {
                    // Disk is authoritative. Never acknowledge or continue a partially applied turn.
                    try { Restore(); } catch { fault=true; }
                    throw;
                }
            }
        }

        Answer Execute(Manager m, Order o)
        {
            Guid dummy;
            if (o==null || o.Room!=Data.Id || o.Club!=m.Club || !Guid.TryParseExact(o.Id,"N",out dummy))
                return Answer.No("Неверная партия, клуб или код команды.");
            string hash=o.Digest();
            if (o.Number>=1 && o.Number<=m.Receipts.Count)
            {
                var previous=m.Receipts[(int)o.Number-1];
                if (previous.Id!=o.Id || previous.Fingerprint!=hash)
                    return Answer.No("Номер команды занят другим решением.");
                return new Answer { Ok=previous.Ok, Text=previous.Text, Repeat=true };
            }
            if (o.Day!=game.Day || o.Number!=m.Receipts.Count+1 || m.Receipts.Any(x=>x.Id==o.Id) ||
                (o.Kind!="ready" && o.Kind!="cancel" && o.Kind!="skip" && o.Revision!=Data.Version))
                return Answer.No("День или номер команды устарел. Проверьте обновлённые данные.");
            if (o.Kind=="skip" && (m.Slot!=0 || !o.Confirm || o.Option<1 || o.Option>31))
                return Answer.No("Только хост может подтвердить пропуск от 1 до 31 дня.");
            if (m.Ready && o.Kind!="cancel" && o.Kind!="skip")
                return Answer.No("Сначала отмените готовность.");
            if (o.Kind=="ready" && Data.Members.Count!=Capacity)
                return Answer.No("Дождитесь выбора клубов всеми участниками.");
            if (o.Kind=="skip" && Data.Members.Count!=Capacity)
                return Answer.No("Для первого дня заполните все места.");
            Answer result=null;
            switch(o.Kind)
            {
                case "ready":
                    m.Ready=true;
                    Publish(m.Name+" готов.");
                    if (Data.Members.All(x=>x.Ready)) Advance(1);
                    result=Answer.Yes(o.Day==game.Day ? "Готовность подтверждена." : "Все готовы. Новый день.");
                    break;
                case "cancel":
                    if(!m.Ready) return Answer.No("Вы ещё не подтвердили готовность.");
                    m.Ready=false; Publish(m.Name+" отменил готовность.");
                    result=Answer.Yes("Снова можно принимать решения."); break;
                case "skip":
                    string waiting=string.Join(", ",Data.Members.Where(x=>!x.Ready).Select(x=>x.Name));
                    Publish("Хост "+m.Name+" принудительно переводит дату на "+game.DateOf(game.Day+o.Option)+
                            ". Без готовности — "+waiting+".");
                    Advance(o.Option);
                    result=Answer.Yes("Пропущено дней — "+o.Option+"."); break;
                default:
                    long before=Data.Version;
                    int moved=Data.Transfers.Count;
                    game.AsManager(m.Club,()=> result=Manage(m,o));
                    if(result?.Ok==true) AfterSport23(o,before,moved);
                    if (result==null) return Answer.No("Неизвестное действие.");
                    if (!result.Ok) return result;
                    foreach (var owner in Data.Members) game.Reconcile(owner.Club);
                    Personal(m,result.Text);
                    break;
            }
            m.Receipts.Add(new Receipt { Number=o.Number, Id=o.Id, Fingerprint=hash, Text=result.Text, Ok=result.Ok });
            Persist();
            return result;
        }

        void Advance(int count)
        {
            foreach(var m in Data.Members) m.Ready=false;
            for(int i=0;i<count;i++)
            {
                int start=game.Day;
                int transfers=Data.Transfers.Count;
                var mail=Data.Members.ToDictionary(m=>m.Club,m=>Mailbox(m).Count);
                game.ResolveStaff23();
                game.Advance();
                if (game.Day!=start+1) throw new InvalidOperationException("Ошибка перехода даты.");
                Publish("Начался новый день.");
                foreach (var g in game.MatchesOn(game.Day))
                    Publish(Hockey.OpeningClubs[g.Home]+"   "+g.Score[0]+" : "+g.Score[1]+"   "+Hockey.OpeningClubs[g.Visitors]+
                        (g.Forfeit ? " · технический результат" : ""));
                foreach(var t in Data.Transfers.Skip(transfers))
                {
                    var p=game.Players.Find(x=>x.Id==t.Player);
                    Publish((p?.Name ?? t.Player)+" переходит в «"+Hockey.OpeningClubs[t.Buyer]+"» · № "+t.Id.Substring(0,8));
                }
                Expire23();
                foreach(var member in Data.Members)
                    foreach(var letter in Mailbox(member).Skip(mail[member.Club]))
                        Personal(member,letter.Sender+" · "+letter.Subject);
            }
        }

        List<ClubMessage> Mailbox(Manager member)
        {
            return member.Club==game.Club ? game.Inbox : member.Private.Mail;
        }

        Answer Manage(Manager m, Order o)
        {
            var p=game.Players.Find(x=>x.Id==o.Target && !x.Retired && !x.InSystem && !x.Relief);
            int k=o.Option;
            switch(o.Kind)
            {
                case "offer":
                    var reason=game.BuyingIssue(p,m.Club,o.Seller,o.Amount,o.Years,o.Role,o.Fee,o.Bonus);
                    if (reason!=null) return Answer.No(reason);
                    if (game.Managed(o.Seller)) return Propose(m,o,p);
                    // The single-player agent owns the rounds, counters and cooling period.
                    string reply=game.Offer(p,o.Amount,o.Years,o.Role,o.Fee,o.Bonus);
                    if (p.Team==m.Club) Publish(p.Name+" переходит в «"+Hockey.OpeningClubs[m.Club]+"» · № "+Data.Transfers.Last().Id.Substring(0,8));
                    return Answer.Yes(p.Name+" · "+reply);
                case "withdraw":
                    if (p==null || !game.AgentOffers.Any(b=>b.Club==m.Club && b.PlayerId==p.Id))
                        return Answer.No("Действующей заявки нет.");
                    return Answer.Yes(p.Name+" · "+game.Withdraw(p));
                case "accept": case "reject": case "recall": return Respond(m,o);
                case "role":
                    if (p==null || p.Team!=m.Club || p.Team!=o.Seller || !o.Confirm) return Answer.No("Подтвердите роль игрока своего клуба.");
                    bool accepted;
                    string decision=game.RoleAnswer42(p,o.Role,true,out accepted);
                    return accepted ? Answer.Yes(decision) : Answer.No(decision);
                case "renew":
                    p=Projection.Visible23(game,m.Club,o.Target);
                    if (p==null || p.Team!=m.Club || p.Team!=o.Seller || o.Role!=k || p.JuniorRights ||
                        p.Cooldown41>game.Day || Career.Refuses42(p) || p.NextWage41>0 || k<0 || k>2 || o.Amount<1 ||
                        o.Amount>250 || o.Years<1 || o.Years>4 || o.Amount>game.FutureRoom41(p,o.Years))
                        return Answer.No("Проверьте клуб, зарплату, повторное продление и будущий лимит.");
                    return Answer.Yes(game.Renew41(p,o.Years,o.Amount,k));
                case "goalie":
                    if (o.Target!=null && (p==null || p.Team!=m.Club || p.Position!="Вратарь" || p.ReturnDay>game.Day))
                        return Answer.No("Выберите доступного вратаря своего клуба.");
                    game.NextStartingGoalie=o.Target;
                    return Answer.Yes("Вратарь на следующий матч — "+(p?.Name ?? "выбор тренера")+".");
                case "focus":
                    p=Projection.Visible23(game,m.Club,o.Target);
                    if (p==null || p.Team!=m.Club || p.Profile31==null || k< -1 || k>=p.Profile31.Keys.Length)
                        return Answer.No("Выберите навык игрока своего клуба.");
                    p.Focus31(k<0 ? null : p.Profile31.Keys[k].Key);
                    return Answer.Yes("Тренировки · "+p.Name+" · "+(k<0?"решение штаба":p.Profile31.Keys[k].Name));
                case "style":
                    if (k<0 || k>=Hockey.Styles.Length) return Answer.No("Неизвестный стиль.");
                    return Answer.Yes(game.AskStyle(k));
                case "load":
                    if(k< -1 || k>=Career.Loads.Length) return Answer.No("Проверьте нагрузку.");
                    game.PracticePlan[m.Club]=k;
                    return Answer.Yes("Нагрузка — "+(k<0?"решает тренер":Career.Loads[k])+".");
                case "price":
                    if(k<0 || k>=Career.PricePlans.Length) return Answer.No("Неизвестный режим.");
                    game.Accounts[m.Club].PricePlan=k;
                    return Answer.Yes("Цены — "+Career.PricePlans[k]+".");
                case "help":
                    game.DelegateDepth=o.Confirm;
                    return Answer.Yes("Помощь при комплектации "+(o.Confirm?"включена.":"выключена."));
                case "scout": case "hire":
                    if (k<0 || k>=ScoutProfile.Market.Length) return Answer.No("Выберите скаута.");
                    var scout=ScoutProfile.Market[k];
                    if (o.Kind=="hire")
                    {
                        if (game.Cash[m.Club]<scout.Price || game.EmployedThrough(scout)>game.Day)
                            return Answer.No("Скаут уже нанят или не хватает денег.");
                        return Answer.Yes(game.Hire(scout));
                    }
                    string issue=game.AssignmentIssue(p,scout);
                    return issue==null ? Answer.Yes(game.Assign(p,scout)) : Answer.No(issue);
                case "exchange":
                    if(k<0 || k>=game.Inbox.Count || Projection.LetterKey23(game.Inbox[k],k)!=o.Target)
                        return Answer.No("Обновите список входящих.");
                    var mail=game.Inbox[k];
                    if(mail.Subject!="Предложение обмена" || !string.IsNullOrEmpty(mail.Resolution))
                        return Answer.No("Предложение недоступно.");
                    int previous=Data.Transfers.Count;
                    string result=game.Respond(mail,o.Confirm?"Принять обмен":"Отказаться");
                    mail.Seen=true;
                    if(Data.Transfers.Count>previous) Publish("Обмен между «"+Hockey.OpeningClubs[m.Club]+"» и «"+mail.Sender+"».");
                    return Answer.Yes(result);
                case "read":
                    if(k<0 || k>=game.Inbox.Count || Projection.LetterKey23(game.Inbox[k],k)!=o.Target)
                        return Answer.No("Обновите список входящих.");
                    game.Inbox[k].Seen=true; return Answer.Yes("Прочитано · "+game.Inbox[k].Subject);
                default:
                    var answer=SportAction23(m,o,p);
                    if(answer==null)ClubAction23(m,o,ref answer);
                    return answer;
            }
        }

        Answer Propose(Manager m, Order o, Player p)
        {
            var r=new TransferRequest { Id=Wire.NewId(), Player=p.Id, Buyer=m.Club, Seller=p.Team,
                Salary=o.Amount, Fee=o.Fee, Term=o.Years, Role=o.Role, Bonus=ContractPolicy42.Signing(o.Bonus), Until=game.Day+5 };
            var issue=game.PlayerConsent(r,p);
            if(issue!=null) return Answer.No(issue);
            var old=Data.Requests.Find(x=>x.Bundle23==null && x.Buyer==m.Club && x.Player==p.Id);
            if(old!=null) CloseBid(old,"Условия покупки обновлены.");
            Data.Requests.Add(r);
            var seller=Data.Members.Find(x=>x.Club==p.Team);
            string body="За "+p.Name+" предлагают "+r.Fee+" млн ₽ до "+game.DateOf(r.Until)+". Ответьте на вкладке «Заявки».";
            Mailbox(seller).Add(new ClubMessage { Day=game.Day, Sender=Hockey.OpeningClubs[r.Buyer], Subject="Предложение о покупке", Body=body });
            Personal(seller,body);
            return Answer.Yes(p.Name+" · предложение передано менеджеру.");
        }

        void CloseBid(TransferRequest r, string text)
        {
            Data.Requests.Remove(r);
            foreach (var m in Data.Members.Where(x=>x.Club==r.Buyer || x.Club==r.Seller))
                Personal(m,text+"  ·  № "+r.Id.Substring(0,8));
        }

        Answer Respond(Manager m, Order o)
        {
            var r=Data.Requests.Find(x=>x.Id==o.Target);
            if (r==null || (o.Kind=="recall" ? r.Sender23 : r.Recipient23)!=m.Club || game.Day>r.Until)
                return Answer.No("Заявка недоступна.");
            if (o.Kind!="accept")
            {
                CloseBid(r,o.Kind=="recall" ? "Отправитель отозвал заявку." : "Получатель отклонил заявку.");
                return Answer.Yes("Заявка закрыта.");
            }
            if(r.Bundle23!=null) return AcceptPackage23(r);
            var p=game.Players.Find(x=>x.Id==r.Player);
            var issue=game.BuyingIssue(p,r.Buyer,r.Seller,r.Salary,r.Term,r.Role,r.Fee,r.Bonus) ??
                      game.PlayerConsent(r,p);
            if (issue!=null) return Answer.No("Условия перехода уже не выполняются. Попросите новую заявку.");
            game.CompleteRequest(r,p);
            foreach(var deal in Data.Requests.Where(x=>x.Includes23(r.Player)).ToArray())
                CloseBid(deal,deal==r?"Сделка завершена.":"Игрок перешёл в другой клуб.");
            Publish(p.Name+" переходит из «"+Hockey.OpeningClubs[r.Seller]+"» в «"+Hockey.OpeningClubs[r.Buyer]+"».");
            return Answer.Yes("Сделка № "+r.Id.Substring(0,8)+" · "+p.Name+".");
        }

        public void Dispose()
        {
            lock(gate) if (lease!=null) { lease.Dispose(); lease=null; }
        }
    }
}
