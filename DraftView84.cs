using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    internal sealed class DraftView84
    {
        public int Year,Number,Owner;
        public bool CanPick,Auto;
        public string Summary;
        public DraftRow84[] Pool,Rights,Picks,History;
    }
    internal sealed class DraftRow84
    {
        public string Id,Name,Country,Position,Club,Scout,Style,Risk,Ready,Status,Until,Origin,Owner,Detail;
        public int Year,Round,Number,Age;
        public bool CanSign,CanPass;
    }

    internal static partial class Projection
    {
        internal static DraftView84 Draft84(Career c,int team)
        {
            if(c.Draft84==null || !Nhl82.Is(team) || c.Club!=team || !c.Managed(team))return null;
            return c.DraftDesk84();
        }
    }

    public partial class Career
    {
        internal DraftView84 DraftDesk84()
        {
            var b=Draft84;var turn=b.Turn;
            int span=ScoutSpan84(Club);
            var people=People84().ToDictionary(x=>x.Id);
            var plan=DraftPlanFor86(Club,people);
            var juniors=new HashSet<string>(Youth41.Select(x=>x.Id));
            var unsigned=new HashSet<string>(b.Unsigned.Select(x=>x.Id));
            string TeamName(int t)=>Nhl82.Is(t)?Hockey.Clubs[t]:"—";
            string Where(Player p)
            {
                if(p==null)return "Вне игрового состава";
                if(p.Team<0)return unsigned.Contains(p.Id)?"Без контракта":"Вне клуба";
                if(juniors.Contains(p.Id))return "МХЛ · "+Hockey.Clubs[p.Team];
                return (p.InSystem || Lower7(p.Team)?"ВХЛ · ":Nhl82.Is(p.Team)?"НХЛ · ":"КХЛ · ")+Hockey.Clubs[p.Team];
            }
            DraftRow84 Candidate(Claim84 r,Player p)
            {
                int age=r.Age(b.Year),value=Estimate84(p,Club,span),risk=Risk84(p,age,span),wait=Wait84(p,age,value);
                string style=string.IsNullOrEmpty(r.Style)?null:Rookies84.StyleLabel(r.Style);
                if(style==null && p.Profile31!=null && p.Team==Club)
                {
                    var vector=p.Profile31.Points;
                    style=Tactic42.For(p.Position).OrderByDescending(t=>t.Grade.Score(vector)).First().Title;
                }
                string access=p.Team>=0?"Действующий клуб сохраняется":"С 1 июля можно обсудить первый договор";
                return new DraftRow84{Id=p.Id,Name=p.Name,Country=r.Country??ForeignQuota.Country(p),Age=age,Club=Where(p),
                    Position=p.Position,Style=style??"—",Origin=r.Source,Status=r.Attempts==1?"Повторный выбор":"Первый выбор",
                    Risk=risk==2?"Высокий":risk==1?"Средний":"Низкий",
                    Ready=wait==0?"Сейчас":wait>=5?"5+ лет":"~"+wait+" г.",
                    Scout=Math.Max(1,value-span)+"–"+Math.Min(99,value+span),
                    Detail=access+". Возраст на 15 сентября. Право переговоров до 01.06."+(b.Year+(age==18?4:3))+
                        ". "+plan.Text(p.Position)};
            }
            DraftRow84 Right(Claim84 r)
            {
                people.TryGetValue(r.Id,out var p);
                bool own=r.Owner==Club;
                string issue=EntryIssue84(r,p,Club);
                bool can=own && issue==null;
                string status=can?(r.Passed>0?"Отложено":"Можно подписать"):
                    r.Basis=="qualifying_offer"?"RFA":p?.Team>=0?"Другой клуб":r.Year>CapYear82?"С 1 июля":"Права";
                string details=own?(issue??EntryTerms84(r)):"Эксклюзивное право переговоров принадлежит другому клубу.";
                if(own && p!=null && unsigned.Contains(p.Id))
                {
                    int mid=Estimate84(p,Club,span);
                    details="Оценка "+Math.Max(1,mid-span)+"–"+Math.Min(99,mid+span)+". "+details;
                }
                if(r.Basis=="qualifying_offer")details+=" Срок оценочный.";
                if(r.Review)details+=" Клуб и срок расчётные.";
                if(own && p!=null)details+=" "+plan.Text(p.Position);
                return new DraftRow84{Id=r.Id,Name=p?.Name??r.Name,Year=r.Year,Position=p?.Position??"—",
                    Club=Where(p),Age=Date.Year-r.Born/10000-(Date.Month*100+Date.Day<r.Born%10000?1:0),Owner=TeamName(r.Owner),Until="01.06."+r.End,
                    Status=(r.Review?"≈ ":"")+status,Detail=details,CanSign=can,
                    CanPass=own && r.Passed==0 && r.Basis!="qualifying_offer" && unsigned.Contains(r.Id)};
            }
            DraftRow84 Selection(Pick84 x)=>new DraftRow84{
                Name=x.Name??"—",Year=x.Year,Number=x.Number,Round=x.Round,Owner=TeamName(x.Owner),
                Origin=TeamName(x.Original),Status=x.Method??(turn==x?"Сейчас выбирает":"Ожидание"),
                Detail=x.Original<0?"Выбор до старта карьеры. Текущие права смотрите на вкладке «Права».":
                    (x.Original==x.Owner?"Собственный выбор.":"Первоначальный клуб · "+TeamName(x.Original)+".")+
                    " Индекс ценности пика "+DraftPlan86.Value(x.Round,x.Number)+". Средний выбор первого раунда — 100."};
            var result=new DraftView84{Year=b.Year,Number=turn?.Number??0,Owner=turn?.Owner??-1,Auto=AutoDraft84,
                CanPick=turn?.Owner==Club && !AutoDraft84};
            result.Picks=b.Picks.Where(x=>x.Year==b.Year).Select(Selection).ToArray();
            bool ordered=result.Picks.Length>0;
            if(!ordered)
            {
                // Show the holdings without guessing lottery positions or resolving
                // conditional picks ahead of the actual order.
                result.Picks=Enumerable.Range(1,7).SelectMany(round=>Nhl82.Teams.Select(t=>new DraftRow84{
                    Year=b.Year,Round=round,Owner=TeamName(PickOwners84.Owner(b.Year,round,t)),Origin=TeamName(t),
                    Name="—",Status="До лотереи",Detail="Индекс ценности пика ≈ "+DraftPlan86.Value(round)+
                        ". Средний выбор первого раунда — 100. Условные передачи будут учтены после определения порядка."
                })).OrderBy(x=>x.Round).ThenByDescending(x=>x.Owner==TeamName(Club)).ThenBy(x=>x.Origin).ToArray();
            }
            result.Pool=b.Pool.Where(people.ContainsKey).Select(id=>people[id]).Where(p=>CanDraft84(p,b.Find(p.Id),b.Year))
                .OrderByDescending(p=>Estimate84(p,Club,span)).ThenBy(p=>p.Name)
                .Select(p=>Candidate(b.Find(p.Id),p)).ToArray();
            result.Rights=b.Register.Where(r=>r.Held).OrderByDescending(r=>r.Owner==Club).ThenBy(r=>r.End)
                .ThenBy(r=>r.Name).Select(Right).ToArray();
            // The archive is public. Omit internal identity/provenance and never
            // project another club's planned signings, ratings or delegation.
            result.History=b.Picks.Where(x=>x.PlayerId!=null).Concat(b.Archive)
                .OrderByDescending(x=>x.Year).ThenBy(x=>x.Number).Select(Selection).ToArray();
            result.Summary=LotterySummary84(b.Year)+"   ·   "+(!ordered?
                "Номера выборов определятся 27 июня. Пока показаны владельцы без условных передач.":
                turn==null?"Драфт завершён. Откройте «Права».":"После выбора договор и клуб хоккеиста сохраняются.")+
                "\r\nОсталось выборов · "+plan.Picks+"  /  ценность ≈ "+plan.Capital+
                "  /  прав · "+b.Register.Count(r=>r.Owner==Club)+"  /  ≈ оценка  /  скаут ±"+span;
            return result;
        }
    }
}
