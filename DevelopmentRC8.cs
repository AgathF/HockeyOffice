using System;
using System.Linq;

namespace HockeyOffice
{
    internal static class Outlook8
    {
        // Only the owning staff can ask for this qualitative signal. Never return
        // a price, potential, unused credit or a projected maximum to an observer.
        internal static bool Possible(Player p,int year)
        {
            return !p.Retired && (p.Uses343 ? p.CanPay343(year) : p.GrowthRoom341>0);
        }

        // A scout's prior remains an estimate for a buyer. The owner sees the
        // same coarse evidence as the training page, without pricing a fraction
        // that cannot even change the displayed overall.
        internal static double Estimate(Player p,int observer,int year,double prior)
        {
            if(observer<0 || p.Team!=observer || prior<=0)return prior;
            if(!p.Uses343)return Math.Min(prior,Math.Max(0,p.GrowthRoom341));
            if(!Possible(p,year))return 0;
            int current=Skills341.Role(p.Profile31.Origin341.Role).Score(p.Profile31.Points);
            int steps=((current+p.Room343/10+50)/100)-p.Overall;
            return Math.Min(prior,Math.Max(0,steps));
        }

        internal static string Summary(Player p,int year)
        {
            var log=p.Progress33;
            bool season=log!=null && log.Year==year && (log.Appearances+log.Practices+log.Misses+
                log.IceGains+log.PracticeGains+log.RustLosses>0);
            string now=season?"Матчи +"+log.IceGains+" · занятия +"+log.PracticeGains+" · простой −"+log.RustLosses:
                "За сезон нет наблюдений";
            return now+"   /   "+(Possible(p,year)?"Возможен прогресс":"Цель · поддержание");
        }

        // These are independent training opportunities, not additive promises.
        // A zero-weight specialty needs a paid teammate in the same channel.
        internal static bool Available(Player p,Skill31 d,int year)
        {
            var v=p.Profile31;
            bool Ready(Skill31 skill) => v.Points[skill.Index]<99 && Development33.Rate(p,year,skill.Key)>-.8 &&
                (skill.Key==v.Focus || Development33.Curve(skill.Key)!=Curve33.Trait);
            bool Paid(Skill31 skill)
            {
                int price=p.Debit344(skill.Index);
                return price>0 && price*10<=p.Room343;
            }
            if(!Ready(d))return false;
            if(Paid(d))return true;
            return d.Key==v.Focus && Skills341.Role(v.Origin341.Role).Cost343(d.Index)==0 &&
                v.Keys.Any(x=>x.Channel==d.Channel && Ready(x) && Paid(x));
        }

        internal static string Basis(Career c,Player p)
        {
            if(c.Club<0 || c.Club!=p.Team)return "Оценка соперника доступна по отчёту скаута.";
            string start=p.Uses343 ? "Рейтинг с начала карьеры · "+
                Skills341.Round(p.Profile31.Origin341.Opening100/100.0)+" → "+p.Overall+". " : "";
            string focus=p.Profile31?.Keys.FirstOrDefault(x=>x.Key==p.Profile31.Focus)?.Name??"выбор штаба";
            return start+"Возраст для развития · "+p.DevelopmentAge343(c.SeasonYear)+". Акцент · "+focus+".\r\n"+
                (Possible(p,c.SeasonYear) ?
                 "Прогноз по навыкам показывает отдельные возможности. Несколько улучшений могут делить один запас. Целый рейтинг может остаться прежним." :
                 "Сейчас штаб не ожидает прибавки. Поддерживайте форму и контролируйте усталость.")+
                "\r\nНа темп влияют возрастная кривая, игровое время, нагрузка и восстановление. Без практики оценка предварительная.";
        }
    }

    public partial class Career
    {
        internal string Scenario8(Player p,string key,string visible,bool peak)
        {
            if(Club<0 || p.Team!=Club)
                return ForecastReport36(p)==null ? "Нет оценки" : "См. отчёт";
            if(p.Retired || visible=="?" || string.IsNullOrEmpty(visible))return "Нет оценки";
            var skill=p.Profile31.Find(key);
            if(skill==null)return "Нет оценки";
            bool can=p.Uses343?Outlook8.Available(p,skill,SeasonYear):
                Outlook8.Possible(p,SeasonYear) && p.Profile31.Points[skill.Index]<99 &&
                (skill.Key==p.Profile31.Focus || Development33.Curve(key)!=Curve33.Trait);
            double rate=Development33.Rate(p,SeasonYear+2,key);
            if(peak) return can ? "Возможен рост" : "Текущий уровень";
            if(p.ReturnDay>Day)return "После допуска";
            if(rate<=-.8)return "Риск снижения";
            if(!can)return "Поддержание";
            if(rate<0 || p.RehabDays>0 || p.Fatigue>52 || Outlook33.Opportunity(p)<.7)
                return "Зависит от формы";
            return "Возможен рост";
        }
    }
}
