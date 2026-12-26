using System;
using System.Linq;

namespace HockeyOffice
{
    internal static class Outlook8
    {
        // A broad age heuristic for training priorities. The simulation's
        // actual ability budget, future peak and learning rate stay private.
        internal static bool Possible(Player p,int year)=>
            !p.Retired && p.AgeIn(year)<=Player.ReferencePeak344(p.Position)+2;

        // An existing forecast is already based on this observer's evidence.
        // Do not cap the prediction by the player's hidden remaining growth.
        internal static double Estimate(Player p,int observer,int year,double prior)=>prior;

        internal static string Summary(Player p,int year)
        {
            var log=p.Progress33;
            return log==null || log.Year!=year?"За сезон нет наблюдений":
                "Выходов на лёд "+log.Appearances+" · занятий "+log.Practices+" · пропусков "+log.Misses;
        }

        internal static string Basis(Career c,Player p)
        {
            if(c.Club<0 || c.Club!=p.Team)return "Оценка соперника доступна по отчёту скаута.";
            string focus=p.Profile31?.Keys.FirstOrDefault(x=>x.Key==p.Profile31.Focus)?.Name??"выбор штаба";
            return "Оценка штаба "+c.Rating36(p)+" · "+p.AgeText344(c.Date)+" · акцент "+focus+".\r\n"+
                c.Potential(p)+" · Чем больше игр, тем точнее прогноз. Помогают отдел скаутинга и отчёты скаутов.\r\nСценарии зависят от практики, возраста и амплуа. "+
                "Новые сведения могут изменить прогноз даже без изменения навыков.";
        }
    }

    public partial class Career
    {
        internal string Scenario8(Player p,string key,string visible,bool peak)
        {
            if(Club<0 || p.Team!=Club)
                return ForecastReport36(p)==null ? "Нет оценки" : "См. отчёт";
            if(p.Retired || visible=="?" || string.IsNullOrEmpty(visible) || p.Profile31?.Find(key)==null)
                return "Нет оценки";
            if(p.ReturnDay>Day)return "После допуска";
            double usage=Outlook33.Opportunity(p);
            if(p.RehabDays>0 || p.Fatigue>52)usage*=.8;
            return Outlook33.Band(visible,key,p.Position,p.DisplayAge344(Date),Mid36(p),usage,peak,Radius27(p));
        }
    }
}
