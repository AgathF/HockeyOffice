using System;
using System.IO;
using System.Reflection;
using System.Drawing;
class Profile42
{
    static int Main(string[] args)
    {
        var path = AppDomain.CurrentDomain.BaseDirectory;
        var assembly = Assembly.LoadFrom(Path.Combine(path,"HockeyOffice.exe"));
        var type = assembly.GetType("HockeyOffice.Mammoth9", true);
        var flags = BindingFlags.Static | BindingFlags.NonPublic;
        var method = type.GetMethod("Name",flags);
        var user = (string)method.Invoke(null, new object[]{false});
        var shared = (string)method.Invoke(null, new object[]{true});
        bool tester=args[0]=="Tester";
        const string alias="Варламов И.Т.";
        string expected = tester ? File.ReadAllText(Path.Combine(path,"LocalPlayers","intake-076.txt")).Trim() : alias;
        if(user!=expected || shared!=alias || (tester && expected==alias))return 1;
        using(var image=(Bitmap)type.GetMethod("Headshot",flags).Invoke(null,null)){
            if(tester ? image==null || image.Width!=160 || image.Height!=160 : image!=null)return 2;
        }
        Console.WriteLine("PASS "+args[0]+": actual name policy, portrait, shared alias");
        return 0;
    }
}
