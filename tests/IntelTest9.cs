using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Collections.Generic;
using System.Xml.Serialization;

namespace HockeyOffice
{
    internal static class IntelTest9
    {
        static void Check(bool success,string label)
        {
            if(!success)throw new InvalidDataException(label);
        }

        static readonly string[] Roles={"Нападающий","Защитник","Вратарь"};
        static readonly List<string> Csv=new List<string>{"cohort,department,visit,n,mae,average_span,coverage,skill_mae,skill_span,skill_coverage,average_days"};

        sealed class Result
        {
            public int N,Hit,Span,K,HitK,SpanK;
            public double Error,SkillError,Days;
            public void Add(Career c,int t,Player p)
            {
                var shot=c.IntelSlice9(t,p);
                int estimated=c.Estimate9(t,p);
                c.Band9(t,p,out int low,out int high);
                Check(low<high && low>=1 && high<=99 && low<=estimated && estimated<=high &&
                    shot.RatingLow36==low && shot.RatingHigh36==high,"rating projection");
                if(p.Overall>=low && p.Overall<=high)Hit++;
                Error+=Math.Abs(p.Overall-estimated);
                Span+=high-low;
                N++;
                for(int i=0;i<shot.Min.Length;i++)
                {
                    int value=p.Profile31.Points[i],lo=shot.Min[i],hi=shot.Max[i];
                    Check(lo<hi && hi<=99 && lo>=1,"skill interval");
                    if(value>=lo && value<=hi)HitK++;
                    SkillError+=Math.Abs(value-(lo+hi)*.5);
                    SpanK+=hi-lo;
                    K++;
                }
            }
            public void Write(string group,int department,int visit)
            {
                string row=string.Format("{0},{1},{2},{3},{4:F3},{5:F3},{6:F4},{7:F3},{8:F3},{9:F4},{10:F3}",
                    group,department,visit,N,Error/N,(double)Span/N,(double)Hit/N,SkillError/K,(double)SpanK/K,
                    (double)HitK/K,Days/N);
                Csv.Add(row);
                Console.WriteLine(row);
            }
        }

        static Player Prospect(int i,int seed)
        {
            var p=Rookies84.Unsigned("intel-test-"+i,"Тест",Roles[i%3],2009-i%18);
            GeneratedSkills342.Create(p,1,55+i%34,new Random(seed+i));
            p.Ceiling=Math.Max(88,p.Overall);
            p.Team=-1;
            return p;
        }

        static void Accuracy()
        {
            foreach(int seed in new[]{5126,9127,20261226})
            {
                var c=new Career{SeasonYear=2026,Day=1,BargainingSeed=seed,Club=0};
                var cohort=Enumerable.Range(1,1000).Select(i=>Prospect(i,seed)).ToArray();
                var results=new Result[2,4];
                var before=cohort.Select(p=>Convert.ToBase64String(p.Profile31.Points)).ToArray();
                var open=new Result();
                foreach(var p in cohort){c.PublicIntel9(p);open.Add(c,-1,p);}
                open.Write("generated-"+seed,-1,0);
                for(int level=0;level<=3;level+=3)
                {
                    var office=c.OfficeIntel9(0);
                    office.Year=c.SeasonYear;office.Level=level;
                    foreach(var p in cohort)p.Sights9=null;
                    for(int i=0;i<4;i++)
                    {
                        c.Day=10+i*18;
                        var r=results[level/3,i]=new Result();
                        foreach(var p in cohort)
                        {
                            r.Days+=c.PlanV2(p,ScoutProfile.Market[2],false).Days;
                            c.LearnClub9(0,p,2);
                            r.Add(c,0,p);
                            c.LearnClub9(0,p,3);
                            Check(p.Sights9.Single().N==i+1,"same day replay");
                        }
                        r.Write("generated-"+seed,level,i+1);
                    }
                }
                for(int level=0;level<=3;level+=3)
                {
                    c.OfficeIntel9(0).Level=level;
                    var studies=new Result[2];
                    for(int i=0;i<2;i++)
                    {
                        bool deep=i==1;
                        var r=studies[i]=new Result();
                        var scout=ScoutProfile.Market[2];
                        foreach(var p in cohort)
                        {
                            p.Sights9=null;
                            c.Day=10;
                            var plan=c.PlanV2(p,scout,deep);
                            r.Days+=plan.Days;
                            var job=new Report{Author=scout.Name,PlayerId=p.Id,ReadyDay=plan.ReadyDay,StartedDay=plan.StartDay,
                                Cost36=plan.Cost,Deep36=deep,Span=plan.Width,FutureWidth36=plan.FutureWidth};
                            c.Day=plan.ReadyDay;
                            c.Observe31(p,job);
                            c.Observe31(p,job);
                            Check(p.Sights9.Single().N==1 && job.Scan31.FutureLow>0 && job.Scan31.FutureWidth>=5 &&
                                job.Scan31.FutureLow+job.Scan31.FutureWidth<=100 && plan.Cost==(deep?1:0),"individual forecast");
                            r.Add(c,0,p);
                        }
                        r.Write((deep?"individual-deep-":"individual-standard-")+seed,level,1);
                    }
                    Check(studies[1].Error<studies[0].Error && studies[1].Span<studies[0].Span &&
                        studies[1].Days>studies[0].Days,"individual depth");
                }
                Check(cohort.Select(p=>Convert.ToBase64String(p.Profile31.Points)).SequenceEqual(before),"observer effect");
                for(int j=0;j<=1;j++)
                {
                    var a=results[j,0];
                    var b=results[j,3];
                    Check(a.Error<open.Error && b.Error<a.Error && b.SkillError<a.SkillError &&
                        b.Span<a.Span && b.Hit>.75*b.N && b.HitK>.75*b.K,"repeat accuracy");
                }
                Check(results[1,0].Days<results[0,0].Days && results[1,0].Error<results[0,0].Error &&
                    results[1,3].Error<results[0,3].Error,"department effect");
            }
        }

        static string Visible(Career c,Player p)
        {
            var card=c.View31(p);
            Check(c.OwnNow27(p)?PrivacyDesk9Test.Exact(card,p):PrivacyDesk9Test.Intervals(card),"skill permissions");
            foreach(var role in Skills31.Roles.Where(x=>x.Applies344(p.Position)))
                Check(Visible31.Display(Visible31.RoleBand(card,role)).Contains("–")!=c.OwnNow27(p),"role permissions");
            var json=Wire.Json().Serialize(card);
            Check(new[]{"Press9","Sights9","Ceiling","Profile31","Pace9","Mature9","PeakAge","Origin341"}.All(k=>!json.Contains(k)),"private fields");
            return json+"|"+c.Rating36(p)+"|"+c.MarketRating36(c.Club,p)+"|"+
                string.Join(",",Enumerable.Range(0,6).Select(i=>c.Attribute9(c.Club,p,i)));
        }

        static void Activity()
        {
            var c=new Career{SeasonYear=2026,Day=1,BargainingSeed=5126,Club=0};
            var p=Prospect(1000,5126);
            p.Team=0;
            c.Players.Add(p);
            int neutral=c.Estimate9(0,p);
            int truth=p.Overall;
            p.Overall=2;
            Check(c.Estimate9(0,p)==neutral,"cold profile");
            p.Overall=truth;
            c.KnowDay9();
            var log=p.Log33(2026);
            c.Day=17;
            log.LastRest=16;
            log.Practices++;
            c.KnowDay9();
            Check(p.Sights9.Single().N==2,"practice");
            c.Day=36;log.LastRest=35;
            c.KnowDay9();
            Check(p.Sights9.Single().N==2,"rest is not evidence");
            c.Day=37;
            p.Team=2;
            p.ClubEntryDay=c.Day;
            c.KnowDay9();
            c.Day=41;
            log.LastRest=40;
            c.KnowDay9();
            Check(c.IntelAge9(2,p)==-1,"new club without practice");
            c.Day=42;
            log.LastGame=41;
            log.Appearances=1;
            c.KnowDay9();
            Check(c.IntelAge9(2,p)==0 && c.IntelAge9(0,p)==25,"new practice after move");
            c.Day=192;
            c.KnowDay9();
            Check(p.PressDay9==1,"public clock");
            c.Day=193;log.LastGame=192;log.Appearances=8;
            c.KnowDay9();
            Check(p.PressDay9==193 && c.IntelAge9(2,p)==0,"renewed public sample");
            Check(c.PriorBand9(2,p,out int date,out int lo,out int hi) && date==42 && hi>lo,"history");
            var snapshot=(byte[])p.Press9.Clone();
            c.KnowDay9();
            Check(snapshot.SequenceEqual(p.Press9),"same-day renewal");
            Console.WriteLine("PASS cold profile / actual practice / no credit for rest / public event / prior band");
        }

        static void Computer(Career c,Player p)
        {
            int club=3;
            foreach(var t in c.Playing16.Where(i=>!c.Managed(i)))
            {
                var old=c.AiScouts36.FirstOrDefault(x=>x.Club==t);
                if(old==null)c.AiScouts36.Add(new AiDesk36{Club=t,NextReview=c.Day+50});
                else old.NextReview=c.Day+50;
            }
            var desk=c.AiScouts36.First(x=>x.Club==club);
            var report=new Report{ReadyDay=c.Day+1,StartedDay=c.Day-2,PlayerId=p.Id,Span=9,
                Author=ScoutProfile.Market[2].Name,FutureWidth36=12};
            desk.Reports.Add(report);
            int manager=c.Estimate9(0,p);
            c.ScoutAiDay36();
            Check(c.IntelAge9(club,p)==-1 && report.Scan31==null,"AI pending");
            c.Day++;
            c.ScoutAiDay36();
            c.ScoutAiDay36();
            c.Band9(club,p,out int lo,out int hi);
            Check(c.Club==0 && !c.Reports.Contains(report) && manager==c.Estimate9(0,p) &&
                p.Sights9.Single(x=>x.T==club).N==1 && c.AiReport36(club,p)==report &&
                report.Scan31.RatingLow36==lo && report.Scan31.RatingHigh36==hi &&
                c.MarketRating36(club,p)==c.Estimate9(club,p),"computer desk");
            Console.WriteLine("PASS one AI report on completion / private context restored");
        }

        static void Events()
        {
            var c=Career.NewOffice31(0,5126,solo73:true);
            c.KnowDay9();
            c.CheckIntel9();
            var own=new Result();
            var pub=new Result();
            foreach(var player in c.Everyone31().Where(x=>x.Team>=0 && !x.Retired && x.Profile31!=null))
            {
                own.Add(c,player.Team,player);
                pub.Add(c,-1,player);
            }
            pub.Write("opening-public",-1,0);
            own.Write("opening-owner",0,1);
            Check(own.Error<pub.Error && own.Span<pub.Span,"owner advantage");

            var p=c.Players.First(x=>x.Team==0 && !x.Retired && !x.Relief && !x.InSystem && x.Profile31!=null);
            var rival=c.Players.First(x=>x.Team==1 && !x.Relief && !x.Retired && !x.InSystem && x.Profile31!=null);
            string start=Visible(c,p);
            int original=p.Overall,limit=p.Ceiling;
            double learning=p.Pace9;
            byte[] truePoints=p.Profile31.Points;
            int[] attrs=p.Attributes;
            p.Profile31.Points=Enumerable.Repeat((byte)12,truePoints.Length).ToArray();
            p.Attributes=Enumerable.Repeat(12,6).ToArray();
            p.Overall=12;p.Ceiling=97;p.Pace9=2;
            c.KnowDay9();
            Check(start!=Visible(c,p) && c.Rating36(p)=="12","live update for owner");
            p.Overall=original;p.Ceiling=limit;p.Pace9=learning;p.Profile31.Points=truePoints;p.Attributes=attrs;
            var scout=ScoutProfile.Market.FirstOrDefault(x=>c.EmployedThrough(x)>c.Day+30);
            if(scout==null){scout=ScoutProfile.Market[0];c.Hire(scout);}
            Check(c.AssignmentIssue(p,scout,false)==null,"own inquiry "+c.AssignmentIssue(p,scout,false));
            c.Assign(p,scout,false);
            var order=c.PendingV2(p);
            Check(order!=null && Visible(c,p).Contains("отчёт к") && c.AssignmentIssue(p,scout,false)!=null,"pending");
            int observations=p.Sights9.Single(x=>x.T==0).N;
            c.Day=order.ReadyDay-1;
            c.ScoutMorning36();
            Check(order.Scan31==null,"premature");
            c.Day=order.ReadyDay;
            c.KnowDay9();
            c.ScoutMorning36();
            c.ScoutMorning36();
            Check(order.Scan31?.Intel9==true && p.Sights9.Single(x=>x.T==0).N==observations+1 &&
                order.Scan31.FutureLow>0 && c.AssignmentIssue(p,scout,false)!=null,"single paid report");
            var xml=new XmlSerializer(typeof(Player));
            Player copy;
            using(var f=new MemoryStream())
            {
                xml.Serialize(f,p);
                f.Position=0;
                copy=(Player)xml.Deserialize(f);
            }
            c.Day+=15;
            c.LearnClub9(0,p,0);
            c.LearnClub9(0,copy,0);
            Check(copy.Sights9.Single(x=>x.T==0).V.SequenceEqual(p.Sights9.Single(x=>x.T==0).V),"reload");
            Computer(c,rival);
            string his=Visible(c,rival);
            c.LearnClub9(2,rival,3);
            Check(his==Visible(c,rival) && c.IntelAge9(0,rival)==-1 && c.IntelAge9(2,rival)==0,"cross club");
            c.LearnClub9(0,rival,2);
            Check(!rival.Sights9.Single(x=>x.T==0).V.SequenceEqual(rival.Sights9.Single(x=>x.T==2).V),"distinct opinions");
            var pre=c.Estimate9(0,rival);
            c.Band9(0,rival,out int a,out int b);
            rival.Team=0;
            rival.ClubEntryDay=c.Day;
            c.Acquired36(rival,0);
            c.Band9(0,rival,out int x1,out int x2);
            Check(pre==c.Estimate9(0,rival) && x2-x1>=b-a && c.Rating36(rival)==rival.Overall.ToString(),"transfer");
            rival.Role="test-change";
            rival.ReturnDay=c.Day+14;
            c.Band9(0,rival,out int y1,out int y2);
            Check(y2-y1>x2-x1,"risk widening");
            c.Day+=182;
            rival.ReturnDay=0;
            c.Band9(0,rival,out int z1,out int z2);
            Check(z2-z1>x2-x1,"stale");
            var legacy=ScoutSlice31.Make(rival,c.Day,0,1);
            legacy.Intel9=false;
            legacy.Migrated=false;
            legacy.Min=legacy.Max=(byte[])rival.Profile31.Points.Clone();
            legacy.RatingLow36=legacy.RatingHigh36=(byte)rival.Overall;
            var previous=new Report{Author=scout.Name,PlayerId=rival.Id,ReadyDay=c.Day,Scan31=legacy};
            c.Reports.Add(previous);
            c.ReportProfiles31(false);
            c.ReportProfiles31(false);
            Check(previous.Scan31.Migrated && previous.Scan31.Min[0]<previous.Scan31.Max[0] &&
                c.LeadingV2(rival,true)==null,"old exact report");
            Console.WriteLine("PASS hidden changes, assignment, stale, role, injury, XML, transfer, migration, privacy");
        }

        [STAThread] public static void Main(string[] args)
        {
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            Accuracy();
            Activity();
            Events();
            if(args.Length>0)File.WriteAllLines(args[0],Csv);
        }
    }
}
