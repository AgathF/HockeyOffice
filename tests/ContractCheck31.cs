using System;
using System.IO;
using System.Linq;
using System.Text;
using HockeyOffice;

internal static class ContractCheck31
{
    static void Check(bool ok,string why){ if(!ok) throw new InvalidDataException(why); }
    public static void Main()
    {
        var c=Career.New(0,42191);
        string skater=c.Players.First(x=>x.Position=="Нападающий").Id;
        string goalie=c.Players.First(x=>x.Position=="Вратарь").Id;
        string k=",2026/27,2026-08-01,";
        string a=skater+k,b=goalie+k;
        string positions=a+"3,2,1,,0,,R,\n"+b+",,,,,3,,L";
        string estimates=a+"skating,1,prior,low,group\n"+a+"passing,99,estimated,medium,group\n"+b+"g_glove,75,observed,high,video";
        string sources="group,2025/26,2026-07-14,day,\"calc, inputs\",\"sample\nmodel\"\nvideo,2025/26,2026-02-02,day,test,example";
        string root=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),Wire.NewId())).FullName;
        int valid=0,invalid=0;
        Action<string,string,string,string,bool> test=(mode,p,s,r,pass)=>{
            var dir=Directory.CreateDirectory(Path.Combine(root,mode)).FullName;
            File.WriteAllText(Path.Combine(dir,"position-fit.csv"),Import31.Positions+"\n"+p+"\n",Encoding.UTF8);
            File.WriteAllText(Path.Combine(dir,"skills-start.csv"),Import31.Skills+"\n"+s+"\n");
            File.WriteAllText(Path.Combine(dir,"sources.csv"),Import31.Sources+"\n"+r+"\n");
            var stage=new Import31(c,mode);
            stage.Package(dir);
            Check((stage.Issues.Count==0)==pass,"preflight "+mode+" "+p+" "+s+" "+String.Join("/",stage.Issues));
            if(pass)
            {
                valid++;
                Check(stage.Diff.Count(d=>d.Contains(",same,") || d.Contains(",proposed,"))==3,"skill differences");
                Check(stage.Estimates.Count==3 && stage.Staged[skater][6]=="" && stage.Staged[skater][7]=="0","empty vs 0");
                Check(stage.Evidence["group"][4]=="calc, inputs" && stage.Evidence["group"][5].Contains("\n"),"quoted CSV");
            }
            else invalid++;
        };
        var original=Wire.Hash(Wire.Json().Serialize(c.FindPro(skater).Profile31));
        test("strict",positions,estimates,sources,true);
        test("strict",positions,estimates,sources.Replace("2026-07-14","2026-07-31"),true);
        test("strict",positions,estimates,sources.Replace("2026-07-14","2026-08-01"),false);
        test("archive",positions,estimates,sources.Replace("2026-07-14","2026-08-01"),false);
        string archived=sources.Replace("2026-07-14,day",",season");
        test("archive",positions,estimates,archived,true);
        test("strict",positions,estimates,archived,false);
        foreach(var p in new[]{positions+"\n"+positions,positions.Replace(skater,skater.ToUpperInvariant()),
            positions.Replace("3,2,1","4,2,1"),positions.Replace(",R,",",X,"),positions.Replace(",R,",",R,L"),
            positions.Replace(",2,1,",",,1,").Replace("2026-08-01","2026-08-02"),
            positions.Replace("2026/27","2025/26"),positions.Replace("3,2,1","-1,2,1"),
            positions+"\n"+Skills31.Hold+k+",,,,,3,,L",positions.Replace(",R,",",,L")})
            test("strict",p,estimates,sources,false);
        foreach(var s in new[]{estimates.Replace("prior","raw"),estimates.Replace("low","unknown"),
            estimates.Replace("g_glove","skating"),estimates.Replace("prior,low,group","prior,low,no_id"),
            estimates.Replace("skating","Speed"),estimates.Replace("skating,1","skating,0"),
            estimates.Replace(",99,",",100,"),estimates.Replace(",99,",",75.0,"),estimates+"\n"+estimates})
            test("strict",positions,s,sources,false);
        foreach(var r in new[]{sources.Replace("2026-02-02","2026-08-02"),sources.Replace("2025/26","2026/29"),
            sources.Replace(",test,",",,"),sources+"\n"+sources,archived.Replace("2025/26","2026/27")})
            test("archive",positions,estimates,r,false);
        var strict=Path.Combine(root,"strict");
        File.AppendAllText(Path.Combine(strict,"skills-start.csv"),"a");
        File.WriteAllBytes(Path.Combine(strict,"sources.csv"),new byte[]{0xff,0x89});
        var bad=new Import31(c,"strict");bad.Package(strict);
        Check(bad.Issues.Count>=2,"all errors before mutation");
        var wrong=new Import31(c,"archive");wrong.Package(strict);Check(wrong.Issues.Count!=0,"mode");
        Check(Wire.Hash(Wire.Json().Serialize(c.FindPro(skater).Profile31))==original,"preflight mutated career");
        Console.WriteLine("PASS synthetic CSV outside release, valid={0} rejected={1} + invalid UTF-8, multiple errors, mode isolation, no writes to save",valid,invalid);
    }
}
