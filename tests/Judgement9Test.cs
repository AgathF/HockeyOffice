using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace HockeyOffice
{
    internal static class Judgement9Test
    {
        [STAThread] static int Main()
        {
            try
            {
                CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
                string home=Directory.CreateDirectory("artifacts/judgement9-"+Guid.NewGuid().ToString("N")).FullName;
                Environment.SetEnvironmentVariable("HOCKEY_HOME",home);
                var c=Career.NewOffice31(0,5126,solo73:true);
                c.AuditJudgement9(home);
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }

    public partial class Career
    {
        // No date change, match or observation between the two decisions. Do not
        // persist deliberately contradictory simulator values in the test slot.
        internal void AuditJudgement9(string home)
        {
            var clubs=Playing16.OrderBy(x=>x).ToArray();
            if(clubs.Length!=84)throw new InvalidDataException("expected all 84 clubs");
            var sample=Players.Where(p=>!p.Relief && !p.Retired && p.Team>=0)
                .GroupBy(p=>new{p.Team,p.Position}).Select(g=>g.OrderBy(p=>p.Id,StringComparer.Ordinal).First())
                .Concat(Farm.Concat(Reserve82).Concat(Youth41).Where(p=>!p.Retired && p.Team>=0)
                    .GroupBy(p=>new{p.Team,p.Position,p.JuniorRights}).Select(g=>g.First()))
                .Where(x=>x.Profile31!=null).Distinct().ToArray();
            if(sample.Length<252 || !sample.Any(Youth41.Contains) || !sample.Any(Reserve82.Contains))
                throw new InvalidDataException("incomplete sample");
            var path=Path.Combine(home,"career.xml");
            Saves.Write(this,path);
            var baseline=DecisionVector9(clubs,sample);
            var restored=Saves.Read(path);
            var byId=restored.Everyone31().Concat(restored.Reserve82).Concat(restored.Youth41)
                .GroupBy(p=>p.Id).ToDictionary(g=>g.Key,g=>g.First());
            void Compare(string test,List<string> current)
            {
                if(current.Count!=baseline.Count)throw new InvalidDataException(test+" count");
                for(int i=0;i<baseline.Count;i++)
                    if(current[i]!=baseline[i])throw new InvalidDataException(test+" "+baseline[i].Split('|')[0]+" row "+i);
                Console.WriteLine("PASS {0}: {1} comparisons",test,current.Count);
            }
            Compare("reload",restored.DecisionVector9(clubs,sample.Select(p=>byId[p.Id]).ToArray()));
            foreach(int x in new[]{45,96})
            {
                foreach(var p in sample.Concat(Draft84.Unsigned).Concat(Players.Where(q=>q.Team<0))
                    .Where(q=>q.Profile31!=null).Distinct())
                {
                    p.Overall=x;p.Ceiling=x+3;
                    p.PeakAge=x==45?23:33;p.Pace9=x==45?.65:1.75;
                    p.Mature9=x==45?17:23;p.PeakSpan9=x==45?1:4;
                    p.HockeySense=p.Discipline=p.Teamwork=p.InjuryRisk=x;
                    p.Attributes=Enumerable.Repeat(x,6).ToArray();
                    var v=p.Profile31;
                    v.Points=Enumerable.Repeat((byte)x,v.Points.Length).ToArray();
                    v.Recovery344=x;
                }
                if(Sporting418(sample[0]).Overall!=x)throw new InvalidDataException("simulator control");
                Compare("changed hidden "+x,DecisionVector9(clubs,sample));
            }
            // Positive control. Only the observing club should re-evaluate these
            // synthetic high-skill versions after an actual observation event.
            var inspected=sample.Where(p=>p.Team!=Club && Players.Contains(p) && IntelAge9(Club,p)<0)
                .OrderBy(x=>x.Id,StringComparer.Ordinal).Take(20).ToArray();
            int updates=0;
            foreach(var p in inspected)
            {
                double oldRank=Rank419(p,Club),other=Rank419(p,p.Team);
                int price=MarketWage(p),previous=Estimate9(Club,p);
                LearnClub9(Club,p,3);
                double nextRank=Rank419(p,Club);
                if(nextRank!=oldRank && previous!=Estimate9(Club,p))updates++;
                LearnClub9(Club,p,3);
                if(Rank419(p,p.Team)!=other || MarketWage(p)!=price || Rank419(p,Club)!=nextRank)
                    throw new InvalidDataException("leak across observers or duplicate visit");
            }
            if(updates<15)throw new InvalidDataException("positive control");
            Console.WriteLine("PASS independent observations updated ranks {0}/{1}",updates,inspected.Length);
            Console.WriteLine("PASS {0} clubs, {1} roster subjects, {2} juniors, {3} NHL reserves, {4} unsigned, {5} free agents",clubs.Length,
                sample.Length,sample.Count(Youth41.Contains),sample.Count(Reserve82.Contains),Draft84.Unsigned.Count,
                Players.Count(p=>p.Team<0 && !p.InSystem && !p.Retired && p.Profile31!=null));
        }

        List<string> DecisionVector9(int[] clubs,Player[] sample)
        {
            var result=new List<string>();
            void Add(string group,params object[] row)=>result.Add(group+"|"+string.Join("|",row));
            snapshots62.Clear();boardDay62=-1;
            foreach(var p in sample)
            {
                int t=p.Team;
                var e=Sporting418(p,t);
                if(e.Base!=null || e.Permanent!=null || e.Overall!=Estimate9(t,p))
                    throw new InvalidDataException("raw sporting snapshot");
                Add("position",Map419(p,t),Special62(p,t,true),Special62(p,t,false),Candidate33(p),CoachDevelopment(t,p));
                Add("wage",MarketWage(p),LeagueWage42(p,t),Demand41(p,t,2,1,true),CredibleRole42(p,t),Retain64(p));
                Add("other office",Rank419(p,Club),BaseDemand64(p,Club,2,1,false),Estimate84(p,Nhl82.First,5),
                    Risk84(p,p.AgeIn(SeasonYear),5),ExpectedGain85(p,Nhl82.First,Estimate9(Nhl82.First,p)));
                var peers=Players.Where(x=>x!=p && x.Team==t && x.Position==p.Position && !x.Retired)
                    .OrderByDescending(x=>Candidate33(x)).ToArray();
                var call=PreferCall33(p,peers,SeasonYear,out string why);
                Add("recall",call,why,CoachedSkill41(TeachingStaff41(t),p,1,SeasonYear));
            }
            var people=People84().ToDictionary(p=>p.Id);
            if(Draft84.Pool.Count<224)throw new InvalidDataException("missing draft class");
            var agents=Players.Where(p=>p.Team<0 && !p.InSystem && !p.Retired && p.Profile31!=null)
                .OrderBy(x=>x.Id,StringComparer.Ordinal).ToArray();
            if(agents.Length==0)throw new InvalidDataException("missing free agents");
            foreach(var p in agents)
                Add("free agent",MarketWage(p),Demand41(p,0,1,1,false),MinimumOffer41(p,0,1,1));
            foreach(int t in clubs)
            {
                var s=SnapshotFor62(t);
                var unit=SelectSquad(t,0,null);
                var lineup=unit.Forwards.Concat(unit.Defenders).Concat(unit.Keepers).Where(x=>x!=null).ToArray();
                Add("lines and special teams",string.Join(",",lineup.Select(x=>x.Id)),string.Join(",",Pick418(lineup,0,null).SelectMany(b=>b.Ids)));
                Add("roster",string.Join(",",s.Roster.Select(x=>x.Id)),s.Strength,s.Young,s.Needs.Main,
                    string.Join(",",s.Needs.Gap),s.Needs.Power,s.Needs.Kill,s.Needs.Mismatch);
                Add("planning",string.Join(",",s.Horizon.Select(y=>y.Replacements)),
                    string.Join(",",s.Reserve.OrderByDescending(Candidate33).Select(x=>x.Id)));
                if(t==Club)continue;
                if(Nhl82.Is(t))
                {
                    var p=s.Roster.First();
                    var other=Main82(Nhl82.First+(t==Nhl82.First?1:0)).First(x=>x.Position==p.Position);
                    Add("NHL swap",SwapGain82(p,other));
                    Add("draft choice",Choose84(t,people).Id);
                }
                else
                {
                    var move=Choose62(s);
                    Add("AI decision",move.Kind,move.Add?.Id,move.Give?.Id,move.Value,move.Fee,move.Wage,move.Years,move.Role);
                }
            }
            var leads=StaffShortlist86();
            if(leads.Length==0)throw new InvalidDataException("empty advice");
            foreach(var lead in leads)Add("staff advice",lead.Id,lead.Route,lead.Reason,lead.Terms);
            return result;
        }
    }
}
