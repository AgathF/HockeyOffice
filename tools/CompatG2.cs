using System;
using System.IO;
using System.Reflection;
using System.Collections;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
class CompatG2
{
    static Type career,saves;
    static object Invoke(Type t,string name,params object[] args)
    {
        return t.GetMethods(BindingFlags.Public|BindingFlags.Static|BindingFlags.NonPublic)
            .Single(m=>m.Name==name && m.GetParameters().Length==args.Length).Invoke(null,args);
    }
    static string Hash(dynamic c)
    {
        var sb=new StringBuilder();
        foreach(dynamic m in c.Games)
        {
            sb.AppendFormat("{0}:{1}:{2}:{3}:{4}:{5}|",m.Day,m.Home,m.Visitors,m.Stage,m.Score[0],m.Score[1]);
            foreach(dynamic p in m.Squad)sb.AppendFormat("{0}-{1}-{2}-{3}-{4}-{5}-{6}-{7}/",p.Id,p.Side,p.Goals,p.Assists,p.Shots,p.Against,p.Saves,p.IceSeconds);
        }
        using(var h=SHA256.Create())return Convert.ToBase64String(h.ComputeHash(Encoding.UTF8.GetBytes(sb.ToString())));
    }
    static void Write(object c,string path){Invoke(saves,"Write",c,path);}
    public static void Main(string[] args)
    {
        var asm=Assembly.LoadFrom(Path.GetFullPath(args[0]));
        career=asm.GetType("HockeyOffice.Career");
        saves=asm.GetType("HockeyOffice.Saves");
        dynamic c;
        if(args[1]=="new")
        {
            c=Invoke(career,"New",0,42191);c.DelegateDepth=true;
            while(c.Day<231)c.Advance();
            Write(c,args[2]);
        }
        else
        {
            c=Invoke(saves,"Read",Path.GetFullPath(args[1]));
            if(args.Length>2){c.Advance();Write(c,args[2]);}
        }
        Console.WriteLine("{0} day={1} matches={2} SHA256={3}",asm.GetName().Version,c.Day,c.Games.Count,Hash(c));
    }
}