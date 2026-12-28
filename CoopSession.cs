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
        public string Client11=Snapshots11.Client;
        public string Kind, Target, Name, Candidate36;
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
        public WatchColumn36[] WatchColumns36;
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
                if (!Directory24.Has(people[0].Club)) throw new ArgumentException("Выберите клуб.");
                if(people.Any(x=>Nhl82.Is(x.Club)) && !NhlData82.Available)
                    throw new ArgumentException("Для старта в НХЛ хосту нужен локальный набор допуска НХЛ.");
                s.game=Career.NewOffice31(people[0].Club,seed,solo73:true,forming23:true);
                s.game.Room=new RoomData { Id=Wire.NewId(), Format=1, Capacity=capacity, Lan=lan,
                    ClubOrder=Directory24.Fingerprint82(s.game) };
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
                s.game.TrendsDay428();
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
                d.ClubOrder!=Directory24.Fingerprint82(game) ||
                d.Members.Any(m=>m.Slot<0 || m.Slot>=d.Capacity || !game.Offices7.Contains(m.Club) ||
                    (game.World73 && Registry7.Slot(m.ClubKey24)!=m.Club) ||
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
            if (!game.Offices7.Contains(p.Club) || Data.Members.Any(x=>x.Club==p.Club || x.Slot==slot))
                throw new ArgumentException("Клуб или место уже занято.");
            var m=new Manager { Slot=slot, Club=p.Club, ClubKey24=game.World73?Registry7.Keys[p.Club]:-1, Name=name, Id=Wire.NewId() };
            m.Credential=token==null ? PinKey(p.Pin,m.Id) : Wire.Hash(token);
            if (slot>0)
            {
                m.Private=new ManagerDesk { Style=Hockey.StartingStyle[p.Club] };
                var starter=ScoutProfile.Market[p.Club==0 ? 3 : 0];
                var taken=Data.Members.SelectMany(x=>x.Club==game.Club?game.Scouts:x.Private.Scouts)
                    .Where(x=>x.ThroughDay>game.Day).Select(x=>x.Name);
                var scout=ScoutProfile.Market.OrderByDescending(s=>s==starter)
                    .ThenBy(s=>s.Price).FirstOrDefault(s=>!taken.Contains(s.Name));
                if(scout!=null)m.Private.Scouts.Add(new ScoutContract {Name=scout.Name,ThroughDay=game.Day+30});
                m.Private.Mail.Add(new ClubMessage { Day=game.Day, Sender=game.HeadName(p.Club),
                    Subject="План на сборы", Body="Оцените состав, выберите игровую систему и стартового вратаря." });
            }
            Data.Members.Add(m);
            if(game.World73)game.OpenDesk24(m);
            game.PrepareClub23();
            Publish(name+" берёт «"+Hockey.Clubs[m.Club]+"».");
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
                if(q.Client11!=Snapshots11.Client)return Fail("Нужны те же игровые данные, что и у организатора. Проверьте версию архива игры.");
                if(a==null || a.Room!=Data.Id || (Lan && !Current(a))) return Fail("Нет доступа к партии.");
                if(!Rules23.Valid(q))return Fail("Неизвестный запрос или недопустимые параметры.");
                var m=Data.Members.Find(x=>x.Slot==a.Slot);
                if(Lan && m!=null && q.Kind=="join")return Fail("Место уже закреплено за клубом. Вернитесь по своему приглашению.");
                try
                {
                    if (m==null)
                    {
                        if (q.Kind!="join") return new Response { Lobby=Projection.Seats(Data), Available24=Available24(), Result=Answer.Yes("Выберите клуб.") };
                        if (!Lan || a.Slot<=0 || a.Slot>=Capacity || Data.Members.Count>=Capacity)
                            return Fail(new LanFault("full").Message);
                        try { Register(a.Slot,new Registration { Name=q.Name,Club=Registry7.Slot(q.Club) },Direct ? Data.Direct[a.Slot-1].ReturnHash : Data.Invitations[a.Slot-1]); }
                        catch(ArgumentException e) { return new Response { Result=Answer.No(e.Message),Lobby=Projection.Seats(Data), Available24=Available24() }; }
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
                        r.Result=Decide231(m,q.Command,r);
                            break;
                        case "club23": r.Result=ReadClub23(m,q,r); break;
                        case "card":
                            r.Card=Projection.Card(game,m,q.Target);
                            if(q.Command!=null)
                            r.Result=Decide231(m,q.Command,r);
                            break;
                        case "seasons51":
                            var subject=Projection.Inspectable36(game,m.Club,q.Target);
                            if(subject==null)return Fail("Выберите доступного игрока.");
                            r.Seasons51=Projection.Seasons51(game,subject);
                            break;
                        case "compare": case "compareList36":
                            var selected=Projection.Inspectable36(game,m.Club,q.Target);
                            if(selected==null) return Fail("Выберите игрока.");
                            var second=q.Candidate36==null?null:Projection.Inspectable36(game,m.Club,q.Candidate36);
                            if(q.Candidate36!=null && (second==null || (second.Position=="Вратарь")!=(selected.Position=="Вратарь")))
                                return Fail("Выберите доступного игрока того же типа.");
                            game.AsManager(m.Club,()=>{
                                r.Comparison=second==null?new[]{Projection.Compare23(game,selected)}:
                                    new[]{Projection.Compare23(game,selected),Projection.Compare23(game,second)};
                                r.WatchColumns36=Projection.WatchColumns36(game,selected);
                            });
                            break;
                        case "season":
                            if(q.Year<Archive22.First || q.Year>game.SeasonYear) return Fail("Нет такого сезона.");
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
            if(o.Kind=="ready" || o.Kind=="skip")
            {
                if(game.PauseDraft84() is string pause)return Answer.No(pause);
                string block=RegistrationBlock82(m,o.Kind=="skip" || Data.Members.All(x=>x==m || x.Ready));
                if(block!=null)return Answer.No(block);
            }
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
                    Publish("Хост "+m.Name+" запустил пропуск до "+game.DateOf(game.Day+o.Option)+
                            ". Без готовности — "+waiting+".");
                    Advance(o.Option);
                    result=Answer.Yes("Пропущено дней — "+(game.Day-o.Day)+"."+
                        (game.Day-o.Day<o.Option?" "+(game.PauseDraft84()??"Проверьте регистрацию НХЛ."):"")); break;
                default:
                    long before=Data.Version;
                    int moved=Data.Transfers.Count;
                    var partner=Partner85(o);
                    result=Decide231(m,o);
                    if(result?.Ok==true) AfterSport23(o,before,moved);
                    if (result==null) return Answer.No("Неизвестное действие.");
                    if (!result.Ok) return result;
                    foreach (var owner in Data.Members) game.Reconcile(owner.Club);
                    partner=partner??Partner85(o);
                    if(partner!=null)Personal(partner,"Международный рынок · обновлены заявки вашего клуба.");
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
                if(game.PauseDraft84() is string pause){Publish(pause);break;}
                if(i>0 && RegistrationBlock82(Data.Members[0],true)!=null)
                {
                    Publish("Пропуск остановлен. Нужна проверка заявки НХЛ.");
                    break;
                }
                int start=game.Day;
                int transfers=Data.Transfers.Count;
                var mail=Data.Members.ToDictionary(m=>m.Club,m=>Mailbox(m).Count);
                game.ResolveStaff23();
                game.Advance();
                if (game.Day!=start+1) throw new InvalidOperationException("Ошибка перехода даты.");
                Publish("Начался новый день.");
                foreach (var g in game.MatchesOn(game.Day))
                    Publish(Hockey.Clubs[g.Home]+"   "+g.Score[0]+" : "+g.Score[1]+"   "+Hockey.Clubs[g.Visitors]+
                        (g.Forfeit ? " · технический результат" : ""));
                foreach(var g in game.VhlGames.Where(g=>g.Day==game.Day && (game.Managed(Registry7.VSlot(g.Home)) || game.Managed(Registry7.VSlot(g.Away)))))
                    Publish("ВХЛ · "+Hockey.Clubs[Registry7.VSlot(g.Home)]+" "+g.A+":"+g.B+" "+Hockey.Clubs[Registry7.VSlot(g.Away)]);
                foreach(var t in Data.Transfers.Skip(transfers))
                {
                    var p=game.Players.Find(x=>x.Id==t.Player);
                    Publish((p?.Name ?? t.Player)+" переходит в «"+ClubUi.Team(t.Buyer)+"» · № "+t.Id.Substring(0,8));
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
            Mailbox(seller).Add(new ClubMessage { Day=game.Day, Sender=Hockey.Clubs[r.Buyer], Subject="Предложение о покупке", Body=body });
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
            return game.QueueDomestic42(r);
        }

        public void Dispose()
        {
            lock(gate) if (lease!=null) { lease.Dispose(); lease=null; }
        }
    }
}
