using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    // Only these display values cross the wire. The executable choices stay on the host.
    internal sealed class ClubPage23
    {
        public string Section, Caption;
        public int Team, Day, Year, Offset, Total;
        public long Next, Revision;
        public string[] Columns;
        public List<ClubRow23> Rows = new List<ClubRow23>();
    }

    internal sealed class ClubRow23
    {
        public string[] Cells;
        public string Info, Key, Submit;
        public ClubField23[] Fields;
    }

    internal sealed class ClubField23
    {
        public string Label;
        public int Value, Min, Max;
        public string[] Options;
    }

    internal sealed partial class Session
    {
        // Called from Handle under gate after authenticating the slot.
        Answer ReadClub23(Manager member, Query q, Response response)
        {
            if(q.Club!=member.Club || q.Command!=null || q.Target==null || q.Target.Length>128 ||
               (q.Name??"").Length>24 || q.Year<2026 || q.Year>game.SeasonYear)
                return Answer.No("Проверьте клуб и сезон.");
            string[] parts=q.Target.Split('/');
            if(parts[0]=="quote")
            {
                Answer result=null;
                game.AsManager(member.Club,()=>result=ClubBoard23.Preview(game,member,parts,response));
                return result;
            }
            int offset;
            if(parts.Length!=2 || !int.TryParse(parts[1],out offset) || offset<0 ||
               !ClubBoard23.Sections.Contains(parts[0])) return Answer.No("Раздел недоступен.");
            game.AsManager(member.Club,()=>response.Club23=Projection.Club23(game,member,parts[0],q.Year,q.Name,offset));
            return Answer.Yes("Данные клуба обновлены.");
        }

        // Execute already owns the receipt, day, manager and readiness checks.
        Answer ManageClub23(Manager member, Order o)
        {
            string key=o.Target??"";
            int i=key.IndexOf('/');
            if(!o.Confirm || o.Bonus!=0 || key.Length>128 || i<1 || !ClubBoard23.Writable.Contains(key.Substring(0,i)))
                return Answer.No("Подтвердите доступное решение клуба.");
            var board=new ClubBoard23(game,member,key.Substring(0,i),game.SeasonYear);
            var result=board.Execute(key,new[]{o.Option,o.Amount,o.Years,o.Role,o.Fee,o.Seller});
            // Private changes already advance the owner's receipt and feed. Broadcast invalidation
            // only for decisions that can affect another club's arena, inbox or staff market.
            if(result.Ok && (key.StartsWith("works/") || key.StartsWith("venue/") ||
                key.StartsWith("staff/") || key.StartsWith("market/") || key.StartsWith("mail/reply-"))) Data.Version++;
            return result;
        }
    }

    internal static partial class Projection
    {
        internal static ClubPage23 Club23(Career c,Manager m,string section,int year,string search,int start)
        {
            var page=new ClubBoard23(c,m,section,year).Page;
            string term=(search??"").Trim();
            var matches=page.Rows.Where(x=>term.Length==0 || History5.Contains(string.Join(" ",x.Cells)+" "+x.Info,term)).ToList();
            page.Total=matches.Count;
            page.Offset=start<page.Total?start:0;
            page.Rows=matches.Skip(page.Offset).Take(ClubBoard23.Size).ToList();
            return page;
        }
    }

    internal sealed partial class ClubBoard23
    {
        internal const int Size=80;
        internal static readonly string[] Writable={"budget","gate","store","partners","venue","works","health","staff","market","mail"};
        internal static readonly string[] Sections=Writable.Concat(new[]{
            "flow","wages","forecast","sales","moves","clubs","awards","records","allrecords","impact","players","career","news"}).ToArray();
        internal readonly ClubPage23 Page;
        readonly Career c;
        readonly ClubAccount a;
        readonly Manager manager;
        readonly int t,year;
        readonly Dictionary<string,Func<int[],Answer>> handlers=new Dictionary<string,Func<int[],Answer>>();

        internal ClubBoard23(Career game,Manager member,string section,int season)
        {
            if(game.Room==null || game.Club!=member.Club || !game.Room.Members.Contains(member))
                throw new InvalidOperationException("Неверный кабинет.");
            c=game; manager=member; t=c.Club; year=season; a=c.Accounts[t];
            Page=new ClubPage23 {Team=t,Section=section,Year=year,Day=c.Day,Next=member.Receipts.Count+1,Revision=game.Room.Version};
            switch(section)
            {
                case "budget": Budget();break;
                case "flow": Flow();break;
                case "wages": Wages();break;
                case "forecast": Forecast();break;
                case "impact": Impact();break;
                case "sales": Sales();break;
                case "gate": Tickets();break;
                case "store": Store();break;
                case "partners": Partners();break;
                case "venue": Venue();break;
                case "works": Works();break;
                case "health": HealthDesk();break;
                case "staff": Staff();break;
                case "market": Market();break;
                case "mail": Mail();break;
                default: History(section);break;
            }
        }

        internal Answer Execute(string key,int[] values)
        {
            Func<int[],Answer> action;
            if(!handlers.TryGetValue(key,out action))return Answer.No("Условия изменились. Обновите раздел.");
            var fields=Page.Rows.First(x=>x.Key==key).Fields;
            for(int i=0;i<values.Length;i++)
                if(i<fields.Length ? values[i]<fields[i].Min || values[i]>fields[i].Max : values[i]!=0)
                    return Answer.No("Значение вне допустимого диапазона.");
            return c.ExecuteClub23(manager,()=>action(values));
        }

        void Title(string text,string columns)
        {
            Page.Caption=text;
            Page.Columns=columns.Split('|');
        }
        ClubRow23 Row(string info,params object[] cells)
        {
            var r=new ClubRow23{Info=info??"",Cells=cells.Select(x=>Convert.ToString(x)??"").ToArray()};
            Page.Rows.Add(r);
            return r;
        }
        void Offer(ClubRow23 row,string id,string submit,Func<int[],Answer> run,params ClubField23[] fields)
        {
            // Stable IDs plus the current terms. A stale selection cannot address a different row.
            row.Key=Page.Section+"/"+id;
            row.Submit=submit; row.Fields=fields;
            handlers.Add(row.Key,run);
        }
        static ClubField23 Num(string label,int value,int min,int max) =>
            new ClubField23{Label=label,Value=Math.Max(min,Math.Min(max,value)),Min=min,Max=max};
        static ClubField23 Choice(string label,int value,params string[] items) =>
            new ClubField23{Label=label,Value=value,Min=0,Max=items.Length-1,Options=items};
        static ClubField23 Flag(string label,bool value)=>Choice(label,value?1:0,"Нет","Да");
        static string Rub(long n)=>n.ToString("N0")+" ₽";
        static string Mil(long n)=>(n/1e6).ToString("N2");
        static string Yes(bool x)=>x?"Да":"Нет";
        static string Join(params string[] lines)=>string.Join("\r\n",lines.Where(x=>!string.IsNullOrEmpty(x)));
        static string Id(string key)=>Wire.Hash(key);
        string Date(int day)=>History5.Date(day);
        static Answer Ok(string message)=>Answer.Yes(message);
        static Answer No(string message)=>Answer.No(message);
    }

    public partial class Career
    {
        // The lobby can be saved before the last guest joins. Do not spend for unclaimed seats.
        public bool Forming23;
        public bool ShouldSerializeForming23()=>Forming23;
        public List<int> ClubDesks23=new List<int>();
        public bool ShouldSerializeClubDesks23()=>Room!=null && ClubDesks23.Count>0;
        int spending23=-1;
        internal bool MaySpend23(int t)=>Room==null || !Managed(t) || (t==Club && spending23==t);

        internal void PrepareClub23()
        {
            foreach(var m in Room.Members.Where(x=>!ClubDesks23.Contains(x.Club)))
            {
                var shop=Shop6(m.Club);
                shop.AutoStock=shop.DelegateDeals=shop.DelegatePrices=false;
                Office62(m.Club);
                AsManager(m.Club,TrackOffice);
                ClubDesks23.Add(m.Club);
            }
            if(Forming23 && Room.Members.Count==Room.Capacity)
            {
                Forming23=false;
                PrepareDirectors();
                FundSchools23();
            }
            foreach(int team in Offices7)
            {
                var account=Accounts[team];
                if(account.Accrued73==0)account.Accrued73=account.Accrued+account.Paid73+account.Unpaid73;
            }
        }

        internal Answer ExecuteClub23(Manager m,Func<Answer> run)
        {
            if(Room==null || m.Club!=Club || !Room.Members.Contains(m) || m.Ready || spending23!=-1)
                return Answer.No("Клуб недоступен для решения.");
            spending23=Club;
            try
            {
                Answer result=run();
                if(result.Ok) Changed62(Club);
                return result;
            }
            finally { spending23=-1; }
        }
        internal IEnumerable<Player> Payroll23()=>ContractsOf41(Club);
    }
}
