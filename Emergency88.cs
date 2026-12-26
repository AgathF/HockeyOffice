using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;
using System.IO;

namespace HockeyOffice
{
    // Private organizational records. Not a Player contract or a transferable asset.
    public sealed class GoalieOffice88
    {
        [XmlAttribute] public int Year, Team, Registered, ProGames, LastPro, NhlSpc;
        [XmlAttribute] public bool Obligated, Listed, Approved, UsedLast, ShortLast, Declined;
        [XmlAttribute] public int LastGame=-1, Charged=-1, NextBid=-1, Appearances;
        [XmlAttribute] public long Carry, Deferred;
        [XmlAttribute] public string Reason;
        public List<string> Ir=new List<string>();
        public List<Call88> Calls=new List<Call88>();
        internal string Id=>"ebug88-"+Team+"-"+Year;
        internal bool Eligible(int day)=>Approved && Registered<=day-(Registered==Career.August(Year)?2:1) && NhlSpc==0 && ProGames>=0 &&
            ProGames<=80 && LastPro<Year-3 && !Obligated && !Listed;

        internal Player Emergency()
        {
            // Generated practice goalies, never import later signings into the August snapshot.
            string[] first={"Марк","Тайлер","Кайл","Шон","Дэн","Алекс","Люк","Джек"};
            string[] last={"Бейкер","Миллер","Уолш","Форд","Рид","Уэст","Брукс","Кларк"};
            int i=Team-Nhl82.First;
            var rng=new Random(Year*131+Team*3191);
            var p=Rookies84.Unsigned(Id,first[i%8]+" "+last[(i/8+Year)%8]+" · EBUG №00","Вратарь",Year-rng.Next(24,36));
            p.Team=p.LocationClub=Team;
            p.Morale=50;
            GeneratedSkills342.Create(p,Career.August(Year),rng.Next(53,64),rng);
            p.Profile31.Map="000003";
            p.Profile31.Catches=rng.Next(10)==0?"R":"L";
            p.PreparePhysique();
            return p;
        }
    }

    public sealed class Call88
    {
        [XmlAttribute] public string Id, Role;
        [XmlAttribute] public int Since;
        [XmlAttribute] public bool Exception;
    }

    public partial class Career
    {
        const string Net88="Вратарь";
        static GoalieOffice88 Registration88(int t,int y)=>new GoalieOffice88 {
            Team=t,Year=y,Registered=August(y),Approved=true,ProGames=(17*t+13*y)%75,LastPro=y-4-t%5
        };
        void RegisterGoalies88()
        {
            foreach(var b in NhlPayroll82)
            {
                if(b.Emergency88==null)b.Emergency88=Registration88(b.Team,b.Year);
                var e=b.Emergency88;
                if(e.Year!=b.Year || e.Team!=b.Team || e.Registered>Day && e.Registered>August(b.Year) ||
                    e.Carry<0 || e.Deferred<0 || e.LastGame>Day || e.Charged>Day ||
                    e.Ir==null || e.Calls==null || e.Calls.Count>50 || e.Ir.Count>50 ||
                    e.Ir.Any(string.IsNullOrEmpty) || e.Ir.Distinct().Count()!=e.Ir.Count ||
                    e.Appearances<0 || e.Appearances>82 || e.Registered<August(b.Year) ||
                    e.Calls.Any(c=>c==null || c.Since>Day || string.IsNullOrEmpty(c.Id) || !CapPositions82.Contains(c.Role)) ||
                    e.Calls.Select(c=>c.Id).Distinct().Count()!=e.Calls.Count)
                    throw new InvalidDataException("Проверьте журнал экстренных вызовов НХЛ.");
            }
        }
        int Days88(int y)
        {
            var days=NhlSchedule82(y);
            return days.Last().Day-days.First().Day+1;
        }
        long Carry88(int t,int y)
        {
            var e=Book82(t)?.Emergency88;
            if(e==null)return 0;
            return y==e.Year?e.Carry:y==e.Year+1?(long)Math.Round(e.Deferred/(decimal)Days88(e.Year)):0;
        }
        void RenewEmergency88(NhlOffice82 b,int y)
        {
            long carry=Carry88(b.Team,y);
            b.Emergency88=Registration88(b.Team,y);
            b.Emergency88.Carry=carry;
        }
        bool Ready88(Player p)=>!p.Retired && p.ReturnDay<=Day && p.WaiverUntil==0 &&
            !p.JuniorRights && !p.Relief && !Reserved85(p.Id);
        bool OnCall88(Player p)=>Book82(p.Team)?.Emergency88?.Calls.Any(c=>c.Id==p.Id)==true;
        bool OnIr88(Player p,int y,int day)=>p.ReturnDay>day && y==CapYear82 &&
            Book82(p.Team)?.Emergency88?.Ir.Contains(p.Id)==true;
        bool Help88(int t)=>!Managed(t) || Assisted(t);
        void Change88(Player p,bool up)
        {
            if(Managed(p.Team) && p.Team!=Club)AsManager(p.Team,()=>SetActive82(p,up));
            else SetActive82(p,up);
        }
        void Notice88(int t,string title,string text)
        {
            if(Managed(t))MailTo(t,"Регистратор НХЛ",title,text,Day);
        }
        void ResetCalls88(NhlOffice82 b,bool close)
        {
            int t=b.Team;
            var e=b.Emergency88;
            var all=Main82(t).ToList();
            e.Ir.RemoveAll(id=>!all.Any(p=>p.Id==id && p.ReturnDay>Day));
            foreach(var p in all.Where(p=>p.ReturnDay>Day && !e.Ir.Contains(p.Id)))
                if(p.ReturnDay-Day>=7 || Injuries.Any(i=>i.PlayerId==p.Id && i.ReturnDay==p.ReturnDay && i.ReturnDay-i.Day>=7))
                    e.Ir.Add(p.Id);
            e.Calls.RemoveAll(c=>!all.Any(x=>x.Id==c.Id));
            foreach(var p in EndCalls14(e,all,Day,close))
            {
                // 13.12(m) return to the same organization as soon as the need ends.
                e.Calls.RemoveAll(c=>c.Id==p.Id);
                Change88(p,false);
                Notice88(t,"Экстренный вызов завершён",p.Name+" вернулся в резерв организации.");
            }
        }
        // A forecast and the actual morning must close the same calls, in order.
        IEnumerable<Player> EndCalls14(GoalieOffice88 e,List<Player> all,int day,bool close)
        {
            foreach(var call in e.Calls.OrderByDescending(c=>c.Exception).ThenBy(c=>all.Find(p=>p.Id==c.Id) is Player found ? Estimate9(e.Team,found) : 0).ThenByDescending(c=>c.Since).ToArray())
            {
                var p=all.Find(x=>x.Id==call.Id);
                if(p==null)continue;
                bool healed=!all.Any(x=>x.Position==call.Role && x.ReturnDay>day && x!=p);
                if(!close && !healed && all.Count(x=>x!=p && x.Position==call.Role && x.ReturnDay<=day)<RoleSlots(call.Role))continue;
                if(p.ReturnDay>day || Reserved85(p.Id))continue;
                all.Remove(p);
                yield return p;
            }
        }
        bool Late88(int t,string role)
        {
            return Main82(t).Where(p=>p.Position==role && p.ReturnDay>Day)
                .Any(p=>Injuries.Any(i=>i.PlayerId==p.Id && i.Day==Day && i.ReturnDay==p.ReturnDay));
        }
        // A regular emergency recall is still paid and subject to the cap.
        // On the daily clock a warm-up injury is after the last possible flight.
        bool Recall88(NhlOffice82 b,string role,bool regular,bool allowException)
        {
            int t=b.Team,y=b.Year;
            var e=b.Emergency88;
            var active=Main82(t).ToArray();
            int healthy=active.Count(x=>x.Position==role && x.ReturnDay<=Day);
            if(healthy>=RoleSlots(role))return false;
            var injuries=active.Where(p=>p.Position==role && p.ReturnDay>Day).ToArray();
            bool medical=injuries.Length>0;
            if(medical && Late88(t,role))return false;
            var bench=Subs82(t).ToArray();
            var options=bench.Where(p=>p.Position==role && Ready88(p)).OrderByDescending(p=>Estimate9(t,p))
                .ThenBy(p=>Rate82(p,y).Net).ThenBy(p=>p.Id,StringComparer.Ordinal).ToArray();
            if(options.Length==0)return false;
            var v=Count82(t,y,active,bench);
            // Do not create a slot by silently waiving a player under a manager.
            Player down=null;
            if(v.Active>=MaxActive82(y))
            {
                if(!Help88(t))return false;
                down=active.Where(p=>Ready88(p) && CanSend82(p) && !OnCall88(p) && p.ListedUntil42<=Day &&
                    active.Count(other=>other.Position==p.Position && other.ReturnDay<=Day)>RoleSlots(p.Position))
                    .OrderBy(p=>Estimate9(t,p)).ThenBy(p=>p.Id,StringComparer.Ordinal)
                    .FirstOrDefault(p=>NorthWindow87(p)==null && Exempt87(p,out _));
                if(down==null)return false;
            }
            var next=active.Where(p=>p!=down).ToList();
            var subs=bench.ToList();
            if(down!=null)subs.Add(down);
            var baseCost=Count82(t,y,next,subs);
            long room=baseCost.Limit(y)-baseCost.Used;
            if(room<0 && !medical)return false;
            var charges=options.Select(p=>new{P=p,After=Count82(t,y,next.Concat(new[]{p}),subs.Where(other=>other!=p))})
                .Where(x=>x.After.Floor>=Math.Min(v.Floor,NhlRules82.Lower(y))).ToList();
            var ordinary=charges.Where(x=>x.After.Used<=x.After.Limit(y) && x.After.Exception<=baseCost.Exception).ToArray();
            var selected=ordinary.FirstOrDefault(x=>!medical || FeasibleCall15(b,x.P));
            // A forecast risk alone cannot qualify a recall for 50.10(e)
            // or justify opening an LTIR case that is unnecessary today.
            if(selected==null && ordinary.Length!=0)return false;
            bool exception=false;
            if(selected==null && medical && regular)
            {
                // Existing LTIR is checked first. Open an eligible medical case only if needed.
                foreach(var p in active.Where(x=>x.ReturnDay>Day && !b.Exempt.Contains(x.Id) && CanExempt82(t,x)))
                {
                    if(!Help88(t))break;
                    b.Exempt.Add(p.Id);
                    return Recall88(b,role,regular,allowException);
                }
                var prior=Other82(t,y).FirstOrDefault(a=>a.Team==t && a.LongTerm && !b.Exempt.Contains(a.Id));
                if(prior!=null && Help88(t))
                {
                    b.Exempt.Add(prior.Id);
                    return Recall88(b,role,regular,allowException);
                }
                if(allowException && e.ShortLast && room>=0 && room<NhlRules82.Buried(y) &&
                    !active.Any(p=>p.ReturnDay>Day && !b.Exempt.Contains(p.Id) && CanExempt82(t,p)) &&
                    prior==null &&
                    (role==Net88 || active.Count(x=>!Keeper42(x) && x.ReturnDay<=Day)<18))
                {
                    selected=charges.Where(x=>Rate82(x.P,y).Net<=NhlRules82.Buried(y) && x.After.Used<=x.After.Limit(y)+Rate82(x.P,y).Net)
                        .OrderBy(x=>Rate82(x.P,y).Net).FirstOrDefault();
                    exception=selected!=null;
                }
            }
            if(selected==null)return false;
            if(down!=null)Change88(down,false);
            var q=selected.P;
            Change88(q,true);
            if(medical)
            {
                e.Calls.Add(new Call88{Id=q.Id,Role=role,Since=Day,Exception=exception});
                EmergencyCalls++;
                Notice88(t,exception?"Вызов по 50.10(e)":"Экстренный вызов",q.Name+" · "+role+
                    (exception?". Непокрытая часть ставки уменьшит потолок следующего сезона.":". Договор и ставка сохранены."));
            }
            return true;
        }

        void Cover88(NhlOffice82 b,bool regular,bool game)
        {
            foreach(string role in CapPositions82)
            {
                if(!Help88(b.Team) && (!game || role!=Net88))continue;
                int missing=RoleSlots(role)-Main82(b.Team).Count(p=>p.Position==role && p.ReturnDay<=Day);
                while(missing-->0 && Recall88(b,role,regular,game)){}
            }
        }
        void Morning88(NhlOffice82 b)
        {
            int t=b.Team,y=b.Year;
            if(b.Emergency88==null)b.Emergency88=Registration88(t,y);
            bool off=Date>new DateTime(y+1,4,10);
            ResetCalls88(b,Date==new DateTime(y+1,4,11));
            if(off)return;
            if(Date>=NhlRules82.Filing(y).AddDays(-10))Cover88(b,Date>NhlRules82.Filing(y),false);
            if(Help88(t))PlanRoster88(b);
            if(Managed(t) && b.Emergency88.LastGame==Day-1 && b.Emergency88.UsedLast)
            {
                int n=Main82(t).Count(p=>Keeper42(p) && p.ReturnDay<=Day);
                if(n<2)Notice88(t,"Проверьте заявку вратарей",
                    "Готовы "+n+" из двух. Здоровых в резерве "+Subs82(t).Count(p=>Keeper42(p) && Ready88(p))+
                    ". Проверьте ведомость, права драфта и рынок. Повторный EBUG возможен только при травме обоих вратарей во время следующей игры.");
            }
        }

        // Charge once per calendar day, including rest days. Preserve the integer
        // numerator to avoid rounding a one-day amount 190 times.
        internal void ChargeDay88(NhlOffice82 b,bool game=false)
        {
            var e=b.Emergency88;
            if(e.Charged>=Day || Date<=NhlRules82.Filing(b.Year) || Date>new DateTime(b.Year+1,4,10))return;
            e.Charged=Day;
            if(!e.ShortLast && !e.Calls.Any(c=>c.Exception) && !e.Declined)return;
            var v=Count82(b.Team,b.Year);
            long gap=v.Exception;
            if(e.ShortLast && game || e.Declined)
            {
                var active=Main82(b.Team).ToList();
                int skaters=active.Count(x=>!Keeper42(x) && x.ReturnDay<=Day);
                int goalies=active.Count(x=>Keeper42(x) && x.ReturnDay<=Day);
                int missing=Math.Max(0,18-skaters)+Math.Max(0,2-goalies);
                long room=Math.Max(0,v.Limit(b.Year)-v.Used);
                e.Declined=missing>0 && room<NhlRules82.Buried(b.Year) && active.Any(x=>x.ReturnDay>Day) &&
                    !active.Any(p=>!b.Exempt.Contains(p.Id) && CanExempt82(b.Team,p)) &&
                    !Other82(b.Team,b.Year).Any(a=>a.Team==b.Team && a.LongTerm && !b.Exempt.Contains(a.Id));
                if(e.Declined)gap+=NhlRules82.Buried(b.Year)-room;
            }
            e.Deferred+=gap;
        }
    }
}
