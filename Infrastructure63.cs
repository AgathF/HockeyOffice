using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // Work and Completion remain on ClubAccount. IDs 0..4 and their XML keep their old meaning.
    public sealed class Facilities63
    {
        public int[] Level=new int[Plan63.All.Length];
        public int[] Opened=new int[Plan63.All.Length];
        [XmlAttribute] public int Venue, Seats, LockedUntil, Start, LastReview=-1000, LastOrder=-1000;
        [XmlAttribute] public long Price, Paid;
        [XmlAttribute] public int Closed, PaidStages;
        [XmlAttribute] public double Pipeline;
        [XmlAttribute] public int PipelineYear, LastMonth9;
        [XmlAttribute] public double YearCapacity9;
        internal Facilities63 Copy()
        {
            var f=(Facilities63)MemberwiseClone();
            f.Level=(int[])Level.Clone();
            f.Opened=(int[])Opened.Clone();
            return f;
        }
    }

    internal sealed class Plan63
    {
        internal readonly string Name,Effect;
        internal readonly int Page,Cost,Days,Limit,Close;
        internal readonly long Service;
        Plan63(int page,string name,int cost,int days,int max,int thousands,string effect,int close=0)
        {
            Page=page; Name=name; Cost=cost; Days=days; Limit=max; Service=1000L*thousands;
            Effect=effect; Close=close;
        }
        internal const int Stand=5,Box=6,Comfort=7,Store=8,Boards=9,Ground=10,Energy=11,
            Base=12,Ice=13,Gym=14,Rest=15,Keeper=16,Video=17,Lab=18,Rehab=19,Monitor=20,
            School=21,Tutors=22,Region=23,Operator=24,Lease=25,Build=26;
        internal static readonly string[] Pages={"Арена","Коммерческие объекты","Тренировочная база","Медицина",
            "Академия","Текущие проекты","Финансирование"};
        internal static readonly Plan63[] All={
            new Plan63(0,"Ремонт арены",0,24,0,0,"Состояние +15, максимум 100. Износ снова снизит спрос.",5),
            new Plan63(0,"Покупка участка",0,35,4,0,"Земля под трибуны, парковку и благоустройство. Дохода сама по себе не даёт."),
            new Plan63(1,"Парковка",0,75,5,0,"Ещё 350 мест. После первой очереди нужен участок. Спрос зависит от тарифа."),
            new Plan63(0,"Расширение трибун",0,180,4,0,"Ещё 750 кресел за один участок. Без дефицита мест выручка не растёт.",8),
            new Plan63(1,"Точки питания",0,21,3,0,"Больше порций и напитков. Персонал стоит 45 тыс. ₽ за матч сверх содержания."),
            new Plan63(0,"Реконструкция трибун",48,115,2,110,"Состояние +10 и удобнее проходы. При аншлагах спрос ограничен.",15),
            new Plan63(1,"VIP-ложи",32,82,3,135,"Часть гостей покупает сервис в ложах. Оператор получает договорную долю.",4),
            new Plan63(0,"Комфорт зрителей",20,53,3,85,"Навигация и акустика повышают спрос на разовые билеты.",3),
            new Plan63(1,"Клубный магазин",11,38,3,55,"Повышает спрос у стадиона. Для продаж нужны товары на складе."),
            new Plan63(1,"Рекламные площади",16,42,3,60,"Локальная реклама на бортах оплачивается за аудиторию. Доля оператора удерживается."),
            new Plan63(0,"Прилегающая территория",22,68,2,75,"Удобнее путь к арене, выше спрос на билеты. Занимает участок."),
            new Plan63(0,"Эффективность эксплуатации",24,72,3,42,"Рекуперация тепла снижает часть затрат на здание. У арендатора меньше экономия."),
            new Plan63(2,"Тренировочный комплекс",38,108,3,235,"Повышает отдачу от занятий. Важны нагрузка и квалификация штаба."),
            new Plan63(2,"Дополнительный лёд",45,145,2,310,"Больше времени на льду для команды и школы. Лёд требует постоянного содержания."),
            new Plan63(2,"Тренажёрный зал",13,38,3,75,"Помогает набирать форму в дни занятий. Не заменяет игровую практику."),
            new Plan63(2,"Помещения восстановления",17,50,3,110,"Ускоряют снятие усталости после нагрузки. Эффект ограничен общей готовностью."),
            new Plan63(2,"Центр подготовки вратарей",21,72,3,115,"Улучшает занятия вратарей с тренером. Не меняет стиль игры."),
            new Plan63(2,"Видеоаналитика",10,28,3,95,"Повышает шанс отработать выбранный навык при индивидуальной тренировке."),
            new Plan63(3,"Диагностика",12,35,3,105,"Сужает окно прогноза допуска. Фактический день определяет модель травмы."),
            new Plan63(3,"Реабилитационный центр",25,84,3,165,"Может сократить период набора формы после тяжёлых травм. Допуск не ускоряет."),
            new Plan63(3,"Контроль нагрузки",9,25,3,68,"Уменьшает добавочный риск при раннем выходе и корректирует тяжёлые занятия."),
            new Plan63(4,"Корпус академии",30,108,3,175,"Улучшает подготовку поколений МХЛ и молодых резервистов при наличии минут."),
            new Plan63(4,"Школа юниорских тренеров",14,57,3,110,"Повышает квалификацию наставников школы. Полный эффект требует нескольких наборов."),
            new Plan63(4,"Региональные отделения",19,83,3,130,"Снижают влияние конкуренции на подготовку. Талант конкретного игрока не гарантирован."),
            new Plan63(0,"Договор с оператором",28,60,1,0,"Игровой договор на 5 лет с продлением. Доля оператора 18%, доступна реконструкция."),
            new Plan63(0,"Другая арена в городе",39,95,1,0,"Игровой вариант на 3 года с продлением. Аренда, доля оператора 36%. Стационарные объекты остаются на старой площадке."),
            new Plan63(0,"Новая собственная арена",0,720,1,0,"Игровая стройка на отдельной площадке. Земля в смете. Пять платежей, старое здание работает до открытия.")
        };
    }

    // Read model for G7. Monetary values are roubles. There is no league decision here.
    internal sealed class Site63
    {
        internal string City,Arena,Rights,Project,VenueId;
        internal int VenueClosedUntil;
        internal int Capacity,Seats,Owner,Completion,LockedUntil;
        internal double Condition,Training;
        internal long Outstanding,Monthly,MatchRent;
        internal int OperatorShare;
    }

    public partial class Career
    {
        internal Facilities63 SiteData63(int t) => Accounts[t].Site63;
        internal int Level63(int t,int k) => t<0 || Accounts==null || t>=Accounts.Length || Accounts[t]==null
            ? 0 : SiteData63(t).Level[k];
        internal static double Gain63(int level) => level<=0 ? 0 : level==1 ? 1 : level==2 ? 1.55 : 1.85;
        internal double Gain63(int t,int k) => Gain63(Level63(t,k));
        internal double Active63(int t,int k)
        {
            int n=Level63(t,k);
            if(n==0) return 0;
            double part=Measurements.Bound((Day-SiteData63(t).Opened[k])/90.0,0,1);
            return Gain63(n-1)+part*(Gain63(n)-Gain63(n-1));
        }
        internal int Rights63(int t,ClubAccount terms=null)
        {
            var f=(terms??Accounts[t]).Site63;
            if(f.Venue==2) return 0;
            if(f.Level[Plan63.Operator]>0) return 1;
            return f.Venue==1 ? 3 : ProfileFor(t).Rights;
        }
        internal string ArenaName63(int t)
        {
            int mode=SiteData63(t).Venue;
            return mode==0 ? Arena.All[t].Name : mode==1 ? "Альтернативная арена (игровая)" : "Новая арена клуба (игровая)";
        }
        internal bool Shared63(int t) => (t==0 || t==21) && VenueOwner(21)==0;
        internal string Terms63(int t)
        {
            int rights=Rights63(t);
            string title=SiteData63(t).Venue==2 ? "Собственная арена" : ClubProfile.RightsNames[rights];
            return (Shared63(t)?"Совместное использование · ":"")+title;
        }
        internal string Origin63(int t) => SiteData63(t).Venue==0 ? ProfileFor(t).ArenaInfo : ArenaName63(t);
        internal int Physical63(int t) => (SiteData63(t).Seats>0 ? SiteData63(t).Seats : Arena.All[t].Seats)+Building(t).ExtraSeats;
        internal int Available63(int t,int day)
        {
            var b=Building(t);
            return Physical63(t)-(b.Work>=0 && day<b.Completion ? b.Site63.Closed : 0);
        }
        internal Site63 Infrastructure63(int t)
        {
            var a=Accounts[t]; var f=a.Site63;
            return new Site63 {City=Arena.All[t].City,Arena=ArenaName63(t),Rights=Terms63(t),Owner=VenueOwner(t),
                VenueId=f.Venue==0 ? "initial-"+(t==21?0:t) : "city-"+t+"-"+f.Venue,
                VenueClosedUntil=Building(t).Site63.Closed>0 ? Building(t).Completion : 0,
                Condition=Building(t).Condition,Capacity=Capacity(t),Seats=Physical63(t),LockedUntil=f.LockedUntil,
                Project=a.Work<0 ? null : Projects[a.Work],Completion=a.Work<0 ? 0 : a.Completion,
                Outstanding=Outstanding63(t),Monthly=MonthlyUpkeep(t),MatchRent=MatchRent(t),OperatorShare=Share(t),
                Training=Enumerable.Range(Plan63.Base,6).Sum(k=>Active63(t,k))/
                    Enumerable.Range(Plan63.Base,6).Sum(k=>Gain63(Plan63.All[k].Limit))};
        }
        internal int Stage63(int t,int k)
        {
            var a=Accounts[t];
            if(k==Plan63.Stand || k==Plan63.Comfort || k==Plan63.Ground) return Building(t).Site63.Level[k];
            switch(k)
            {
                case 0:return (int)Building(t).Condition;
                case 1:return a.Plots;
                case 2:return a.Parking/350;
                case 3:return Building(t).ExtraSeats/750;
                case 4:return a.Shops;
                default:return Level63(t,k);
            }
        }
        internal int TargetSeats63(int t,int k) => k==Plan63.Build ? Math.Max(10500,Physical63(t)+3500) :
            k==Plan63.Lease ? Physical63(t)+1200 : Physical63(t)+(k==3?750:0);
        internal int ExtraPrice63(int t,int k)
        {
            if(k==Plan63.Build) return 180+TargetSeats63(t,k)/85+Arena.All[t].LandPrice;
            return (int)Math.Round(Plan63.All[k].Cost*(1+.35*Stage63(t,k)));
        }
        internal int Closed63(int t,int k) => Physical63(t)*Plan63.All[k].Close/100;
        bool Presold63(int t,int capacity,int end)
        {
            var a=Accounts[t];
            int pass=a.PassYear==SeasonYear ? a.PassCount : 0;
            int middle=capacity-capacity/4-capacity/10;
            return pass>middle || a.Orders.Any(o=>o.Day>=Day && o.Day<end &&
                (o.Seats[0]>capacity/4 || o.Seats[1]+pass>middle || o.Seats[2]>capacity/10));
        }
        internal string Limit63(int t,int k)
        {
            if(k<0 || k>=Projects.Length) return "Неизвестный проект";
            var a=Accounts[t]; var f=a.Site63; var p=Plan63.All[k];
            if(a.Work>=0) return "Стройка до "+DateOf(a.Completion);
            if(Room!=null && Managed(t) && Club!=t) return "Управлять объектом может только свой клуб.";
            if(k==Plan63.Lease && f.Venue==1) return "Предел улучшений";
            if(k==0 && Building(t).Condition>=99.99) return "Ремонт не нужен";
            if(p.Limit>0 && Stage63(t,k)>=p.Limit) return "Предел улучшений";
            int r=Rights63(t);
            if(k>=Plan63.Operator)
            {
                if(f.LockedUntil>Day) return "Договор до "+DateOf(f.LockedUntil);
                if(f.Venue==2) return "Собственная арена уже построена";
                if(k==Plan63.Operator && (r<=1 || Shared63(t))) return "Действуют особые права";
            }
            else if(k<Plan63.Base)
            {
                if(r==3 && k!=4 && k!=Plan63.Store) return "Только мобильная торговля";
                if(r==2 && (k==1 || k==3 || k==5 || k==6 || k==10)) return "Нужен договор с оператором";
                if((k==2 && a.Parking>=350 || k==3 || k==Plan63.Ground) && a.Plots<=a.UsedPlots)
                    return "Нужен свободный участок";
                if(Closed63(t,k)>0)
                {
                    int cap=Physical63(t)-Closed63(t,k),end=Day+ProjectDays(t,k);
                    if(Presold63(t,cap,end) || t==0 && Shared63(t) && Presold63(21,cap,end))
                        return "Есть проданные места в закрываемом секторе";
                }
            }
            return Available14(t)<Advance63(t,k) ? "Недостаточно денег на первый платёж" : "";
        }
    }
}
