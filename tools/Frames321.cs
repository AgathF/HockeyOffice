using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections;
using System.Reflection;
using System.Security.Cryptography;

// Separate process per release so both game assemblies can keep their original names.
internal static class Frames321
{
    const BindingFlags PublicOrPrivate=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    static object Value(object x,string key)
    {
        var property=x.GetType().GetProperty(key,PublicOrPrivate);
        return property==null?x.GetType().GetField(key,PublicOrPrivate).GetValue(x):property.GetValue(x,null);
    }
    public static void Main(string[] args)
    {
        var game=Assembly.LoadFrom(Path.GetFullPath(args[0]));
        var read=game.GetType("HockeyOffice.Saves").GetMethods(BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic)
            .Single(m=>m.Name=="Read" && m.GetParameters().Length==1);
        var career=read.Invoke(null,new object[]{Path.GetFullPath(args[1])});
        int count=0,frames=0;
        using(var sha=SHA256.Create())
        using(var stream=new CryptoStream(Stream.Null,sha,CryptoStreamMode.Write))
        using(var w=new BinaryWriter(stream,Encoding.UTF8))
        {
            foreach(var m in (IEnumerable)Value(career,"Games"))
            {
                if((bool)Value(m,"SummaryOnly"))continue;
                int n=(int)Value(m,"FrameCount");
                if(n==0)continue;
                byte[] track=(byte[])Value(m,"PositionFrames");
                if(n*48!=track.Length)throw new Exception("G1.2 stride");
                if(m.GetType().GetProperty("Rules")!=null && Value(m,"Rules")!=null)
                    throw new Exception("Unexpected new decisions in legacy replay");
                count++;
                frames+=n;
                w.Write(track.Length);
                w.Write(track);
                foreach(string s in (IEnumerable)Value(m,"Events"))w.Write(s);
            }
            if(count==0)throw new Exception("No retained replay");
            w.Flush();
            stream.FlushFinalBlock();
            Console.WriteLine("replays={0} frames={1} SHA256={2}",count,frames,BitConverter.ToString(sha.Hash).Replace("-",""));
        }
    }
}
