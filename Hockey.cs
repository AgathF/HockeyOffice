using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    public static class Hockey
    {
        public static readonly string[] Clubs = { "СКА", "Северсталь" };
        public static readonly string[] Coaches = { "Игорь Ларионов", "Андрей Козырев" };
        public static readonly int[] CoachAdaptability = { 65, 82 };
        public static readonly int[] CoachCommunication = { 84, 78 };
        public static readonly string[] Styles = { "Контроль шайбы", "Быстрый переход", "Высокий форчек", "Средняя зона" };
        public static readonly string[] Roles = { "Ротация", "Основной состав", "Ведущая роль" };
        public static readonly string[] Skills = { "Катание", "Бросок", "Пас", "Контроль шайбы", "Оборона", "Силовая борьба" };
        public static readonly string[] GoalieSkills = { "Перемещение", "Реакция", "Пас клюшкой", "Контроль отскока", "Выбор позиции", "Игра вблизи" };
        public static readonly string[] StyleDetails = {
            "Розыгрыш под контролем, короткий пас и поддержка игрока с шайбой.",
            "Быстрый выход после отбора. Длинный или диагональный пас на свободного партнёра.",
            "Давление на выход соперника из зоны. Нужны скорость и борьба у борта.",
            "Перекрыть центр и линии передач, дождаться ошибки и вернуть шайбу."
        };
        private static readonly int[][] Weights = {
            new[]{2,1,4,4,1,1}, new[]{4,2,4,1,2,1}, new[]{4,1,1,1,2,4}, new[]{2,1,2,1,5,2}
        };
        public static int Weighted(int[] skills, int[] weights)
        {
            return (int)Math.Round(skills.Select((v,i) => v * weights[i]).Sum() / (double)weights.Sum());
        }
        public static int Fit(Player p, int style)
        {
            if (p.Position == "Вратарь")
                return style == 1 ? Weighted(p.Attributes,new[]{3,2,4,1,2,1}) : Weighted(p.Attributes,new[]{2,3,1,3,3,2});
            return Weighted(p.Attributes,Weights[style]);
        }
        public static int CoachSkill(int club, int style)
        {
            // Design values used to try the mechanic. They are not scouting reports.
            return (club == 0 ? new[]{92,84,70,62} : new[]{89,86,80,66})[style];
        }
    }

    public class Player
    {
        public string Id, Name, Position, Source, Role;
        public int Team, Overall, Ceiling, Wage, Years;
        public int Leadership, Discipline, Teamwork, FightTendency;
        public bool Known, Signed;
        public int[] Attributes;
    }

    public static class People
    {
        private static Player Make(string id, string name, int club, string pos, int wage, string source,
                                   int ceiling, bool known, int[] skills, int[] character)
        {
            int[] importance = pos == "Защитник" ? new[]{2,1,3,2,5,2} :
                pos == "Вратарь" ? new[]{2,4,1,3,4,2} : new[]{3,3,3,2,1,1};
            return new Player { Id=id, Name=name, Team=club, Position=pos, Wage=wage, Source=source,
                Ceiling=ceiling, Known=known, Attributes=skills, Overall=Hockey.Weighted(skills,importance),
                Leadership=character[0], Discipline=character[1], Teamwork=character[2], FightTendency=character[3] };
        }
        public static List<Player> Start()
        {
            const string se="Оценка «Спорт-Экспресса» за 2026/27, без бонусов. Рекламная часть неизвестна.";
            const string demo="Вымышленный свободный агент. Ориентир для переговоров задан для игры.";
            // Behaviour ratings are neutral for real players until individually researched.
            int[] neutral = {50,50,50,50};
            return new List<Player> {
                Make("aim","Данил Аймурзин",0,"Нападающий",75,se+" Также «Фонтанка».",92,true,new[]{87,85,88,86,71,70},neutral),
                Make("ata","Василий Атанасов",0,"Нападающий",50,se,91,true,new[]{91,86,81,88,69,64},neutral),
                Make("sev","Егор Савиков",0,"Защитник",15,se,89,false,new[]{79,68,78,75,82,76},neutral),
                Make("lis","Адам Лишка",1,"Нападающий",40,se+" Сумму также публиковал Sports.ru.",87,true,new[]{82,80,78,79,83,85},neutral),
                Make("sko","Александр Скоренов",1,"Нападающий",19,se,84,false,new[]{83,80,73,78,70,70},neutral),
                Make("greg","Томас Грегуар",1,"Защитник",45,se,88,true,new[]{79,81,88,84,79,72},neutral),
                Make("sam","Александр Самойлов",1,"Вратарь",20,"Оценка BelarusHockey по прежнему договору. В августе договор изменился.",88,false,new[]{84,88,64,79,83,86},neutral),
                Make("free1","Артём Вершинин",-1,"Нападающий",18,demo,87,false,new[]{88,70,77,71,66,64},new[]{51,78,83,16}),
                Make("free2","Илья Северин",-1,"Защитник",28,demo,84,false,new[]{70,62,75,69,89,91},new[]{82,66,85,61}),
                Make("free3","Марк Речкин",-1,"Нападающий",36,demo,89,false,new[]{80,86,90,88,67,59},new[]{73,88,84,12})
            };
        }
    }

    public class Talk
    {
        public string PlayerId, LastReply;
        public int Round, BlockedUntil;
    }

    public class Report
    {
        public string PlayerId;
        public int ReadyDay;
    }

    public class NewsItem
    {
        public int Day;
        public string Text;
    }

    public class ClubMessage
    {
        public int Day;
        public string Sender, Subject, Body, Resolution;
    }

    public class Career
    {
        public int Club, Day, Style, LastStyleDay=-10;
        public List<Player> Players = new List<Player>();
        public List<Talk> Talks = new List<Talk>();
        public List<Report> Reports = new List<Report>();
        public List<string> Journal = new List<string>();
        public List<NewsItem> News = new List<NewsItem>();
        public List<ClubMessage> Inbox = new List<ClubMessage>();
        public int[] OtherPayroll, Cash;
        public static Career New(int club)
        {
            var c = new Career { Club=club, Players=People.Start(), OtherPayroll=new[]{660,490}, Cash=new[]{340,180} };
            c.Log("Открыта предсезонная подготовка клубов.");
            c.Receive(Hockey.Coaches[club],"План на сборы","Прошу оценить состав к началу сборов. В штабе можно обсудить игровую систему.",0);
            return c;
        }
        public DateTime Date { get { return new DateTime(2026,8,1).AddDays(Day); } }
        public int Payroll(int club) { return OtherPayroll[club]+Players.Where(p=>p.Team==club).Sum(p=>p.Wage); }
        public void Log(string message) { News.Add(new NewsItem{Day=Day,Text=message}); }
        public void Receive(string sender,string subject,string body,int day)
        { Inbox.Add(new ClubMessage{Day=day,Sender=sender,Subject=subject,Body=body}); }
        public void Resolve(ClubMessage m, string answer)
        {
            if(m!=null && Inbox.Contains(m) && string.IsNullOrEmpty(m.Resolution)) m.Resolution=answer;
        }
        public void ImportLegacyJournal()
        {
            DateTime start=new DateTime(2026,8,1), previous=start;
            foreach(var line in Journal)
            {
                var parts=line.Split(new[]{"   "},2,StringSplitOptions.None);
                int entryDay=Day; string body=line; DateTime parsed;
                if(parts.Length==2 && DateTime.TryParseExact(parts[0]+"."+previous.Year,"dd.MM.yyyy",
                    System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out parsed))
                {
                    if(parsed<previous) parsed=parsed.AddYears(1);
                    previous=parsed; entryDay=(parsed-start).Days; body=parts[1];
                }
                if(body.StartsWith("Запрос штаба:")) Receive(Hockey.Coaches[Club],"Запрос на усиление",body,entryDay);
                else if(body.StartsWith("Готов отчёт")) Receive("Скаутская служба","Отчёт готов",body,entryDay);
                else if(body.StartsWith("Тренер отказался")) Receive(Hockey.Coaches[Club],"Ответ по игровой системе",body,entryDay);
                else if(body.Contains("Клуб просит")||body.Contains("Представитель просит")) Receive("Переговоры","Ответ по предложению",body,entryDay);
                else News.Add(new NewsItem{Day=entryDay,Text=body});
            }
            Journal.Clear();
        }
        public void Advance()
        {
            Day++;
            foreach (Report r in Reports.Where(r=>r.ReadyDay==Day))
                Receive("Скаутская служба","Отчёт готов","Готов отчёт по игроку "+Players.First(p=>p.Id==r.PlayerId).Name+".",Day);
            if (Day%9==3)
            {
                string request=new[]{"найдите игрока с хорошим пасом и контролем шайбы.","нужен быстрый нападающий для выхода из обороны.","ищем игрока для давления и борьбы у борта.","нужен защитник с хорошим выбором позиции."}[Style];
                var candidate=Players.Where(p=>p.Team!=Club && p.Position!="Вратарь").OrderByDescending(p=>Hockey.Fit(p,Style)).FirstOrDefault();
                if(Day%18==12 && candidate!=null) request+=" Предлагаю рассмотреть: "+candidate.Name+".";
                Receive(Hockey.Coaches[Club],"Запрос на усиление",request,Day);
            }
        }
        public string Potential(Player p)
        {
            var report=Reports.Find(r=>r.PlayerId==p.Id);
            if(report!=null && Day>=report.ReadyDay) return Math.Max(p.Overall,p.Ceiling-3)+"–"+Math.Min(99,p.Ceiling+3)+" · отчёт скаута";
            if(p.Known) return Math.Max(p.Overall,p.Ceiling-6)+"–"+Math.Min(99,p.Ceiling+5)+" · публичная оценка";
            return report==null ? "Неизвестен" : "Отчёт к "+new DateTime(2026,8,1).AddDays(report.ReadyDay).ToString("dd.MM");
        }
        public string Scout(Player p)
        {
            if(Reports.Any(r=>r.PlayerId==p.Id)) return Potential(p);
            Reports.Add(new Report{PlayerId=p.Id,ReadyDay=Day+3});
            return "Скаут готовит отчёт по игроку "+p.Name+". Срок — три игровых дня.";
        }
        public string AskStyle(int style)
        {
            if(style==Style) return "Штаб уже использует этот стиль.";
            if(Day-LastStyleDay<3) return "Следующее обсуждение — через "+(3-Day+LastStyleDay)+" дн.";
            LastStyleDay=Day;
            int skill=Hockey.CoachSkill(Club,style);
            bool accepts=skill+Hockey.CoachAdaptability[Club]/5>=81;
            string response=accepts ? "Тренер принял предложение. Новый стиль: "+Hockey.Styles[style]+"." :
                "Тренер отказался: эта система слишком далека от его специализации.";
            if(accepts) Style=style;
            if(accepts) Log(Hockey.Clubs[Club]+" переходит на стиль «"+Hockey.Styles[style]+"».");
            Receive(Hockey.Coaches[Club],"Ответ по игровой системе",response,Day); return response;
        }
        public string Offer(Player p,int wage,int years,int role,int fee)
        {
            if(p.Team==Club) return "Игрок уже в вашем клубе.";
            if(wage<1||years<1||years>4||role<0||role>2||fee<0) return "Проверьте условия.";
            if(p.Team<0) fee=0;
            if(Payroll(Club)+wage>950) return "Предложение превышает потолок 950 млн ₽. Раунд не потрачен.";
            if(fee>Cash[Club]) return "Для компенсации недостаточно денег. Раунд не потрачен.";
            Talk talk=Talks.Find(t=>t.PlayerId==p.Id);
            if(talk==null) { talk=new Talk{PlayerId=p.Id}; Talks.Add(talk); }
            if(talk.BlockedUntil>Day) return talk.LastReply;
            if(talk.BlockedUntil>0) { talk.Round=0; talk.BlockedUntil=0; }
            talk.Round++;
            int minimumFee=p.Team<0?0:(int)Math.Ceiling(p.Wage*.65);
            int target=Math.Max(1,(int)Math.Ceiling(p.Wage*(p.Team<0?1:1.1))+(2-years)*2+(1-role)*3);
            string reply;
            if(fee<minimumFee) reply="Клуб просит компенсацию не ниже "+minimumFee+" млн ₽.";
            else if(wage<target) reply="Представитель просит "+target+" млн ₽ за сезон при этих сроке и роли.";
            else
            {
                if(p.Team>=0) Cash[p.Team]+=fee;
                Cash[Club]-=fee;
                p.Team=Club; p.Wage=wage; p.Years=years; p.Role=Hockey.Roles[role]; p.Signed=true;
                Talks.Remove(talk);
                reply="Подписан "+p.Name+": "+wage+" млн ₽/сезон, срок "+years+" г., "+p.Role+".";
                Log(Hockey.Clubs[Club]+". "+reply);
                Receive(p.Name,"После подписания","Готов присоединиться к команде. Прошу подтвердить мою роль на сборах: "+p.Role+".",Day);
                return reply;
            }
            if(talk.Round>=3)
            {
                talk.BlockedUntil=Day+5;
                reply+=" Сторона завершила переговоры до "+Date.AddDays(5).ToString("dd.MM")+".";
            }
            else reply+=" Можно ответить сейчас. Осталось предложений: "+(3-talk.Round)+".";
            talk.LastReply=reply; Receive("Переговоры · "+p.Name,"Ответ по предложению",reply,Day); return reply;
        }
    }

    public static class Saves
    {
        public static string FileFor(int club)
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"HockeyOfficePrototype","club-"+club+".xml");
        }
        public static void Write(Career c,string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            try {
                using(var f=File.Create(tmp)) new XmlSerializer(typeof(Career)).Serialize(f,c);
                if(File.Exists(path)) File.Replace(tmp,path,null); else File.Move(tmp,path);
            } finally { if(File.Exists(tmp)) File.Delete(tmp); }
        }
        public static Career Read(string path)
        {
            using(var f=File.OpenRead(path))
            {
                var career=(Career)new XmlSerializer(typeof(Career)).Deserialize(f);
                career.ImportLegacyJournal();
                return career;
            }
        }
    }
}
