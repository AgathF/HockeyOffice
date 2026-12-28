using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // One byte per visible value. Index 0 is overall, 1..6 are the legacy
    // team channels and the rest follow Skills31. Zero denotes missing data.
    public sealed class Point428
    {
        [XmlAttribute] public int Day,Unit,Price;
        [XmlAttribute] public byte[] Low,High;
        internal string At(int i)=>Low[i]==0?"—":High==null || High[i]==Low[i]?Low[i].ToString():Low[i]+"–"+High[i];
        internal decimal? Value=>Unit==0?(decimal?)null:Unit==2?Price/10m:Price;
        internal static string Diff(decimal n)=>n.ToString("+0.#;−0.#;0");
        internal static string PriceChange(Point428 a,Point428 b)
        {
            if(a.Day==b.Day || a.Unit==0 || a.Unit!=b.Unit)return "нет данных для сравнения";
            var delta=b.Value.Value-a.Value.Value;
            return Diff(delta)+(a.Price>0?"   ("+Diff(delta*100/a.Value.Value)+"%)":"");
        }
    }

    public sealed class Series428
    {
        [XmlAttribute] public int Team,Year;
        [XmlAttribute] public string Id;
        [XmlAttribute] public bool Estimate;
        [XmlElement("P")] public List<Point428> Points=new List<Point428>();
    }

    internal sealed class Trend428
    {
        public string Name,Terms;
        public bool Keeper,Estimate;
        public int Year,Day;
        public Series428[] Seasons;
    }

    internal sealed partial class CardInfo
    {
        public Trend428 Trend;
        public SeasonLine51[] History428;
    }

    public partial class Career
    {
        [ScriptIgnore,XmlElement("Trend428")] public List<Series428> Trends428=new List<Series428>();
        internal string OldSlot428;

        static int Size428(Player p)=>7+Skills31.For(Keeper42(p)).Length;
        static Point428 ScoutPoint428(Player p,ScoutSlice31 v,int day)
        {
            var a=new Point428{Day=day,Low=new byte[Size428(p)],High=new byte[Size428(p)]};
            a.Low[0]=v.RatingLow36;
            a.High[0]=v.RatingHigh36;
            if(p.Profile31!=null)
            {
                v.Min.CopyTo(a.Low,7);
                v.Max.CopyTo(a.High,7);
            }
            return a;
        }

        Point428 Snapshot428(Player p,bool estimate)
        {
            Point428 a;
            if(estimate)a=ScoutPoint428(p,IntelSlice9(Club,p),Day);
            else
            {
                a=new Point428{Day=Day,Low=new byte[Size428(p)]};
                a.Low[0]=(byte)p.Overall;
                for(int i=0;i<6;i++)a.Low[i+1]=(byte)p.Attributes[i];
                p.Profile31?.Points.CopyTo(a.Low,7);
            }
            if(p.Team<0 || p.JuniorRights || p.Relief || Youth41.Contains(p))return a;
            if(Nhl82.Is(p.Team))
            {
                if(Nhl82.Is(Club) && HasNhl82 && MarketBand422.Read(VisibleWage41(p),out var l,out var h))
                {
                    a.Unit=2;
                    a.Price=(int)Math.Round(TradeMerit82(p,Club,(double)(l+h)*500000/MarketBand422.RubPerUsd)*10);
                }
            }
            else if(!estimate){a.Unit=1;a.Price=ClubFee(p);}
            else if(!Nhl82.Is(Club) && !p.InSystem && Players.Contains(p) && DirectIssue87(p,Club)==null && !Managed(p.Team))
            {
                a.Price=Fee26(p);
                if(a.Price>0)a.Unit=1;
            }
            return a;
        }

        Point428 Opening428(Player p)
        {
            var s=p.Opening;
            if(s==null || s.Year!=SeasonYear || s.Team!=Club || s.Day<August(SeasonYear) ||
                s.Day>Day || s.Source=="По стартовой базе" || s.Rating<=0 || s.Skills?.Length!=6)return null;
            var old=new Point428{Day=s.Day,Low=new byte[Size428(p)]};
            old.Low[0]=(byte)s.Rating;
            for(int i=0;i<6;i++)old.Low[i+1]=(byte)s.Skills[i];
            if(!Nhl82.Is(Club) && s.Fee>0){old.Price=s.Fee;old.Unit=1;}
            return old;
        }

        Series428 NewSeries428(Player p,bool estimate)
        {
            var s=new Series428{Team=Club,Id=p.Id,Year=SeasonYear,Estimate=estimate};
            if(!estimate)
            {
                var start=Opening428(p);
                if(start!=null && start.Day<Day)s.Points.Add(start);
            }
            else if(KnownTo9(Club,p) is Sight9 obs && obs.First>=August(SeasonYear) && obs.First<Day && obs.Low>0 && obs.High>obs.Low)
            {
                var first=new Point428{Day=obs.First,Low=new byte[Size428(p)],High=new byte[Size428(p)]};
                first.Low[0]=(byte)obs.Low; first.High[0]=(byte)obs.High;
                s.Points.Add(first);
            }
            return s;
        }

        void Sample428(Player p,Series428 series=null)
        {
            if(p==null || p.Relief || p.Retired || string.IsNullOrEmpty(p.Id) || p.Attributes?.Length!=6)return;
            bool estimate=!OwnNow27(p);
            if(series==null)series=Trends428.LastOrDefault(x=>x.Team==Club && x.Id==p.Id && x.Year==SeasonYear && x.Estimate==estimate);
            if(series==null)Trends428.Add(series=NewSeries428(p,estimate));
            var now=Snapshot428(p,estimate);
            if(series.Points.LastOrDefault()?.Day==Day)series.Points.RemoveAt(series.Points.Count-1);
            series.Points.Add(now);
        }

        internal void TrendsDay428(bool closing=false)
        {
            // Include deals concluded between two mornings. Only the final
            // day of July needs another full measurement at close of play.
            bool checkpoint=closing?Day==August(SeasonYear+1)-1:Date.Day==1;
            ForManagers(()=>{
                var rows=Trends428.Where(r=>r.Team==Club && r.Year==SeasonYear && !r.Estimate).ToDictionary(r=>r.Id);
                foreach(var p in Players.Concat(Farm).Concat(Youth41).Concat(Reserve82).Where(OwnNow27))
                {
                    if(!rows.TryGetValue(p.Id,out var s) || checkpoint || !closing && p.ClubEntryDay==Day)
                        Sample428(p,s);
                }
            });
        }

        // Projection never records a new observation. Old exact readings are
        // not sent as scout data after a transfer, even for the same ID.
        internal Trend428 TrendView428(Player p)
        {
            bool estimate=!OwnNow27(p);
            var seasons=Trends428.Where(x=>x.Team==Club && x.Id==p.Id && x.Estimate==estimate)
                .ToDictionary(s=>s.Year,s=>new Series428{Id=p.Id,Year=s.Year,Team=Club,Estimate=estimate,Points=s.Points.ToList()});
            if(!seasons.TryGetValue(SeasonYear,out var current))
                seasons.Add(SeasonYear,current=NewSeries428(p,estimate));
            // Reports in older careers have dated bands, but no historical price.
            // Never reconstruct one from today's player or an archived forecast.
            if(estimate)
            {
                foreach(var r in Reports)
                {
                    var v=r.Scan31;
                    if(v?.Intel9!=true || v.Migrated || v.Day>=Day || !LocalReportV2(r,p) || !Projection.PrivateReport9(this,r))continue;
                    int year=History5.Year(v.Day);
                    if(!seasons.TryGetValue(year,out var series))
                        seasons.Add(year,series=new Series428{Team=Club,Id=p.Id,Year=year,Estimate=true});
                    var other=series.Points.FirstOrDefault(x=>x.Day==v.Day);
                    if(other!=null && (other.Unit!=0 || other.Low[7]!=0))continue;
                    if(other!=null)series.Points.Remove(other);
                    series.Points.Add(ScoutPoint428(p,v,v.Day));
                }
                foreach(var s in seasons.Values)s.Points.Sort((a,b)=>a.Day.CompareTo(b.Day));
            }
            var now=Snapshot428(p,estimate);
            current.Points.RemoveAll(x=>x.Day==Day);
            current.Points.Add(now);
            string pay=p.JuniorRights || Youth41.Contains(p)?"—":MarketPay14(p);
            string extra=now.Unit==2?"Обменная ценность в баллах. Денежного выкупа в НХЛ нет.":
                now.Unit==1?"Стоимость — оценка цены перехода, млн ₽. Итог зависит от сделки.":
                "Нет доступной цены перехода. Права и компенсация зависят от договора.";
            return new Trend428{Year=SeasonYear,Day=Day,Keeper=Keeper42(p),Name=p.Name,Estimate=estimate,
                Terms="Оклад за сезон · "+(pay=="—"?"нет данных":pay)+"     /     "+extra,
                Seasons=seasons.Values.OrderByDescending(x=>x.Year).ToArray()};
        }

        internal void Restore428(string path)
        {
            if(Storage21<4)
            {
                OldSlot428=Path.GetFullPath(path);
                TrendsDay428();
            }
            Check428();
        }

        internal void Check428()
        {
            void require(bool ok){if(!ok)throw new InvalidDataException("Неверная история развития или задание скаутов.");}
            var tracks=new HashSet<string>();
            foreach(var s in Trends428)
            {
                require(s!=null && s.Team>=0 && s.Team<Accounts.Length && s.Year>=2026 && s.Year<=SeasonYear &&
                    !string.IsNullOrEmpty(s.Id) && tracks.Add(s.Team+"/"+s.Year+"/"+s.Estimate+"/"+s.Id) && s.Points.Count>0);
                int prior=August(s.Year)-1;
                foreach(var a in s.Points)
                {
                    require(a!=null && a.Day>prior && a.Day<August(s.Year+1) && a.Day<=Day && a.Unit>=0 && a.Unit<=2 &&
                        a.Low!=null && (a.Low.Length==Skills31.Goalies.Length+7 || a.Low.Length==Skills31.Skaters.Length+7) &&
                        a.Low[0]>0 && a.Low.All(v=>v<=99) && (s.Estimate?a.High?.Length==a.Low.Length &&
                        a.High.Select((v,i)=>v<=99 && (a.Low[i]==0?v==0:v>a.Low[i])).All(b=>b):a.High==null));
                    prior=a.Day;
                }
            }
            var jobs=new HashSet<string>();
            foreach(var j in Searches428)
                require(j!=null && j.Team>=0 && j.Team<Accounts.Length && j.Number>0 && jobs.Add(j.Team+"/"+j.Number) &&
                    j.Scout>=0 && j.Scout<ScoutProfile.Market.Length && j.Created>=0 && j.Created<=Day && j.Created<=j.Start &&
                    j.Start<j.Due && j.Cost>0 && j.Reach>0 && j.Reach<=10 && Criteria428.Parse(j.Code)!=null &&
                    j.Hits.Count<=j.Reach && (j.Done?j.Due<=Day:j.Hits.Count==0) &&
                    j.Hits.All(x=>x!=null && !string.IsNullOrEmpty(x.Id)));
        }
    }
}
