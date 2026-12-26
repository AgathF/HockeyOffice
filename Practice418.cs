using System;
using System.Linq;
using System.Collections.Generic;
using System.Xml.Serialization;
using System.ComponentModel;

namespace HockeyOffice
{
    public partial class Player
    {
        [XmlAttribute,DefaultValue(-1)] public int Intensity418=-1;
    }

    // Read-only by convention, detached from player state. Simulation only, never send to clients.
    internal sealed class SportingSnapshot418
    {
        internal int Overall, Age, SecondsK, SecondsV, SecondsM, Power, Kill, Games;
        internal double Rhythm, Fatigue, Acute;
        internal string Positions;
        internal string VisiblePotential;
        internal int[] Cups, Base;
        internal Dictionary<string,int> Permanent;
        internal Dictionary<string,string> Observed;
        internal ScoutSlice31 Intervals9;
    }

    public partial class Career
    {
        internal SportingSnapshot418 Sporting418(Player p) { return Sporting418(p,null); }

        // The economic projection drops the simulation-only arrays at the source.
        internal SportingSnapshot418 Sporting418(Player p,int? observer,bool forPricing=false)
        {
            var log=p.Progress33?.Year==SeasonYear?p.Progress33:null;
            var v=p.Profile31;
            var result=new SportingSnapshot418 {
                Overall=observer.HasValue?Estimate9(observer.Value,p):p.Overall, Age=p.AgeIn(SeasonYear), Rhythm=p.Rhythm, Fatigue=p.Fatigue,
                SecondsK=log?.SecondsK??0, SecondsV=log?.SecondsV??0, SecondsM=log?.SecondsM??0,
                Power=log?.Power418??0, Kill=log?.Kill418??0, Games=log?.Appearances??0,
                Acute=log?.Acute??0, Cups=CupYears(p)
            };
            if(observer.HasValue) Project419(result,p,observer.Value,forPricing);
            else {
                result.VisiblePotential=Potential(p);
                result.Base=(int[])p.Attributes.Clone();
                result.Permanent=v?.Keys.ToDictionary(d=>d.Key,d=>(int)v.Points[d.Index])??new Dictionary<string,int>();
                result.Observed=View31(p).Skills.ToDictionary(x=>x.Key,x=>x.Value);
            }
            return result;
        }

        internal static readonly string[] Loads418={"По плану команды","Восстановление","Лёгкая","Обычная","Интенсивная"};
        internal int Advice418(Player p)
        {
            double acute=p.Progress33?.Acute??0;
            if(p.ReturnDay>Day || p.Fatigue>=58 || acute>=3.2) return 0;
            if(p.RehabDays>0 || p.Fatigue>=35 || acute>=2 || p.Progress33?.LastGame==Day-1 && Day>0) return 1;
            return p.Rhythm<43 && p.Fatigue<15 && acute<.8 ? 3 : 2;
        }
        internal int Work418(Player p,int teamLoad)
        {
            if(p.ReturnDay>Day || p.Progress33?.LastGame==Day) return 0;
            int load=p.Intensity418>=0 && Managed(p.Team) ? p.Intensity418 :
                (Managed(p.Team)?teamLoad:Math.Min(teamLoad,Advice418(p)));
            return p.RehabDays>0?Math.Min(1,load):load;
        }
        internal string Prescribe418(Player p,int level)
        {
            if(p.Team!=Club || p.Retired || level< -1 || level>3) return "Назначение недоступно.";
            p.Intensity418=level;
            return "Нагрузка · "+Loads418[level+1]+". В день игры и на лечении занятия пропускаются.";
        }
        internal string AdviceText418(Player p)
        {
            var log=p.Progress33;
            string detail="Форма "+p.Rhythm.ToString("F0")+" · усталость "+p.Fatigue.ToString("F0")+
                " из 100 · нагрузка последних дней "+((log?.Acute??0)>=2?"высокая":(log?.Acute??0)>=1?"средняя":"низкая")+
                ". Штаб рекомендует · "+Loads418[Advice418(p)+1]+".";
            if(log!=null && log.Year==SeasonYear && (log.SecondsN84>0 || Nhl82.Is(p.Team)))
                detail+="\r\nВ составе НХЛ · большинство "+MatchPlayer.Clock(log.PowerN84)+
                    " · меньшинство "+MatchPlayer.Clock(log.KillN84)+". Эти минуты уже входят в общее время.";
            if(log!=null && log.Year==SeasonYear && (log.SecondsK>0 || !Nhl82.Is(p.Team)))
                detail+="\r\nВ составе КХЛ · большинство "+MatchPlayer.Clock(log.Power418)+
                    " · меньшинство "+MatchPlayer.Clock(log.Kill418)+". Эти минуты уже входят в общее время.";
            if(log!=null && log.PowerV24+log.KillV24>0)detail+="\r\nВХЛ · большинство "+MatchPlayer.Clock(log.PowerV24)+" · меньшинство "+MatchPlayer.Clock(log.KillV24);
            if(p.Position=="Вратарь") return detail+"\r\nБоковое перемещение помогает после перевода, баланс важен на добивании. Фиксация останавливает игру, контроль отскоков влияет на направление шайбы. За воротами важны выбор момента выхода и точность паса клюшкой.";
            var card=View31(p);
            string Band(string key)=>Visible31.Display(Visible31.RoleBand(card,Skills31.Roles.Single(r=>r.Key==key)));
            return detail+"\r\nБольшинство "+Band("PP")+" · пас и обработка помогают разыгрывать шайбу. Меньшинство "+
                Band("PK")+" · выбор позиции и отбор помогают прервать розыгрыш.";
        }

        private double Rotation418(Player p)
        {
            var log=p.Progress33;
            if(log==null || log.Year!=SeasonYear || p.RehabDays>0) return 0;
            double rest=Math.Min(4,Math.Max(0,log.Acute-1.6)*1.6);
            double opportunity=p.AgeIn(SeasonYear)<=23?Math.Min(2.5,log.Rust*.35):0;
            return opportunity-rest;
        }

        // Direct transfers only. Keep the existing rules for registration, salary and waivers.
        internal Player DevelopmentLoan418(Player[] main,int places,int affiliate)
        {
            if(main.Length<=places || affiliate<=0) return null;
            return main.Skip(places).Where(p=>p.CanGoDirect && !p.Relief && p.RehabDays==0 && p.ReturnDay<=Day &&
                p.AgeIn(SeasonYear)<=(p.Position=="Вратарь"?25:23) && p.Progress33?.Year==SeasonYear &&
                p.Progress33.Rust>=(p.Position=="Вратарь"?9:5) && Day-p.ClubEntryDay>=14 && Day-p.AssignedDay>=14 &&
                Farm.Count(q=>q.AffiliateId==affiliate && q.Position==p.Position && q.ReturnDay<=Day &&
                    Estimate9(p.Team,q)>Estimate9(p.Team,p))<(p.Position=="Вратарь"?2:places))
                .OrderByDescending(p=>p.Progress33.Rust).ThenBy(p=>p.Id,StringComparer.Ordinal).FirstOrDefault();
        }
    }
}