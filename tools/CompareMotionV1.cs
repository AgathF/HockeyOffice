using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;

// Run once per unpacked HockeyOffice executable, in a fresh process.
internal static class CompareMotionV1
{
    private static string Digest(byte[] bytes)
    {
        using (var sha=SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","");
    }

    [STAThread] public static void Main(string[] args)
    {
        string file=Path.GetFullPath(args[0]);
        Directory.SetCurrentDirectory(Path.GetDirectoryName(file));
        Assembly asm=Assembly.LoadFrom(file);
        Type c=asm.GetType("HockeyOffice.Career",true);
        Type p=asm.GetType("HockeyOffice.Player",true);
        var career=c.GetMethod("New",BindingFlags.Static|BindingFlags.NonPublic,null,
                               new[]{typeof(int),typeof(int?)},null).Invoke(null,new object[]{0,(int?)42191});
        var fn=c.GetMethods(BindingFlags.Instance|BindingFlags.Public)
            .Single(x=>x.Name=="CreateMatch"&&x.GetParameters().Length==6);
        var match=fn.Invoke(career,new object[]{0,1,new[]{0,1},Array.CreateInstance(p,2),true,7741});
        Type t=match.GetType();
        var step=t.GetMethod("Step",BindingFlags.NonPublic|BindingFlags.Instance);
        int i=0;
        while(i++<1600&&(bool)step.Invoke(match,new object[]{5,true})){}
        if(i>1600) throw new InvalidDataException("Step limit exceeded");
        var bytes=(byte[])t.GetProperty("PositionFrames").GetValue(match,null);
        var score=(int[])t.GetProperty("Score").GetValue(match,null);
        var events=(List<string>)t.GetProperty("Events").GetValue(match,null);
        Console.WriteLine("score "+string.Join(":",score)+" frames "+bytes.Length/48+" "+Digest(bytes)
            +" events "+events.Count+" "+Digest(Encoding.UTF8.GetBytes(string.Join("\n",events))));
    }
}
