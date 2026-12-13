// Standalone .NET Framework probe. Reference only the unpacked HockeyOffice.exe.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;
using HockeyOffice;

internal static class Season417
{
    const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
    const BindingFlags Static=BindingFlags.Static|BindingFlags.NonPublic;
    static readonly PropertyInfo Summary=typeof(PeriodGame).GetProperty("SummaryOnly",Hidden);
    static readonly FieldInfo Sheet=typeof(PeriodGame).GetField("ArchivedSheet",Hidden);
    static readonly MethodInfo Decode=typeof(Career).GetMethod("ReadOfficial",Static);
    static readonly MethodInfo Coach=typeof(Career).Assembly.GetType("HockeyOffice.CoachImpact").GetMethod("Rows",Static);
    static void Check(bool ok,string reason){if(!ok)throw new InvalidDataException(reason);}
    static bool Short(PeriodGame m){return (bool)Summary.GetValue(m,null);}
    static string Hash(IEnumerable<string> rows)
    {
        using(var sha=SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(string.Join("\n",rows)))).Replace("-","");
    }
    static string Stats(PeriodGame g)
    {
        return string.Join("|",g.Day,g.Home,g.Visitors,g.Stage,g.Score[0],g.Score[1],g.Forfeit,
            string.Join("/",g.Squad.Select(p=>string.Join(",",p.Id,p.Side,p.Goals,p.Assists,p.Shots,p.Against,p.Saves,p.IceSeconds))));
    }
    static string[] Ratings(IEnumerable<PeriodGame> games)
    {
        var rows=(IEnumerable<string[]>)Coach.Invoke(null,new object[]{games,true});
        return rows.Select(row=>string.Join("|",row)).ToArray();
    }
    static string[] History(Career c)
    {
        return c.News.Where(n=>n.Text.StartsWith("Переход · ") || n.Text.StartsWith("Обмен · ") || n.Text.StartsWith("Обмен: "))
            .Select(n=>n.Day+"|"+n.Text).ToArray();
    }
    static string[] Farm(Career c)
    {
        return c.VhlMoves41.Select(x=>string.Join("|",x.Id,x.Name,x.Year,x.From,x.Parent,x.To,x.Birth,x.Grade,x.Games,x.Position,x.Graduate)).ToArray();
    }
    static void Window(Career c)
    {
        var complete=c.Games.Where(g=>g.Period==3 || g.Forfeit).Reverse().ToArray();
        var last=new HashSet<PeriodGame>();
        foreach(int club in Hockey.Teams) last.UnionWith(complete.Where(g=>g.Home==club || g.Visitors==club).Take(5));
        Check(complete.All(g=>last.Contains(g)!=Short(g)),"rolling window day "+c.Day);
        Check(c.OfficialSheets.Count==last.Count(g=>g.Stage!=0),"orphan or duplicate detail");
    }
    static void Replay(Career c)
    {
        var match=c.Games.First(m=>!Short(m) && !m.Forfeit && m.PositionFrames.Length>0);
        var before=match.PositionFrames;
        using(var f=(Form)Activator.CreateInstance(typeof(Career).Assembly.GetType("HockeyOffice.MotionReplay"),Hidden,null,
            new object[]{match,new[]{"×5","×10","×25","×100"},new[]{1000,500,200,50}},null))
        {
            f.ShowInTaskbar=false;
            f.Show();
            Application.DoEvents();
            var bar=f.Controls.OfType<FlowLayoutPanel>().Single();
            var smooth=bar.Controls.OfType<CheckBox>().Single();
            var play=bar.Controls.OfType<Button>().First();
            var slider=f.Controls.OfType<TrackBar>().Single();
            Check(smooth.Checked && smooth.Text=="Плавно","smooth default");
            foreach(int i in Enumerable.Range(0,4))
            {
                bar.Controls.OfType<ComboBox>().Single(x=>x.Items.Contains("×5")).SelectedIndex=i;
                slider.Value=i+3;
                play.PerformClick();
                Check(play.Text=="Пауза","start");
                slider.Value=i+21;
                Check(play.Text=="Воспроизвести","seek must pause");
                Application.DoEvents();
            }
            f.Close();
        }
        Check(before.SequenceEqual(match.PositionFrames),"replay mutated track");
    }
    static Career RoundTrip(Career c,string dest)
    {
        var news=History(c);var farm=Farm(c);
        var stats=c.Games.Select(Stats).ToArray();
        var coaches=Ratings(c.Games);
        Saves.Write(c,dest);
        var result=Saves.Read(dest);
        Check(result.Day==c.Day && result.SeasonYear==c.SeasonYear,"date");
        Check(History(result).SequenceEqual(news) && Farm(result).SequenceEqual(farm),"transfer history");
        Check(result.Games.Select(Stats).SequenceEqual(stats) && Ratings(result.Games).SequenceEqual(coaches),"statistics after reload");
        Window(result);
        return result;
    }
    [STAThread] public static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        string dir=Directory.CreateDirectory(args[0]).FullName;
        bool current=typeof(Career).Assembly.GetName().Version.ToString()=="0.41.7.0";
        if(args.Length==3 && args[1]=="seed")
        {
            Check(!current,"control must be 0.41.6");
            var factory=typeof(Career).GetMethod("NewOffice31",Static);
            foreach(string mode in new[]{"none","strict","archive"})
            {
                Environment.SetEnvironmentVariable("HOCKEY_OPENING31",mode=="none"?null:Path.Combine(args[2],mode,"opening.ho31"));
                var old=(Career)factory.Invoke(null,new object[]{0,42191});
                Saves.Write(old,Path.Combine(dir,mode+".xml"));
            }
            return;
        }
        if(args.Length>1)
        {
            var c0=Saves.Read(args[1]);
            int d=c0.Day;
            Window(c0);
            if(current)Replay(c0);
            c0.Advance();
            var c1=RoundTrip(c0,Path.Combine(dir,"migrated.xml"));
            Check(c1.Day==d+1,"next day");
            Console.WriteLine("PASS legacy day {0} -> {1} matches={2} stats={3}",d,c1.Day,c1.Games.Count,Hash(c1.Games.Select(Stats)));
        }
        var c=(Career)typeof(Career).GetMethod("New",Static,null,new[]{typeof(int),typeof(int?)},null).Invoke(null,new object[]{0,42191});
        c.DelegateDepth=true;
        var raw=new List<byte[]>();
        for(int day=1;day<=365;day++)
        {
            int old=c.Games.Count;
            c.Advance();
            Check(c.Day==day,"daily progression");
            foreach(var m in c.Games.Skip(old))
            {
                var bytes=(byte[])Sheet.GetValue(m);
                Check(bytes!=null,"missing protocol");
                raw.Add(bytes);
            }
            Window(c);
            if(day==231 || day==364 || day==365)
            {
                c=RoundTrip(c,Path.Combine(dir,"day-"+day+".xml"));
                if(current) Replay(c);
            }
        }
        var full=raw.Select(b=>(PeriodGame)Decode.Invoke(null,new object[]{b})).ToArray();
        var history=History(c);
        Check(full.Count(m=>m.Stage==1)==748 && full.Any(m=>m.Stage>1) && c.SeasonYear==2027,"season not complete");
        Check(history.Length>0 && history.Distinct().Count()==history.Length,"empty or duplicated transfers");
        Check(full.Select(Stats).SequenceEqual(c.Games.Select(Stats)),"original vs archived players");
        Check(Ratings(full).Length>0 && Ratings(full).SequenceEqual(Ratings(c.Games)),"original vs archived coaches");
        int frames=0;
        for(int i=0;i<full.Length;i++)
        {
            var saved=c.Games[i];
            if(Short(saved)) continue;
            Check(saved.PositionFrames.SequenceEqual(full[i].PositionFrames) && saved.Events.SequenceEqual(full[i].Events),"retained replay");
            frames+=saved.PositionFrames.Length/48;
        }
        Console.WriteLine("PASS season=2027-08-01 regular=748 playoffs={0} games={1} rows={2} coaches={3} detailed={4} frames={5} summaries={6}",
            full.Count(m=>m.Stage>1),full.Length,full.Sum(m=>m.Squad.Count),Ratings(full).Length,c.OfficialSheets.Count,frames,c.Games.Count(Short));
        Console.WriteLine("transfers={0} exchanges={1} farm={2} history={3}",history.Count(s=>s.Contains("|Переход · ")),history.Count(s=>s.Contains("|Обмен")),c.VhlMoves41.Count,Hash(history.Concat(Farm(c))));
        Console.WriteLine("stats="+Hash(c.Games.Select(Stats))+" coaches="+Hash(Ratings(c.Games)));
    }
}
