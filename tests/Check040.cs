using System;
using System.Reflection;
using HockeyOffice;
class TestPrior
{
    [STAThread] public static void Main()
    {
        try {
            typeof(Check).GetMethod("Check040",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,null);
            Console.WriteLine("Check040 PASS");
        }
        catch(TargetInvocationException ex){Console.WriteLine(ex.InnerException); Environment.Exit(7);}
    }
}
