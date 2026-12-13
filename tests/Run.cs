using System;
using System.Linq;
using System.Reflection;
class Run {
 [STAThread] public static void Main(string[] args){
 foreach(string test in args){
 var meth=typeof(Run).Assembly.GetTypes().Single(t=>t.Name==test).GetMethod("Main",BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public);
 Console.WriteLine("Running "+test);try{meth.Invoke(null,meth.GetParameters().Length==0?null:new object[]{new string[0]});}catch(Exception e){Console.WriteLine(e);Environment.ExitCode=1;}}}
}
