using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    internal sealed class CoachOffer18
    {
        internal StaffCandidate Person;
        internal StaffContract Source;
        internal int Fee;
        internal decimal Salary,Exit;
        internal decimal Cost=>Salary+Fee+Exit;
        internal double Score;
    }

    // One row per person. Contact, consent, budget, registration and a signed
    // agreement are different stages. A preview never reserves the person.
    internal sealed class Search18
    {
        internal int People,Occupied,External,Free,Contact,Consent,Affordable,Registered,Offers,Refused;
        internal decimal Min;
        internal readonly List<CoachOffer18> Options=new List<CoachOffer18>();
        internal string Block=>Contact==0?"нет доступных специалистов":Consent==0?"нет согласия":
            Affordable==0?"нет покрытия":Registered==0?"регистрация недоступна":
            Options.Count==0?"условия хуже действующего договора":"условия изменились";
        internal string Summary=>$"контакт {Contact}, согласие {Consent}, в бюджете {Affordable}, допуск {Registered}, предложений {Offers}, отказов {Refused}";
    }

    public partial class Career
    {
        internal static string PersonKey18(string name)=>new string((name??"").ToLowerInvariant().Replace('ё','е')
            .Where(char.IsLetterOrDigit).ToArray());

        static bool Named18(string name)=>!string.IsNullOrWhiteSpace(name) && !name.Contains(" · ");

        bool AliasEmployed18(StaffCandidate p,StaffContract source)
        {
            string key=PersonKey18(p.Name);
            return StaffDeals.Any(d=>d!=source && SamePerson18(d.Name,key));
        }

        static bool SamePerson18(string name,string key)
        {
            if(string.IsNullOrEmpty(name))return false;
            int i=0;
            foreach(char ch in name)
            {
                if(!char.IsLetterOrDigit(ch))continue;
                char lower=char.ToLowerInvariant(ch);
                if(i==key.Length || key[i++]!=(lower=='ё'?'е':lower))return false;
            }
            return i==key.Length;
        }

        // Old VHL slots used a department label as the signed post, while the
        // real incumbent was listed separately in OutsideCoaches. Do not trade
        // that label or count the external row as another unemployed person.
        static string Employer18(string club)=>club=="Металлург Новокузнецк"?"Металлург Нк":
            club=="ХК Норильск"?"Норильск":club;
        static int Home18(StaffCandidate p)
        {
            if(p.Origin=="НХЛ")return Array.IndexOf(Hockey.Coaches,p.Name);
            if(p.Origin=="ВХЛ")return Array.IndexOf(Hockey.Clubs,Employer18(p.Employer));
            return -1;
        }

        bool FormerHead18(StaffCandidate p)
        {
            if(p.Role!=0 || !World73)return false;
            int home=Home18(p);
            if(home<0 || !Offices7.Contains(home))return false;
            var old=Post23(home,0);
            // An unfilled/changed opening seat in an RC17 world is evidence
            // of departure. A surviving home label is still an employer.
            return old==null || old.Name!=p.Name && old.Name!=Hockey.Coaches[home];
        }

        void ReleaseCoach18(StaffContract d)
        {
            if(d.Role!=0 || string.IsNullOrEmpty(d.Name))return;
            var p=NamedStaff41(d.Name);
            if(!Named18(d.Name) && d.Name==Hockey.Coaches[d.Club])
                p=Candidates.FirstOrDefault(x=>x.Origin=="ВХЛ" && Home18(x)==d.Club);
            if(p?.Origin!=null && !ReleasedOutside.Contains(p.Name))ReleasedOutside.Add(p.Name);
        }

        // New worlds only. No changes to static cards, to the 12 resources or
        // to an RC17 save's names. See docs/RC18-Staff.md for provenance.
        void OpeningStaff18()
        {
            foreach(var p in Candidates.Where(x=>x.Origin=="ВХЛ"))
            {
                int t=Home18(p);
                var d=Post23(t,0);
                if(d==null || Named18(d.Name) || StaffDeals.Any(x=>x.Name==p.Name))continue;
                Graduates.RemoveAll(x=>x.Native==t && x.Role==0 && x.Name==d.Name);
                d.Name=p.Name;
            }
            void Assistant(string team,string name,int role,int grade,int salary,int profile)
            {
                int t=Array.IndexOf(Hockey.Clubs,team);
                var d=Post23(t,role);
                if(d==null || Named18(d.Name) || PeopleMarket.Any(x=>PersonKey18(x.Name)==PersonKey18(name)))return;
                Graduates.Add(new StaffCandidate(name,role,grade,salary,profile){Native=t,ReadyYear=SeasonYear});
                d.Name=name;
                SetStaffValue(role,t,grade);
            }
            Assistant("Лада","Игорь Горбенко",1,77,6,0);
            Assistant("Амур","Павел Десятков",2,79,8,1);
            Assistant("Сочи","Алексей Ковалёв",1,78,7,0);
            const string coach="Дмитрий Михайлов";
            if(!PeopleMarket.Any(p=>PersonKey18(p.Name)==PersonKey18(coach)))
                Graduates.Add(new StaffCandidate(coach,0,73,9,1){ReadyYear=SeasonYear,Origin="МХЛ",Employer="Академия СКА"});
        }

        bool LinkedPost18(StaffCandidate p)
        {
            if(p.Origin!="ВХЛ" || !World73 || ReleasedOutside.Contains(p.Name))return false;
            int t=Home18(p);
            return t>=0 && Post23(t,0)?.Name==Hockey.Coaches[t];
        }

        Search18 SearchCoach18(Snapshot62 s,StaffContract current,double urgency,bool expired)
        {
            int t=s.Team;
            var a=Office62(t);var b=a.Board17;
            decimal exit=Severance62(current);
            double threshold=BenchScore62(s,Head(t))+(expired?2:1)-urgency;
            var result=new Search18();
            var occupied=StaffDeals.Where(x=>Named18(x.Name)).ToLookup(x=>PersonKey18(x.Name));
            var actor=Computer232(t);
            foreach(var group in PeopleMarket.Where(x=>x.Role==0 && Named18(x.Name)).GroupBy(x=>PersonKey18(x.Name)))
            {
                var p=group.OrderBy(o=>o.Name,StringComparer.Ordinal).First();
                var source=occupied[group.Key].FirstOrDefault();
                result.People++;
                if(source!=null || LinkedPost18(p))
                {
                    result.Occupied++;
                    // Do not open a second hole in a playing team or commit for
                    // a manager. Only buy out a non-playing club's live deal.
                    if(source==null || source.Club==t || !Suspended16(source.Club) || Managed(source.Club) ||
                        source.Role!=0 || source.Until<=Day || source.Name!=p.Name)continue;
                }
                else if(p.Origin!=null && MarketOrigin(p)!="Свободен" && MarketOrigin(p)!=StaffPool18.Break)result.External++;
                else result.Free++;
                if(p.Name==b.Declined18 || p.Name==b.EarlyExitV2 && Protected17(t) || StaffBids23.Any(bid=>bid.Name==p.Name))continue;
                result.Contact++;
                if(StaffAvailability232(t,p,source)!=null)continue;
                result.Consent++;
                var x=new CoachOffer18{Person=p,Source=source,Salary=Request23(p,source,t),Fee=Fee23(p,source,t),Exit=exit};
                if(result.Min==0 || x.Cost<result.Min)result.Min=x.Cost;
                if(!CanPayStaff62(s,x.Cost) || Available14(t)<x.Cost*Million41)continue;
                result.Affordable++;
                if(!Hire232(actor,p,source,x.Salary,x.Fee,false).Ok)continue;
                result.Registered++;
                x.Score=BenchScore62(s,p)-(.06+.001*a.Manager.Thrift)*(double)x.Cost;
                if(current==null || x.Score>=threshold)result.Options.Add(x);
            }
            return result;
        }

        bool SignCoach18(Snapshot62 s,Search18 search)
        {
            int t=s.Team;
            foreach(var x in search.Options.OrderByDescending(o=>o.Score).ThenBy(o=>o.Person.Name,StringComparer.Ordinal))
            {
                search.Offers++;
                var hired=Hire232(Computer232(t),x.Person,x.Source,x.Salary,x.Fee,true);
                if(!hired.Applied){search.Refused++;continue;}
                s.Low-=hired.Cost/1e6;
                Record17(t,"назначение",Hockey.Styles[Preferred41(x.Person)]+
                    $" · оклад {x.Salary}, выкуп {x.Fee}, компенсация {x.Exit}. "+search.Summary,x.Person.Name,-hired.Cost);
                return true;
            }
            return false;
        }
    }
}
