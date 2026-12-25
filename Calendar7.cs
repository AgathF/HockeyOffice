using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    internal static class Calendar7
    {
        internal const int MinK=8,MaxK=24;
        internal static int PerSide16(int count)=>count>=16?8:4;
        private sealed class Pair
        {
            internal int H,A;
            internal Pair(int home,int away) { H=home;A=away; }
        }

        // Circle method, one bye on an odd field. Nearby clubs are adjacent in
        // the rotation. The second pass reverses every individual pairing.
        static List<List<Pair>> Circle(int[] teams,bool flip)
        {
            var a=teams.ToList();
            if(a.Count%2!=0)a.Add(-1);
            var first=new List<List<Pair>>();
            for(int round=0;round<a.Count-1;round++)
            {
                var games=new List<Pair>();
                for(int i=0;i<a.Count/2;i++)
                {
                    int x=a[i],y=a[a.Count-1-i];
                    if(x<0 || y<0)continue;
                    bool reverse=((i==0?round:i)%2==1)^flip;
                    games.Add(reverse?new Pair(y,x):new Pair(x,y));
                }
                first.Add(games);
                int tail=a[a.Count-1];a.RemoveAt(a.Count-1);a.Insert(1,tail);
            }
            return first.Concat(first.Select(r=>r.Select(p=>new Pair(p.A,p.H)).ToList())).ToList();
        }

        // One directed ring adds exactly one home and one road game per team.
        // Split each cycle into alternating matchings and a third for odd cycles.
        static List<List<Pair>> Extra(int[] side,int quota,bool flip)
        {
            int n=side.Length;
            var result=new List<List<Pair>>();
            while(quota>=n-1){result.AddRange(Circle(side,!flip));quota-=n-1;}
            if(n%2==0 && quota>n/2)
            {
                var rounds=Circle(side,flip);
                result.AddRange(rounds.Take(quota));result.AddRange(rounds.Skip(n-1).Take(quota));
                return result;
            }
            for(int step=1;step<=quota;step++)
            {
                var split=new[]{new List<Pair>(),new List<Pair>(),new List<Pair>()};
                var used=new bool[n];
                for(int i=0;i<n;i++)
                {
                    if(used[i])continue;
                    int j=i,count=0;
                    do
                    {
                        used[j]=true;
                        int k=(j+step)%n;
                        split[k==i && count%2==0?2:count%2].Add(flip?new Pair(side[k],side[j]):new Pair(side[j],side[k]));
                        count++;j=k;
                    }while(j!=i);
                }
                result.AddRange(split.Where(g=>g.Count>0));
            }
            return result;
        }

        internal static bool Build(Field7 s,out string error,Func<int,int,bool> blocked=null)
        {
            error=null;
            if(s.K.Length<MinK || s.K.Length>MaxK || s.V.Length<Competition7.V.Playoff)
            {error="Нет проверенного формата для такого числа клубов.";return false;}
            var ordered=s.K.OrderBy(Registry7.Lon).ThenBy(t=>t).ToArray();
            s.West=ordered.Take(ordered.Length/2).ToArray();
            int quota=34-(ordered.Length-1);
            bool flip=s.Year%2==1;
            var rounds=Circle(ordered,flip);
            var w=Extra(s.West,quota,flip);
            var e=Extra(ordered.Skip(s.West.Length).ToArray(),quota,!flip);
            var extra=new List<List<Pair>>();
            for(int i=0;i<Math.Max(w.Count,e.Count);i++)
            {
                var row=new List<Pair>();
                if(i<w.Count)row.AddRange(w[i]);
                if(i<e.Count)row.AddRange(e[i]);
                extra.Add(row);
            }
            rounds.InsertRange(rounds.Count/2,extra);
            var arenas=new HashSet<long>();
            s.Top.Clear();s.Lower.Clear();
            if(!Place(s,rounds,true,arenas,blocked) ||
               !Place(s,Circle(s.V.OrderBy(Registry7.Lon).ThenBy(t=>t).ToArray(),flip),false,arenas,blocked))
            {error="Нет свободной арены или дня отдыха до конца регулярного чемпионата.";return false;}
            return Validate(s,out error);
        }

        internal static int Venue(Field7 s,int home) => s.Alternative.Contains(home)?2000+home:home==21 && !s.Separate.Contains(21)?0:home;
        static long Booking(int venue,int day) => (long)day*10000+venue;
        static bool Break(int y,int offset)
        {
            var d=new DateTime(y,8,1).AddDays(offset);
            return (d.Month==12 && (d.Day>=30 || d.Day>=14 && d.Day<=17)) || (d.Month==1 && d.Day<=2);
        }

        static bool Place(Field7 s,List<List<Pair>> rounds,bool top,HashSet<long> booked,Func<int,int,bool> blocked)
        {
            var last=new Dictionary<int,int>();
            var from=new Dictionary<int,int>();
            var dest=top?s.Top:s.Lower;
            int start=top?35:32,end=top?230:229;
            for(int i=0;i<rounds.Count;i++)
            {
                int target=start+i*(end-start-4)/(rounds.Count-1);
                int j=0;
                foreach(var p in rounds[i])
                {
                    int earliest=start;
                    bool far=false;
                    foreach(int team in new[]{p.H,p.A})
                    {
                        if(!last.ContainsKey(team))continue;
                        earliest=Math.Max(earliest,last[team]+2);
                        if(LeagueData.Distance(from[team],p.H)>3200)far=true;
                    }
                    // Spread the round between adjacent dates. Prefer extra rest
                    // for a long trip. A full day without a game is mandatory.
                    int day=Math.Max(target+(j++%2),earliest);
                    if(far && earliest>=day && day<=target+1)day++;
                    int venue=Venue(s,p.H);
                    while(day<=end && (Break(s.Year,day)||booked.Contains(Booking(venue,day))||
                        (blocked!=null && blocked(venue,day))))day++;
                    if(day>end)return false;
                    booked.Add(Booking(venue,day));
                    last[p.H]=last[p.A]=day;
                    from[p.H]=from[p.A]=p.H;
                    dest.Add(new Date7{Day=day,Home=p.H,Away=p.A});
                }
            }
            dest.Sort((a,b)=>a.Day==b.Day?a.Home.CompareTo(b.Home):a.Day.CompareTo(b.Day));
            return true;
        }

        internal static bool Validate(Field7 s,out string error)
        {
            error="Нарушена принадлежность клубов или состав конференций.";
            if(s.K==null || s.V==null || s.V.Length<Competition7.V.Playoff || s.Paused16==null || s.West==null || s.Alternative==null || s.K.Length<MinK || s.K.Length>MaxK ||
                s.Alternative.Except(s.K.Concat(s.V)).Any() || s.Alternative.Distinct().Count()!=s.Alternative.Length ||
                !s.K.Concat(s.V).Concat(s.Paused16).OrderBy(t=>t).SequenceEqual(Enumerable.Range(0,Nhl82.First)) ||
                s.West.Except(s.K).Any() || s.West.Distinct().Count()!=s.West.Length ||
                Math.Min(s.West.Length,s.K.Length-s.West.Length)<PerSide16(s.K.Length))return false;
            error="Двойное или недействительное фарм-соглашение.";
            if(s.Links.GroupBy(l=>l.Affiliate).Any(g=>g.Count()!=1) ||
               s.Links.Any(l=>!s.K.Contains(l.Parent)||!s.V.Contains(Registry7.VSlot(l.Affiliate))||
                  (s.ManagedLinks ? l.Limit<1 || l.Limit>(l.Dependent?40:10) || l.Through<s.Year : l.Limit!=40 && l.Limit!=10)))return false;
            if(!s.Custom)
            {
                if(!s.K.SequenceEqual(Registry7.Opening)||!s.V.SequenceEqual(Registry7.Lower)||!Fixture.West.SetEquals(s.West))return false;
                error=null;return true;
            }
            var booked=new HashSet<long>();
            foreach(bool isK in new[]{true,false})
            {
                var clubs=isK?s.K:s.V;
                var dates=isK?s.Top:s.Lower;
                int home=isK?34:clubs.Length-1;
                error="Не соблюдён баланс пар и домашних матчей.";
                if(dates.Count!=clubs.Length*home)return false;
                var last=clubs.ToDictionary(t=>t,t=>0);
                var pairs=new int[Registry7.Keys.Length,Registry7.Keys.Length];
                foreach(var d in dates)
                {
                    error="Конфликт дат, арены или времени отдыха.";
                    if(d.Home==d.Away || !last.ContainsKey(d.Home)||!last.ContainsKey(d.Away)||
                       d.Day<(isK?35:32) || d.Day>(isK?230:229) || Break(s.Year,d.Day) ||
                       d.Day-last[d.Home]<2 || d.Day-last[d.Away]<2 || !booked.Add(Booking(Venue(s,d.Home),d.Day)))return false;
                    last[d.Home]=last[d.Away]=d.Day;
                    pairs[d.Home,d.Away]++;
                }
                error="Не соблюдён баланс пар и домашних матчей.";
                foreach(int t in clubs)
                {
                    if(clubs.Sum(a=>pairs[t,a])!=home || clubs.Sum(a=>pairs[a,t])!=home)return false;
                    foreach(int a in clubs.Where(x=>x!=t))
                        if(pairs[t,a]<1 || (!isK && pairs[t,a]!=1) || Math.Abs(pairs[t,a]-pairs[a,t])>1)return false;
                }
            }
            error=null;return true;
        }
    }
}
