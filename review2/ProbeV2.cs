using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using HockeyOffice;

// Compile only in a disposable copy of P1. The original viewer remains unchanged.
internal static class ProbeV2 {
    static void Check(bool ok,string msg) { if(!ok) throw new InvalidDataException(msg); }
    static string Kind(Player p) {
        if(p.Position=="Вратарь") return "G";
        if(p.Position=="Защитник") return "D";
        Check(p.Position=="Нападающий",p.Id+" position "+p.Position);
        return "F";
    }
    static string League(Career c,Player p) {
        if(c.Youth41.Contains(p)) return "MHL";
        if(c.Farm.Contains(p)||c.Independent41.Contains(p)) return "VHL";
        return p.Team<0?"FA":"KHL";
    }
    static string Visible(Career c,Player p,string[] row) {
        // Session membership is essential even on or after the release day.
        if(p==null || p.Id!=row[0] || p.Profile31==null || Kind(p)!=row[1] ||
           !Object.ReferenceEquals(c.FindPro(p.Id),p) || c.OpeningHash31!=null ||
           c.SeasonYear<2026 || (c.SeasonYear==2026 && c.Day<int.Parse(row[2]))) return "?";
        string saved=p.Profile31.Goalie?p.Profile31.Catches:p.Profile31.Shoots;
        return saved=="L" || saved=="R" ? saved : row[3];
    }
    static string Direct(Career c, Player p, string[] row) {
        if(c.OpeningHash31!=null || p==null || p.Profile31==null || p.Id!=row[0] ||
           Kind(p)!=row[1] || row[2]!=(p.Profile31.Goalie?"catches":"shoots") ||
           !c.Everyone31().Any(a=>Object.ReferenceEquals(a,p))) return "?";
        string saved=p.Profile31.Goalie?p.Profile31.Catches:p.Profile31.Shoots;
        return saved=="L" || saved=="R" ? saved : row[3];
    }
    static void CheckDirect(Career c,string path,string stage,List<string> log) {
        var rows=File.ReadAllLines(path).Skip(1).Select(line=>line.Split(',')).ToArray();
        Check(rows.Length==10 && rows.Select(r=>r[0]).Distinct().Count()==10,"ordinary table");
        foreach(var row in rows) {
            var p=c.Everyone31().Single(x=>x.Id==row[0]);
            Check(PublicPositions32.Hand(c,p)=="?" && Direct(c,p,row)==row[3],"direct "+row[0]);
            var invalid=(string[])row.Clone();
            invalid[2]=row[2]=="catches"?"shoots":"catches";
            Check(Direct(c,p,invalid)=="?","wrong field "+row[0]);
            foreach(var mode in new[]{Career.Dated31,Career.Archive31}) {
                c.OpeningHash31=mode;
                Check(Direct(c,p,row)=="?" && PublicPositions32.Hand(c,p)=="?","leak "+row[0]);
            }
            c.OpeningHash31=null;
            log.Add(String.Join(",",stage,row[0],row[2],Direct(c,p,row)));
        }
    }
    static void Inspect(Career c,string path) {
        var lines=new List<string>{"player_id|kind|league|team|year|name|p1|staff|hand"};
        foreach(var p in c.Everyone31().OrderBy(x=>x.Id,StringComparer.Ordinal)) {
            string rec="",staff="",hand="";
            if(c.Players.Contains(p)&&p.Team>=0) {
                c.Club=p.Team;
                var card=c.View31(p);
                rec=PublicPositions32.Recorded(c,p);
                staff=card.Observed.Contains("рекомендует")?"1":"0";
                hand=card.Hand;
                Check((staff=="1")==(Kind(p)!="G" && !PublicPositions32.Rated(rec)),p.Id+" recommendation");
            }
            lines.Add(String.Join("|",p.Id,Kind(p),League(c,p),p.Team.ToString(),p.BirthYear.ToString(),p.Name,rec,staff,hand));
        }
        c.Club=0;
        File.WriteAllLines(path,lines,new UTF8Encoding(false));
    }
    static void AssertDay(Career c,string[][] rows,bool moved,List<string> log,string stage) {
        c.ValidateProfiles31();
        foreach(var r in rows) {
            var id=r[0];var p=c.FindPro(id);bool released=c.Day>=int.Parse(r[2]);
            Check(c.Everyone31().Count(q=>q.Id==id)==(released?1:0),stage+" multiplicity "+id);
            Check((p!=null)==released,stage+" presence "+id);
            var expected=released?r[3]:"?";
            Check(Visible(c,p,r)==expected,stage+" ordinary "+id);
            if(p!=null) {
                Check((p.Team>=0)==moved && Kind(p)==r[1],stage+" team/class "+id);
                Check(PublicPositions32.Hand(c,p)=="?",stage+" P1 "+id);
                Check(Visible(c,AgentData.Create(AgentData.Rows[id]),r)=="?",stage+" outside "+id);
                foreach(var mode in new[]{Career.Dated31,Career.Archive31}) {
                    c.OpeningHash31=mode;
                    Check(Visible(c,p,r)=="?",stage+" history "+id);
                }
                c.OpeningHash31=null;
            }
            log.Add(String.Join(",",c.Day.ToString(),stage,id,p==null?"absent":p.Team<0?"FA":"club",expected));
        }
    }
    public static int Main(string[] args) {
        try {
            var c=Career.New(0,42191);
            Inspect(c,Path.Combine(args[0],"observed.psv"));
            if(args.Length<2) return 0;
            var rows=File.ReadAllLines(args[1]).Skip(1).Select(s=>s.Split(',')).ToArray();
            Check(rows.Length==13 && rows.Select(r=>r[0]).Distinct().Count()==13,"FA table");
            var direct=new List<string>{"stage,player_id,field,visible"};
            CheckDirect(c,args[2],"start",direct);
            var log=new List<string>{"day,stage,player_id,presence,visible"};
            var path=Path.Combine(Path.GetTempPath(),Wire.NewId()+".xml");
            foreach(var day in new[]{0,31,32,33,67,68,69}) {
                c.Day=day;
                if(day==32 || day==68) foreach(var r in rows.Where(r=>int.Parse(r[2])==day)) {
                    var ghost=AgentData.Create(AgentData.Rows[r[0]]);
                    ghost.Initialize31(day);
                    Check(c.FindPro(r[0])==null && Visible(c,ghost,r)=="?","before actual release");
                }
                c.ReleaseAgents040();c.ReleaseAgents040();
                AssertDay(c,rows,false,log,"market");
                Saves.Write(c,path);c=Saves.Read(path);
                AssertDay(c,rows,false,log,"reload");
                if(day==32 || day==68) {
                    var branch=Saves.Read(path);
                    foreach(var r in rows.Where(r=>day>=int.Parse(r[2]))) branch.MovePlayer(branch.FindPro(r[0]),0);
                    branch.ReleaseAgents040();
                    AssertDay(branch,rows,true,log,"move");
                    Saves.Write(branch,path);var copy=Saves.Read(path);
                    AssertDay(copy,rows,true,log,"move_reload");
                }
            }
            CheckDirect(c,args[2],"reload69",direct);
            File.WriteAllLines(Path.Combine(args[0],"direct.csv"),direct,new UTF8Encoding(false));
            File.Delete(path);
            File.WriteAllLines(Path.Combine(args[0],"release.csv"),log,new UTF8Encoding(false));
            Console.WriteLine("PASS 13 agents, 7 days, 2 transfers as groups, 9 reloads, {0} rows",log.Count-1);
            return 0;
        } catch(Exception e) {Console.Error.WriteLine(e);return 1;}
    }
}
