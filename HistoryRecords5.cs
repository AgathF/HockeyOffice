using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    internal sealed class Record5
    {
        internal string Category,Title,Name,Result,Info,Player;
        internal int Stage,Team,Year;
        internal double Value;
    }

    // One leader per metric and competition. Match and streak maxima are
    // calculated in calendar order, so equal records retain their first holder.
    internal sealed class Records5
    {
        readonly int year;
        readonly Dictionary<string,Record5> best=new Dictionary<string,Record5>();
        readonly Dictionary<string,int> runs=new Dictionary<string,int>();
        internal IEnumerable<Record5> Leaders {get{return best.Values;}}
        internal Records5(int y){year=y;}

        void Note(string category,string title,int stage,double value,string who,string result,string info,int team=-1,string id=null,int season=0)
        {
            string key=category+"/"+stage+"/"+title;
            Record5 previous;
            if(best.TryGetValue(key,out previous) && previous.Value>=value)return;
            best[key]=new Record5{Category=category,Title=title,Stage=stage,Value=value,Name=who,Result=result,Info=info,
                Team=team,Player=id,Year=season==0?year:season};
        }
        int Streak(string key,bool ok)
        {
            int length;
            runs.TryGetValue(key,out length);
            return runs[key]=ok?length+1:0;
        }
        internal void Game(PeriodGame m,Dictionary<int,string> clubs)
        {
            int stage=Math.Min(2,m.Stage);
            string pair=clubs[m.Home]+"  "+m.Score[0]+":"+m.Score[1]+"  "+clubs[m.Visitors]+(m.Shootout?" Б":"");
            string day=History5.Date(m.Day);
            int total=m.Score.Sum()-(m.Shootout?1:0);
            Note("Матч","Шайбы двух команд",stage,total,pair,total.ToString(),day+" · без решающего буллита",m.Home);
            int margin=Math.Abs(m.Score[0]-m.Score[1]);
            if(margin>0)Note("Матч","Крупнейшая победа",stage,margin,pair,"+"+margin,day,m.Score[0]>m.Score[1]?m.Home:m.Visitors);
            for(int s=0;s<2;s++)
            {
                int team=m.TeamAt(s);
                foreach(bool win in new[]{true,false})
                {
                    int n=Streak(stage+"/"+team+"/"+win,win?m.Score[s]>m.Score[1-s]:m.Score[s]<m.Score[1-s]);
                    if(n>0)Note("Серия",win?"Победы подряд":"Поражения подряд",stage,n,clubs[team],n.ToString(),"По "+day,team);
                }
            }
        }
        internal void Player(PeriodGame m,MatchPlayer p,Line5 r)
        {
            int stage=r.Stage;
            string detail=r.TeamName+" · "+History5.Date(m.Day);
            if(p.Goalie)
            {
                if(p.Saves>0)Note("Матч","Спасения",stage,p.Saves,r.Name,p.Saves.ToString(),detail,r.Team,r.Id);
                return;
            }
            int points=p.Goals+p.Assists;
            if(points>0)Note("Матч","Очки",stage,points,r.Name,points.ToString(),detail,r.Team,r.Id);
            if(p.Goals>0)Note("Матч","Голы",stage,p.Goals,r.Name,p.Goals.ToString(),detail,r.Team,r.Id);
            if(p.Assists>0)Note("Матч","Передачи",stage,p.Assists,r.Name,p.Assists.ToString(),detail,r.Team,r.Id);
            int n=Streak("P/"+stage+"/"+p.Id,points>0);
            if(n>0)Note("Серия","Игры с очками подряд",stage,n,r.Name,n.ToString(),detail,r.Team,r.Id);
        }
        void AddLines(IEnumerable<Line5> lines,string category,int season)
        {
            foreach(var r in lines)
            {
                string info=r.Games+" игр · "+MatchPlayer.Clock(r.Seconds);
                Action<string,int> add=(title,n)=>{if(n>0)Note(category,title,r.Stage,n,r.Name,n.ToString(),info,r.Team,r.Id,season);};
                if(r.Goalie)
                {
                    add("Сухие матчи",r.Shutouts);add("Победы вратаря",r.Wins);add("Спасения",r.Saves);
                    if(Awards5.Qualified(r))
                    {
                        Note(category,"Процент отражённых",r.Stage,r.SaveRate,r.Name,r.Rate,info,r.Team,r.Id,season);
                        Note(category,"Коэффициент надёжности",r.Stage,-r.Per60(r.Against),r.Name,r.Gaa,info,r.Team,r.Id,season);
                    }
                }
                else {add("Очки",r.Points);add("Голы",r.Goals);add("Передачи",r.Assists);add("Матчи",r.Games);}
            }
        }
        internal static IEnumerable<Record5> Book(Career c,int year,string league=History5.K)
        {
            var b=new Records5(year);
            var all=new List<Line5>();
            foreach(int y in c.Years5().Where(y=>year==0 || y==year).OrderBy(y=>y))
            {
                var stats=c.Stats5(y);
                var best=league==History5.K?stats.Best:league==History5.N?stats.NorthBest82:null;
                if(best!=null)foreach(var r in best)b.Note(r.Category,r.Title,r.Stage,r.Value,r.Name,r.Result,r.Info,r.Team,r.Player,y);
                var rows=stats.Totals.Where(x=>x.League==league);
                b.AddLines(rows,"Сезон",y);
                all.AddRange(rows);
            }
            if(year==0)b.AddLines(all.GroupBy(x=>new{x.Id,x.Stage}).Select(g=>Line5.Combine(g)),"Карьера",0);
            foreach(var d in History5.Moves(c,year).Where(x=>x.HasLeague(league) && x.Fee!=0))
                b.Note("Рынок","Компенсация",0,Math.Abs((long)d.Fee),d.Side(false),d.Amount,d.Route+" · "+History5.Date(d.Day),d.Buyer,d.Assets[0].Player,d.Year);
            var awards=c.Seasons5.Where(x=>x.League==league && (year==0 || year==x.Year)).SelectMany(x=>x.Prizes).ToArray();
            foreach(var group in awards.Where(x=>x.Code=="cup-player" || x.Code=="cup-coach").GroupBy(x=>new{x.Code,x.Id}))
            {
                var p=group.First();
                b.Note("Титулы",p.Code=="cup-player"?"Кубки игрока":"Кубки тренера",2,group.Count(),p.Name,group.Count().ToString(),
                    league==History5.N?"Кубок Стэнли":"Кубок Гагарина",p.Team,p.Code=="cup-player"?p.Id:null);
            }
            return b.Leaders.OrderBy(x=>x.Stage).ThenBy(x=>x.Category).ThenBy(x=>x.Title);
        }
    }
}
