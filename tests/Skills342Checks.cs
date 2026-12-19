using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Globalization;
using HockeyOffice;

namespace HockeyOffice
{
    public partial class PeriodGame
    {
        internal static double MovementProbe342(byte speed,byte burst,byte turn,double vx=0,double vy=0)
        {
            var v=new PlayerProfileV1 { Kind="S",Points=Enumerable.Repeat((byte)80,28).ToArray() };
            v.Points[v.Find("speed").Index]=speed;
            v.Points[v.Find("acceleration").Index]=burst;
            v.Points[v.Find("agility").Index]=turn;
            var p=new MatchPlayer { X=2,Y=14,Vx=vx,Vy=vy,Skating=Skills341.Channels(false,v.Points)[0] };
            p.SplitSkating342(new EpisodeSkills32(v,null,null));
            SkateTo(p,58,14);
            return p.X;
        }
    }
}

// Local deterministic probes only. Never starts a session or advances a match.
internal static class Skills342Checks
{
    static void Check(bool success,string operation)
    {
        if(!success) throw new InvalidDataException(operation);
    }

    static void Numeric()
    {
        foreach(string role in new[]{"F","D","G"})
        {
            bool g=role=="G";
            var keys=Skills31.For(g);
            Check(keys.Length==(g?20:28),"registry "+role);
            var p=new Player { Id="fixture", Position=g?"Вратарь":role=="D"?"Защитник":"Нападающий", Ceiling=94 };
            GeneratedSkills342.Create(p,0,70,new Random(12));
            var v=p.Profile31;
            foreach(var d in keys)
            {
                Development33.Curve(d.Key);
                p.Focus31(d.Key);
                var old=(byte[])v.Points.Clone();
                double before=Skills341.Level(p);
                p.Adjust31(p.TrainingFocus,1,true);
                Skills341.Refresh(p);
                Check(v.Points[d.Index]==old[d.Index]+1 && old.Where((n,i)=>n!=v.Points[i]).Count()==1,"training "+d.Key);
                Check(Skills341.Level(p)>=before && p.Overall==Skills341.Round(Skills341.Level(p)),"monotone "+d.Key);
                v.Points=old;
            }
            p.Focus31(null);
            Skills341.Refresh(p);
            int level=p.Overall;
            var bars=string.Join(",",p.Attributes);
            p.Overall=1; p.Ceiling=1; p.Rhythm=10; p.Fatigue=100;
            v.Aggression342=99; v.Decisiveness342=1;
            Skills341.Refresh(p);
            Check(level==p.Overall && bars==string.Join(",",p.Attributes),"condition, tendencies or potential affected "+role);
            foreach(var t in Tactic42.For(p.Position)) Check(t.Grade.Score(v.Points)>0,"tactic "+t.Key);
        }
        // Same summary of 80, different acceleration, flying speed and turn response.
        Check(PeriodGame.MovementProbe342(80,92,68)>PeriodGame.MovementProbe342(80,68,92),"first strides");
        Check(PeriodGame.MovementProbe342(92,80,68,7)>PeriodGame.MovementProbe342(68,80,92,7),"flying speed");
        Check(PeriodGame.MovementProbe342(80,68,92,0,7)>PeriodGame.MovementProbe342(80,92,68,0,7),"cut");
        Console.WriteLine("PASS same skating summary, different starts, flying speed and turns");
        byte[] source=Enumerable.Range(1,34).Select(i=>(byte)i).ToArray();
        var field=ProfileMigration342.For(false).Convert(source);
        var net=ProfileMigration342.For(true).Convert(source.Take(24).ToArray());
        Check(field[10]==15 && field[26]==32 && field[19]==24 && field[18]==20,"legacy skater mapping");
        Check(net[2]==4 && net[7]==12 && net[17]==22 && net[3]==4 && net[4]==11,"legacy goalie mapping");
        var scan=new ScoutSlice31{Kind="S",Min=source,Max=source.Select(i=>(byte)(i+6)).ToArray()};
        ProfileMigration342.Scan(scan);
        Check(scan.Migrated && scan.Min.SequenceEqual(field) && scan.Max[26]==38 && scan.Behavior342==0,"report interval");
        Console.WriteLine("PASS 28/20, training, monotonicity, derived bars, roles, migration map and report");
    }

    static void Tactics(Career c)
    {
        foreach(bool g in new[]{false,true})
        {
            string pos=g?"Вратарь":"Нападающий";
            var p=c.Players.First(x=>x.Team==c.Club && x.Position==pos && x.Profile31!=null);
            var v=p.Profile31;
            var old=v.Points;
            string Focus(string list)
            {
                v.Points=Enumerable.Repeat((byte)60,v.Keys.Length).ToArray();
                foreach(var k in list.Split(' ')) v.Points[v.Find(k).Index]=95;
                Skills341.Refresh(p);
                return c.EvenPlan42(new[]{p},c.Style).Get(p).Key;
            }
            string a=Focus(g?"g_pass_read g_lateral g_post g_reaction g_balance g_pads":"finishing off_puck long_shot reception coordination");
            string b=Focus(g?"g_puck_freeze g_rebound_control g_glove g_blocker g_composure":"passing hockey_sense creativity reception teamwork");
            v.Points=old; Skills341.Refresh(p);
            Check(a!=b,"coach insensitive "+pos);
            Console.WriteLine("PASS role change {0} -> {1}",a,b);
        }
    }

    static string Snapshot(Player p) => string.Join("|",p.Id,p.Overall,p.PracticeProgress,p.MinutesCredit,
        p.Profile31.Focus,p.Profile31.Origin341?.RatingId,p.Profile31.Origin341?.Adjusted1000,
        Convert.ToBase64String(p.Profile31.Points),string.Join(",",p.Attributes));

    static void Migrate(string input,string output)
    {
        byte[] initial=File.ReadAllBytes(input);
        File.WriteAllBytes(output,initial);
        var c=Saves.Read(output);
        Check(c.ProfileSchema31==2 && c.Migrated342 && File.ReadAllBytes(output).SequenceEqual(initial),"read-only migration");
        if(c.HasSkills341) Check(c.SkillsVersion341==OpeningSkills341.LegacySchema,"old pack was replaced");
        else
        {
            var p=c.FindPro("aim");
            Check(p.Profile31.Mark("passing")==91 && p.PracticeProgress==12.375,"developed skill or practice lost");
        }
        var snapshot=c.Everyone31().Where(x=>x.Profile31!=null).Select(Snapshot).ToArray();
        Saves.Write(c,output);
        var copy=Saves.Read(output);
        Check(!copy.Migrated342 && copy.Everyone31().Where(x=>x.Profile31!=null).Select(Snapshot).SequenceEqual(snapshot),"second migration");
        Check(initial.SequenceEqual(File.ReadAllBytes(output+".pre-g342.bak")),"rollback");
        Console.WriteLine("PASS {0} old slot -> schema 2, {1} profiles, rollback",c.HasSkills341?"G341":"G42",snapshot.Length);
    }

    static void Host(string dir,string prior)
    {
        var packed=File.ReadAllBytes(OpeningSkills341.Location);
        var store=OpeningSkills341.Read(packed);
        bool failed=false;
        try { OpeningSkills341.Read(packed.Take(packed.Length/2).ToArray()); }
        catch(InvalidDataException) { failed=true; }
        Check(failed,"truncated file");
        var c=Career.NewOffice31(0,42191,solo73:true);
        c.ValidateProfiles31();
        var roster=c.Everyone31().ToDictionary(p=>p.Id);
        var controls=prior==null ? null : File.ReadAllLines(Path.Combine(prior,"old341","g42-office.csv"))
            .Skip(1).ToDictionary(l=>l.Split(';')[0]);
        int imported=0, nhl=0;
        foreach(var x in store.Rows.Values)
        {
            Player p;
            if(x.League=="NHL")
            {
                int n=int.Parse(x.Id.Substring(3));
                p=new Player { Id="nhl:"+n, Position=x.Position, BirthYear=x.Birth, Wage=16, Team=82 };
                Check(NhlSkills341.TryApply(p,n) && p.Wage==16 && p.Team==82 &&
                    !NhlSkills341.TryApply(p,n) && NhlSkills341.RatingId(n)==x.Rating,"NHL "+x.Id);
                nhl++;
            }
            else
            {
                p=roster[x.Id];
                if(controls!=null)
                {
                    var current=string.Join(";",p.Id,p.Team,p.AffiliateId,p.Wage,p.Years,p.ContractEnd41,
                        p.JuniorRights,p.TwoWay,p.Role,p.Jersey,p.BirthYear,p.Position);
                    Check(controls[x.Id]==current,"changed terms "+x.Id+" "+current+" vs "+controls[x.Id]);
                }
                imported++;
            }
            var v=p.Profile31;
            Check(v.Schema==2 && v.Points.SequenceEqual(x.Points) && v.Origin341.RatingId==x.Rating &&
                v.Origin341.Adjusted1000==x.Adjusted1000 && v.Origin341.Baseline1000==x.Base1000 &&
                v.Origin341.Weight100000==x.Future100000 && p.Overall==Skills341.Round(x.Current100/100.0),"origin "+x.Id);
            var start=Snapshot(p);
            Skills341.Refresh(p);
            Check(Snapshot(p)==start,"stale projection "+x.Id);
        }
        Check(imported==1432 && nhl==2328,"register coverage");
        Check(roster.Values.All(p=>p.Id==Skills31.Hold || p.Profile31.Model!="projection-1"),"legacy opening projection");
        Console.WriteLine("PASS {0} KHL/VHL, {1} NHL adapter, terms checked={2}",imported,nhl,controls!=null);
        Tactics(c);
        var foreign=c.Players.First(p=>p.Team>0 && !p.Known && c.Best(p)==null);
        var card=c.View31(foreign);
        string json=Wire.Json().Serialize(card);
        Check(card.Skills.Values.All(v=>v=="?") && new[]{"Ceiling","Origin341","Adjusted1000","RatingId","PriorMask","Decisiveness342"}
            .All(k=>!json.Contains(k)),"unscouted projection");
        var own=c.Players.First(p=>p.Team==0 && p.AgeIn(2026)<23 && p.GrowthRoom341>1 && p.ReturnDay<=0);
        Check(c.View31(own).Skills.All(s=>s.Value==own.Profile31.Mark(s.Key).ToString()),"own skills");
        var path=Path.Combine(dir,"new.xml");
        var previous=(byte[])own.Profile31.Points.Clone();
        int before=own.Overall;
        c.EarnForTest33(own,.001);
        Check(own.Overall==before && own.Profile31.Points.SequenceEqual(previous),"first practice");
        Check(own.PracticeProgress>0,"practice did not earn credit");
        Saves.Write(c,path);
        var next=Saves.Read(path);
        Check(Snapshot(own)==Snapshot(next.FindPro(own.Id)) && !next.Migrated342,"new slot roundtrip");
        var trainee=next.FindPro(own.Id);
        next.EarnForTest33(trainee,1000);
        Check(!previous.SequenceEqual(trainee.Profile31.Points) && trainee.Overall==Skills341.Round(Skills341.Level(trainee)),
            "training did not recalculate from skills");
        double ranking=c.Rank419(foreign,0);
        double required=c.Assess419(0,null,foreign).Required;
        foreign.Ceiling=1; foreign.Profile31.Origin341.Adjusted1000=1000;
        Check(c.Rank419(foreign,0)==ranking && c.Assess419(0,null,foreign).Required==required,"AI leaked hidden potential");
        Console.WriteLine("PASS exact own, hidden foreign, first practice, saved opening, skill growth and AI privacy");
    }

    public static int Main(string[] args)
    {
        try
        {
            Console.OutputEncoding=Encoding.UTF8;
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            var dir=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"skills342-"+Guid.NewGuid().ToString("N"))).FullName;
            Environment.SetEnvironmentVariable("HOCKEY_HOME",dir);
            Numeric();
            EpisodeChecks32.Skills(dir);
            Console.WriteLine("PASS 48 directed episode sensitivities");
            string prior=args.Length>0?args[0]:null;
            if(prior!=null)
            {
                Migrate(Path.Combine(prior,"old341","previous.xml"),Path.Combine(dir,"g42.xml"));
                if(args.Length>1) Migrate(args[1],Path.Combine(dir,"g341.xml"));
            }
            Check(typeof(Career).Assembly.GetManifestResourceNames().All(s=>!s.EndsWith(".gz")),"embedded private pack");
            if(OpeningSkills341.Installed) Host(dir,prior);
            else
            {
                bool blocked=false;
                try { Career.NewOffice31(0,42191); }
                catch(InvalidDataException) { blocked=true; }
                Check(blocked && NhlSkills341.RatingId(8485673)==null,"guest loaded host data");
                Console.WriteLine("PASS guest without host pack. Host checks skipped.");
            }
            return 0;
        }
        catch(Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }
}
