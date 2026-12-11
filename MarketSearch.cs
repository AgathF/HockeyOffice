using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace HockeyOffice
{
    internal static class MarketSearch
    {
        const int Miss=1000, EditCost=16;
        static string[] Words(string value)
        {
            return Regex.Matches((value ?? "").ToLowerInvariant().Replace('ё','е'), @"[\p{L}\p{Nd}]+")
                .Cast<Match>().Select(m=>m.Value).ToArray();
        }
        // Optimal string alignment also treats two swapped neighbours as one typo.
        static int Distance(string a,string b)
        {
            var d=new int[a.Length+1,b.Length+1];
            for(int i=0;i<=a.Length;i++)d[i,0]=i;
            for(int j=0;j<=b.Length;j++)d[0,j]=j;
            for(int i=1;i<=a.Length;i++)for(int j=1;j<=b.Length;j++){
                d[i,j]=Math.Min(d[i-1,j]+1,Math.Min(d[i,j-1]+1,d[i-1,j-1]+(a[i-1]==b[j-1]?0:1)));
                if(i>1 && j>1 && a[i-1]==b[j-2] && a[i-2]==b[j-1])
                    d[i,j]=Math.Min(d[i,j],d[i-2,j-2]+1);
            }
            return d[a.Length,b.Length];
        }
        static int WordCost(string query,string word)
        {
            if(query==word)return 0;
            if(word.StartsWith(query,StringComparison.Ordinal))return 1;
            if(query.Length>=3 && word.Contains(query))return 2;
            if(query.Length<3 || Math.Abs(query.Length-word.Length)>2)return Miss;
            int edits=Distance(query,word);
            return edits<=(query.Length>=5?2:1)?edits*EditCost:Miss;
        }
        static int MatchWords(string[] q,string[] name,int index,int used)
        {
            if(index==q.Length)return 0;
            int best=Miss;
            for(int i=0;i<name.Length;i++){
                if((used&(1<<i))!=0)continue;
                int cost=WordCost(q[index],name[i]);
                if(cost<best)best=Math.Min(best,cost+MatchWords(q,name,index+1,used|(1<<i)));
            }
            return best;
        }
        public static IEnumerable<Player> Filter(IEnumerable<Player> players,string query)
        {
            var words=Words(query);
            if(words.Length==0)return players;
            var candidates=players.ToArray();
            bool surnameQuery=words.Length==1 && candidates.Any(p=>Words(p.Name).LastOrDefault()==words[0]);
            return candidates.Select(p=>{
                var name=Words(p.Name);
                int rank=surnameQuery?WordCost(words[0],name.Last()):MatchWords(words,name,0,0);
                if(words.SequenceEqual(name))rank=-1;
                return new {Player=p,Rank=rank};
            }).Where(x=>x.Rank<3*EditCost).OrderBy(x=>x.Rank).Select(x=>x.Player);
        }
    }
}
