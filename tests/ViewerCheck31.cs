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
    public static void Main()
    {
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
            Check(unknown.Hand=="?" && unknown.Positions.All(r=>r.Value=="?") && unknown.Skills.All(r=>r.Value=="?") &&
                unknown.Focus==null && Visible31.RoleBand(unknown,Skills31.Roles.First())==null,"unscouted");
            Check(Card(room,a,p).Hand=="R" && Card(room,a,g).Hand=="L" && Card(room,b,g).Hand=="?","separate hands");
            Check(Visible31.Hand(Card(room,a,g),true).Contains("Ловушка") && Visible31.Hand(Card(room,a,p),false).Contains("Хват"),"labels");
            var before=Json(unknown);
            var board=Json(room.Handle(b,new Query{Kind="compare",Target=p.Id}).Comparison);
            var ice=Json(CoopChecks.See(room,b).Ice);
            var publicDigest=LanSeries.Public(CoopChecks.See(room,a));
            v.Points[0]=1;v.Map="30?2?0";v.Shoots="L";
            Check(Json(Card(room,b,p))==before && Json(CoopChecks.See(room,b).Ice)==ice &&
                Json(room.Handle(b,new Query{Kind="compare",Target=p.Id}).Comparison)==board &&
                publicDigest==LanSeries.Public(CoopChecks.See(room,b)),"changed secret altered public or comparison view");
            c.AsManager(1,()=>Check(viewer.For(p.Id)==null && new ManagerPositions31(c).For(p.Id).All(x=>x==PositionFit.Unknown),"viewer invalidated"));
            v.Map="?2?0??";v.Shoots="R";
            CoopChecks.Send(room,b,CoopChecks.Act(room,b,"focus",p.Id,1),false);
            CoopChecks.Send(room,a,CoopChecks.Act(room,a,"focus",p.Id,34),false);
            CoopChecks.Send(room,a,CoopChecks.Act(room,a,"focus",p.Id,2));
            Check(v.Focus=="reception" && Card(room,b,p).Focus==null,"focus authorization");
            CoopChecks.Send(room,b,CoopChecks.Act(room,b,"scout",p.Id,0));
            CoopChecks.Step(room,a,1);
            Check(Card(room,b,p).Hand=="?" && Card(room,b,p).Skills.All(k=>k.Value=="?"),"premature report");
            CoopChecks.Step(room,a,1);
            var reported=Card(room,b,p);
            Check(reported.Positions["C"]=="2" && reported.Positions["LD"]=="0" && reported.Positions["LW"]=="?" &&
                reported.Hand=="R" && reported.Observed.Contains(c.DateOf(2)) && reported.Skills.All(k=>k.Value.Contains("–")),"partial report");
            frozen=Json(reported);
            v.Points[0]=99;v.Map="123???";v.Shoots="L";
            Check(frozen==Json(Card(room,b,p)) && Card(room,a,p).Hand=="L" &&
                CoopChecks.See(room,b).Ice[id]=="?2?0??R","report is not a snapshot");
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
