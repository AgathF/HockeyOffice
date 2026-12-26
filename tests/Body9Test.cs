using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    internal static class Body9Test
    {
        static void Check(bool ok,string reason)
        {
            if(!ok)throw new InvalidDataException("G9.2 body · "+reason);
        }

        static Player Make(string id,string position,int mature)
        {
            var p=new Player { Id=id, Position=position, BirthYear=2010, Mature9=mature,
                NaturalFitness=75, Attributes=Enumerable.Repeat(70,6).ToArray() };
            p.Birth9(true);
            p.Learn9(9127);
            return p;
        }

        static Player SaveLoad(Player p)
        {
            var xml=new XmlSerializer(typeof(Player));
            using(var s=new MemoryStream())
            {
                xml.Serialize(s,p);
                s.Position=0;
                return (Player)xml.Deserialize(s);
            }
        }

        static void Cases(string dir)
        {
            var c=Career.New(0,5126,true);
            int measured=0,all=0;
            foreach(var p in c.Players.Concat(c.Farm).Concat(c.Independent41).Concat(c.Reserve82).Concat(c.Youth41))
            {
                int h=p.HeightCm, kg=p.BaseWeightKg;
                double before=p.WeightKg;
                p.Body9(2026,false,true);
                p.PreparePhysique();
                p.Body9(2026,true);
                Check(p.HeightCm==h && p.BaseWeightKg==kg && p.WeightKg==before,"opening size changed");
                if(p.HasMeasurements && p.BirthYear>0)
                {
                    Check(p.MeasuredCm9==h && p.MeasuredKg9==kg && p.MeasuredAt9==0,"undated observation");
                    if(p.VerifiedSize41 && p.Profile31?.Origin341!=null)
                        Check(Math.Abs(p.Body.Strength-.86*p.MuscleChangeKg)<.00001,"no second credit for measured frame");
                    measured++;
                }
                all++;
            }
            Check(measured>2500,"opening census");
            Console.WriteLine("Opening · {0} checked, {1} observed",all,measured);

            var known=Make("record","Нападающий",23);
            known.HeightCm=177; known.BaseWeightKg=72; known.VerifiedSize41=true;
            known.MeasuredAt9=20260713;
            known.Body9(2026);
            Check(known.BodyHistory9().Contains("13.07.2026"),"timestamp");
            var restored=SaveLoad(known);
            for(int y=2027;y<=2040;y++)
            {
                restored.Team=y%2==0?55:1;
                restored.Body9(y,true);
                restored.Body9(y);
                restored.PreparePhysique();
            }
            known.Body9(2040);
            Check(known.WeightKg==restored.WeightKg && known.HeightCm==restored.HeightCm &&
                restored.MeasuredCm9==177 && restored.MeasuredKg9==72 && restored.MeasuredAt9==20260713 &&
                restored.BodyLabel9.Contains("модель"),"transition and observation");
            var altered=SaveLoad(restored);
            altered.Body9(2038);
            Check(altered.HeightCm==restored.HeightCm && altered.WeightKg==restored.WeightKg,"stale update");
            int lateGrowth=0;
            for(int i=0;i<200;i++)
            {
                var early=Make("timing-"+i,"Нападающий",17);
                var late=Make(early.Id,early.Position,23);
                early.Body9(2029); late.Body9(2029);
                int h=early.HeightCm, lower=late.HeightCm;
                early.Body9(2033); late.Body9(2033);
                Check(h==early.HeightCm && late.HeightCm==h,"same frame, different timing");
                if(late.HeightCm>lower)lateGrowth++;
                late.Body9(2050);
                Check(h==late.HeightCm,"adult height");
            }
            Check(lateGrowth>100,"late spurt");
            var injured=Make("injury","Защитник",20);
            injured.Body9(2027);
            for(int i=0;i<60;i++)injured.ConditionBody(false,true,0);
            var prior=injured.Body;
            double muscle=injured.MuscleChangeKg, fat=injured.FatChangeKg;
            Check(fat>0 && muscle<0,"injured");
            injured.Body9(2028);
            Check(injured.MuscleChangeKg==muscle && injured.FatChangeKg==fat,"growth separate from conditioning");
            for(int i=0;i<120;i++)injured.ConditionBody(i%3==0,false,2);
            Check(injured.MuscleChangeKg>muscle && injured.FatChangeKg<fat &&
                injured.Body.Load<prior.Load && injured.Body.Acceleration>prior.Acceleration,"return");
            var rows=new List<string>{"position,height,kg,strength,reach_m,acceleration,load,coverage"};
            foreach(string role in new[]{"Нападающий","Вратарь"})
            {
                var p=Make("match",role,20);
                p.Profile31=new PlayerProfileV1();
                BodyEffect Effect(int cm,int kg)
                {
                    p.HeightCm=cm;p.BaseWeightKg=kg;
                    var effect=p.Body;
                    rows.Add(string.Join(",",new[]{role=="Вратарь"?"G":"F",cm.ToString(),kg.ToString(),N(effect.Strength),
                        N(effect.Reach),N(effect.Acceleration),N(effect.Load),N(effect.Coverage)}));
                    return effect;
                }
                var small=Effect(170,68);
                var tall=Effect(197,68);
                var heavy=Effect(197,102);
                Check(heavy.Strength>tall.Strength && heavy.Load>tall.Load && heavy.Acceleration<tall.Acceleration &&
                    small.Acceleration>heavy.Acceleration && heavy.Strength-small.Strength<2,
                    "mass, load, burst and no large static advantage");
                Check(role=="Вратарь"? tall.Coverage>small.Coverage && tall.Reach==0 : tall.Reach>small.Reach &&
                    tall.Coverage==0,"reach or coverage");
                Check(p.Attributes.All(v=>v==70),"no double skill credit");
            }
            File.WriteAllLines(Path.Combine(dir,"effects.csv"),rows);
            Console.WriteLine("PASS timing · late growth {0}/200 · injury {1}/{2} -> {3}/{4}",lateGrowth,
                N(muscle),N(fat),N(injured.MuscleChangeKg),N(injured.FatChangeKg));
        }

        static string N(double n)=>n.ToString("0.####",CultureInfo.InvariantCulture);
        static double Quantile(double[] sorted,double p)
        {
            double ix=(sorted.Length-1)*p;
            int k=(int)ix;
            return sorted[k]+(ix-k)*(sorted[(int)Math.Ceiling(ix)]-sorted[k]);
        }
        static string Stats(IEnumerable<double> observations)
        {
            var a=observations.OrderBy(v=>v).ToArray();
            return string.Join(",",new[]{.05,.5,.95}.Select(q=>N(Quantile(a,q))));
        }
        class Pair
        {
            internal string League,Position,Band;
            internal double H,W,DH,DW;
        }
        static double Corr(Pair[] a)
        {
            double h=a.Average(r=>r.H),w=a.Average(r=>r.W);
            return a.Sum(r=>(r.H-h)*(r.W-w))/Math.Sqrt(a.Sum(r=>(r.H-h)*(r.H-h))*a.Sum(r=>(r.W-w)*(r.W-w)));
        }
        static void Series(string dir)
        {
            var sample=new List<Pair>();
            var hold=File.ReadAllLines("docs/G9-Sample/body-holdout.csv").Skip(1).Select(s=>s.Split(',')).ToArray();
            var rng=new Random(9127);
            foreach(var row in hold.Where(x=>x[1]!="All" && x[2]!="All"))
            {
                var band=row[2].Split('-');
                int from=band.Length==1?30:int.Parse(band[0]), to=band.Length==1?37:int.Parse(band[1]);
                string pos=row[1]=="F"?"Нападающий":row[1]=="G"?"Вратарь":"Защитник";
                for(int i=0;i<80*int.Parse(row[3]);i++)
                {
                    int age=rng.Next(from,to+1);
                    var p=Make("body-series-"+sample.Count,pos,0);
                    p.Body9(2026,row[0]=="NHL");
                    p.Body9(2010+age);
                    var r=new Pair{ League=row[0], Position=row[1], Band=row[2], H=p.HeightCm, W=p.WeightKg };
                    p.Body9(2011+age);
                    r.DH=p.HeightCm-r.H;
                    r.DW=p.WeightKg-r.W;
                    Check(r.DH>=0 && r.DH<=5 && r.DW>=0 && r.DW<=8 && (age<23 || r.DH==0),"growth limits");
                    sample.Add(r);
                }
            }
            Check(sample.Count==867*80 && sample.Any(r=>r.H<170) && sample.Any(r=>r.H>202) &&
                sample.Any(r=>r.W>=110) && sample.Any(r=>r.W<65),"sample and tails");
            var output=new List<string>{"league,position,age,observed_n,obs_cm05,obs_cm50,obs_cm95,obs_kg05,obs_kg50,obs_kg95,obs_r,model_n,cm05,cm50,cm95,kg05,kg50,kg95,r,dh05,dh50,dh95,dw05,dw50,dw95"};
            foreach(var row in hold)
            {
                var a=sample.Where(r=>row[0]==r.League && (row[1]=="All" || row[1]==r.Position) &&
                    (row[2]=="All" || row[2]==r.Band)).ToArray();
                Check(a.Length==80*int.Parse(row[3]),"cell weight");
                double corr=Corr(a);
                string display=string.Join(",",row)+","+a.Length+","+Stats(a.Select(r=>r.H))+","+Stats(a.Select(r=>r.W))+","+
                    N(corr)+","+Stats(a.Select(r=>r.DH))+","+Stats(a.Select(r=>r.DW));
                output.Add(display);
                if(row[1]=="All" && row[2]=="All")
                {
                    Console.WriteLine(display);
                    Check(corr>.4 && corr<.82 && Math.Abs(a.Average(x=>x.H)-double.Parse(row[5],CultureInfo.InvariantCulture))<3 &&
                        Math.Abs(a.Average(x=>x.W)-double.Parse(row[8],CultureInfo.InvariantCulture))<4,"league reference");
                }
            }
            File.WriteAllLines(Path.Combine(dir,"holdout.csv"),output);
            var pairs=new List<Pair>();
            for(int i=0;i<10000;i++)
            {
                var p=Make("repeat-"+i,i%10==0?"Вратарь":i%3==0?"Защитник":"Нападающий",0);
                p.Body9(2028,true);
                var item=new Pair{H=p.HeightCm,W=p.WeightKg};
                p.Body9(2029);
                item.DH=p.HeightCm-item.H; item.DW=p.WeightKg-item.W;
                pairs.Add(item);
            }
            var reference=File.ReadAllLines("docs/G9-Sample/roster-change.csv").Single(s=>s.StartsWith("units_checked,")).Split(',');
            string comparison="WJSS,"+reference[1]+","+string.Join(",",reference.Skip(3));
            string generated="Model,"+pairs.Count+","+pairs.Min(r=>r.DH)+","+Stats(pairs.Select(r=>r.DH))+","+pairs.Max(r=>r.DH)+","+
                pairs.Min(r=>r.DW)+","+Stats(pairs.Select(r=>r.DW))+","+pairs.Max(r=>r.DW);
            File.WriteAllLines(Path.Combine(dir,"changes.csv"),new[]{"source,n,dh_min,dh05,dh50,dh95,dh_max,dw_min,dw05,dw50,dw95,dw_max",comparison,generated});
            Console.WriteLine(comparison+" · "+generated);
        }
        [STAThread] static int Main()
        {
            var dir=Directory.CreateDirectory("artifacts/body9").FullName;
            Environment.SetEnvironmentVariable("HOCKEY_HOME",Directory.CreateDirectory(Path.Combine(dir,Guid.NewGuid().ToString("N"))).FullName);
            Cases(dir);
            Series(dir);
            Console.WriteLine("PASS · Body9");
            return 0;
        }
    }
}
