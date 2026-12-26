using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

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
        public bool Tenths30;
        public string[] Options;
    }

    internal sealed partial class ClubBoard23
    {
        internal const int Size=80;
        internal static readonly string[] Writable={"budget","monthly","fund","gate","store","partners","venue","works","health","staff","market","mail"};
        internal static readonly string[] Sections=Writable.Concat(new[]{
            "flow","wages","forecast","sales","moves","clubs","awards","records","allrecords","impact","players","career","news"}).ToArray();
        internal readonly ClubPage23 Page;
        readonly Career c;
        readonly ClubAccount a;
        readonly ClubActor232 actor;
        readonly int t,year;
        readonly Dictionary<string,Func<int[],bool,ClubResult232>> handlers=
            new Dictionary<string,Func<int[],bool,ClubResult232>>();

        // These sections deliberately omit even the viewing manager's identity and finances.
        static readonly string[] open={"moves","clubs","awards","players","records","allrecords"};
        internal static ClubPage23 Public232(Career c,string section,int year,string search,int start)
        {
            if(c==null || !open.Contains(section) || year<2026 || year>c.SeasonYear || start<0)return null;
            return new ClubBoard23(c,null,section,year).Slice(search,start);
        }

        internal static ClubPage23 Read232(ClubActor232 actor,string section,int year,string search,int start)
        {
            var c=actor?.World;
            if(c==null || !c.CanRead232(actor) || !Sections.Contains(section) ||
               year<2026 || year>c.SeasonYear || start<0)return null;
            var page=open.Contains(section)?Public232(c,section,year,search,start):
                new ClubBoard23(c,actor,section,year).Slice(search,start);
            page.Team=actor.Team;
            if(!open.Contains(section))NhlMoney82.Format(page);
            page.Next=(actor.Member?.Receipts.Count??0)+1;
            page.Revision=c.Room?.Version??0;
            return page;
        }

        ClubPage23 Slice(string search,int start)
        {
            string term=(search??"").Trim();
            if(term.Length>0)Page.Rows.RemoveAll(x=>!History5.Contains(string.Join(" ",x.Cells)+" "+x.Info,term));
            Page.Total=Page.Rows.Count;
            Page.Offset=start<Page.Total?start:0;
            Page.Rows=Page.Rows.Skip(Page.Offset).Take(Size).ToList();
            return Page;
        }

        ClubBoard23(Career game,ClubActor232 viewer,string section,int season)
        {
            c=game; actor=viewer; t=viewer?.Team??-1; year=season; a=t<0?null:c.Accounts[t];
            Page=new ClubPage23 {Team=t,Section=section,Year=year,Day=c.Day};
            switch(section)
            {
                case "budget": Budget();break;
                case "monthly": Monthly21();break;
                case "fund": FundPage16();break;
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

        // A form binding, not a second order protocol. Rebuild terms from the live club.
        internal static ClubResult232 Decision232(ClubActor232 actor,string key,int[] values,bool apply)
        {
            var c=actor?.World;
            int slash=key?.IndexOf('/')??-1;
            if(c==null || slash<1 || values==null || values.Length!=6 ||
               !Writable.Contains(key.Substring(0,slash)))return ClubResult232.Refuse("Проверьте решение.");
            lock(c.Transactions41)
            {
                if(!c.CanRead232(actor) || actor.Member?.Ready==true)
                    return ClubResult232.Refuse("Клуб недоступен для решения.");
                var board=new ClubBoard23(c,actor,key.Substring(0,slash),c.SeasonYear);
                if(!board.handlers.TryGetValue(key,out var action))
                    return ClubResult232.Refuse("Условия изменились. Обновите раздел.");
                var fields=board.Page.Rows.First(x=>x.Key==key).Fields;
                for(int i=0;i<values.Length;i++)
                    if(i<fields.Length ? values[i]<fields[i].Min || values[i]>fields[i].Max : values[i]!=0)
                        return ClubResult232.Refuse("Значение вне допустимого диапазона.");
                return action(values,apply);
            }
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
        void Offer(ClubRow23 row,string id,string submit,Func<int[],bool,ClubResult232> run,params ClubField23[] fields)
        {
            // Stable IDs plus the current terms. A stale selection cannot address a different row.
            row.Key=Page.Section+"/"+id;
            row.Submit=submit; row.Fields=fields;
            handlers.Add(row.Key,run);
        }
        static ClubField23 Num(string label,int value,int min,int max) =>
            new ClubField23{Label=label,Value=Math.Max(min,Math.Min(max,value)),Min=min,Max=max};
        static ClubField23 Choice(string label,int value,params string[] items) =>
            new ClubField23{Label=label,Value=value,Min=0,Max=items.Length-1,Options=items.ToArray()};
        static ClubField23 Flag(string label,bool value)=>Choice(label,value?1:0,"Нет","Да");
        static string Rub(long n)=>n.ToString("N0")+" ₽";
        static string Mil(long n)=>(n/1e6).ToString("N2");
        static string Yes(bool x)=>x?"Да":"Нет";
        static string Join(params string[] lines)=>string.Join("\r\n",lines.Where(x=>!string.IsNullOrEmpty(x)));
        static string Id(string key)
        {
            using(var h=SHA256.Create())return Convert.ToBase64String(h.ComputeHash(Encoding.UTF8.GetBytes(key)));
        }
        string Date(int day)=>History5.Date(day);
    }
}
