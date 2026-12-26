using System;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // The personnel search has its own clock. It must not move a sporting
    // deadline or consume a warning set for an actual coach.
    public sealed class Vacancy18
    {
        [XmlAttribute] public int Checked=-1,Next,LastNotice=-1,Market,Contact,Consent,Affordable,Registered,Offers,Refused;
        [XmlAttribute] public bool HasCash;
        [XmlAttribute] public decimal Trigger35,Need;
        [XmlAttribute] public string Cause,Owner,Action;
    }

    public partial class Career
    {
        static bool ValidVacancy18(Vacancy18 v)=>v==null ||
            v.Checked>=0 && v.Next>=v.Checked && v.LastNotice<=v.Checked &&
            v.Need>=0 && v.Trigger35>=0 && v.Contact>=v.Consent && v.Consent>=v.Affordable &&
            v.Affordable>=v.Registered && v.Registered>=v.Offers && v.Offers>=v.Refused && v.Refused>=0 &&
            !string.IsNullOrEmpty(v.Owner) && !string.IsNullOrEmpty(v.Cause) && !string.IsNullOrEmpty(v.Action);

        internal decimal StaffNeed18(int t)
        {
            var b=Offices62.Find(o=>o.Team==t)?.Board17;
            if(b?.Interim?.Invited==true)
                return Math.Max(0,(Post23(t,0)?.Salary??0)-b.Interim.Advance);
            return b?.Vacancy18==null || Managed(t) || Post23(t,0)!=null && b.Interim==null?0:b.Vacancy18.Need;
        }

        // Stable across save/load. Only changes affecting a head search matter.
        int MarketStamp18()
        {
            int stamp=Day/90;
            foreach(var d in StaffDeals)
                if(d.Role==0)
                {
                    unchecked
                    {
                        int key=d.Club+1;
                        foreach(char ch in d.Name)key=key*31+ch;
                        stamp+=key;
                    }
                }
            return unchecked(stamp+Graduates.Count(x=>x.Role==0 && x.ReadyYear<=SeasonYear)*7919);
        }

        bool SearchDue18(int t,Mandate17 b)
        {
            if(b==null || b.Interim==null && Post23(t,0)!=null ||
                b.Interim!=null && (b.Interim.Invited || !b.Interim.Vacancy || Managed(t)))return false;
            var v=b.Vacancy18;
            if(v==null)return true;
            if(v.Checked>=Day)return false;
            if(Day>=v.Next)return true;
            if(Managed(t))return false;
            return v.Market!=MarketStamp18() || !v.HasCash && v.Need>0 && Available14(t)>=v.Need*Million41;
        }

        void ManagerVacancy18(Snapshot62 s)
        {
            var b=Office62(s.Team).Board17;
            if(!SearchDue18(s.Team,b))return;
            VacancyPlan18(s,null);
        }

        void VacancyPlan18(Snapshot62 s,Search18 search)
        {
            int t=s.Team;
            var b=Office62(t).Board17;
            var v=b.Vacancy18??(b.Vacancy18=new Vacancy18());
            bool human=Managed(t);
            bool money=search!=null && search.Consent>0 && search.Affordable==0;
            decimal request=money?search.Min:0;
            string reason=human?"решение менеджера":money?
                StaffBlock18(s,request)??"недостаточно свободных средств":
                b.Interim!=null && search.Affordable>0?"идёт проверка помощника":search.Block;
            bool notice=v.LastNotice<0 || Day-v.LastNotice>=(human?28:7) ||
                reason!=v.Cause && Day-v.LastNotice>=3;
            v.Checked=Day;
            v.Next=b.Interim!=null && b.ReviewDue>Day?Math.Min(Day+7,b.ReviewDue):Day+7;
            v.Market=MarketStamp18();
            v.Need=request;
            v.HasCash=request>0 && Available14(t)>=request*Million41;
            decimal cover=request*(s.Cash17.Gap>0?3:1);
            v.Trigger35=money && (s.Cash17.Danger || s.Cash17.Low<cover*Million41)?cover:0;
            v.Contact=search?.Contact??0;v.Consent=search?.Consent??0;
            v.Affordable=search?.Affordable??0;v.Registered=search?.Registered??0;
            v.Offers=search?.Offers??0;v.Refused=search?.Refused??0;
            v.Cause=reason;
            v.Owner=human?"менеджер":money?"финансовая служба":"генменеджер";
            v.Action=human?"В «Мой клуб → Штаб» назначьте своего помощника или пригласите свободного и. о. на шесть матчей. Для постоянного договора откройте рынок штаба.":
                money?"Проверить покрытие "+ClubMoney86.Cash(t,StaffPay30.Cash(request))+" на найм без ущерба для зарплат.":
                "Проверить новые освобождения, согласие на переход и готовность помощников.";
            if(b.DueGames==0 && !b.Closed)b.ReviewDue=v.Next;
            if(!human)Changed62(t);
            if(!notice)return;
            v.LastNotice=Day;
            string coverage=b.Interim==null?"Штатное замещение.":"До конца проверки команду ведёт "+b.Interim.Name+".";
            string text=coverage+" Причина — "+reason+". Ответственный — "+v.Owner+". "+
                v.Action+" Следующая проверка "+DateOf(v.Next)+"."+(human?"":" "+search.Summary+".");
            Record17(t,"вакансия",text,v.Action);
            if(human)MailTo(t,"Правление","Вакансия главного тренера",text,Day);
        }

        // A bad run calls for a review, not a fictional dismissal. Use the
        // same evidence and frozen mandate as for an employed head.
        void ReviewVacancy18(Snapshot62 s,ReviewV2 view,Form17[] recent,int[] dates,string reason,bool slump,bool follow)
        {
            int t=s.Team;
            var a=Office62(t);var b=a.Board17;
            bool injured=s.Injured>=3 || view.Shortage>=3;
            bool depth=s.Shallow>0 || view.Recruiting>0 || recent.Any(x=>x.Technical);
            bool finance=b.Crisis || s.Cash17.Danger || !CanPayStaff62(s,1);
            string action=injured?"Медицинской службе проверить сроки возвращения, штабу перераспределить минуты.":
                depth?"Генменеджеру проверить допуск, резерв и комплектование · "+Need62.Names[s.Needs.Main]+".":
                view.Bench>0?"Штабу проверить практику новичков.":"Штабу пересмотреть сочетания и спецбригады.";
            if(depth && !Managed(t))FocusV2(s,Day+21);
            if(finance)action+=" Финансовой службе проверить платёжный календарь до найма.";
            int window=Math.Min(dates.Length,5);
            b.WarningGames=s.Games;b.WarningPoints=s.Points;
            b.DueGames=window==0?0:s.Games+window;
            b.Required=window==0?0:window+(b.Target<=6?1:0);
            b.ReviewDue=window==0?0:dates[window-1];
            a.Warnings=0;b.Decision="поручение";
            string text=reason+". Главный не назначен. "+action+
                (window==0?" Регулярный чемпионат завершён. Следующий разбор по итогам сезона.":
                 $" Проверка в матче №{b.DueGames} ({DateOf(b.ReviewDue)}), цель команды — {b.Required} очк.");
            Record17(t,follow?"срок проверки":slump?"спад":"обсуждение",text,action);
            Trace62(t,b.Decision+" · "+text);
            if(Managed(t))MailTo(t,"Правление","Разбор игры без главного тренера",text,Day);
        }

        string Units18(Snapshot62 s,Form17[] recent,out double pressure)
        {
            int t=s.Team,pp=0,pk=0,made=0,allowed=0;
            pressure=0;
            if(!Lower7(t))
            {
                foreach(var m in Games.AsEnumerable().Reverse().TakeWhile(x=>x.Day>=recent.Last().Day)
                    .Where(x=>x.Stage==1 && !x.Forfeit && (x.Home==t || x.Visitors==t) && x.Day<=Day))
                {
                    int i=m.Home==t?0:1;
                    if(m.PowerHome41<0 || m.PowerAway41<0 || m.PowerGoals==null || m.PowerGoals.Length<2)continue;
                    pp+=i==0?m.PowerHome41:m.PowerAway41;
                    pk+=i==0?m.PowerAway41:m.PowerHome41;
                    made+=m.PowerGoals[i];allowed+=m.PowerGoals[1-i];
                }
            }
            if(pp>=12 && made*10<pp && s.Needs.Power<3)pressure+=.4;
            if(pk>=12 && allowed*3>pk && s.Needs.Kill<3)pressure+=.4;
            return pp+pk>0?$"большинство {made}/{pp}, пропущено в меньшинстве {allowed}/{pk}":
                $"нет сводки спецбригад, дефицит по составу Б {s.Needs.Power:F1}, М {s.Needs.Kill:F1}";
        }
    }
}
