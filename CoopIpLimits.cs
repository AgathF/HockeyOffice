using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

namespace HockeyOffice
{
    internal sealed class IpLimits
    {
        readonly Stopwatch clock=Stopwatch.StartNew();
        readonly Queue<Tuple<long,string>> recent=new Queue<Tuple<long,string>>();
        readonly Dictionary<int,Queue<long>> calls=new Dictionary<int,Queue<long>>();

        // A small bounded window. Addresses are used in memory only.
        internal bool Accept(string source)
        {
            lock(recent)
            {
                long now=clock.ElapsedMilliseconds;
                while(recent.Count>0 && now-recent.Peek().Item1>=60000)recent.Dequeue();
                if(recent.Count>=48 || recent.Count(x=>x.Item2==source)>=12)return false;
                recent.Enqueue(Tuple.Create(now,source));
                return true;
            }
        }
        internal bool Request(int slot)
        {
            lock(calls)
            {
                long now=clock.ElapsedMilliseconds;
                Queue<long> queue;
                if(!calls.TryGetValue(slot,out queue))calls[slot]=queue=new Queue<long>();
                while(queue.Count>0 && now-queue.Peek()>=5000)queue.Dequeue();
                if(queue.Count>=60)return false;
                queue.Enqueue(now);
                return true;
            }
        }
    }

    internal static class IpQuery
    {
        static InvalidDataException Bad() {return new InvalidDataException("Некорректный запрос.");}

        // Count field separators outside strings. A duplicate property would
        // otherwise be silently collapsed by JavaScriptSerializer.
        static int Separators(string value)
        {
            bool quoted=false;
            int fields=0;
            for(int i=0;i<value.Length;i++)
            {
                char c=value[i];
                if(quoted && c=='\\'){i++;continue;}
                if(c=='"')quoted=!quoted;
                else if(!quoted && c==':')fields++;
                else if(!quoted && (c=='\''))throw Bad();
            }
            return fields;
        }
        static int Check(object raw,Type type)
        {
            var fields=raw as IDictionary<string,object>;
            if(fields==null || (type==typeof(Query) && (!fields.ContainsKey("Protocol") || !fields.ContainsKey("Client11"))))throw Bad();
            int count=fields.Count;
            foreach(var pair in fields)
            {
                var field=type.GetField(pair.Key);
                if(field==null)throw Bad();
                var t=field.FieldType;
                object v=pair.Value;
                if(v==null && !t.IsValueType)continue;
                if(t==typeof(Order)){count+=Check(v,t);continue;}
                if(t==typeof(string[]))
                {
                    if(!(v is object[] ids) || ids.Length>40 || ids.Any(id=>!Rules23.Token(id as string)))throw Bad();
                    continue;
                }
                if(t==typeof(long) && v is int)continue;
                if(v==null || t!=v.GetType())throw Bad();
                if(v is string s && (s.Length>128 || s.Any(char.IsControl)))throw Bad();
            }
            return count;
        }
        internal static Query Parse(JavaScriptSerializer json,string message)
        {
            int fields=Separators(message);
            var obj=json.DeserializeObject(message);
            if(Check(obj,typeof(Query))!=fields)throw Bad();
            var q=json.ConvertToType<Query>(obj);
            if(!Rules23.Valid(q))throw Bad();
            return q;
        }
    }
}
