using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using HockeyOffice;

// Also compiles against the unmodified 0.41.6 tree. Output contains private data.
internal static class OpeningControl
{
    internal static string Hash(byte[] bytes)
    {
        using(var sha=SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","");
    }
    internal static string Kind(Player p)
    {
        return p.Position=="Вратарь"?"G":p.Position=="Защитник"?"D":p.Position=="Нападающий"?"F":"!";
    }
    internal static string League(Career c,Player p)
    {
        if(c.Youth41.Contains(p)) return "MHL";
        if(c.Farm.Contains(p) || c.Independent41.Contains(p)) return "VHL";
        return p.Team<0?"FA":"KHL";
    }
    internal static string Match(Career c)
    {
        var g=Series321.Match(c,0);
        while(g.NextPeriod()) {}
        return string.Join(",",g.Seed,g.Score[0],g.Score[1],g.FrameCount,Hash(Saves.PackOfficial41(g)));
    }
    public static void Main(string[] args)
    {
        string dir=Directory.CreateDirectory(args[0]).FullName;
        var c=Career.New(0,42191);
        using(var w=new StreamWriter(Path.Combine(dir,"roster.psv"),false,new UTF8Encoding(false)))
        {
            w.WriteLine("player_id|kind|league|team|year|name|affiliate|hand|role|staff");
            foreach(var p in c.Everyone31().OrderBy(x=>x.Id,StringComparer.Ordinal))
            {
                c.Club=Math.Max(0,p.Team);
                var card=c.View31(p);
                w.WriteLine(string.Join("|",p.Id,Kind(p),League(c,p),p.Team,p.BirthYear,p.Name,p.AffiliateId,
                    card.Hand,PublicPositions32.Recorded(c,p),card.Observed.Contains("рекомендует")?"1":"0"));
            }
        }
        c.Club=0;
        string result=Match(c);
        Console.WriteLine(result);
        File.WriteAllText(Path.Combine(dir,"match.csv"),"seed,home,away,frames,packed_sha256\n"+result+"\n");
        using(var file=new StreamWriter(Path.Combine(dir,"releases.csv"),false,new UTF8Encoding(false)))
        {
            file.WriteLine("day,player_id,kind,side");
            foreach(int day in new[]{0,31,32,33,67,68,69})
            {
                c.Day=day;
                c.ReleaseAgents040();
                foreach(var a in AgentData.Rows.Values.Where(x=>int.Parse(x[13])>0))
                {
                    var p=c.FindPro(a[0]);
                    file.WriteLine(string.Join(",",day,a[0],a[6],p==null?"absent":c.View31(p).Hand));
                }
            }
        }
        foreach(var mode in new[]{"none","strict","archive"})
        {
            Environment.SetEnvironmentVariable("HOCKEY_OPENING31",mode=="none"?null:Path.Combine(args[1],mode,"opening.ho31"));
            var old=Career.NewOffice31(0,42191);
            Saves.Write(old,Path.Combine(dir,mode+".xml"));
            Console.WriteLine(mode+" "+old.OpeningHash31);
        }
    }
}
