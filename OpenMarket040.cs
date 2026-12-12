using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    internal static class AgentData
    {
        internal static readonly Dictionary<string,string[]> Rows=LeagueData.ReadRows("AgentPool.csv").ToDictionary(r=>r[0]);
        internal static Player Create(string[] r){
            string pos=r[6]=="G"?"Вратарь":r[6]=="D"?"Защитник":"Нападающий";
            int[] skills=r[8].Split(' ').Select(int.Parse).ToArray();
            int level=People.Rating(pos,skills),year=int.Parse(r[2]);
            int day=int.Parse(r[13]);
            var p=new Player{Id=r[0],Name=r[1],Team=-1,Position=pos,BirthYear=year,HeightCm=int.Parse(r[4]),BaseWeightKg=int.Parse(r[5]),
                Wage=int.Parse(r[7]),Overall=level,Attributes=skills,Ceiling=level+Math.Max(1,year-1996),
                Source=day<0?"Игровой сценарий возвращения после ВХЛ. Статус НСА не подтверждён.":
                    (day==32?"Рынок НХЛ, 02.09.2026":day==68?"Международный рынок, 08.10.2026":"Рынок КХЛ, начало августа 2026")+". Оклад и интерес к КХЛ смоделированы.",
                InjuryRisk=Health.Risk(r[0]),ClubEntryDay=-1,FaceoffRating=skills[3]};
            PlayerModel.Prospect(p);
            p.Contact=int.Parse(r[9]);p.Roughness=int.Parse(r[10]);p.FightTendency=int.Parse(r[11]);
            p.Discipline=Math.Max(38,88-p.Roughness/2);
            p.PrepareDevelopment();p.StartingMarketRating=level;p.StartingMarketWage=p.Wage;
            return p;
        }
    }

    public partial class Career
    {
        public bool NewMarket,ReturnRequested;
        internal void ReleaseAgents040(bool migrate=false){
            if(migrate&&!NewMarket){
                foreach(var p in Players.Where(x=>x.Id=="free1"||x.Id=="free2"||x.Id=="free3").ToArray()){
                    if(p.Team>=0)continue; // Retain already signed contracts in legacy careers.
                    Players.Remove(p);Watchlist.Remove(p.Id);Reports.RemoveAll(r=>r.PlayerId==p.Id);
                    AgentOffers.RemoveAll(o=>o.PlayerId==p.Id);Talks.RemoveAll(o=>o.PlayerId==p.Id);
                }
            }
            if(SeasonYear!=2026){NewMarket=true;return;}
            if(NewMarket&&Day!=32&&Day!=68)return;
            int n=0;
            foreach(var r in AgentData.Rows.Values){
                int date=int.Parse(r[13]);
                if(date<0||date>Day||FindPro(r[0])!=null)continue;
                var p=AgentData.Create(r);Players.Add(p);n++;
            }
            if(n>0){
                PrepareStyles();
                foreach(var p in Players.Where(p=>p.Opening==null&&AgentData.Rows.ContainsKey(p.Id)))CaptureOpening(p,"Выход на рынок");
                if(NewMarket)Receive("Службы клуба","Новые свободные агенты","Доступны "+n+" игроков. Условия перехода можно уточнить на рынке.",Day);
            }
            NewMarket=true;
        }
        internal string InviteVerba(){
            if(ReturnRequested||FindPro("free-verba")!=null||SeasonYear!=2026)return "Окно приглашения закрыто.";
            ReturnRequested=true;
            var p=AgentData.Create(AgentData.Rows["free-verba"]);
            Players.Add(p);PrepareStyles();CaptureOpening(p,"Просмотр");
            string msg=p.Name+" согласился на просмотр. Игровой сценарий возвращения. Переговоры и конкуренция за контракт открыты на рынке.";
            Receive("Службы клуба","Приглашение на просмотр",msg,Day);return msg;
        }
    }
}
