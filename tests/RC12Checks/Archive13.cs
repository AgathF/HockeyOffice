using static Acceptance17.Read17;
using static HockeyOffice.Windows17;
using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    internal static partial class Rc12CareerStudy
    {
        static void Audit13(int y)
        {
            // Independent scan of completed games, including shared and technical results.
            int full=0,compact=0,wrong=0;
            var count=new int[Hockey.Clubs.Length];
            for(int i=c.Games.Count-1;i>=0;i--)
            {
                var g=c.Games[i];
                if(g.Period!=3 && !g.Forfeit)continue;
                bool keep=count[g.Home]<5 || count[g.Visitors]<5;
                count[g.Home]++;count[g.Visitors]++;
                if(g.Compact())compact++;else full++;
                if(keep==g.Compact() || (g.Compact() && Get(g,"ArchivedSheet")!=null))wrong++;
            }
            Row("archive13",c.Day,y,full,compact,wrong);

            // Strictly after settlement. Stop exposure at the next recorded exit.
            // One line per direction, even when the recipient never used the player.
            var deals=c.Transactions41.Where(x=>x.Day>=August(y) && x.Day<c.Day && x.Kind=="переход" &&
                x.Buyer>=0 && x.Seller>=0 && x.Buyer<84 && x.Seller<84).ToArray();
            var incoming=deals.Where(x=>c.LeagueName7(x.Seller,y)!=c.LeagueName7(x.Buyer,y)).ToArray();
            if(incoming.Length==0)return;
            var access=new Dictionary<string,List<Tuple<int,int,int>>>();
            var watch=new HashSet<string>(incoming.Select(x=>x.Player));
            void Ice(int team,string id,int day,int stage,int seconds)
            {
                if(!watch.Contains(id) || seconds<=0)return;
                string key=team+"/"+id;
                if(!access.TryGetValue(key,out var rows))access.Add(key,rows=new List<Tuple<int,int,int>>());
                rows.Add(Tuple.Create(day,stage,seconds));
            }
            foreach(var m in c.SeasonMatches(y).Where(x=>x.Stage>0 && x.Period==3 && !x.Forfeit))
                foreach(var p in (m.Compact()?m.SummaryRoster():m.Squad).Where(x=>x.Played))
                    Ice(m.TeamAt(p.Side),p.Id,m.Day,m.Stage,p.IceSeconds);
            int missing=0;
            foreach(var m in c.VhlGames.Where(x=>x.Day>=August(y) && x.Day<c.Day && !x.Forfeit24))
            {
                var sheet=Unpack(m.Sheet24);
                if(sheet.Length==0)missing++;
                foreach(var p in sheet)Ice(Slot(p.Side==0?m.Home:m.Away),p.Id,m.Day,m.Stage+1,p.Ice);
            }
            foreach(var x in incoming)
            {
                int end=deals.Where(z=>z.Player==x.Player && z.Seller==x.Buyer && z.Day>x.Day)
                    .Select(z=>z.Day).DefaultIfEmpty(c.Day).Min();
                var games=access.TryGetValue(x.Buyer+"/"+x.Player,out var rows)
                    ? rows.Where(v=>v.Item1>x.Day && v.Item1<end).ToArray():Array.Empty<Tuple<int,int,int>>();
                Row("post13",c.Day,y,x.Day,c.LeagueName7(x.Seller,y),c.LeagueName7(x.Buyer,y),x.Seller,x.Buyer,
                    end-x.Day-1,games.Length,games.Where(v=>v.Item2==1).Sum(v=>v.Item3),
                    games.Where(v=>v.Item2>1).Sum(v=>v.Item3),c.LeagueName7(x.Buyer,y)=="ВХЛ"?missing:0);
            }
        }
    }
}
