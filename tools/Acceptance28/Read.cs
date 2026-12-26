using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text;
using System.Reflection;
using System.Globalization;
using HockeyOffice;

class Read28
{
    static int[] Range(int n,int count)=>Enumerable.Range(n,count).ToArray();
    static int Start(int year)=>(new DateTime(year,8,1)-new DateTime(2026,8,1)).Days;
    static int V(int key)=>key>=1000?key-1000:key-77+22;
    static void Check(bool ok,string msg){if(!ok)throw new InvalidDataException(msg);}
    static StreamWriter output;
    static void Row(params object[] fields)=>output.WriteLine(string.Join(";",fields.Select(f=>(f??"").ToString().Replace("; ",", ").Replace(';',',').Replace('\n',' ').Replace('\r',' '))));
    static int[] Clubs(Career c,int y,char league)
    {
        var f=c.Leagues.Seasons.SingleOrDefault(x=>x.Year==y);
        return league=='K'?(f?.K??Range(0,22)):league=='V'?(f?.V??Range(22,30)):(f?.Paused16??new int[0]);
    }
    static void Scan(Career c,HashSet<string> ids,int y)
    {
        bool full=c.Day>=Start(y+1);
        int[] k=Clubs(c,y,'K'),v=Clubs(c,y,'V'),p=Clubs(c,y,'P');
        int[] kn=Clubs(c,y+1,'K'),vn=Clubs(c,y+1,'V'),pn=Clubs(c,y+1,'P');
        Check(k.Concat(v).Concat(p).OrderBy(i=>i).SequenceEqual(Range(0,52)),"field");
        var top=new Dictionary<string,int>();
        var adult=new HashSet<string>();
        var all=(IEnumerable<PeriodGame>)typeof(Career).GetMethod("SeasonMatches",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(c,new object[]{y});
        var games=all.Where(g=>g.Stage>0 && (g.Forfeit||g.Period==3)).ToArray();
        Row("meta",c.Day,c.SeasonYear,c.Club,Hockey.Clubs[c.Club],c.BargainingSeed,c.Leagues.Enabled,full,k.Length,v.Length,p.Length);
        foreach(var t in Range(0,84)){
            var a=c.Accounts[t];
            string league=t>=52?"N":k.Contains(t)?"K":v.Contains(t)?"V":"P";
            string next=!full?league:t>=52?"N":kn.Contains(t)?"K":vn.Contains(t)?"V":"P";
            Row("club",t,Hockey.Clubs[t],league,next,c.Cash[t]*1000000L+a.Remainder,a.Debt,a.Unpaid73,c.Finance65[t].Control?.Phase,
                c.StaffDeals.Count(d=>d.Club==t),c.Players.Count(q=>q.Team==t && !q.Retired));
        }
        foreach(var x in c.News.Where(n=>n.Day>=Start(y) && n.Day<Start(y+1) && (n.Text.StartsWith("Отказ в допуске НХЛ") || n.Text.StartsWith("КХЛ · ") && games.Any(g=>g.Forfeit && g.Day==n.Day))))
            Row("headline",x.Day,x.Text);
        foreach(string league in new[]{"K","N"}){
            var gs=games.Where(g=>league=="K"?k.Contains(g.Home):g.Home>=52).ToArray();
            Row("sport",league,gs.Length,gs.Count(g=>g.Forfeit),gs.Count(g=>g.Stage==1),gs.Count(g=>g.Stage>1),gs.Count(g=>g.Stage==1 && g.Forfeit));
            foreach(var g in gs){
                if(g.Forfeit){
                    Row("fault",league,g.Day,g.Stage,g.Home,g.Visitors,g.Score[0],g.Score[1],g.Score[0]==g.Score[1]?-1:g.Score[0]==0?g.Home:g.Visitors,string.Join(" ",g.Events??new List<string>()));
                    continue;
                }
                foreach(var a in g.Squad.Where(a=>a.Played && ids.Contains(a.Id))){
                    adult.Add(a.Id);
                    if(league=="K"){top.TryGetValue(a.Id,out int n);top[a.Id]=n+1;}
                }
            }
        }
        var vs=c.VhlGames.Where(g=>g.Year==y).ToArray();
        Row("sport","V",vs.Length,vs.Count(g=>g.Forfeit24),vs.Count(g=>g.Stage==0),vs.Count(g=>g.Stage>0),vs.Count(g=>g.Stage==0 && g.Forfeit24));
        foreach(var g in vs.Where(g=>g.Forfeit24))Row("fault","V",g.Day,g.Stage,V(g.Home),V(g.Away),g.A,g.B,g.A==g.B?-1:g.A==0?V(g.Home):V(g.Away),g.Reason15);
        var js=c.JuniorGames41.Where(g=>g.Year==y).ToArray();
        Row("sport","M",js.Length,js.Count(g=>g.Missing9!=0),js.Count(g=>g.Stage==0),js.Count(g=>g.Stage>0),js.Count(g=>g.Stage==0 && g.Missing9!=0));
        foreach(var g in js.Where(g=>g.Missing9!=0))Row("fault","M",g.Day,g.Stage,g.Home,g.Away,g.A,g.B,g.Missing9==3?-1:g.Missing9==1?g.Home:g.Away);
        foreach(var a in c.VhlStats.Where(a=>a.Year==y && a.Games>0 && ids.Contains(a.Id)))adult.Add(a.Id);
        // Only ordinal positions in the opening cohort, no player profiles.
        int ix=0;
        foreach(string id in ids.OrderBy(s=>s,StringComparer.Ordinal)){
            if(adult.Contains(id))Row("alumnus",ix,top.TryGetValue(id,out int gp)?gp:0);
            ix++;
        }
        var retired=new HashSet<string>(c.Exits9.Select(x=>x.Id).Concat(c.Players.Where(x=>x.Retired).Select(x=>x.Id)));
        Row("people",ids.Count,ids.Count(retired.Contains),c.Youth41.Count,c.Retirements,c.Pensions19.Count,
            c.Graduates.Count(a=>a.FromId!=null),c.Graduates.Count(a=>a.FromId!=null && a.Certified9),c.StaffMoves,c.HeadMoves,
            c.Players.Count(a=>a.Team<0 && !a.Retired),c.Players.Count(a=>a.Team<0 && !a.Retired && a.FreeFrom19>0 && c.Day+1-a.FreeFrom19>=730),
            c.StaffDeals.Count(d=>c.Pensions19.Any(a=>a.Name==d.Name)));
        var review=c.Leagues.Reviews.SingleOrDefault(r=>r.Year==y);
        if(review!=null)foreach(var a in review.Cases.Where(a=>a.Candidate && (a.Offered || a.Entry?.Requested==true)))
            Row("entry",a.Team,a.Index72,a.Offered,a.Ready,a.Entry?.Requested,a.Entry?.Approved,a.Decision,a.Entry?.Reason,a.Reason);
        foreach(var a in c.Fund16.Requests.Where(r=>r.Issued>0))
            Row("fund",a.Team,a.IssuedOn,a.Entry!=null,a.Issued,a.Parts.Sum(r=>r.Paid),a.Parts.Where(r=>r.Due<c.Day).Sum(r=>r.Amount-r.Paid));
        foreach(var g in c.Transactions41.Where(a=>a.Day>Start(y) && a.Day<=Start(y+1)).GroupBy(a=>new{a.Kind,a.Buyer}))
            Row("market",g.Key.Kind,g.Key.Buyer,g.Count());
        Row("finish",c.Day);
    }
    [STAThread] static int Main(string[] args)
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        string folder=Path.GetFullPath(args[0]);
        Environment.SetEnvironmentVariable("HOCKEY_FINANCE_RC10",null);
        Environment.SetEnvironmentVariable("HOCKEY_HOME",Directory.CreateDirectory(Path.Combine(folder,"reader")).FullName);
        foreach(var d in Directory.GetDirectories(folder).Where(dir=>File.Exists(Path.Combine(dir,"0.xml"))).OrderBy(dir=>dir)){
            string[] rows;
            using(var log=new StreamReader(new FileStream(Path.Combine(d,"run.log"),FileMode.Open,FileAccess.Read,FileShare.ReadWrite)))
                rows=log.ReadToEnd().Split('\n');
            var days=rows.Where(s=>s.StartsWith("SAVE ")).Select(s=>int.Parse(s.Split(' ')[1])).ToList();
            var todo=days.Where(n=>n>0 && (Range(2027,4).Any(y=>Start(y)==n)||args.Skip(1).Contains(n.ToString())) && !File.Exists(Path.Combine(d,"stats-"+n+".csv"))).ToArray();
            if(todo.Length==0)continue;
            var ids=new HashSet<string>(Saves.Read(Path.Combine(d,"0.xml")).Youth41.Select(a=>a.Id));
            foreach(int n in todo){
                var c=Saves.Read(Path.Combine(d,n+".xml"));
                string path=Path.Combine(d,"stats-"+n+".csv");
                Console.WriteLine(Path.GetFileName(d)+" "+n+" "+Hockey.Clubs[c.Club]);
                using(output=new StreamWriter(path+".tmp",false,new UTF8Encoding(false)))Scan(c,ids,c.Day==Start(c.SeasonYear)?c.SeasonYear-1:c.SeasonYear);
                File.Move(path+".tmp",path);
            }
        }
        return 0;
    }
}
