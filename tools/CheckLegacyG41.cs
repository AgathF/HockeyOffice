using System;
using System.IO;
using System.Reflection;
using System.Linq;
using System.Collections.Generic;
class Legacy {
 static string Snapshot(dynamic c) {
    var values=new List<string>();
    foreach(dynamic p in c.Players)values.Add(p.Id+"="+p.Wage+"/"+p.OpeningCommercial+"/"+p.PaidBonus41);
    values.Sort(StringComparer.Ordinal);
    foreach(dynamic a in c.Accounts)values.Add(a.Accrued+"/"+a.Journal.Count);
    return string.Join("|",values);
 }
 [STAThread] static int Main(string[] args) {
    try {
      if(args.Length!=3 || !Directory.Exists(args[1]) || (args[2]!="old" && args[2]!="new"))
         throw new ArgumentException("Legacy.exe HockeyOffice.exe isolated-test-folder old|new");
      Environment.SetEnvironmentVariable("HOCKEY_HOME",Path.GetFullPath(args[1]));
      var asm=Assembly.LoadFrom(args[0]);
      var career=asm.GetType("HockeyOffice.Career");
      var saves=asm.GetType("HockeyOffice.Saves");
      string path=Path.Combine(args[1],"base.xml"), copy=Path.Combine(args[1],"copy.xml"), t=Path.Combine(args[1],"snapshot.txt");
      Func<string,object> read=file=>saves.GetMethod("Read").Invoke(null,new object[]{file});
      Action<object,string> write=(o,file)=>saves.GetMethod("Write").Invoke(null,new object[]{o,file});
      if(args[2]=="old"){
        if(File.Exists(path) || File.Exists(copy) || File.Exists(t)) throw new IOException("Use an empty directory.");
        dynamic c=career.GetMethod("New",new Type[]{typeof(int)}).Invoke(null,new object[]{0});
        write(c,path);
        File.WriteAllText(t,Snapshot(c));
        Console.WriteLine("base "+c.Players.Count);
      }else{
        if(File.Exists(copy)) throw new IOException("Test copy already exists.");
        var original=File.ReadAllBytes(path);
        string previous=File.ReadAllText(t);
        dynamic c=read(path);
        if(Snapshot(c)!=previous || c.PartialHistory41!=2026 || c.LastAccrual41!=c.Day)throw new Exception("old vs new mismatch");
        write(c,copy);
        c=read(copy);
        if(Snapshot(c)!=previous || !File.ReadAllBytes(path).SequenceEqual(original))throw new Exception("second load vs original");
        Console.WriteLine("Legacy OK. Players "+c.Players.Count+", partial year "+c.PartialHistory41+", last accrual day "+c.LastAccrual41);
      }
      return 0;
    } catch(Exception e){Console.WriteLine(e);return 1;}
 }
}
