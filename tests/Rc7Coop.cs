using System;
using System.IO;
using System.Linq;
using System.Text;

namespace HockeyOffice
{
    // The caller supplies an isolated hot-seat world. No listener or peer is created.
    internal static class Rc7Coop
    {
        static void Check(bool ok,string detail)
        {
            if(!ok)throw new InvalidDataException("RC7 cooperative career · "+detail);
        }

        static void PrivateFields(string json)
        {
            foreach(var field in new[]{"Profile31","Origin341","Opening100","Adjusted1000","Baseline1000",
                "Weight100000","Used100343","Lost343","Recovery344","RecoveryGrade344","NaturalFitness","PriorMask","RatingId",
                "Ceiling","recovery","g_recovery","leadership","g_glove","g_blocker","coordination","composure","g_composure"})
                Check(!json.Contains("\""+field+"\":"),"private or removed field "+field);
        }

        static void Card(CardInfo card,Player p,bool owned)
        {
            var profile=p.Profile31;
            Check(card?.Id==p.Id && card.Skills.Count==(profile.Goalie?17:24) &&
                profile.Keys.All(d=>card.Skills.ContainsKey(d.Key)),"wrong dictionary");
            Check(card.Notes231?.Sources==null && !string.IsNullOrEmpty(card.AgeText344),"card metadata");
            if(owned)
                Check(card.Skills.All(x=>x.Value==profile.Mark(x.Key).ToString()) &&
                    card.Focus==(profile.Focus??""),"owner marks or focus");
            else
                Check(card.Focus==null && card.Notes231?.Body==null && card.Skills.Values.All(x=>{
                    var band=SkillGuideV2.Band(x);
                    return band!=null && band[0]<band[1];
                }),"rival sees a private value");
            PrivateFields(Wire.Json().Serialize(card));
        }

        internal static void Run(Session s,Authority host,Authority guest)
        {
            var c=s.Model;
            Check(!s.Lan && c.ProfileSchema31==3 && OpeningSkills341.Schema=="PlayerSkills-v6/24-17/3","world");
            var home=c.Room.Members.Single(x=>x.Slot==host.Slot);
            var away=c.Room.Members.Single(x=>x.Slot==guest.Slot);
            var json=Wire.Json();
            var view=CoopChecks.See(s,guest);
            Check(Wire.Compatible344(view.League) && Wire.LanHello=="HO2.7.16.11" &&
                !s.Handle(guest,new Query{Protocol=6,Kind="sync"}).Result.Ok,"RC6 client not rejected");
            Check(!Wire.Compatible344(new LeagueView{Schema=Wire.Fields,Policy=Wire.Visibility,
                Skills344="PlayerSkills-v5/28-20/2"}),"guest accepted an old host dictionary");
            var player=c.FindPro(view.Sport.Forwards.First());
            var goalie=c.FindPro(view.Sport.Keepers.First());
            var rival=c.Players.First(x=>x.Team==home.Club && x.Position=="Нападающий" &&
                !x.Retired && !x.Relief && !x.InSystem && x.Profile31!=null);
            var focus=player.Profile31.Focus;
            string key=focus=="passing"?"reception":"passing";
            Order Choose(string skill)=>Order.Make(view,"focus",player.Id).Focus344(skill);
            Answer Submit(Authority who,Order o)=>s.Handle(who,DeskCommands231.Request(o)).Result;
            var wrong=Choose(key);
            wrong.Ref23="PlayerSkills-v5/28-20/2";
            Check(!Submit(guest,wrong).Ok && !Submit(guest,Order.Make(view,"focus",player.Id).With(2)).Ok &&
                !Submit(guest,Choose(key).With(2,arg:key)).Ok,"obsolete or extra fields");
            var stale=Choose(key);
            stale.Revision--;
            Check(!Submit(guest,stale).Ok && !Submit(host,Choose(key)).Ok &&
                !Submit(guest,Order.Make(view,"focus",rival.Id).Focus344(key)).Ok &&
                !Submit(guest,Choose("g_hands")).Ok && !Submit(guest,Choose("recovery")).Ok &&
                player.Profile31.Focus==focus && away.Receipts.Count+1==view.Next,"rights, role or revision");
            var query=IpQuery.Parse(json,json.Serialize(DeskCommands231.Request(Choose(key))));
            var reply=s.Handle(guest,query);
            Check(reply.Result.Ok && player.Profile31.Focus==key && reply.View.Next==view.Next+1 &&
                c.Room.Version==view.League.Version,"private order");
            var duplicate=s.Handle(guest,query).Result;
            query.Command.Arg="finishing";
            Check(duplicate.Ok && duplicate.Repeat && !s.Handle(guest,query).Result.Ok &&
                player.Profile31.Focus==key && away.Receipts.Count==view.Next,"retry and changed receipt");
            Card(Projection.Card(c,away,player.Id),player,true);
            Card(Projection.Card(c,home,player.Id),player,false);
            Card(Projection.Card(c,away,goalie.Id),goalie,true);
            Card(Projection.Card(c,home,goalie.Id),goalie,false);
            var comparison=s.Handle(guest,new Query{Kind="compareList36",Target=player.Id,Candidate36=rival.Id,
                Version=c.Room.Version,After=away.Feed.Count});
            Check(comparison.Result.Ok && comparison.Comparison.Length==2,"guest comparison");
            Card(comparison.Comparison[0],player,true);
            Card(comparison.Comparison[1],rival,false);
            Check(Submit(guest,Order.Make(reply.View,"focus",player.Id).Focus344(focus)).Ok &&
                player.Profile31.Focus==focus,"restore training");

            const string label="RC7-private-observation";
            var report=new Report{Author=label,PlayerId=rival.Id,ReadyDay=c.Day,Span=3,
                Scan31=ScoutSlice31.Make(rival,c.Day,away.Club,3)};
            away.Private.Reports.Add(report);
            try
            {
                foreach(var m in c.Room.Members)
                {
                    var v=Projection.Personal(c,m,0);
                    string encoded=json.Serialize(new Response{View=v});
                    int bytes=Encoding.UTF8.GetByteCount(encoded);
                    Check(bytes<Wire.Limit && encoded.Contains(label)==(m==away) &&
                        v.Sport.Own.ContainsKey(player.Id)==(m==away),"observation or roster leaked");
                    PrivateFields(encoded);
                    Console.WriteLine("PASS RC7 personal projection, seat "+m.Slot+" · "+bytes+" bytes");
                }
            }
            finally {away.Private.Reports.Remove(report);}
            Check(c.Club==home.Club && home.Private==null,"host context");
            Console.WriteLine("PASS RC7 7/16/11 · private cards 24/17, comparison, focus rights, revision, receipt");
        }
    }
}
