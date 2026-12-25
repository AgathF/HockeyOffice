using static Acceptance17.Read17;
using static HockeyOffice.Windows17;
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Reflection;
using System.Security.Cryptography;
using System.Collections.Generic;

namespace HockeyOffice
{
    internal static partial class Rc12CareerStudy
    {
        // A digest per domain. Keys are stable player/club IDs, not request GUIDs.
        // Length prefixes distinguish null, empty strings, separators and strings containing line breaks.
        sealed class Digest : IDisposable
        {
            readonly SHA256 sha=SHA256.Create();
            readonly BinaryWriter w;
            internal Digest(){w=new BinaryWriter(new CryptoStream(Stream.Null,sha,CryptoStreamMode.Write),Utf8);}
            internal void Put(params object[] row)
            {
                w.Write(row.Length);
                foreach(var field in row)
                {
                    w.Write(field!=null);
                    if(field is byte[] data){w.Write(data.Length);w.Write(data);}
                    else if(field is double d)w.Write(d);
                    else if(field!=null)w.Write(Convert.ToString(field));
                }
            }
            static readonly Dictionary<Type,FieldInfo[]> fields=new Dictionary<Type,FieldInfo[]>();
            internal void Record(object entity)
            {
                if(entity==null){w.Write(-1);return;}
                Type t=entity.GetType();
                if(!fields.TryGetValue(t,out var cols))
                    fields[t]=cols=t.GetFields(BindingFlags.Instance|BindingFlags.Public)
                        .Where(f=>f.FieldType.IsPrimitive || f.FieldType.IsEnum || f.FieldType==typeof(string) || f.FieldType==typeof(byte[]))
                        .OrderBy(f=>f.Name,StringComparer.Ordinal).ToArray();
                Put(cols.Select(f=>f.GetValue(entity)).ToArray());
            }
            internal string Finish(){w.Dispose();return Hex(sha.Hash);}
            public void Dispose(){w.Dispose();sha.Dispose();}
        }
        static Dictionary<string,string> State(Career g)
        {
            var result=new Dictionary<string,string>();
            void Part(string key,Action<Digest> fill)
            {
                using(var d=new Digest()){fill(d);result.Add(key,d.Finish());}
            }
            var people=g.Everyone31().Concat(g.Reserve82).Concat(g.DeferredAgents84)
                .Concat(g.Draft84.Unsigned).OrderBy(p=>p.Id,StringComparer.Ordinal).ToArray();
            Check(people.All(p=>!string.IsNullOrEmpty(p.Id)) && people.Select(p=>p.Id).Distinct().Count()==people.Length,
                "Duplicate or missing player ID");
            Part("world",h=>{
                h.Put(g.Day,g.SeasonYear,g.Club,g.BargainingSeed,g.AudienceSeed,g.Dynamic(),g.DelegateDepth,g.AutoDraft84,
                    g.SkillsVersion341,g.SkillsHash341,Field(g,"OpeningHash11"),Field(g,"DataStamp11"),g.LastAccrual41);
                foreach(int t in g.Offices().OrderBy(t=>t))h.Put(t,g.LeagueName7(t),g.Accounts[t].Trust);
            });
            Part("rosters",h=>{
                foreach(var group in new IEnumerable<Player>[] {g.Players,g.Farm,g.Youth41,g.Reserve82,g.DeferredAgents84,g.Draft84.Unsigned})
                {
                    h.Put("group");
                    foreach(var p in group)h.Put(p.Id,p.Team,p.AffiliateId,p.AssignedDay,p.Position,p.Retired,p.JuniorRights,
                        p.ReturnDay,p.RehabFor,p.WaiverUntil,p.Relief,p.ShortUntil,p.InSystem,p.LastFarmGame);
                }
                foreach(var i in g.Injuries)h.Put(i.PlayerId,i.Day,i.ReturnDay);
            });
            Part("contracts",h=>{
                foreach(var p in people)
                {
                    h.Put(p.Id,p.Team,p.AffiliateId,p.ContractStartSeason,p.ContractEnd41,p.TwoWay,p.Wage,p.Years,
                        p.NextTerm41,p.NextWage41,p.NextRole41,p.Role,p.EstimatedEnd41);
                    h.Record(p.TermsG41);
                }
                foreach(var p in g.NhlPayBook82)h.Record(p);
                foreach(var x in g.Transactions41)h.Put(x.Day,x.Kind,x.Buyer,x.Seller,x.Player,x.Fee,x.Wage,x.Signing);
                foreach(var x in g.Draft84.Picks)h.Record(x);
                foreach(var x in g.Draft84.Register)h.Record(x);
            });
            Part("management",h=>{
                foreach(var p in g.Offices62.OrderBy(x=>x.Team)){
                    h.Record(p);h.Record(p.Manager);
                    foreach(var item in BoardState(p)){h.Put(item.GetType().Name);h.Record(item);}
                }
                foreach(var d in g.StaffDeals){h.Record(d);}
                foreach(var x in g.Transactions41){
                    h.Put(x.Player,x.Other);h.Record(x.Public5);
                    if(x.Public5?.Extra!=null)foreach(var a in x.Public5.Extra)h.Record(a);
                }
            });
            Part("fund",h=>{
                h.Record(g.Fund16);
                foreach(var e in g.Fund16.Journal)h.Record(e);
                foreach(var r in g.Fund16.Requests){h.Record(r);foreach(var p in r.Parts)h.Record(p);}
                foreach(var f in g.Fund16.Fines)h.Record(f);
            });
            Part("membership",h=>{
                void FieldDigest(Field7 f){
                    h.Record(f);
                    if(f==null)return;
                    foreach(var a in new[]{f.K,f.V,f.Paused16,f.West})h.Put(a==null?"":string.Join("/",a));
                    foreach(var d in f.Top.Concat(f.Lower))h.Record(d);
                    foreach(var x in f.Links)h.Record(x);
                }
                h.Record(g.Leagues);
                foreach(var f in g.Leagues.Seasons)FieldDigest(f);
                foreach(var r in g.Leagues.Reviews){
                    h.Record(r);FieldDigest(r.Plan);
                    foreach(var v in r.Cases){h.Record(v);h.Record(v.Finance16);}
                }
                foreach(var f in g.Leagues.Files)h.Record(f);
            });
            Part("progress",h=>{
                foreach(var p in people)
                {
                    h.Put(p.Id,p.Overall,p.PracticeProgress,p.MinutesCredit,p.Morale,p.Fatigue,p.Rhythm);
                    h.Record(p.Profile31);
                    h.Record(p.Profile31?.Origin341);
                    h.Record(p.Progress33);
                }
            });
            Part("payroll",h=>{
                foreach(var line in g.SeasonPay41)h.Record(line);
                foreach(var b in g.NhlPayroll82)
                {
                    h.Record(b);h.Record(b.Emergency88);
                    foreach(var key in b.Exempt)h.Put("exempt",key);
                    foreach(var id in b.Emergency88.Ir)h.Put("ir",id);
                    foreach(var call in b.Emergency88.Calls)h.Record(call);
                }
                foreach(var f in g.FloorChecks41)h.Record(f);
            });
            Part("finance",h=>{
                foreach(int t in g.Offices().OrderBy(t=>t))
                {
                    var a=g.Accounts[t];var b=g.Finance65[t];
                    h.Put(t,g.Money(t),a.Debt,a.DebtMonths,a.Unpaid73,a.Accrued73,a.Accrued,a.Paid73,a.Trust);
                    h.Record(b);
                    h.Record(b.Request14);
                    foreach(var x in b.Bills)h.Record(x);
                    foreach(var x in b.History)h.Record(x);
                    foreach(var e in a.Journal){h.Record(e);h.Record(e.Trace65);h.Record(e.Detail6);}
                }
            });
            Part("commerce",h=>{
                foreach(int t in g.Offices().OrderBy(t=>t))
                {
                    var a=g.Accounts[t];var r=a.Retail6;
                    h.Put(t,a.Ticket,a.PricePlan,a.PassCount,a.PassYear);
                    h.Record(r);
                    foreach(var d in r.Deals)h.Record(d);
                    foreach(var s in r.Items){h.Record(s);foreach(var m in s.Months)h.Record(m);}
                }
            });
            Part("games",h=>{
                h.Put(g.Games.Count,g.OfficialSheets.Count,g.VhlGames.Count,g.Seasons5.Count);
                foreach(var m in g.Games)
                {
                    h.Put(m.Day,m.Stage,m.Home,m.Visitors,m.Period,m.Score[0],m.Score[1],m.Shootout,m.Forfeit);
                    foreach(var p in (m.Compact()?m.SummaryRoster():m.Squad).Where(x=>x.Played).OrderBy(x=>x.Id,StringComparer.Ordinal))
                        h.Put(p.Id,p.Side,p.Goals,p.Assists,p.IceSeconds,p.Shots,p.Saves,p.Against);
                }
                foreach(var x in g.VhlGames)h.Record(x);
                foreach(var x in g.VhlStats)h.Record(x);
                foreach(var x in g.Seasons5){h.Record(x);foreach(var r in x.Clubs)h.Record(r);}
            });
            return result;
        }
        static void VerifySourceState(string source)
        {
            var rows=File.ReadLines(Path.Combine(Path.GetDirectoryName(source),"rows.csv"))
                .Where(x=>x.StartsWith("state;")).Select(x=>x.Split(';')).ToDictionary(x=>x[2],x=>x[3]);
            var live=State(c);
            Check(rows.Count==live.Count && live.All(p=>rows[p.Key]==p.Value),"Loaded state changed");
        }
    }
}
