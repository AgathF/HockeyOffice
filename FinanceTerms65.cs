using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // All values here are ledger units. No CBA fields or international FX conversions.
    internal sealed class Terms65
    {
        internal const string Hash="58d5639c8dec9a84de87ff3ec115412e7aed597d4a25e12fd0ee8a6db27cd0c5";
        internal string Id,Currency,Parent;
        internal int Key,Slot,Ticket,Bps,Growth,Sport;
        internal long External,Region,Transfer,League,National,Local,Other,Partner,Reserve,Limit,
            Tolerance,Reference,Staff,Operations,Core;
        internal bool Quarterly;
        internal long NetMedia=>National+Local+Other;
        internal static readonly Terms65[] All=Read();
        internal Terms65 Owner=>Transfer==0?null:All.Single(x=>x.Id==Parent);
        internal IEnumerable<Terms65> Children=>All.Where(x=>x.Parent==Id);

        internal static void Require()
        {
            // Validate the shipped copy against the same normalized digest as the embedded terms.
            var raw=Snapshots11.FileBytes("ClubFinance65.csv",128*1024);
            var text=Encoding.UTF8.GetString(raw).TrimStart('\ufeff').Replace("\r\n","\n");
            if(Snapshots11.Hash(Encoding.UTF8.GetBytes(text))!=Hash || All.Length!=84)
                throw Snapshots11.Broken("ClubFinance65.csv");
        }

        static Terms65[] Read()
        {
            string body;
            using(var r=new StreamReader(typeof(Terms65).Assembly.GetManifestResourceStream("ClubFinance65.csv"),Encoding.UTF8))
                body=r.ReadToEnd().Replace("\r\n","\n");
            using(var sha=SHA256.Create())
                if(BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(body))).Replace("-","").ToLowerInvariant()!=Hash)
                    throw new InvalidDataException("Проверьте контрольную сумму ClubFinance v1.");
            var rows=new Terms65[84];
            foreach(string row in body.Split('\n').Skip(1).Where(x=>x.Length>0))
            {
                var a=row.Split(',');
                int i(int k)=>int.Parse(a[k],CultureInfo.InvariantCulture);
                long l(int k)=>long.Parse(a[k],CultureInfo.InvariantCulture);
                var p=new Terms65 {Id=a[1],Key=i(2),Slot=i(3),Currency=a[4],External=l(5),Region=l(6),Parent=a[7],
                    Transfer=l(8),League=l(9),National=l(10),Local=l(11),Other=l(12),Partner=l(13),Reserve=l(14),
                    Limit=l(15),Tolerance=l(16),Reference=l(17),Growth=i(18),Quarterly=i(19)==1,
                    Staff=l(20),Operations=l(21),Bps=i(22),Ticket=i(23),Core=l(24),Sport=i(25)};
                int t=Registry7.Slot(p.Key);
                if(i(0)!=1 || t!=p.Slot || t<0 || t>=rows.Length || rows[t]!=null ||
                   (Nhl82.Is(t)?p.Currency!="USD" || NhlRules82.Team(p.Id.Substring(1))!=t:
                    p.Currency!="RUB" || p.Id!=(t<Registry7.First?"K"+p.Key.ToString("00"):"V"+p.Key)) ||
                   p.External+p.Region+p.Transfer!=p.Core || p.Reference<=0)
                    throw new InvalidDataException("ClubFinance v1 · "+p.Id);
                rows[t]=p;
            }
            if(rows.Any(x=>x==null)||rows.Select(x=>x.Id).Distinct().Count()!=84)
                throw new InvalidDataException("ClubFinance v1 · реестр");
            return rows;
        }

        // All calendar months count from August. The final instalment carries the integer remainder.
        internal static long Part(long total,int count,int index)=>index==count-1?total-total/count*index:total/count;
        internal static int Due(int year,int month,int day)=>
            (new DateTime(year,8,day).AddMonths(month)-Fixture.Start).Days;
        internal static long Line(long limit,long prev,long older,long used,int bad,int trust,bool bought)
        {
            if(bad>=2 || trust<40 || bought)return 0;
            return Math.Max(0,Math.Min(limit,limit+limit/2-prev-older)-used);
        }
        internal static string Club(int t)=>All[t].Id;
        internal static string Label(string code)
        {
            switch(code){
                case "owner":return "Взнос учредителя";
                case "region":return "Регион";
                case "farmAid":return "Целевая помощь фарм-клубу";
                case "farm":return "Финансирование фарм-клуба";
                case "league":return "Распределение КХЛ";
                case "national":return "НХЛ · чистая доля лиги";
                case "local":return "Местные медиаправа";
                case "other":return "Прочие чистые договоры";
                case "staff":return "Штат и аппарат клуба";
                case "operations":return "База, подготовка и обеспечение";
                case "pay":return "Зарплата игроков";
                default:return code;
            }
        }

        internal static void Split(List<Bill65> bills,int year,int t,string source,long value,int count,
            int step=1,int start=0,int day=10,int peer=-1,string party=null,int accrued=-1)
        {
            if(value==0)return;
            string club=Club(t),other=peer>=0?Club(peer):party??Label(source);
            for(int j=0;j<count;j++)
            {
                int due=Due(year,start+j*step,day);
                string from=value>0?other:club,to=value>0?club:other;
                string deal=year+"/"+source+"/"+from+"/"+to;
                bills.Add(new Bill65 {Id=deal+"/"+due+"/"+club,Contract=deal,From=from,To=to,Source=source,
                    Currency=All[t].Currency,Year=year,Due=due,Accrued=accrued<0?Career.August(year):accrued,
                    Value=Part(value,count,j),Peer=peer});
            }
        }

        internal List<Bill65> Plan(int y,bool lower,int parent,IEnumerable<Terms65> farms,long external,long advance=0,
            Func<Terms65,int,long> funding=null)
        {
            var list=new List<Bill65>();
            Split(list,y,Slot,"owner",external,Quarterly?4:10,Quarterly?3:1);
            // Any opening draw offsets the earliest signed receipts, never new income.
            foreach(var b in list){long part=Math.Min(advance,b.Value);b.Value-=part;advance-=part;}
            if(advance!=0)throw new InvalidDataException("Аванс превысил подтверждённый взнос.");
            Split(list,y,Slot,"region",Region,4,3);
            Split(list,y,Slot,"league",lower?0:League!=0?League:Nhl82.Is(Slot)?0:87000000,1,1,1,15);
            Split(list,y,Slot,"national",National,4,3);
            Split(list,y,Slot,"local",Local,4,3);
            Split(list,y,Slot,"other",Other,12);
            if(parent>=0)Split(list,y,Slot,"farm",funding?.Invoke(this,parent)??Transfer,4,3,0,12,parent);
            foreach(var farm in farms)Split(list,y,Slot,"farm",-(funding?.Invoke(farm,Slot)??farm.Transfer),4,3,0,12,farm.Slot);
            Split(list,y,Slot,"staff",-Staff,12,1,0,25);
            Split(list,y,Slot,"operations",-Operations,12,1,0,25);
            return list;
        }

        internal static void Sponsor(List<Bill65> bills,int t,int y,Sponsor6 d)
        {
            if(!d.Covers(y))return;
            int first=Math.Max(Career.August(y),d.Start);
            int end=Career.August(y+1);
            if(first>=end)return;
            long total=d.Annual*(end-first)/(end-Career.August(y));
            var dates=Enumerable.Range(0,4).Select(k=>Due(y,3*k,28)).Where(day=>day>=first).ToList();
            if(dates.Count==0)dates.Add(end-1);
            for(int k=0;k<dates.Count;k++)
            {
                string deal=Club(t)+"/ad/"+d.Slot+"/"+d.Start;
                bills.Add(new Bill65{Id=deal+"/"+dates[k],Contract=deal,Source="ad",From=d.Name,To=Club(t),
                    Currency=All[t].Currency,Year=y,Accrued=first,Due=dates[k],Value=Part(total,dates.Count,k)});
            }
        }
    }

    // Value and Paid have the same sign as the club cash flow. A due wage can be paid in parts.
    public sealed class Bill65
    {
        [XmlAttribute] public string Id,Contract,From,To,Source,Currency;
        [XmlAttribute] public int Year,Accrued,Due,LastPayment=-1,Peer=-1;
        [XmlAttribute] public long Value,Paid;
        [XmlAttribute] public long Held16;
        [XmlAttribute] public string WageFund16;
        public bool ShouldSerializeHeld16()=>Held16!=0;
        [XmlAttribute] public bool Warned14;
        public bool ShouldSerializeWarned14()=>Warned14;
        public long Remaining=>Value-Paid;
        internal string Title=>Source=="ad"?"Партнёр · "+From:Terms65.Label(Source);
    }
}
