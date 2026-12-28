using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Script.Serialization;

namespace HockeyOffice
{
    // One immutable, culture-independent argument in the signed Order tuple.
    // Flags follow the eight rows of the editor. Pay is in tenths of a million.
    internal sealed class Criteria428
    {
        internal static readonly string[] Positions={"Любая","Нападающий","Защитник","Вратарь","Левый край","Центр","Правый край","Левый защитник","Правый защитник"};
        internal static readonly string[] Leagues={"Все лиги","КХЛ","ВХЛ","МХЛ","НХЛ"};
        internal static readonly string[] Access={"Любой статус","Можно начать сделку","Свободный агент","Выставлен клубом","Возможен обмен","Права и резерв"};
        internal static readonly string[] Fields={"Позиция","Роль","Первый навык","Второй навык","Возраст","Лига","Доступность","Зарплата"};
        internal static readonly Skill31[] Skills=Skills31.Skaters.Concat(Skills31.Goalies).ToArray();
        internal static readonly Role31[] Roles=Skills31.Roles.Skip(3).ToArray();
        internal int Pos,Role,One,MinOne=70,Two,MinTwo=70,From=14,To=55,League,Status,Pay,Must=1;
        internal string Code=>string.Join(".",Pos,Role,One,MinOne,Two,MinTwo,From,To,League,Status,Pay,Must);
        internal bool Required(int i)=>(Must&(1<<i))!=0;
        internal string Identity(int team)
        {
            var labels=Labels(team);
            var parts=labels.Select((v,i)=>v==null?"-":(Required(i)?"!":"?")+
                (i==1?Role.ToString():i==2?One+"."+MinOne:i==3?Two+"."+MinTwo:v)).ToArray();
            Array.Sort(parts,2,2,StringComparer.Ordinal);
            return string.Join("/",parts);
        }
        internal string Position=>Positions[Pos<4?Pos:Pos<=6?1:2];
        internal static Criteria428 Parse(string s)
        {
            if(string.IsNullOrEmpty(s) || s.Length>80)return null;
            var parts=s.Split('.');
            var max=new[]{Positions.Length-1,Roles.Length,Skills.Length,99,Skills.Length,99,55,55,4,5,100000,255};
            var n=new int[max.Length];
            if(parts.Length!=max.Length)return null;
            for(int i=0;i<n.Length;i++)
                if(!int.TryParse(parts[i],out n[i]) || n[i]<0 || n[i]>max[i])return null;
            if(n[6]<14 || n[6]>n[7] || n[3]==0 || n[5]==0 || n[2]>0 && n[2]==n[4])return null;
            var c=new Criteria428{Pos=n[0],Role=n[1],One=n[2],MinOne=n[3],Two=n[4],MinTwo=n[5],From=n[6],
                To=n[7],League=n[8],Status=n[9],Pay=n[10],Must=n[11]};
            return c.Code==s?c:null;
        }
        internal string[] Labels(int team)
        {
            string skill(int i,int min)=>i==0?null:Skills[i-1].Name+" ≥ "+min;
            return new[]{Pos==0?null:Positions[Pos],Role==0?null:Roles[Role-1].Name+" ≥ 70",skill(One,MinOne),skill(Two,MinTwo),
                From==14 && To==55?null:From+"–"+To+" лет",League==0?null:Leagues[League],Status==0?null:Access[Status],
                Pay==0?null:"до "+(Pay/10m).ToString("0.#")+" "+ClubMoney86.Million(team)+"/год"};
        }
        internal string Summary(int team)
        {
            var labels=Labels(team);
            string group(bool hard)=>string.Join(", ",labels.Where((x,i)=>x!=null && Required(i)==hard));
            var a=group(true);var b=group(false);
            return (a==""?"Без обязательных условий":"Обязательно · "+a)+(b==""?"":"\r\nЖелательно · "+b);
        }
        internal static Criteria428 Coach(string key)
        {
            int skill(string k)=>Array.FindIndex(Skills,x=>x.Key==k)+1;
            int role(string k)=>Array.FindIndex(Roles,x=>x.Key==k)+1;
            switch(key)
            {
                case "kill":return new Criteria428{Pos=5,Role=role("PK"),One=skill("faceoff"),MinOne=75,Two=skill("positioning")};
                case "большинство":
                case "power":return new Criteria428{Role=role("PP"),One=skill("passing"),Two=skill("finishing"),Must=2};
                case "rotation":return new Criteria428{Pos=3,One=skill("g_reaction"),Two=skill("g_positioning")};
                case "защита":return new Criteria428{Pos=2,One=skill("positioning")};
                case "молодёжь":return new Criteria428{To=23,Must=16};
                case "центр":return new Criteria428{Pos=5,One=skill("faceoff")};
            }
            if(key!=null && key.StartsWith("depth-") && int.TryParse(key.Substring(6),out int slot) && slot>=0 && slot<7)
            {
                if(slot>4)return Coach("rotation");
                if(slot==1)return Coach("центр");
                return new Criteria428{Pos=4+slot,One=skill(slot<3?"finishing":"positioning")};
            }
            return null;
        }
    }

    public sealed class SearchHit428
    {
        public string Id,Name,Club,Rating,Fit,Confidence,Details;
    }
    public sealed class SearchJob428
    {
        public int Team,Number,Created,Start,Due,Scout,Reach;
        public long Cost;
        public string Code,Source,Topic,Summary,Result;
        public List<SearchHit428> Hits=new List<SearchHit428>();
        public bool Done=>!string.IsNullOrEmpty(Result);
        internal string Title=>"Подбор игроков · № "+Number;
        internal static string ActionText(SearchJob428 job,int day)=>job==null?"Поручить поиск скаутам":
            job.Done?"Открыть отчёт скаутов":"Ход поиска · "+job.Progress(day);
        internal string Progress(int day)=>Done?"Готов":day<Start?"В очереди":"В работе · "+Math.Min(99,100*(day-Start)/(Due-Start))+"%";
    }
    internal sealed class Request428
    {
        public string Id,Title,Code;
        public override string ToString()=>Title;
    }
    internal sealed class Slot428
    {
        public int Scout,Free,End,Load;
    }
    internal sealed class Plan428
    {
        internal int Start,Due,Scout,Reach;
        internal long Cost;
        internal string Stamp=>string.Join(".",Scout,Start,Due,Cost,Reach);
    }
    internal sealed class SearchPage428
    {
        public int Team,Day,Level;
        public bool Lower;
        public Request428[] Requests;
        public SearchJob428[] Jobs;
        public Slot428[] Slots;
        internal SearchJob428 Linked(Letter m)=>m==null?null:Jobs.FirstOrDefault(x=>m.Search428!=null?
            m.Search428==x.Source:m.From=="Скаутский отдел" && m.Subject==x.Title);
        internal string ActionText(Letter m)
        {
            var j=Linked(m);
            return j!=null || m?.Search428!=null && Requests.Any(x=>x.Id==m.Search428)?SearchJob428.ActionText(j,Day):null;
        }
        internal bool Duplicate(Criteria428 q)=>Jobs.Any(j=>!j.Done && Criteria428.Parse(j.Code).Identity(Team)==q.Identity(Team));
        internal Plan428 Plan(Criteria428 q)
        {
            var plans=from slot in Slots
                let s=ScoutProfile.Market[slot.Scout]
                let youth=q.League==3 || q.To<=21
                let quality=(youth?s.Youth:s.Accuracy)+(s.Position==q.Position?9:0)+(s.League==Criteria428.Leagues[q.League]?14:0)
                let due=slot.Free+Math.Max(2,7+s.Days-Level-quality/24)
                where due<=slot.End && slot.Load<ScoutProfile.QueueLimit36
                orderby slot.Free>Day, due*6-quality, slot.Scout
                select new Plan428{Scout=slot.Scout,Start=slot.Free,Due=due,Reach=2+Level+quality/35,
                    Cost=(q.League==4 && !Nhl82.Is(Team)?450000L:300000L)*Math.Max(1,4-Level)/4*(Lower?1:4)};
            return plans.FirstOrDefault();
        }
    }

    internal sealed partial class Decision231
    {
        internal Answer Search428()
        {
            var answer=game.Assign428(Actor,o);
            return answer.Applied?Answer.Yes(answer.Text):Answer.No(answer.Text);
        }
    }

    public partial class Career
    {
        [ScriptIgnore] public List<SearchJob428> Searches428=new List<SearchJob428>();
        internal string Source428(ClubMessage m)
        {
            if(m==null || m.Staff64==null && !IsRequest62(m))return null;
            return Wire.Hash(Club+"/"+(m.Staff64?.LastSent??m.Day)+"/"+m.Sender+"/"+(m.Staff64?.Key??m.Subject));
        }
        internal SearchJob428 Linked428(ClubMessage m)
        {
            if(m==null)return null;
            var key=Source428(m);
            return Searches428.LastOrDefault(j=>j.Team==Club && (key!=null?j.Source==key:m.Subject==j.Title && m.Sender=="Скаутский отдел"));
        }
        internal Request428 Request428(ClubMessage m)
        {
            if(m==null || !string.IsNullOrEmpty(m.Resolution))return null;
            string key=null;
            if(m.Staff64!=null && m.Staff64.Author!="finance")
            {
                var h=m.Staff64;
                if(Day>h.Until || Day<h.WaitUntil || m.Sender!=Sender64(h.Author))return null;
                key=h.Key;
            }
            else if(IsRequest62(m) && m.CoachAtIssue==HeadName(Club) && Day-m.Day<28)
                key=Offices62.Find(x=>x.Team==Club)?.Topic;
            var q=Criteria428.Coach(key);
            if(q==null)return null;
            q.League=Nhl82.Is(Club)?4:Lower7(Club)?2:1;
            q.Status=1;
            return new Request428{Id=Source428(m),Code=q.Code,Title=m.Subject+" · "+m.Sender+" · "+DateOf(m.Day)};
        }
        internal SearchPage428 SearchesPage428()
        {
            var active=Searches428.Where(x=>x.Team==Club).OrderByDescending(x=>x.Number).ToArray();
            return new SearchPage428{Team=Club,Day=Day,Level=Department9(Club),Lower=Lower7(Club),Jobs=active,
                Requests=Inbox.Select(Request428).Where(q=>q!=null && !active.Any(a=>a.Source==q.Id && !a.Done)).ToArray(),
                Slots=ScoutProfile.Market.Select((s,i)=>new Slot428{Scout=i,End=EmployedThrough(s),
                    Load=Queued36(s),Free=Math.Max(AwayUntil9(Club,s.Name),Reports.Where(x=>x.Author==s.Name)
                        .Select(x=>x.ReadyDay).DefaultIfEmpty(Day).Max())}).Where(x=>x.End>Day).ToArray()};
        }
        internal ClubResult232 Assign428(ClubActor232 actor,Order order)
        {
            return Decide232(actor,true,t=>{
                var q=Criteria428.Parse(order.Arg);
                if(q==null || order.Day!=Day || order.Club!=t || Suspended16(t))return Denied232("Проверьте условия и дату задания.");
                var page=SearchesPage428();
                var request=page.Requests.FirstOrDefault(x=>x.Id==order.Target);
                if(order.Target!="manual" && request==null)return Denied232("Обращение уже обрабатывается или закрыто.");
                if(request!=null)
                {
                    var letter=Inbox.First(x=>Source428(x)==request.Id);
                    if(letter.Staff64!=null && CurrentPitch64(letter)==null)return Denied232("Тренер пересмотрел рекомендацию. Обновите входящие.");
                }
                if(page.Duplicate(q))return Denied232("Такое задание уже в работе.");
                var plan=page.Plan(q);
                if(plan==null || plan.Stamp!=order.Ref23)return Denied232("Изменилась доступность скаутов. Проверьте стоимость и сроки.");
                if(Accounts[t].Unpaid73>0 || Available14(t)<plan.Cost)return Denied232("Недостаточно свободных средств или есть задолженность.");
                var job=new SearchJob428{Team=t,Number=(page.Jobs.FirstOrDefault()?.Number??0)+1,Created=Day,Start=plan.Start,
                    Due=plan.Due,Cost=plan.Cost,Scout=plan.Scout,Reach=plan.Reach,Code=q.Code,Source=request?.Id,
                    Topic=request?.Title??"Задание менеджера",Summary=q.Summary(t)};
                return Plan232(job.Title+" · "+job.Progress(Day)+" · до "+DateOf(job.Due),()=>{
                    Post(t,new ClubEntry{Day=Day,StaffCost=job.Cost,Description=job.Title});
                    Searches428.Add(job);
                },-plan.Cost,plan.Due);
            });
        }
    }
}
