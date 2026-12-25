using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Linq;
using HockeyOffice;

namespace Acceptance17
{
    // Only the Windows assembly owns game state. Reflection calls its internal APIs.
    internal static class Read17
    {
        const BindingFlags Flags = BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
        static readonly Dictionary<Type,ILookup<string,MethodInfo>> methods = new Dictionary<Type,ILookup<string,MethodInfo>>();
        internal static Type GameType(string name) => typeof(Career).Assembly.GetType("HockeyOffice."+name,true);
        internal static object Get(object obj,string name)
        {
            var t=obj as Type??obj.GetType();
            var f=t.GetField(name,Flags);
            if(f!=null)return f.GetValue(obj);
            var p=t.GetProperty(name,Flags);
            if(p==null)throw new MissingMemberException(t.Name,name);
            return p.GetValue(obj);
        }
        internal static object Call(object obj,string name,params object[] args)
        {
            var t=obj as Type??obj.GetType();
            if(!methods.TryGetValue(t,out var map))methods[t]=map=t.GetMethods(Flags).ToLookup(m=>m.Name);
            var choices=map[name].Where(m=>{
                var p=m.GetParameters();
                return p.Length>=args.Length && p.Skip(args.Length).All(x=>x.IsOptional) &&
                    p.Take(args.Length).Select((x,i)=>args[i]==null || x.IsOut || x.ParameterType.IsInstanceOfType(args[i])).All(b=>b);
            }).OrderBy(m=>m.GetParameters().Length).ToArray();
            if(choices.Length==0)throw new MissingMethodException(t.Name,name+"/"+args.Length);
            var fn=choices[0];
            var pars=fn.GetParameters();
            if(choices.Length>1 && pars.Length==choices[1].GetParameters().Length)throw new AmbiguousMatchException(t.Name+"."+name);
            return fn.Invoke(obj,pars.Length==args.Length?args:args.Concat(pars.Skip(args.Length).Select(x=>x.DefaultValue)).ToArray());
        }
        internal static IEnumerable<object> Items(object source)=>((IEnumerable)source).Cast<object>();
        static readonly FieldInfo board=typeof(OfficePlan62).GetField("Board17");
        internal static object Mandate(OfficePlan62 plan)=>board?.GetValue(plan);
        internal static IEnumerable<object> BoardState(OfficePlan62 plan)
        {
            var b=Mandate(plan);
            if(b!=null){
                yield return b;
                foreach(var name in new[]{"Additions","Contacts"})
                    foreach(var x in Items(Get(b,name)))yield return x;
            }
            if(board!=null)foreach(var x in Items(Get(plan,"History17")))yield return x;
        }
        internal static Career Start(int team,int seed)=> (Career)Call(typeof(Career),"NewOffice31",team,seed,true,false);
        internal static long Cash17(Career c,int t)=>c.Cash[t]*1000000L+c.Accounts[t].Remainder;
    }
}
