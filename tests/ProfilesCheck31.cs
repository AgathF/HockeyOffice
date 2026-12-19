using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using HockeyOffice;

internal static class ProfilesCheck31
{
    static void Check(bool ok,string why) { if(!ok) throw new InvalidDataException(why); }
    static string Digest(Career c)
    {
        return Wire.Hash(String.Join("\n",c.Everyone31().Select(p=>p.Id+"|"+Wire.Json().Serialize(p.Profile31))));
    }
    static void Reject(string slot,Func<string,string> change)
    {
        string path=slot+"."+Wire.NewId();
        File.Copy(slot,path);
        using(var z=ZipFile.Open(path,ZipArchiveMode.Update))
        {
            var e=z.GetEntry("career.xml");
            string xml;
            using(var sr=new StreamReader(e.Open())) xml=sr.ReadToEnd();
            var changed=change(xml);
            Check(xml!=changed,"bad test mutation");
            e.Delete();
            using(var w=new StreamWriter(z.CreateEntry("career.xml").Open(),new UTF8Encoding(false))) w.Write(changed);
        }
        byte[] before=File.ReadAllBytes(path);
        try { Saves.Read(path); throw new Exception("accepted corrupted save"); }
        catch(InvalidDataException ex){ Check(ex.Message.Length>10 && before.SequenceEqual(File.ReadAllBytes(path)),"no diagnostic or wrote input"); }
        File.Delete(path);
    }
    static void Coverage(Career c)
    {
        c.ValidateProfiles31();
        var all=c.Everyone31().ToArray();
        foreach(var group in new[]{c.Players.Where(p=>p.Team>=0),c.Farm,c.Independent41,c.Youth41})
            foreach(bool g in new[]{true,false})
                Check(group.Any(p=>p.Profile31!=null && p.Profile31.Goalie==g),"class missing in league");
        Check(all.Single(p=>p.Id==Skills31.Hold).Profile31==null,"hold");
        foreach(var id in "sim100041 mhl207893001 sim100254 mhl826442907 sim100386 mhl640520038 vhl44424 mhl2509742595".Split(' '))
            Check(all.Count(p=>p.Id==id)==1,"identity "+id);
        Console.WriteLine("players={0}, farm={1}, independent={2}, MHL={3}, FA={4}, S={5} G={6} HOLD=1",
            c.Players.Count,c.Farm.Count,c.Independent41.Count,c.Youth41.Count,c.Players.Count(p=>p.Team<0),
            all.Count(p=>p.Profile31?.Kind=="S"),all.Count(p=>p.Profile31?.Kind=="G"));
    }
    static void RoleTest(Career c)
    {
        foreach(bool g in new[]{true,false})
        {
            var keys=Skills31.For(g);
            Check(keys.Length==(g?20:28) && keys.Select(d=>d.Key).Distinct().Count()==keys.Length,"registry");
            var p=c.Players.First(x=>x.Team==0 && x.Profile31.Goalie==g);
            var data=p.Profile31;
            var old=(byte[])data.Points.Clone();
            var pay=p.Wage;
            foreach(var d in keys)
            {
                data.Points=Enumerable.Repeat((byte)70,keys.Length).ToArray();
                p.Focus31(d.Key);
                var scores=Skills31.Roles.Where(r=>r.Goalie==g).ToDictionary(r=>r,r=>r.Score(data.Points));
                p.Adjust31(p.TrainingFocus,1,true);
                Check(data.Points.Count(x=>x==71)==1 && data.Points[d.Index]==71,"training "+d.Key);
                Check(scores.Any(x=>x.Key.Score(data.Points)>x.Value),"role "+d.Key);
                data.Points[d.Index]=99;p.Adjust31(d.Channel,1,true);Check(data.Points[d.Index]==99,"max");
                data.Points[d.Index]=1;p.Adjust31(d.Channel,-1,true);Check(data.Points[d.Index]==1,"min");
            }
            p.Focus31(null);data.Points=old;
            Check(pay==p.Wage,"pay");
        }
        var roles=new[]{"PP","PK","shutdown","finisher"}.Select(k=>Skills31.Roles.Single(r=>r.Key==k)).ToArray();
        var forwards=c.Players.Where(p=>p.Team>=0 && p.Position=="Нападающий").ToArray();
        Func<Player,int,int> score=(p,i)=>roles[i].Score(p.Profile31.Points);
        var pair=(from a in forwards from b in forwards where a.Overall==b.Overall &&
            score(a,2)>score(b,2) && score(a,3)<score(b,3)
            orderby score(a,2)-score(b,2)+score(b,3)-score(a,3) descending select new[]{a,b}).First();
        foreach(var p in pair) Console.WriteLine("{0} OVR {1}, PP/PK/shutdown/finisher {2}",p.Name,p.Overall,
            string.Join(" / ",roles.Select(r=>(r.Score(p.Profile31.Points)/100m).ToString("F2"))));
    }
    internal static void Migrated(string root)
    {
        foreach(string name in new[]{"solo.xml","live.xml","coop.hcoop"})
        {
            var original=Path.Combine(root,name);
            var bytes=File.ReadAllBytes(original);
            var path=Path.Combine(root,Wire.NewId()+"-"+name);
            File.Copy(original,path);
            var first=Saves.Read(path);
            var expected=Digest(first);
            Check(Digest(Saves.Read(path))==expected,"migration deterministic");
            if(name!="live.xml")
            {
                Check(first.Players.Any(p=>p.PracticeProgress==23.875 && p.Profile31.Focus=="passing" &&
                    p.Profile31.Points[p.Profile31.Find("passing").Index]==87 && p.Profile31.Points[p.Profile31.Find("faceoff").Index]==83),"progress");
                Check(first.Reports.Any(r=>r.Scan31!=null && r.Scan31.Migrated),"legacy report");
            }
            Saves.Write(first,path);
            var second=Saves.Read(path);
            Saves.Write(second,path);
            Check(expected==Digest(second) && Digest(Saves.Read(path))==expected && bytes.SequenceEqual(File.ReadAllBytes(path+".pre-0415.bak"))
                && bytes.SequenceEqual(File.ReadAllBytes(original)),"repeat or rollback");
            if(name=="coop.hcoop")
            {
                using(var s=Session.Load(path))
                {
                    var p=s.Enter(1,"6101");
                    Check(s.Model.Room.Members[1].Ready && s.Model.Room.Members[1].Private.Reports.Any(r=>r.Scan31.Migrated),"personal desk");
                    Check(CoopChecks.See(s,p).Club==1,"login");
                }
            }
            Console.WriteLine("PASS 0.41.4 "+name+" read twice, rollback, profile digest "+expected);
        }
    }

    public static void Main(string[] args)
    {
        string path=Path.Combine(Path.GetTempPath(),Wire.NewId()+".xml");
        var c=Career.NewOffice31(0,42191);
        Coverage(c);RoleTest(c);
        var agents=AgentData.Rows.Values.Where(row=>int.Parse(row[13])>0).ToArray();
        foreach(int day in new[]{32,68}) { c.Day=day; c.ReleaseAgents040(); }
        Check(agents.Length==13 && agents.All(row=>c.FindPro(row[0])?.Profile31!=null) && c.Players.Any(p=>p.Team<0 && p.Profile31.Goalie),"delayed FA");
        Coverage(c);
        Check(c.ProspectClass().All(p=>p.Profile31!=null),"academy");
        Console.WriteLine("PASS deferred="+agents.Length+" draft and 48 isolated training / role weights");
        var player=c.Players.First(x=>x.Team==0);
        player.Profile31.Points[1]=99;
        Saves.Write(c,path);
        var copy=Saves.Read(path);
        Check(Digest(c)==Digest(copy),"changed profiles");
        Reject(path,s=>s.Replace("ProfileSchema31=\"2\"","ProfileSchema31=\"99\""));
        Reject(path,s=>s.Replace("Model=\""+player.Profile31.Model+"\"","Model=\"future\""));
        Reject(path,s=>s.Replace("Map=\"??????\"","Map=\"?4????\""));
        Reject(path,s=>s.Replace("Points=\""+Convert.ToBase64String(player.Profile31.Points)+"\"","Points=\"AA==\""));
        File.Delete(path);
        Console.WriteLine("PASS HM44 roundtrip and atomic rejection of version, model, map, vector");
        if(args.Length>0) Migrated(args[0]);
    }
}
