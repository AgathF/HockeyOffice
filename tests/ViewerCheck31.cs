using System;
using System.IO;
using System.Linq;
using HockeyOffice;

internal static class ViewerCheck31
{
    static void Check(bool ok,string reason) { if(!ok) throw new Exception(reason); }
    static string Json(object o) { return Wire.Json().Serialize(o); }
    static CardInfo Card(Session s,Authority a,Player p)
    {
        return s.Handle(a,new Query{Kind="card",Target=p.Id,Club=p.Team}).Card;
    }
    static void CheckClubs()
    {
        var c=Career.New(0,42191);
        bool hasReference=typeof(Career).Assembly.GetManifestResourceNames().Contains("PublicPositions32.csv");
        int n=0, staff=0, skaters=0, goalies=0;
        var rows=new System.Collections.Generic.List<string>();
        foreach(int team in Hockey.Teams)
        {
            c.Club=team;
            foreach(var p in c.Players.Where(x=>x.Team==team))
            {
                string saved=p.Profile31.Map;
                var card=c.View31(p);
                Check(card.Positions.Values.Any(x=>x=="1" || x=="2" || x=="3"),"missing role "+p.Id);
                Check(PrivacyDesk9Test.Intervals(card) && saved==p.Profile31.Map,"staff, no model write");
                if(card.Observed.Contains("рекомендует")) staff++;
                if(card.Hand=="?")
                {
                    if(p.Profile31.Goalie) goalies++; else skaters++;
                    rows.Add(Hockey.Clubs[team]+" | "+p.Name+" | "+p.Id+" | "+p.Position);
                }
                c.Club=(team+1)%Hockey.Clubs.Length;
                var other=c.View31(p);
                Check(other.Hand==card.Hand && other.Positions.Values.All(x=>x=="?") &&
                    other.Focus==null && !other.Observed.Contains("Штаб"),"public/private "+p.Id);
                c.Club=team;
                n++;
            }
        }
        Check(n==554,"roster size");
        var forward=c.Players.First(x=>x.Position=="Нападающий");
        var defender=c.Players.First(x=>x.Position=="Защитник");
        Check(PublicPositions32.Recommend(defender,"??????")=="???11?","no guessed defensive flank");
        var prior=forward.Profile31.Shoots;
        var first=PublicPositions32.Recommend(forward,"??????");
        forward.Profile31.Shoots=prior=="R"?"L":"R";
        Check(PublicPositions32.Recommend(forward,"??????")==first,"no handedness bias");
        forward.Profile31.Shoots=prior;
        bool grants=typeof(Career).Assembly.GetManifestResourceNames().Contains("OpeningSides32.dat");
        if(hasReference) Check(staff==152 && skaters==(grants?3:11) && goalies==1,"verified public directory");
        Console.WriteLine("PASS 22 clubs / {0} owner cards, recommendations {1}, missing grips {2}, catches {3}",n,staff,skaters,goalies);
        foreach(var line in rows.Take(12)) Console.WriteLine(line);
    }
    public static void Main()
    {
        CheckClubs();
        string path=Path.Combine(Path.GetTempPath(),Wire.NewId()+".hcoop");
        string id, frozen;
        using(var room=Session.Create(path,2,false,CoopChecks.People(2),42191))
        {
            var c=room.Model;
            var a=room.Enter(0,"6100");var b=room.Enter(1,"6101");
            var p=c.Players.First(x=>x.Team==0 && !x.Known && !x.InSystem && x.Position=="Нападающий");
            var g=c.Players.First(x=>x.Team==0 && !x.InSystem && x.Position=="Вратарь");
            id=p.Id;
            var v=p.Profile31;
            v.Map="?2?0??";v.Shoots="R";g.Profile31.Map="?????3";g.Profile31.Catches="L";
            var viewer=new ManagerPositions31(c);
            var unknown=Card(room,b,p);
            Check(unknown.Hand=="R" && unknown.Positions.All(r=>r.Value=="?") && PrivacyDesk9Test.Intervals(unknown) &&
                unknown.Focus==null && Visible31.RoleBand(unknown,Skills31.Roles.First()).Distinct().Count()==2,"unscouted");
            Check(Card(room,a,p).Hand=="R" && Card(room,a,g).Hand=="L" && Card(room,b,g).Hand=="L","separate hands");
            Check(Visible31.Hand(Card(room,a,g),true).Contains("Ловушка") && Visible31.Hand(Card(room,a,p),false).Contains("Хват"),"labels");
            var before=Json(unknown);
            var board=Json(room.Handle(b,new Query{Kind="compare",Target=p.Id}).Comparison);
            var ice=Json(CoopChecks.See(room,b).Ice);
            var publicDigest=LanSeries.Public(CoopChecks.See(room,a));
            v.Points[0]=1;v.Map="30?2?0";
            Check(Json(Card(room,b,p))==before && Json(CoopChecks.See(room,b).Ice)==ice &&
                Json(room.Handle(b,new Query{Kind="compare",Target=p.Id}).Comparison)==board &&
                publicDigest==LanSeries.Public(CoopChecks.See(room,b)),"changed secret altered public or comparison view");
            c.AsManager(1,()=>Check(viewer.For(p.Id)==null && new ManagerPositions31(c).For(p.Id).All(x=>x==PositionFit.Unknown),"viewer invalidated"));
            v.Map="?2?0??";v.Shoots="R";
            CoopChecks.Send(room,b,CoopChecks.Act(room,b,"focus",p.Id).Focus344("reception"),false);
            CoopChecks.Send(room,a,CoopChecks.Act(room,a,"focus",p.Id,28),false);
            CoopChecks.Send(room,a,CoopChecks.Act(room,a,"focus",p.Id).Focus344("reception"));
            Check(v.Focus=="reception" && Card(room,b,p).Focus==null,"focus authorization");
            CoopChecks.Send(room,b,CoopChecks.Act(room,b,"scout",p.Id,0));
            CoopChecks.Step(room,a,1);
            Check(Card(room,b,p).Hand=="R" && Card(room,b,p).Skills.SequenceEqual(unknown.Skills),"premature report");
            CoopChecks.Step(room,a,1);
            var reported=Card(room,b,p);
            Check(reported.Positions["C"]=="2" && reported.Positions["LD"]=="0" && reported.Positions["LW"]=="?" &&
                reported.Hand=="R" && reported.Observed.Contains(c.DateOf(2)) && reported.Skills.All(k=>k.Value.Contains("–")),"partial report");
            // The public field can change independently of the frozen report.
            reported.Hand="L";
            frozen=Json(reported);
            v.Points[0]=99;v.Map="123???";v.Shoots="L";
            Check(frozen==Json(Card(room,b,p)) && Card(room,a,p).Hand=="L" &&
                CoopChecks.See(room,b).Ice[id]=="?2?0??L","report is not a snapshot");
            int oldTeam=p.Team;
            p.Team=1;
            Check(Card(room,b,p).Positions["C"]=="2" && Card(room,b,p).Positions["LW"]=="?" &&
                Card(room,b,p).Skills.SequenceEqual(reported.Skills) && PrivacyDesk9Test.Intervals(Card(room,a,p)),
                "immediate transfer with old scout report");
            p.Team=oldTeam;
            Saves.Write(c,path);
            Check(!Json(reported).Contains("career-0.41") && !Json(reported).Contains("Points") && !Json(reported).Contains("PriorMask"),"metadata");
        }
        using(var s=Session.Load(path))
        {
            var p=s.Model.FindPro(id);
            Check(Json(Card(s,s.Enter(1,"6101"),p))==frozen && Card(s,s.Enter(0,"6100"),p).Hand=="L","private reload");
        }
        Console.WriteLine("PASS manager switch, before and after scouting, frozen bands + positions after reload, private sort, hand, catch, role, owner-only training");
    }
}
