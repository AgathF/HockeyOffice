using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // Optional on old saves. Day is the career day, not the day of the season.
    public sealed class Conversation42
    {
        [XmlAttribute] public int Club, Day, LastGame;
        [XmlAttribute] public string Topic;
    }

    public partial class Player
    {
        public Conversation42 Conversation;
        [XmlAttribute] public int ListedUntil42, ListedBy42;
        public bool ShouldSerializeListedUntil42() => ListedUntil42>0;
        public bool ShouldSerializeListedBy42() => ListedUntil42>0;
    }

    internal enum Feedback42 { Praise, Support, Review }

    internal sealed class FormReview42
    {
        internal string Summary, Block, Reason;
        internal int LastDay;
        internal bool Strong, Slump, Tough;
    }

    public partial class Career
    {
        internal bool Listed42(Player p) => p.Team==Club && p.ListedBy42==Club &&
            Advertised87(p) && Players.Contains(p);

        internal string ListForTrade42(Player p,bool list)
        {
            if (p.Team!=Club || !Players.Contains(p) ||
                (list && ListingIssue87(p,false)!=null))
                return "Игрок недоступен для обмена.";
            if(!list)Listings87.RemoveAll(a=>a.Player==p.Id && a.Owner==Club);
            p.ListedUntil42=list ? Day+28 : 0;
            p.ListedBy42=Club;
            return list ? "Клубы могут предложить обмен в течение 28 дней, пока открыто окно переходов."
                        : "Игрок снят с обмена. Поступившие предложения сохранены.";
        }

        // Personal comparisons use only fields retained in current-season compact box scores.
        // No replay or inferred skill is needed. A few shifts are not a full appearance.
        sealed class Stint42
        {
            internal int Day;
            internal MatchPlayer P;
            internal int Faced => P.Saves+P.Against;
            internal double Score(Player player,int expectedLevel)
            {
                var s=P;
                double minutes=s.IceSeconds/60.0;
                double level=Math.Max(-1,Math.Min(1,(expectedLevel-75)/12.0));
                if (s.Goalie)
                {
                    double expected=Faced*(.091-.012*level);
                    return (expected-s.Against)*Math.Min(1,Faced/18.0);
                }
                bool blueLine=player.Position=="Защитник";
                double pp=s.PowerSeconds/60.0,pk=s.KillSeconds/60.0;
                double standard=(blueLine ? .017 : .033)*(1+.30*level)*minutes+.070*pp;
                double production=s.Goals+.78*s.Assists+.065*s.Shots-standard;
                double defence=s.EvenSeconds>=240 ? s.EvenSeconds/1450.0-s.EvenGoalsAgainst : 0;
                double work=.10*s.Takeaways+.035*s.Recoveries+.025*s.BodyChecks;
                double context=Math.Min(.12,.04*pk)-.09*s.Minutes;
                return Math.Min(1,minutes/10)*((blueLine ? .52 : 1)*production+
                    (blueLine ? .90 : .34)*defence+Math.Min(.40,work)+context);
            }
        }

        internal FormReview42 ReviewForm42(Player p)
        {
            var report=new FormReview42();
            if (p==null || p.Team!=Club || !Players.Contains(p) || p.Retired || p.Relief)
            {
                report.Block="Разговор доступен игрокам основной команды своего клуба.";
                return report;
            }
            var entries=new List<Stint42>();
            int from=Math.Max(Math.Max(August(SeasonYear),p.ClubEntryDay),Day-70);
            for (int i=Games.Count-1;i>=0 && entries.Count<15;i--)
            {
                var m=Games[i];
                if (m.Day<from || m.Day>Day || m.Period!=3 || m.Forfeit ||
                    (m.Home!=Club && m.Visitors!=Club)) continue;
                bool parked=m.DetailsParkedG1;
                try
                {
                    var s=m.Squad.FirstOrDefault(x=>x.Id==p.Id && x.Played && x.IceSeconds>0 && m.TeamAt(x.Side)==Club);
                    if (s!=null) entries.Add(new Stint42{Day=m.Day,P=s});
                }
                finally { if (parked) m.ParkDetailsG1(); }
            }
            var recent=entries.Where(x=>Day-x.Day<=21).Take(5).ToArray();
            if (recent.Length<2)
            {
                report.Block="Нужны хотя бы два выхода за основной клуб за последние 21 день.";
                return report;
            }
            report.LastDay=recent[0].Day;
            int n=recent.Length,ice=recent.Sum(x=>x.P.IceSeconds),shots=recent.Sum(x=>x.Faced);
            bool goalie=Keeper42(p),def=p.Position=="Защитник";
            if (goalie ? shots<25 || ice<2400 : ice<900)
            {
                report.Block=goalie ? "Для оценки нужны 40 минут и минимум 25 бросков по воротам."
                                    : "Для оценки нужны хотя бы 15 минут на льду в сумме.";
                return report;
            }
            double pp=recent.Sum(x=>x.P.PowerSeconds)/(60.0*n),pk=recent.Sum(x=>x.P.KillSeconds)/(60.0*n);
            double minutes=ice/(60.0*n);
            bool top=minutes>=(def?19:16);
            report.Tough=goalie ? shots*3600.0/ice>=32 : top || pk>=1.5;
            string use=goalie ? (minutes>=40?"основной объём игры в воротах":"выходы на замену или неполные матчи")
                              : (top?"ведущая роль":minutes>=10?"основная ротация":"ограниченное время")+
                                " · ББ "+pp.ToString("0.0")+" / БМ "+pk.ToString("0.0")+" мин";
            var past=entries.Skip(n).ToArray();
            int expectedLevel=Estimate9(p.Team,p);
            double current=recent.Average(x=>x.Score(p,expectedLevel));
            // Shrink a short personal sample towards a comparable workload at this level.
            double normal=(past.Sum(x=>x.Score(p,expectedLevel))+4*(goalie?0:.14))/(past.Length+4);
            double delta=current-normal+1.6*(Development33.Form(p.Rhythm)-1);
            int against=recent.Sum(x=>x.P.EvenGoalsAgainst);
            bool solid=def && recent.Sum(x=>x.P.EvenSeconds)>=n*600 && against*4<=n &&
                       recent.Sum(x=>x.P.Minutes)<=n && delta>=-.06;
            report.Strong=solid || (delta>=.20 && current>=.20);
            report.Slump=!report.Strong && delta<=-.20 && current<.12;
            string detail;
            if (goalie)
            {
                int saves=recent.Sum(x=>x.P.Saves);
                detail="Отражено "+saves+" из "+shots+" ("+(100.0*saves/shots).ToString("F1")+
                    "%) · пропущено за 60 мин "+((shots-saves)*3600.0/ice).ToString("F2");
            }
            else detail="Голы "+recent.Sum(x=>x.P.Goals)+" · передачи "+recent.Sum(x=>x.P.Assists)+
                " · отборы "+recent.Sum(x=>x.P.Takeaways)+" · пропущено при равных составах на льду "+against;
            report.Reason=solid ? "Надёжная защита при равных составах, даже без очков." :
                report.Strong ? (goalie?"Сильная игра с учётом числа бросков.":"Результат выше ожиданий при такой нагрузке.") :
                report.Slump ? "Результат ниже ожидаемого для этой нагрузки." : "Игра близка к обычному уровню.";
            report.Summary="Последние матчи · "+n+"   |   В среднем "+MatchPlayer.Clock(ice/n)+
                "   |   Форма · "+FormNames[p.FormTier()]+"\r\n"+use+"\r\n"+detail+"\r\n"+
                (past.Length>0?"Сравнение с предыдущими выходами ("+past.Length+") и ориентиром по роли.":
                "Пока нет личной базы. Ориентир учитывает уровень, позицию и время на льду.")+"\r\n"+report.Reason;
            var last=p.Conversation;
            if (last!=null && last.Club==Club)
            {
                if (Day-last.Day<7) report.Block="Недавно уже говорили. Вернитесь с "+DateOf(last.Day+7)+".";
                else if (recent.Count(x=>x.Day>last.LastGame)<2) report.Block="После разговора нужны ещё два выхода на лёд.";
            }
            return report;
        }

        internal string DiscussForm42(Player p,Feedback42 topic)
        {
            var r=ReviewForm42(p);
            if (r.Block!=null) return r.Block;
            if (!Enum.IsDefined(typeof(Feedback42),topic)) return "Выберите тему разговора.";
            int age=p.AgeIn(SeasonYear);
            bool receptive=p.TrustOwner>=45 && (p.Discipline>=55 || p.Teamwork>=60);
            bool guarded=p.TrustOwner<35 || (p.Usage42?.Club==Club && p.Usage42.Misses>0);
            bool young=age>0 && age<=23;
            int morale=0,trust=0;
            string reaction;
            if (topic==Feedback42.Praise)
            {
                if (!r.Strong)
                {
                    reaction=r.Slump ? "«Мне сейчас нужна помощь, а не комплименты»." : "«Спасибо, но я могу лучше».";
                    trust=r.Slump ? -1 : 0;
                }
                else if (guarded)
                {
                    reaction="«Спасибо. Надеюсь, с ролью тоже всё наладится». Есть вопросы к договорённостям.";
                    morale=1;
                }
                else
                {
                    reaction="«Спасибо, приятно, что вы заметили мою работу».";
                    morale=young || r.Tough ? 3 : 2;
                    trust=receptive ? 2 : 1;
                }
            }
            else if (topic==Feedback42.Support)
            {
                if (r.Slump)
                {
                    reaction=guarded ? "«Дайте мне время. Постараюсь прибавить»." : "«Спасибо, сейчас мне важно это слышать».";
                    morale=guarded ? 1 : young || p.Morale<45 ? 3 : 2;
                    trust=guarded ? 0 : 1;
                }
                else reaction="«Всё в порядке. Я справляюсь». Повода для поддержки после спада пока нет.";
            }
            else
            {
                if (!r.Slump)
                {
                    reaction="«Не вижу спада. Давайте вернёмся к этому после следующих матчей».";
                    trust=r.Strong ? -1 : 0;
                }
                else if (guarded || (!receptive && p.Discipline<45))
                {
                    reaction="«Сначала давайте уточним, что от меня ждут». Игрок воспринял разбор настороженно.";
                    morale=-1;
                }
                else
                {
                    reaction="«Согласен. Разберём эпизоды с тренером и выберем, что исправить».";
                    trust=receptive ? 2 : 1;
                    morale=receptive ? 1 : 0;
                }
            }
            double old=p.Morale;
            int previous=p.TrustOwner;
            p.Morale=Math.Max(0,Math.Min(100,p.Morale+morale));
            p.TrustOwner=Math.Max(0,Math.Min(100,previous+trust));
            p.Conversation=new Conversation42 {Club=Club,Day=Day,LastGame=r.LastDay,Topic=topic.ToString()};
            return reaction+"\r\n"+r.Reason+"\r\nНастроение "+(p.Morale-old).ToString("+0.#;-0.#;0")+
                "   ·   Доверие "+(p.TrustOwner-previous).ToString("+0;-0;0");
        }
    }
}
