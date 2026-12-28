using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;
using System.Web.Script.Serialization;

namespace HockeyOffice
{
    public sealed class ScoutOffice9
    {
        [XmlAttribute] public int Team,Year,Level,Plant,Mode,Through,Next,Area,Completed,Trips;
        [XmlAttribute] public long Investment,Running;
        [XmlAttribute] public string Scout;
        public List<string> Targets=new List<string>();
        public List<string> Seen=new List<string>();
        public List<string> Projected=new List<string>();
        public string Last,Annual,Previous;
    }

    internal sealed class DepartmentPage9
    {
        public string Title,Summary,Annual,Queue;
        public DepartmentOption9[] Options;
        public SearchPage428 Search;
    }
    internal sealed class DepartmentOption9
    {
        public string Kind,Title,Terms,Block;
        public int Option;
    }
    internal sealed partial class Decision231
    {
        internal Answer Department9()
        {
            var actor=people==null?game.Local232():game.Owner232(people.Member);
            var result=game.PlanDepartment9(actor,o.Kind,k,true);
            return result.Applied?Answer.Yes(result.Text):Answer.No(result.Text);
        }
    }

    public partial class Career
    {
        [ScriptIgnore] public List<ScoutOffice9> Departments9=new List<ScoutOffice9>();
        readonly Dictionary<int,ScoutOffice9> officeIndex9=new Dictionary<int,ScoutOffice9>();
        internal ScoutOffice9 OfficeIntel9(int team)
        {
            if(officeIndex9.TryGetValue(team,out var desk))return desk;
            desk=Departments9.Find(x=>x.Team==team);
            if(desk==null)Departments9.Add(desk=new ScoutOffice9{Team=team,Year=SeasonYear});
            return officeIndex9[team]=desk;
        }
        ScoutOffice9 ReadDesk9(int t)=>Departments9.Find(x=>x.Team==t)??new ScoutOffice9{Team=t,Year=SeasonYear};
        internal int Department9(int team)
        {
            if(team<0)return 0;
            var desk=officeIndex9.TryGetValue(team,out var d)?d:Departments9.Find(x=>x.Team==team);
            return desk?.Year==SeasonYear?desk.Level:0;
        }
        internal int AwayUntil9(int team,string author)
        {
            var d=Departments9.Find(x=>x.Team==team);
            int free=d!=null && d.Scout==author && d.Through>Day?d.Through:Day;
            foreach(var j in Searches428)
                if(!j.Done && j.Team==team && j.Due>free && ScoutProfile.Market[j.Scout].Name==author)free=j.Due;
            return free;
        }

        static readonly string[] Areas9={"Свои игроки","Соперник","Последний матч","Запад","Восток","Поколение МХЛ","Северная Америка"};
        static readonly string[] Programs9={"Базовый","Регион","Видео и выезды","Международный"};
        static readonly string[] Services9={"Штатные отчёты и местный обзор","Обучение, выезды по региону",
            "Два региона, видеоархив и разбор матчей","Выезды за рубеж, аналитики и вся сеть"};
        int Reach9(int level)=>2+3*level;
        int Turn9(int level)=>8-level*2;

        long OfficeRate9(int t,int level)
        {
            int scale=Nhl82.Is(t)?20:Lower7(t)?2:10;
            return scale*(long)new[]{0,2,5,10}[level]*Million41/10;
        }
        long OfficePlant9(int t,int level)=>level*(Nhl82.Is(t)?2*Million41:Lower7(t)?Million41/5:Million41);

        ClubPlan232 Budget9(int t,int level)
        {
            if(level<1 || level>3 || Suspended16(t))return Denied232("Недоступная программа.");
            var d=ReadDesk9(t);
            int old=Department9(t);
            int end=August(SeasonYear+1);
            long setup=Math.Max(0,OfficePlant9(t,level)-OfficePlant9(t,d.Plant));
            long running=(OfficeRate9(t,level)-OfficeRate9(t,old))*Math.Max(0,end-Day)/(end-August(SeasonYear));
            long total=setup+running;
            Func<long,string> money=x=>ClubMoney86.Cash(t,x);
            string reason=old>=level?"Этот уровень уже покрыт.":Day>=end-7?"Выберите программу в августе.":
                Accounts[t].Unpaid73>0?"Сначала выплатите задолженность.":Available14(t)<total?"Недостаточно свободных средств.":null;
            string detail=Services9[level]+". До "+DateOf(end-1)+" · до "+Reach9(level)+" игроков за выезд, от "+Turn9(level)+
                " дн. Разово "+money(setup)+", работа до конца сезона "+money(Math.Max(0,running))+
                ". При покупке сейчас "+money(Math.Max(0,total))+". Найм и глубокие отчёты отдельно.";
            if(reason!=null)return Denied232(reason+" "+(old>=level?Services9[level]:detail));
            return Plan232(detail,()=>{
                if(setup>0)Post(t,new ClubEntry{Day=Day,Investment=setup,Description="Скаутский отдел · оборудование"});
                Post(t,new ClubEntry{Day=Day,StaffCost=running,Description="Скаутский отдел · обучение, аналитика и выезды"});
                d=OfficeIntel9(t);
                d.Level=level;d.Plant=Math.Max(d.Plant,level);d.Year=SeasonYear;
                d.Investment+=setup;d.Running+=running;
            },-total,end);
        }

        IEnumerable<Player> PoolTrip9(int t,int area)
        {
            var live=Players.Where(x=>!x.Retired && x.Team>=0);
            if(area==0)return live.Concat(Farm).Concat(Youth41).Concat(Reserve82).Where(x=>x.Team==t);
            if(area==1 || area==2)
            {
                var game=Games.LastOrDefault(g=>g.Period==3 && !g.Forfeit && g.Day<=Day && (g.Home==t || g.Visitors==t));
                if(game==null)return Enumerable.Empty<Player>();
                if(area==1)return live.Where(p=>p.Team==(game.Home==t?game.Visitors:game.Home));
                var used=new HashSet<string>((game.SummaryOnly?game.SummaryRoster():game.Squad).Where(x=>x.Played).Select(x=>x.Id));
                return live.Concat(Farm).Concat(Reserve82).Where(p=>used.Contains(p.Id));
            }
            if(area==5)return Youth41.Where(x=>x.AgeIn(SeasonYear)<=19);
            if(area==6)return live.Concat(Reserve82).Where(x=>Nhl82.Is(x.Team));
            return live.Where(x=>!Nhl82.Is(x.Team) && West7(x.Team)==(area==3));
        }

        ClubPlan232 Trip9(int t,int area)
        {
            if(t!=Club || area<0 || area>=Areas9.Length || Suspended16(t))return Denied232("Недоступная сводка.");
            var d=ReadDesk9(t);
            if(d.Scout!=null)return Denied232("Сначала завершите обзор · "+DateOf(d.Through));
            int level=Department9(t);
            string specialty=area==5?"МХЛ":area==6?"НХЛ":LeagueName7(t);
            var available=ScoutProfile.Market.Where(s=>EmployedThrough(s)>Day && Working(s)==null && AwayUntil9(t,s.Name)<=Day)
                .OrderByDescending(s=>(s.League==specialty?20:0)+(s.Region==Areas9[area]?12:0)+(area==5?s.Youth:s.Accuracy))
                .Where(s=>Day+Turn9(level)+Math.Max(0,s.Days-3)<=EmployedThrough(s)).FirstOrDefault();
            if(available==null)return Denied232("Нужен свободный скаут с действующим договором.");
            int due=Day+Turn9(level)+Math.Max(0,available.Days-3);
            var ids=new HashSet<string>(Reports.Where(x=>x.ReadyDay>Day).Select(x=>x.PlayerId));
            var targets=PoolTrip9(t,area).Where(p=>!p.Relief && p.Profile31!=null && !p.Retired && !ids.Contains(p.Id) &&
                (IntelAge9(t,p)<0 || IntelAge9(t,p)>=14))
                .OrderByDescending(x=>IntelAge9(t,x)<0?999:IntelAge9(t,x)).ThenByDescending(p=>p.Position==available.Position)
                .ThenByDescending(p=>Estimate9(t,p)+(p.AgeIn(SeasonYear)<=20?3:0))
                .ThenBy(p=>p.Id,StringComparer.Ordinal).Take(Reach9(level)).ToArray();
            if(targets.Length==0)return Denied232("Нет новой выборки. Нужен сыгранный матч или обновление через две недели.");
            string line=available.Name+" · "+targets.Length+" чел. · до "+DateOf(due)+
                ". Включено в оклад и бюджет. Уточнение роли и текущей оценки, без гарантии сужения интервала.";
            return Plan232(line,()=>{
                d=OfficeIntel9(t);
                d.Through=due;d.Scout=available.Name;d.Area=area;
                d.Targets=targets.Select(p=>p.Id).ToList();
            },until:due);
        }

        internal ClubResult232 PlanDepartment9(ClubActor232 actor,string kind,int option,bool apply)
        {
            return Decide232(actor,apply,t=>{
                if(kind=="department9")return Budget9(t,option);
                if(kind=="trip9")return Trip9(t,option);
                if(kind!="delegate9" || option<0 || option>1 || Suspended16(t))return Denied232("Проверьте поручение.");
                var d=ReadDesk9(t);
                if(d.Mode==option)return Denied232("Уже установлено.");
                return Plan232(option==1?"Штаб сам выберет обзор и исполнителя. Новых расходов нет.":"Следующий обзор выберет менеджер.",
                    ()=>{d=OfficeIntel9(t);d.Mode=option;d.Next=Day+1;});
            });
        }

        internal DepartmentPage9 DepartmentView9()
        {
            var d=ReadDesk9(Club);
            int level=Department9(Club);
            var options=new List<DepartmentOption9>();
            void Add(string kind,string title,int value,ClubPlan232 plan)
            {
                options.Add(new DepartmentOption9{Kind=kind,Title=title,Option=value,Terms=plan.Result.Text,
                    Block=plan.Result.Ok?null:plan.Result.Text});
            }
            for(int i=1;i<=3;i++)Add("department9","Бюджет · "+Programs9[i],i,Budget9(Club,i));
            for(int a=0;a<Areas9.Length;a++)Add("trip9","Обзор · "+Areas9[a],a,Trip9(Club,a));
            bool auto=d.Mode!=0;
            Add("delegate9",auto?"Вернуть ручное управление":"Поручить обзоры штабу",auto?0:1,Plan232(
                auto?"Текущий обзор будет завершён.":"Обзоры по очереди · без новых трат, не меняет индивидуальные задания.",()=>{}));
            return new DepartmentPage9{Search=SearchesPage428(),Title="Скаутский отдел · "+Hockey.Clubs[Club],
                Summary=Programs9[level]+" · бюджет программы "+ClubMoney86.Cash(Club,d.Investment+d.Running)+
                    " · скаутов "+Scouts.Count(s=>s.ThroughDay>Day)+" · охват "+d.Seen.Count+" · "+(auto?"делегировано":"вручную"),
                Queue=string.Concat(Searches428.Where(j=>j.Team==Club && !j.Done).Select(j=>
                    j.Title+" · "+j.Progress(Day)+" · "+DateOf(j.Due)+"\r\n"))+(d.Scout==null?"Обзор не назначен":d.Scout+" · "+Areas9[d.Area]+" · до "+DateOf(d.Through))+
                    "\r\n"+(d.Last??"Здесь появится сводка по итогам обзора."),
                Annual=(d.Annual??"Первое сравнение появится по итогам сезона.")+"\r\n"+d.Previous,
                Options=options.ToArray()};
        }

        void FinishTrip9(ScoutOffice9 d)
        {
            int t=d.Team;
            var sample=new List<Player>();
            foreach(string id in d.Targets)
            {
                var p=ScoutTarget36(id);
                if(p==null || p.Retired || p.Profile31==null)continue;
                LearnClub9(t,p,1);
                if(!d.Seen.Contains(id))d.Seen.Add(id);
                sample.Add(p);
            }
            d.Last=Areas9[d.Area]+" · "+DateOf(Day)+" · "+sample.Count+" наблюдений. "+
                string.Join(", ",sample.OrderByDescending(x=>Estimate9(t,x)).Take(4).Select(x=>{
                    Band9(t,x,out int l,out int h);return x.Name+" "+Range(l,h);
                }));
            d.Completed+=sample.Count;d.Trips++;
            d.Scout=null;d.Through=0;d.Targets.Clear();d.Next=Day+7;
        }

        void AutoTrip9(ScoutOffice9 d)
        {
            if(d.Scout!=null || d.Next>Day)return;
            int[] order={5,0,1,3,4,2,6};
            int area=order[d.Trips%order.Length];
            var plan=Trip9(d.Team,area);
            if(!plan.Result.Ok && area!=5)plan=Trip9(d.Team,5);
            if(plan.Result.Ok)plan.Commit();
            d.Next=Day+7;
        }

        internal void OfficeDay9()
        {
            foreach(var b in YouthOffers9.Where(x=>x.Trial && x.Until==Day).ToArray())
            {
                var p=ScoutTarget36(b.Id);
                if(p!=null && !p.Retired && p.ReturnDay<=Day)LearnClub9(b.Buyer,p,1);
            }
            foreach(var d in Departments9.Where(x=>x.Scout!=null && x.Through<=Day).ToArray())FinishTrip9(d);
            ForManagers(()=>{var d=OfficeIntel9(Club);if(d.Mode==1)AutoTrip9(d);});
            if(!World73)return;
            foreach(var desk in AiScouts36.Where(x=>!Managed(x.Club) && !Suspended16(x.Club)).ToArray())
            {
                int t=desk.Club;
                var d=OfficeIntel9(t);
                if(Date.Month==8 && Date.Day==8+t%18 && d.Level==0 && Accounts[t].Unpaid73==0)
                {
                    var course=Offices62.Find(o=>o.Team==t)?.Course;
                    int level=course==Direction62.Recovery?0:course==Direction62.Youth || course==Direction62.Rebuild?3:2;
                    long safe=Nhl82.Is(t)?Available14(t)/25:Active65?YouthRoom9(t)/2:Available14(t)/30;
                    for(;level>0;level--)
                    {
                        var plan=Budget9(t,level);
                        if(plan.Result.Ok && plan.Result.Cost<=safe)
                        {PlanDepartment9(Computer232(t),"department9",level,true);break;}
                    }
                }
                if(d.Next<=Day && d.Scout==null && desk.Scouts.Count>0)AtScoutDesk36(desk,()=>AutoTrip9(d));
            }
        }
    }
}
