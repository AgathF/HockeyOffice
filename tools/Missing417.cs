using System;
using System.IO;
using System.Linq;
using System.Reflection;
using HockeyOffice;

// Built beside a deliberately incomplete development EXE, never linked into the game.
internal static class Missing417
{
    static void Check(bool success,string what){if(!success)throw new InvalidDataException(what);}
    public static void Main(string[] args)
    {
        bool table=args[0]=="p1", grants=args[0]=="sides";
        var asm=typeof(Career).Assembly;
        var names=asm.GetManifestResourceNames();
        Check(names.Contains("PublicPositions32.csv")==table && names.Contains("OpeningSides32.dat")==grants,"resource matrix");
        Check(!names.Contains("skills-start.csv"),"unexpected test resource");
        var c=(Career)typeof(Career).GetMethod("New",BindingFlags.Static|BindingFlags.NonPublic,null,
            new[]{typeof(int),typeof(int?)},null).Invoke(null,new object[]{0,42191});
        var method=asm.GetType("HockeyOffice.PublicPositions32").GetMethods(BindingFlags.Static|BindingFlags.NonPublic)
            .Single(m=>m.Name=="Hand" && m.GetParameters().Length==2);
        Func<Player,string> hand=p=>(string)method.Invoke(null,new object[]{c,p});
        var players=c.Players.Where(p=>p.Team>=0).ToArray();
        int unknown=players.Count(p=>hand(p)=="?");
        Check(players.Length==554 && unknown==(table ? 12 : 554),"incomplete data fallback "+unknown);
        var saved=players.First(p=>p.Position=="Вратарь" && hand(p)=="?");
        if(!table)
        {
            saved.Profile31.Catches="R";
            Check(hand(saved)=="R","saved glove");
        }
        Console.WriteLine("PASS input={0} missing={1}/554 no external fallback",args[0],unknown);
    }
}
