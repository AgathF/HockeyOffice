using System;
using System.IO;
using System.Text;
using System.Xml.Serialization;
using System.Collections.Generic;
using System.Linq;
using HockeyOffice;

// Offline study only. No user slot, settings, networking or default game path.
internal static class OpeningTrial
{
    const string Version="G31-start-v2";
    static readonly XmlSerializer All=new XmlSerializer(typeof(Career));
    static readonly XmlSerializer Unchanged=ProtectedFields();
    static XmlSerializer ProtectedFields()
    {
        var attrs=new XmlAttributeOverrides();
        foreach(var field in new[]{"Map","Shoots","Catches","PositionSource"})
            attrs.Add(typeof(PlayerProfileV1),field,new XmlAttributes {XmlIgnore=true});
        attrs.Add(typeof(Career),"OpeningHash31",new XmlAttributes {XmlIgnore=true});
        return new XmlSerializer(typeof(Career),attrs);
    }
    internal static string Digest(Career c,bool all=true)
    {
        using(var stream=new MemoryStream())
        {
            (all?All:Unchanged).Serialize(stream,c);
            return OpeningControl.Hash(stream.ToArray());
        }
    }
    internal static void Require(bool ok,string message)
    {
        if(!ok) throw new InvalidDataException(message);
    }
    static void Reject(Action work)
    {
        try { work(); } catch(InvalidDataException) { return; }
        throw new Exception("Invalid trial accepted");
    }
    static string Merge(string old,string incoming)
    {
        return string.IsNullOrEmpty(incoming) || incoming=="?" ? old : incoming;
    }
    static string MergeMap(string old,string fields)
    {
        var value=old.ToCharArray();
        for(int i=0;i<6;i++) if(fields[i]!='?') value[i]=fields[i];
        return new string(value);
    }

    // Only called on disposable, newly created careers in this executable.
    // SHA pins all 2,474 IDs, classes and filtered cells, including all blanks.
    static void Apply(Career c,string version,string mode,byte[] data,Action afterWrite=null)
    {
        string digest=OpeningControl.Hash(data);
        Require(version==Version && ((mode=="strict" && digest==Career.StrictV2) ||
            (mode=="archive" && digest==Career.ArchiveV2)), "snapshot or mode");
        Require(c.Day==0 && c.SeasonYear==2026 && c.Room==null,"not an offline day-zero career");
        c.ValidateProfiles31();
        var rows=Encoding.UTF8.GetString(data).Split(new[]{'\n'},StringSplitOptions.RemoveEmptyEntries);
        Require(rows.Length==2475 && rows[0]=="HO31|"+version+"|"+mode+"|2026/27|2026-08-01","header");
        var roster=c.Everyone31().ToDictionary(p=>p.Id,StringComparer.Ordinal);
        Require(roster.Count==2504 && (c.OpeningHash31==null || c.OpeningHash31==digest),"mixed snapshots");
        string source=version+"/"+mode;
        var changes=new List<Action>();
        var undo=new List<Action>();
        foreach(var line in rows.Skip(1))
        {
            var r=line.Split('|');
            Player p;
            if(!roster.TryGetValue(r[0],out p) || p.Profile31==null || r[1]!=OpeningControl.Kind(p))
                throw new InvalidDataException("missing ID or incompatible class "+r[0]);
            string fields=r[2];
            if(fields=="????????") continue;
            var v=p.Profile31;
            string map=v.Map,stick=v.Shoots,glove=v.Catches,origin=v.PositionSource;
            Require(Skills31.ValidMap(fields.Substring(0,6)) && fields[v.Goalie?6:7]=='?', "class");
            string next=MergeMap(map,fields),shoots=Merge(stick,fields[6].ToString()),catches=Merge(glove,fields[7].ToString());
            if(c.OpeningHash31==digest)
            {
                Require(map==next && stick==shoots && glove==catches && origin==source,"repeat mismatch");
                continue;
            }
            changes.Add(()=>{ v.Map=next;v.Shoots=shoots;v.Catches=catches;v.PositionSource=source; });
            undo.Add(()=>{ v.Map=map;v.Shoots=stick;v.Catches=glove;v.PositionSource=origin; });
        }
        if(c.OpeningHash31==digest) return;
        try
        {
            foreach(var write in changes) write();
            c.OpeningHash31=digest;
            afterWrite?.Invoke();
            c.ValidateProfiles31();
        }
        catch
        {
            foreach(var revert in undo) revert();
            c.OpeningHash31=null;
            throw;
        }
    }

    static int CompareSkills(Career c,Import31 stage,string path)
    {
        var players=c.Everyone31().ToDictionary(p=>p.Id);
        int changes=0;
        using(var file=new StreamWriter(path,false,new UTF8Encoding(false)))
        {
            file.WriteLine("player_id,key,old,proposed,changed,source_id,confidence");
            foreach(var group in stage.Estimates.Values.GroupBy(r=>r[0]))
            {
                var v=players[group.Key].Profile31;
                var copy=(byte[])v.Points.Clone();
                foreach(var r in group)
                {
                    int n=v.Find(r[3]).Index;
                    copy[n]=byte.Parse(r[4]);
                    bool changed=copy[n]!=v.Points[n];
                    file.WriteLine(string.Join(",",group.Key,r[3],v.Points[n],copy[n],changed?1:0,r[7],r[6]));
                }
                changes+=copy.Where((x,i)=>x!=v.Points[i]).Count();
            }
        }
        return changes;
    }

    static string CheckCards(Career c,Import31 stage,int expectedRoles)
    {
        int roles=0,staff=0,sticks=0,gloves=0,cards=0,old=c.Club;
        foreach(var p in c.Everyone31())
        {
            string[] r;
            string map="??????",hand="?";
            if(stage.Staged.TryGetValue(p.Id,out r))
            {
                map=string.Concat(r.Skip(3).Take(6).Select(x=>x==""?"?":x));
                hand=Merge("?",r[p.Profile31.Goalie?10:9]);
            }
            Require((p.Profile31?.Map??"??????")==map && (PublicPositions32.Recorded(c,p)??"??????")==map &&
                PublicPositions32.Hand(c,p)==hand, "snapshot fallback "+p.Id);
            if(hand!="?") { if(p.Profile31.Goalie) gloves++; else sticks++; }
            if(p.Team<0 || !c.Players.Contains(p)) continue;
            cards++;
            if(PublicPositions32.Rated(map)) roles++;
            c.Club=p.Team;
            var own=c.View31(p);
            if(own.Observed.Contains("рекомендует")) staff++;
            Require(own.Hand==hand && own.Positions.Values.Any(x=>x=="1" || x=="2" || x=="3"),"owner");
            c.Club=(p.Team+1)%22;
            var other=c.View31(p);
            Require(other.Hand==hand && other.Positions.Values.All(x=>x=="?") && other.Focus==null,"opponent");
        }
        c.Club=old;
        Require(cards==554 && roles==expectedRoles && staff==(roles==277?254:103) && sticks==(roles==277?233:1613) && gloves==(roles==277?45:52),"coverage");
        return string.Join(",",roles,staff,sticks,gloves);
    }

    public static void Main(string[] args)
    {
        if(args.Length!=5 || args[0]!=Version || (args[1]!="strict" && args[1]!="archive"))
            throw new ArgumentException("G31-start-v2 strict|archive package prepared new-output");
        string mode=args[1],outDir=args[4];
        Require(!Directory.Exists(outDir),"use an empty destination");
        Directory.CreateDirectory(outDir);
        var data=File.ReadAllBytes(Path.Combine(args[3],mode,"opening.ho31"));
        int roles=mode=="strict"?277:439;
        string digest=mode=="strict"?Career.StrictV2:Career.ArchiveV2;
        string work=Path.Combine(outDir,"trial.xml");
        Saves.Write(Career.New(0,42191),work);
        var original=File.ReadAllBytes(work);
        string fileHash=OpeningControl.Hash(original);
        var c=Saves.Read(work);
        string full=Digest(c),protect=Digest(c,false);
        var stage=new Import31(c,mode);
        stage.Package(Path.Combine(args[2],mode));
        Require(stage.Issues.Count==0 && stage.Staged.Count==2474 &&
            stage.Diff.Count(d=>d.EndsWith(",missing,player"))==30,"preflight");
        int skills=CompareSkills(c,stage,Path.Combine(outDir,"skill-changes.csv"));
        Require(skills==(mode=="strict"?8235:8780) && full==Digest(c),"skills mutated");
        Require(Merge("R","")=="R" && Merge("L","?")=="L" && MergeMap("3??0??","?2??????")=="32?0??","empty fields");
        var faulty=(byte[])data.Clone();faulty[faulty.Length-2]^=1;
        Reject(()=>Apply(c,Version,mode,faulty));
        Reject(()=>Apply(c,Version,mode=="strict"?"archive":"strict",data));
        Reject(()=>Apply(c,"v1",mode,data));
        bool reached=false;
        Reject(()=>Apply(c,Version,mode,data,()=>{reached=c.OpeningHash31==digest;throw new InvalidDataException("injected");}));
        Require(reached && full==Digest(c) && fileHash==OpeningControl.Hash(File.ReadAllBytes(work)),"atomic rollback");
        string rollback=Digest(c);
        var control=Saves.Read(work);
        string check=Path.Combine(outDir,"control.xml");
        Saves.Write(control,check);
        control=Saves.Read(check);
        string coverage;
        try
        {
            Apply(c,Version,mode,data);
            Require(c.OpeningHash31==digest && protect==Digest(c,false),"unrelated field changed");
            string written=Digest(c);
            string other=mode=="strict"?"archive":"strict";
            var alternate=File.ReadAllBytes(Path.Combine(args[3],other,"opening.ho31"));
            Reject(()=>Apply(c,Version,other,alternate));
            Apply(c,Version,mode,data);
            Require(written==Digest(c),"repeat");
            coverage=CheckCards(c,stage,roles);
            Saves.Write(c,work);
            var copy=Saves.Read(work);
            Require(copy.OpeningHash31==digest && CheckCards(copy,stage,roles)==coverage,"reload");
            Require(Digest(copy,false)==Digest(control,false),"reload drift");
            Apply(copy,Version,mode,data);
            copy.Advance(); control.Advance();
            Require(copy.Day==1 && copy.OpeningHash31==digest && Digest(copy,false)==Digest(control,false),"advance drift");
            Reject(()=>Apply(copy,Version,mode,data));
            Saves.Write(copy,work);
            var next=Saves.Read(work);
            Require(next.Day==1 && next.OpeningHash31==digest && CheckCards(next,stage,roles)==coverage,"day 1 reload");
            foreach(string wrong in new[]{null,"unknown",Career.Dated31,Career.Archive31,
                mode=="strict"?Career.ArchiveV2:Career.StrictV2})
            {
                next.OpeningHash31=wrong;
                Reject(()=>next.ValidateProfiles31());
            }
        }
        finally
        {
            string restore=Path.Combine(outDir,"original.tmp");
            File.WriteAllBytes(restore,original);
            File.Replace(restore,work,null);
        }
        string restored=OpeningControl.Hash(File.ReadAllBytes(work));
        Require(fileHash==restored && Digest(Saves.Read(work))==full,"slot rollback");
        File.WriteAllLines(Path.Combine(outDir,"checks.csv"),new[]{
            "mode,positions,missing,khl_roles,khl_staff,shoots,catches,skills,changed,protected_sha256,before_sha256,injected_rollback_sha256,slot_sha256,restored_sha256",
            string.Join(",",mode,stage.Staged.Count,30,coverage,stage.Estimates.Count,skills,protect,full,rollback,fileHash,restored)});
        Console.WriteLine("PASS {0}: roles,staff,sticks,gloves={1} skills={2}/{3} read/repeat/day/rollback {4}",mode,coverage,skills,stage.Estimates.Count,restored);
    }
}
