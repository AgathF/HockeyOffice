using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Globalization;
using System.Threading;
using HockeyOffice;

internal static partial class Finance14
{
    const string Inputs="artifacts/finance14-inputs";
    static string root;
    static void Check(bool ok,string text)
    {
        if(!ok)throw new InvalidDataException(text);
    }
    static string Slot(string key)=>Path.Combine(root,key+".xml");
    static Career Copy(string key)=>Saves.Read(Path.Combine(Inputs,key+".xml"));
    static Career Save(Career c,string key)
    {
        c.Validate65();
        Saves.Write(c,Slot(key));
        var saved=Saves.Read(Slot(key));
        saved.Validate65();
        return saved;
    }
    [STAThread] static int Main(string[] args)
    {
        try
        {
            Thread.CurrentThread.CurrentCulture=CultureInfo.InvariantCulture;
            Console.OutputEncoding=Encoding.UTF8;
            root=Directory.CreateDirectory("artifacts/finance14-"+Guid.NewGuid().ToString("N")).FullName;
            Console.WriteLine(root);
            Environment.SetEnvironmentVariable("HOCKEY_HOME",root);
            Environment.SetEnvironmentVariable("HOCKEY_FINANCE_RC10",null);
            if(args.Contains("unit"))Unit();
            if(args.Contains("short"))Short();
            if(args.Contains("path"))SalePath();
            if(args.Contains("fixed"))
            {
                using(var output=File.CreateText(Path.Combine(Inputs,"new.csv")))
                {
                    output.WriteLine("id,year,slot,parent,oldPlan,plan,received,oldFarm,farm,extra,aid,due,paid,debt,peak,cash,reserved");
                    string[] ids={"K1","K2","K3","V1","V2","V3","N2"};
                    int[] teams={0,1,6,24,30,34,58};
                    for(int i=0;i<ids.Length;i++)
                    {
                        var world=Career.NewOffice31(teams[i],42191,true);
                        world.Fixed14(Path.Combine(Inputs,ids[i]),ids[i],output);
                    }
                }
            }
            return 0;
        }catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
}
