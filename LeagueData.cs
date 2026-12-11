using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Globalization;
using System.Collections.Generic;

namespace HockeyOffice
{
    internal static class LeagueData
    {
        internal static string[][] ReadRows(string name)
        {
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            using(var reader=stream==null?File.OpenText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,name)):new StreamReader(stream))
                return reader.ReadToEnd().Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries).Skip(1).Select(l=>l.Split(';')).ToArray();
        }
        internal static readonly string[][] Teams=ReadRows("LeagueClubs.csv");
        static readonly Dictionary<string,string[]> Evidence=ReadRows("PlayerEvidence.csv").ToDictionary(r=>r[0]);
        internal static int[] Extend(int[] original,int value)
        {return original.Concat(Enumerable.Repeat(value,Teams.Length-original.Length)).ToArray();}
        internal static double Number(string s){return double.Parse(s,CultureInfo.InvariantCulture);}
        internal static double Distance(int team,int other)
        {
            double rad=Math.PI/180;
            double lat1=Number(Teams[team][2])*rad,lat2=Number(Teams[other][2])*rad;
            double lon=(Number(Teams[team][3])-Number(Teams[other][3]))*rad;
            return 6371*Math.Acos(Math.Min(1,Math.Max(-1,Math.Sin(lat1)*Math.Sin(lat2)+Math.Cos(lat1)*Math.Cos(lat2)*Math.Cos(lon))));
        }
        internal static void Rate(Player p)
        {
            string[] r;
            if(!Evidence.TryGetValue(p.Id,out r))return;
            if(p.BirthYear==0 && int.Parse(r[4])>0)p.BirthYear=2026-int.Parse(r[4]);
            if(r.Length>7 && r[7].Length>0)p.Source=r[7]+" Оклад и навыки игровые.";
            ApplySeason(p,r);
        }
        internal static void ApplySeason(Player p,string[] r)
        {
            int n=(int)Number(r[1]);if(n==0)return;
            double a=Number(r[2]),b=Number(r[3]);
            // Regress short samples toward positional priors. Keep unobserved skills at the scouting estimate.
            Func<int,double,int> blend=(old,target)=>(int)Math.Round(Math.Min(96,Math.Max(55,.46*old+.54*target)));
            if(p.Position=="Вратарь"){
                if(a<50||a>100)return;
                double saves=(n*a+12*91.5)/(n+12);
                foreach(int i in new[]{1,3,4})p.Attributes[i]=blend(p.Attributes[i],79+(saves-91.5)*3.2);
            }else{
                bool defence=p.Position=="Защитник";double g=defence?.065:.20,ass=defence?.21:.27;
                p.Attributes[1]=blend(p.Attributes[1],78+35*((a+12*g)/(n+12)-g));
                p.Attributes[2]=blend(p.Attributes[2],78+28*((b+12*ass)/(n+12)-ass));
            }
            p.Overall=People.Rating(p.Position,p.Attributes);p.Ceiling=Math.Max(p.Overall,p.Ceiling);
        }
    }
}