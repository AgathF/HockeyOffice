using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        // A report freezes what was shown that morning. Only the ID is resolved
        // again when opening today's card or ordering a follow-up.
        sealed class Match428
        {
            internal Player Player;
            internal string League,Club,Pay,Access;
            internal ScoutSlice31 View;
            internal int Score,Age;
            internal List<string> Good=new List<string>(),Miss=new List<string>();
        }

        internal void FinishSearches428()
        {
            foreach(var job in Searches428.Where(j=>j.Team==Club && !j.Done && j.Due<=Day))
            {
                var q=Criteria428.Parse(job.Code);
                var labels=q.Labels(Club);
                var misses=new int[labels.Length];
                var pool=new List<Match428>();
                var seen=new HashSet<string>();
                var youth=new HashSet<Player>(Youth41);
                var lower=new HashSet<Player>(Farm.Concat(Independent41));
                var schools=JuniorClubs41().ToDictionary(x=>int.Parse(x[0]),x=>x[1]);
                foreach(var p in Players.Concat(Farm).Concat(Independent41).Concat(Youth41).Concat(Reserve82))
                {
                    if(p.Team==Club || p.Retired || p.Relief || p.Profile31==null || !seen.Add(p.Id))continue;
                    bool junior=youth.Contains(p),farm=lower.Contains(p);
                    int league=junior?3:farm || Lower7(p.Team)?2:Nhl82.Is(p.Team)?4:p.Team<0?0:1;
                    var m=new Match428{Player=p,Age=p.DisplayAge344(Date),League=league==0?"Свободный агент":Criteria428.Leagues[league],
                        Club=junior && schools.TryGetValue(p.JuniorClub41,out var school)?school:
                            farm && p.AffiliateId>0?Affiliate.NameOf(p.AffiliateId):p.Team<0?"Без клуба":Hockey.Clubs[p.Team]};
                    bool Test(int i,bool ok,string evidence=null)
                    {
                        if(labels[i]==null)return true;
                        if(ok){m.Good.Add(evidence??labels[i]);m.Score+=q.Required(i)?0:20;return true;}
                        if(q.Required(i)){misses[i]++;return false;}
                        m.Miss.Add(labels[i]);return true;
                    }
                    if(!Test(4,m.Age>=q.From && m.Age<=q.To) || !Test(5,q.League==league))continue;
                    var v=m.View=IntelSlice9(Club,p);
                    int mid(int i)=>(v.Min[i]+v.Max[i])/2;
                    bool fits=q.Position==p.Position;
                    bool projected=false;
                    var marks=Enumerable.Range(0,v.Min.Length).Select(i=>(byte)mid(i)).ToArray();
                    int strength(Role31 role)=>(role.Score(marks)+50)/100;
                    if(fits && q.Pos>=4)
                    {
                        char mark=v.Map[q.Pos-4];
                        fits=mark>='1' && mark<='3';
                        if(mark=='?' && q.Pos==5)
                        {
                            projected=true;
                            fits=strength(Skills31.Roles.Single(r=>r.Key=="C"))>=70 && mid(6)>=70;
                        }
                    }
                    if(!Test(0,fits,labels[0]+(projected?" по оценке навыков":"")))continue;
                    if(q.Role>0)
                    {
                        var role=Criteria428.Roles[q.Role-1];
                        int rank=role.Applies344(p.Position)?strength(role):0;
                        if(!Test(1,rank>=70,role.Name+" ≈ "+rank))continue;
                        m.Score+=rank/4;
                    }
                    bool skill(int field,int index,int min)
                    {
                        if(index==0)return true;
                        var d=Criteria428.Skills[index-1];
                        if(d.Key.StartsWith("g_")!=Keeper42(p))return Test(field,false);
                        int i=d.Index;
                        m.Score+=mid(i)/5;
                        return Test(field,mid(i)>=min,d.Name+" "+Range(v.Min[i],v.Max[i]));
                    }
                    if(!skill(2,q.One,q.MinOne) || !skill(3,q.Two,q.MinTwo))continue;
                    bool rights=junior || p.JuniorRights || p.InSystem || farm || Reserve82.Contains(p);
                    bool free=!rights && p.Team<0;
                    bool deal=!rights && DirectIssue87(p,Club)==null;
                    bool swap=!rights && p.Team>=0 && ExchangeIssue87(p,Club)==null;
                    bool ad=!rights && p.Team>=0 && Advertised87(p);
                    m.Access=rights?"Права и резерв":free?"Свободный агент":deal?"Возможен переход":swap?"Возможен обмен":"Нужно уточнить доступ";
                    if(!Test(6,q.Status==1?deal||swap:q.Status==2?free:q.Status==3?ad:q.Status==4?swap:rights))continue;
                    m.Pay=junior || p.JuniorRights || p.Team<0 && !free?"—":MarketPay14(p);
                    decimal cap=q.Pay/10m*(Nhl82.Is(Club)?MarketBand422.RubPerUsd:1);
                    if(!Test(7,MarketBand422.Read(m.Pay,out var low,out var high) && high<=cap))continue;
                    m.Score+=(v.RatingLow36+v.RatingHigh36)/2;
                    pool.Add(m);
                }
                var hits=pool.OrderByDescending(x=>x.Score).ThenBy(x=>x.Player.Id,StringComparer.Ordinal)
                    .Take(job.Reach).Select(Describe428).ToList();
                string result;
                if(hits.Count==0)
                {
                    var causes=Enumerable.Range(0,misses.Length).Where(i=>misses[i]>0).OrderByDescending(i=>misses[i])
                        .Select(i=>labels[i]+" ("+misses[i]+")");
                    result="Совпадений нет. На последовательных этапах отсева · "+string.Join(", ",causes)+
                        ". Переведите одно из условий в пожелания или расширьте диапазон."+
                        (misses[7]>0?" По зарплате нужен известный верхний предел. Увеличьте лимит или снимите его.":"");
                }
                else result=string.Join("\r\n",hits.Select((x,i)=>(i+1)+". "+x.Name+" · "+x.Club+" · "+x.Rating+"\r\n"+x.Fit));
                job.Hits=hits;
                job.Result=result;
                Receive("Скаутский отдел",job.Title,job.Topic+"\r\n"+job.Summary+"\r\n"+ScoutProfile.Market[job.Scout].Name+
                    " · "+DateOf(Day)+"\r\n\r\n"+result+"\r\n\r\nОткройте отчёт для подробностей. Переговоры не начаты.",Day);
            }
        }

        SearchHit428 Describe428(Match428 m)
        {
            var p=m.Player;
            var v=m.View;
            var order=Skills31.For(Keeper42(p)).OrderByDescending(x=>v.Min[x.Index]+v.Max[x.Index]).ToArray();
            string describe(Skill31 d)=>d.Name+" "+Range(v.Min[d.Index],v.Max[d.Index]);
            int width=v.RatingHigh36-v.RatingLow36;
            int price=m.Access=="Возможен переход" && !Managed(p.Team)?Fee26(p):0;
            string confidence=IntelAge9(Club,p)<0?"Низкая":width<=9?"Высокая":width<=16?"Средняя":"Низкая";
            string cost=p.JuniorRights || m.League=="МХЛ"?"Уточнить компенсацию за права":
                m.Access=="Свободный агент"?"Без выплаты клубу":Nhl82.Is(p.Team)?"Обмен или освобождение":
                price>0?"Клубу ≈ "+price+" млн ₽":"Условия перехода уточнить";
            string fit=m.Good.Count>0?string.Join(" · ",m.Good):p.Position+" · "+m.Age+" лет · "+m.League;
            return new SearchHit428{Id=p.Id,Name=p.Name,Club=m.Club+" · "+m.League,Rating=Range(v.RatingLow36,v.RatingHigh36),
                Fit=fit,Confidence=confidence,Details=p.Name+" · "+p.Position+" · "+m.Age+" лет · "+m.Access+"\r\n"+fit+
                "\r\nСильные стороны · "+string.Join(", ",order.Take(2).Select(describe))+"    /    Слабее · "+describe(order.Last())+
                "\r\nОклад за сезон · "+(m.Pay=="—"?"нет данных":m.Pay)+"    /    "+cost+
                "\r\nПроверить · "+(m.Miss.Count==0?describe(order.Last())+" и соответствие роли":"пожелания вне оценки — "+string.Join(", ",m.Miss))+
                ". "+(IntelAge9(Club,p)<0?"Только публичная оценка.":"Замер от "+DateOf(v.Day)+".")};
        }
    }
}
