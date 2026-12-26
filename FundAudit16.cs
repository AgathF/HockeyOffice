using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

namespace HockeyOffice
{
    public partial class Career
    {
        internal void ValidateFund16()
        {
            void Check(bool ok,string s)
            {
                if(!ok)throw new InvalidDataException("Стабилизационный фонд КХЛ · "+s);
            }
            var b=Fund16;
            Check(b!=null && b.Version==1 && b.Journal.Count>0,"версия");
            var seed=b.Journal[0];
            Check(seed.Id=="seed16" && seed.Source=="seed" && seed.Team==-1 && seed.Day>=0 && seed.Day<=Day &&
                seed.Amount==FundSeed16 && b.Journal.Select(x=>x.Id).Distinct().Count()==b.Journal.Count,"резерв и номера операций");
            var refs=new Dictionary<string,ClubEntry>();
            var dueDates=new Dictionary<string,int>();
            var wages=new Dictionary<string,long>();
            foreach(int t in Offices7)
            {
                foreach(var e in Accounts[t].Journal)
                {
                    var x=e.Trace65;
                    if(x.WageFund16!=null)
                    {
                        Check(x.Source=="pay" && e.Salary>0 && e.Net==-e.Salary,"зарплатный счёт");
                        var key=t+"/"+x.WageFund16+"/"+e.Day;
                        wages.TryGetValue(key,out long paid);
                        wages[key]=paid+e.Salary;
                    }
                    if(e.FundFlow16!=0 || x.Source=="floor16" || x.Held16>0)
                    {
                        Check(x.Id.StartsWith(Terms65.Club(t)+"/cash/") && !refs.ContainsKey(x.Id),"ссылка на бюджет");
                        refs.Add(x.Id,e);
                        if(x.Source=="return16")dueDates.Add(x.Id,x.Due);
                    }
                }
                foreach(var x in Finance65[t].Bills.Where(x=>x.Held16!=0))
                {
                    Check(x.Source=="league" && x.Held16>0 && (x.Remaining>0
                        ? x.Held16==(x.Remaining+x.Held16)*15/100
                        : b.Journal.Any(e=>e.Source=="league" && e.Contract==x.Contract &&
                            e.Team==t && e.Amount==x.Held16)),"удержание "+x.Id);
                }
            }
            long cash=FundSeed16,issued=0,returned=0;
            var links=new HashSet<string>();
            int last=seed.Day;
            foreach(var x in b.Journal.Skip(1))
            {
                Check(x.Team>=0 && x.Team<Finance65.Length && !Nhl82.Is(x.Team) && x.Id=="fund16/"+x.CashId &&
                    x.Day>=last && x.Day<=Day && refs.ContainsKey(x.CashId) &&
                    x.CashId.StartsWith(Terms65.Club(x.Team)+"/cash/"),"ссылка "+x.Id);
                last=x.Day;
                var e=refs[x.CashId];refs.Remove(x.CashId);
                var trace=e.Trace65;
                Check(trace.Source==x.Source && trace.Contract==x.Contract && e.Day==x.Day && x.Amount!=0,"статья "+x.Id);
                switch(x.Source)
                {
                    case "league":
                        Check(x.Amount>0 && e.League==e.Net && e.League>0 && trace.Held16==x.Amount &&
                            x.Amount==(e.Net+x.Amount)*15/100 && links.Add(x.Contract),"центральная выплата");
                        break;
                    case "issue21":
                        Check(x.Amount<0 && e.FundFlow16==e.Net && e.Net==-x.Amount && links.Add(x.Contract),"переход "+x.Contract);
                        issued-=x.Amount;
                        break;
                    case "issue16":
                        var key=x.Team+"/"+x.Contract+"/"+x.Day;
                        Check(x.Amount<0 && e.FundFlow16==e.Net && e.Net==-x.Amount && links.Add(x.Contract) &&
                            wages.TryGetValue(key,out long paid) && paid==-x.Amount,"выдача "+x.Contract);
                        wages.Remove(key);issued-=x.Amount;
                        break;
                    case "return16":
                        Check(x.Amount>0 && e.FundFlow16==e.Net && e.Net==-x.Amount && links.Contains(x.Contract),"возврат");
                        returned+=x.Amount;
                        break;
                    case "floor16":
                        Check(e.Settlement==x.Amount && x.Amount>0 && e.Net==-x.Amount,"оплата штрафа");
                        break;
                    default:throw new InvalidDataException("Неизвестная операция фонда "+x.Source);
                }
                cash=checked(cash+x.Amount);
                Check(cash>=0,"отрицательный остаток");
            }
            Check(refs.Count==0 && wages.Count==0 && cash==b.Cash && b.Free>=0 && issued-returned==b.Receivable,
                "сверка журнала и тела займов");
            Check(b.Requests.Select(r=>r.Contract).Distinct().Count()==b.Requests.Count &&
                b.Fines.Select(f=>f.Contract).Distinct().Count()==b.Fines.Count,"повтор сезона");
            var ops=b.Journal.ToLookup(x=>x.Contract);
            foreach(var f in b.Fines)
            {
                Check(f.Assessed>0 && f.Paid>=0 && f.Paid<=f.Assessed && f.Day>=seed.Day && f.Day<=Day &&
                    FloorChecks41.Any(r=>r.Team==f.Team && r.Year==f.Year && r.Closed && r.Levy==f.Assessed) &&
                    ops[f.Contract].All(e=>e.Team==f.Team && e.Source=="floor16" && e.Day>=f.Day) &&
                    ops[f.Contract].Sum(e=>e.Amount)==f.Paid,"начисление "+f.Contract);
            }
            Check(b.Fines.Sum(x=>x.Paid)==b.Journal.Where(e=>e.Source=="floor16").Sum(e=>e.Amount),"итог штрафов");
            Check(b.Requests.Where(r=>r.Entry!=null).GroupBy(r=>r.Year).All(g=>g.Count()==1),"одно повышение за сезон");
            foreach(var r in b.Requests)
            {
                var entries=ops[r.Contract];
                if(r.Entry!=null)
                {
                    var q=r.Entry;int t=r.Team;
                    Check(t>=0 && t<Nhl82.First && r.Year>2026 && r.Year<=SeasonYear && r.Day==August(r.Year) &&
                        r.Day>=seed.Day && r.Day<=Day && Lower7(t,r.Year-1) && Khl7(r.Year).Contains(t) &&
                        r.Decision==r.Day && r.PayDay==r.Day && r.IssuedOn==r.Day && r.Reserved==0 &&
                        q.Requested && q.Approved && q.Total==r.Gap && q.Total>0 && q.Total<=4*FundMax16+3 &&
                        q.Net?.Length==3 && q.Stress?.Length==3 && q.Net.All(z=>z>=0) && q.Stress.All(z=>z>=0) &&
                        q.Base==Market21(t) && q.Media>0 && q.Media<=120*Million && q.Loan>0 && q.Loan<=FundMax16 &&
                        q.Loan==r.Issued && r.Approved==r.Issued && r.Asked==r.Issued && r.Parts.Count==4,"договор "+r.Contract);
                    var grants=Accounts[t].Journal.Where(e=>e.Trace65.Contract==r.Contract && e.Trace65.Source=="grant21").ToArray();
                    Check(grants.Length==2 && grants.All(e=>e.Day==r.Day && e.Net==e.Region+e.Founder) &&
                        grants.Sum(e=>e.Region)==q.Region && grants.Sum(e=>e.Founder)==q.Owner &&
                        entries.All(e=>e.Team==t && (e.Source=="issue21" && e.Day==r.Day || e.Source=="return16" && e.Day>=r.Day)) &&
                        -entries.Where(e=>e.Source=="issue21").Sum(e=>e.Amount)==r.Issued &&
                        entries.Where(e=>e.Source=="return16").Sum(e=>e.Amount)==r.Parts.Sum(p=>p.Paid),"взносы "+r.Contract);
                    for(int i=0;i<4;i++)
                    {
                        var part=r.Parts[i];
                        Check(part.Due==Maturity21(r.Year,i) && part.Amount==Terms65.Part(r.Issued,4,i) &&
                            part.Paid>=0 && part.Paid<=part.Amount &&
                            part.Paid==entries.Where(e=>e.Source=="return16" && dueDates[e.CashId]==part.Due).Sum(e=>e.Amount),"график "+r.Contract);
                    }
                    continue;
                }
                Check(r.Day>=seed.Day && r.Day<=Day && r.Year<=SeasonYear && r.Day>=August(r.Year) && r.Day<August(r.Year+1) &&
                    r.Team>=0 && r.Team<Finance65.Length && !Nhl82.Is(r.Team) && Khl7(r.Year).Contains(r.Team) && r.Asked>0 &&
                    (r.Decision==-1?r.Day==Day && r.Approved==0:r.Decision==r.Day) &&
                    r.Approved>=0 && r.Approved<=Limit16(r.Asked,r.Gap,FundMax16) && CorrectWindow18(r) &&
                    r.Issued>=0 && r.Issued<=r.Approved && (r.Reserved==0 ||
                    r.Reserved==r.Approved && r.Issued==0 && r.PayDay>=Day && r.PayDay<=r.Day+30),"заявка "+r.Contract);
                Check(entries.All(e=>e.Team==r.Team && (e.Source=="issue16" && e.Day==r.IssuedOn ||
                    e.Source=="return16" && e.Day>=r.IssuedOn)) &&
                    -entries.Where(e=>e.Source=="issue16").Sum(e=>e.Amount)==r.Issued &&
                    entries.Where(e=>e.Source=="return16").Sum(e=>e.Amount)==r.Parts.Sum(p=>p.Paid),"проводки "+r.Contract);
                Check(r.Issued==0?r.Parts.Count==0 && r.IssuedOn==-1:
                    r.Parts.Count==3 && r.IssuedOn==r.PayDay && r.PayDay>=r.Day && r.PayDay<=r.Day+30,"срок выдачи");
                for(int i=0;i<r.Parts.Count;i++)
                {
                    var p=r.Parts[i];
                    Check(p.Amount==Terms65.Part(r.Issued,3,i) && p.Paid>=0 && p.Left>=0 &&
                        p.Due==(Fixture.Start.AddDays(r.IssuedOn).AddMonths(12*(i+1))-Fixture.Start).Days &&
                        p.Paid==entries.Where(e=>e.Source=="return16" && dueDates[e.CashId]==p.Due).Sum(e=>e.Amount),"срок погашения");
                }
            }
            Check(b.Requests.Sum(r=>r.Issued)==issued,"итог выдач");
        }
    }
}
