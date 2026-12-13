using System;
using System.IO;
using System.Linq;
using HockeyOffice;

internal static class Legacy321
{
    static string Digest(PeriodGame g)
    {
        return Wire.Hash(string.Join("\n",g.Events)+":"+Convert.ToBase64String(g.PositionFrames)+":"+
            string.Join("|",g.Squad.Select(p=>p.Id+"/"+p.IceSeconds+"/"+p.DrawsWon+"/"+p.Goals)));
    }
    public static void Main(string[] args)
    {
        string path=Path.GetFullPath(args[0]);
        if(args.Length==1)
        {
            var c=Career.New(0,42191);
            c.DelegateDepth=true;
            while(c.Day<44)c.Advance();
            var m=c.Games.First(g=>g.Stage==1&&!g.SummaryOnly);
            File.WriteAllText(path+".hash",Digest(m));
            Saves.Write(c,path);
            c=Career.New(1,42191);
            var live=c.CreateMatch(1,0,new int[2],new Player[2],true,8115);
            c.PlayPeriod(live);
            Saves.Write(c,path+".live");
        }
        else
        {
            var c=Saves.Read(path);
            var m=c.Games.First(g=>g.Stage==1&&!g.SummaryOnly);
            if(Digest(m)!=File.ReadAllText(path+".hash"))throw new Exception("old replay");
            int d=c.Day;
            c.Advance();
            Saves.Write(c,args[1]);
            if(Saves.Read(args[1]).Day!=d+1)throw new Exception("legacy day");
            c=Saves.Read(path+".live");
            var live=c.Games.Single();
            while(live.Period<3)if(!c.PlayPeriod(live))throw new Exception("resume failed");
            Console.WriteLine("PASS legacy G1.2 replay, save + day, resume P2-P3");
        }
    }
}
