using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // Wage remains the serialized annual package in millions for existing saves.
    // Components are INSIDE Wage. Cash and league registers use whole roubles.
    public sealed class PayTerms41
    {
        [XmlAttribute] public string League = "KHL", Currency = "RUB", Evidence = "model", Published, Url;
        [XmlAttribute] public int Extra, SponsorAd, QualifiedAd, IndividualMax, PointsTarget, TeamMax;
        [XmlAttribute] public long FarmRub;
        [XmlAttribute,System.ComponentModel.DefaultValue(0)] public int Cut29;
        [XmlAttribute] public int IndividualPaidYear, TeamPaidYear;
        [XmlAttribute] public bool InjuryCertificate, SecondTeamCertified;
    }

    public partial class Player
    {
        public PayTerms41 TermsG41;
        [XmlAttribute] public int LastHonour41;
    }

    // Keep legacy XML fields and posted entries intact. New obligations are salary only.
    internal static class ContractPolicy42
    {
        internal static readonly bool Bonuses = false;
        internal static int Signing(int amount) => Bonuses ? amount : 0;
    }

    internal struct Package41
    {
        internal const long M = 1000000;
        internal long Guarantee, Base, Club, Qualified, Cap, Farm, BonusReserve;
        internal static Package41 Read(Player p, bool farm = false, int wage = 0, int payer = -1,int cut29=0)
        {
            if (wage > 0) return Create(wage, 0, null, false,cut29);
            if (p.Team < 0 || p.JuniorRights || p.Relief || p.Retired) return default(Package41);
            var result=Create(p.Wage, p.OpeningCommercial, p.TermsG41, farm && p.TwoWay);
            // Neither the seller’s sponsor nor the league certificate follows a trade.
            if(payer>=0 && payer!=p.Team && p.TermsG41!=null)
            {
                result.Club+=p.TermsG41.SponsorAd*M;
                result.Qualified=0;
            }
            return result;
        }
        internal static Package41 Create(int total, int includedAd, PayTerms41 terms, bool farm,int cut29=0)
        {
            var t = terms;
            int extra = t?.Extra ?? 0, sponsor = t?.SponsorAd ?? 0, qualified = t?.QualifiedAd ?? 0;
            if (total < 0 || includedAd < 0 || includedAd + extra > total || extra < 0 ||
                sponsor < 0 || sponsor > includedAd || qualified < 0 || qualified > includedAd ||
                (t != null && (!(t.Currency=="RUB" && t.League=="KHL" || t.Currency=="USD" && t.League=="NHL") || t.FarmRub < 0 ||
                t.IndividualMax < 0 || t.TeamMax < 0)))
                throw new InvalidOperationException("Проверьте валюту, лигу и состав гарантии.");
            long exact=Pay29.Rub(total,t?.Cut29??cut29);
            long salary=exact-(includedAd+extra)*M;
            if(salary<0)throw new InvalidOperationException("Состав оклада превышает гарантию.");
            long farmRate = t != null && t.FarmRub > 0 ? t.FarmRub : salary;
            long bonus = !ContractPolicy42.Bonuses ? 0 : ((long)(t?.IndividualMax ?? 0) + (t?.TeamMax ?? 0)) * M;
            return new Package41 {
                Base = salary, Farm = farmRate, Guarantee = exact, Qualified = qualified * M,
                Club = exact - sponsor*M - (farm ? salary - farmRate : 0),
                Cap = exact + bonus, BonusReserve = bonus
            };
        }
    }

    internal static class RatesG41
    {
        static readonly Dictionary<string,string[]> Rows = LeagueData.ReadRows("RatesG41.csv")
            .ToDictionary(r => r[0] + "/" + r[2]);
        internal static string[] Rate(Player p, int end)
        {
            string[] r;
            return Rows.TryGetValue(p.Id + "/" + end, out r) ? r : null;
        }
        internal static PayTerms41 Terms(string[] r)
        {
            return new PayTerms41 { Evidence = r[7], Published = r[8], Url = r[9], FarmRub = long.Parse(r[10]) };
        }
        internal static int Millions(string[] row, int i) { return int.Parse(row[i]) / 1000000; }
    }

    public partial class Career
    {
        // Only during construction, before the first accrual. Never reprice a live deal.
        void OpeningEconomy41()
        {
            foreach (int club in Hockey.Teams)
            {
                OtherPayroll[club] = 0; // the old synthetic filler was not a contract
                var roster = ContractsOf41(club).ToArray();
                var estimates = new Dictionary<Player,double>();
                long published = 0;
                foreach (var p in roster)
                {
                    if (p.Id == "korotky") p.BirthYear = 2005;
                    var row = RatesG41.Rate(p, 2027);
                    p.OpeningExempt = false;
                    p.OpeningCommercial = 0;
                    p.TermsG41 = new PayTerms41();
                    if (row != null && row[11]!="terms_only" && int.Parse(row[1]) == club)
                    {
                        p.Wage = RatesG41.Millions(row,3);
                        p.OpeningCommercial = RatesG41.Millions(row,4);
                        p.TermsG41 = RatesG41.Terms(row);
                        if (row[5].Length > 0) { p.ContractEnd41 = int.Parse(row[5]); p.EstimatedEnd41 = false; }
                        if (row[6] == "1") p.TwoWay = true;
                        published += p.Wage;
                        p.Source = "Оценка СМИ за 2026/27 · " + row[8] + " · " + row[9];
                    }
                    else
                    {
                        // Cross-sectional KHL prior. The profile of the club influences
                        // the distribution of unknown packages, never a published amount.
                        int kind = p.Position=="Вратарь" ? 0 : p.Position=="Защитник" ? 1 : 2;
                        if(HasSkills341) p.Wage=OpeningSkills341.OpeningWage(p,club);
                        else estimates.Add(p,WageCurve41.Estimate(Estimate9(-1,p),p.AgeIn(2026),kind));
                        p.Source = "Игровая оценка условий на 1 августа 2026 года.";
                        p.EstimatedEnd41 = true;
                        if(row!=null && row[11]=="terms_only" && int.Parse(row[1])==club){
                            p.ContractEnd41=int.Parse(row[5]);p.EstimatedEnd41=row[7]=="media";
                            if(row[6]=="1")p.TwoWay=true;
                        }
                    }
                    p.Years = p.ContractEnd41 - 2026;
                }
                double media = ClubProfile.All[club].Media;
                double plan = 355 + 5.5 * media;
                double multiplier = (plan - published) / Math.Max(1, estimates.Values.Sum());
                foreach (var item in estimates)
                    item.Key.Wage = Math.Max(1,(int)Math.Round(item.Value * multiplier));
                foreach (var p in roster)
                {
                    p.StartingMarketWage = p.Wage;
                    // InitFarm ran with provisional wages. Preserve published two-way status.
                    var data=RatesG41.Rate(p,2027);
                    p.TwoWay=(data!=null && data[6]=="1") || NewTwoWay41(p,p.Wage);
                }
            }
        }

        internal string PayEvidence41(Player p)
        {
            if (p.Signed) return "игровой договор";
            var t = p.TermsG41;
            if (t == null) return "прежняя версия · источник не проверен";
            if (t.Evidence == "model") return "игровая оценка";
            return "СМИ · " + (t.Evidence == "high" ? "высокая" : "средняя") + " уверенность · " + t.Published;
        }

        internal bool PrivatePay41(Player p)
        {
            return p.Team != Club && (Managed(p.Team) || p.TermsG41 == null || p.TermsG41.Evidence == "model");
        }
        internal string VisibleWage41(Player p, int span = 0)
        {
            if (p.Team < 0 || p.JuniorRights || p.Relief || p.Retired) return "—";
            if(Nhl82.Is(p.Team) && !PrivatePay41(p))return "$"+(Rate82(p,CapYear82).Net/1000000m).ToString("0.###");
            if (!PrivatePay41(p)) return Pay29.Text(p.Wage,p.Cut29);
            var report = Best(p);
            int spread = Math.Max(4,span > 0 ? span : report == null ? 20 : report.Span);
            int low = Math.Max(1, Low(p.Wage,spread));
            if(Nhl82.Is(p.Team))return "$"+(low/10m).ToString("0.0")+"–"+((low+spread-1)/10m).ToString("0.0");
            return low + "–" + (low+spread-1);
        }

        // Keep private wages out of both cells and sorting keys.
        internal string MarketPay14(Player p)
        {
            if(p.Team<0 && !p.Retired && !p.JuniorRights && !p.Relief && !p.InSystem)
            {
                if(HasNhl82 && !Domestic82(Club,p))
                {
                    if(CanNegotiate85(p,Club)!=null)return "—";
                    int quote=Ask85(p,Club,p.AgeIn(SeasonYear)>=33?1:2,1);
                    return "≈ "+SigningMoney(Club,quote*Million41);
                }
                return "≈ "+AgentRange422(p,Math.Max(6,Best(p)?.Span??22));
            }
            string visible=VisibleWage41(p);
            if(visible=="—")return visible;
            return Nhl82.Is(p.Team) ? visible.TrimStart('$')+" млн USD" : visible+" млн ₽";
        }

        internal string RosterPay14(Player p)
        {
            string visible=VisibleWage41(p);
            if(!Nhl82.Is(p.Team) || visible=="—" || p.Team!=Club)return visible.TrimStart('$');
            var rate=Rate82(p,CapYear82);
            return (rate.Proxy?"≈ ":"")+(rate.Charge(Reserve82.Contains(p))/1000000m).ToString("0.######");
        }

        internal string PackageText41(Player p)
        {
            if (p.JuniorRights || p.Relief) return "Права клуба · договор основы ещё не заключён.";
            if (p.Team < 0 || p.Retired) return "Действующего договора нет.";
            if(Nhl82.Is(p.Team))
            {
                if(p.Team!=Club)return "НХЛ · до "+ContractText41(p)+" · нагрузка "+VisibleWage41(p)+" млн";
                var a=Rate82(p,CapYear82);
                return "До "+ContractText41(p)+" · "+(a.TwoWay?"двусторонний":"односторонний")+
                    "\r\nОклад "+(a.Base>0?NhlRules82.Usd(a.Base):"уточняется")+" · выплаты за год "+(a.UnknownCash?"≈":"")+NhlRules82.Usd(a.Cost(Reserve82.Contains(p)))+
                    "\r\nAAV "+NhlRules82.Usd(a.Aav)+" · под потолком "+(a.Proxy?"≈":"")+NhlRules82.Usd(a.Charge(Reserve82.Contains(p)))+
                    (a.Kept>0?" · удержано "+NhlRules82.Usd(a.Kept):"")+
                    (p.NextWage41>0?"\r\nПродлён с 01.07."+p.ContractEnd41+" по 30.06."+(p.ContractEnd41+p.NextTerm41)+" · "+NhlRules82.Usd(p.NextWage41*100000L):"");
            }
            string s = "Зарплата за сезон · " + VisibleWage41(p) + " млн ₽ · " + PayEvidence41(p)
                + "\r\nДо " + ContractText41(p);
            if (p.Team != Club) return s;
            s += "\r\nПод потолком " + Amount41(Charge41(p,FinanceYear41,p.InSystem,Registered41(p.Team))) + " млн ₽";
            if (p.OpeningCommercial > 0) s += " · реклама уже в зарплате";
            if (p.NextWage41 > 0) s += "\r\nПродлён с 01.06." + p.ContractEnd41 + " по 31.05." + (p.ContractEnd41+p.NextTerm41) + " · " + Pay29.Text(p.NextWage41,p.NextCut29) + " млн ₽ · " + Hockey.Roles[p.NextRole41];
            return s;
        }

        // Use the career's regular-season award criteria. No external
        // contemporary results or unpublished conditions are imported.
        void MarketAwards41()
        {
            var records=Players.Concat(Farm).Where(x=>regular41.ContainsKey(x.Id))
                .Select(p=>new{P=p,R=regular41[p.Id]}).ToArray();
            var skaters=records.Where(x=>x.P.Position!="Вратарь").ToArray();
            int points=skaters.Select(x=>x.R.Points).DefaultIfEmpty().Max();
            int goals=skaters.Select(x=>x.R.Goals).DefaultIfEmpty().Max();
            int defence=skaters.Where(x=>x.P.Position=="Защитник").Select(x=>x.R.Points).DefaultIfEmpty().Max();
            foreach(var x in skaters)
                if((points>0 && x.R.Points==points) || (goals>0 && x.R.Goals==goals) ||
                   (defence>0 && x.P.Position=="Защитник" && x.R.Points==defence))
                    x.P.LastHonour41=SeasonYear;
            var goalies=records.Where(x=>x.P.Position=="Вратарь").ToArray();
            double rate=goalies.Sum(x=>x.R.Saves)/(double)Math.Max(1,goalies.Sum(x=>x.R.Saves+x.R.Against));
            var best=goalies.Where(x=>x.R.Ice>=54000 && x.R.Saves+x.R.Against>0)
                .OrderByDescending(x=>x.R.Saves-rate*(x.R.Saves+x.R.Against)).ThenBy(x=>x.P.Id).FirstOrDefault();
            if(best!=null)best.P.LastHonour41=SeasonYear;
        }

        // Real award payments are triggered by the completed competition, never by viewing the card.
        internal void SettleExtras41(bool cup, int winner = -1)
        {
            if (!ContractPolicy42.Bonuses) return;
            ReadNewMarketResults();
            foreach (var p in Players.Concat(Farm).Where(x => x.Team>=0 && !x.JuniorRights && x.TermsG41!=null))
            {
                var t=p.TermsG41;
                Production41 stat;
                if (cup && t.TeamMax>0 && p.Team==winner && t.TeamPaidYear!=SeasonYear)
                {
                    Post(p.Team,new ClubEntry { Day=Day, Bonus=t.TeamMax*Package41.M, Description=p.Name+" · премия за Кубок" });
                    t.TeamPaidYear=SeasonYear;
                }
                if (!cup && t.IndividualMax>0 && t.PointsTarget>0 && t.IndividualPaidYear!=SeasonYear &&
                    regular41.TryGetValue(p.Id,out stat) && stat.Points>=t.PointsTarget)
                {
                    Post(p.Team,new ClubEntry { Day=Day, Bonus=t.IndividualMax*Package41.M, Description=p.Name+" · личная норма очков" });
                    t.IndividualPaidYear=SeasonYear;
                }
            }
        }
    }
}
