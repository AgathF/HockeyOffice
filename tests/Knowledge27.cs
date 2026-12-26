using System;
using System.IO;
using System.Linq;

namespace HockeyOffice
{
    internal static class Knowledge27
    {
        static void Check(bool ok,string detail) => Manager26.Check(ok,detail);
        static int[] Potential(Career c,Player p)
        {
            var text=c.Potential(p);
            var pair=SkillGuideV2.Band(text.Split(' ')[1]);
            if(pair==null || pair[0]<p.Overall || pair[1]>99 || pair[1]<=pair[0])
                throw new InvalidDataException(text);
            return pair;
        }

        static void Progress(Career c,Player p)
        {
            int[] last=null;
            void Narrow(string step)
            {
                var current=Potential(c,p);
                Check(last==null || current[0]>=last[0] && current[1]<=last[1] &&
                    current[1]-current[0]<last[1]-last[0],step+" / "+c.Potential(p));
                last=current;
            }
            Check(c.Sample27(p)==0 && c.Department9(c.Club)==0,"no practice or department");
            Narrow("initial");
            Development33.GameLoad(p,c.SeasonYear,c.Day,0,League33.Khl);
            Check(c.Sample27(p)==0,"no credit on bench");
            const string skill="speed";
            string first=c.Scenario8(p,skill,c.View31(p).Skills[skill],true);
            for(int i=1;i<=50;i++)
            {
                c.Day++;
                Development33.GameLoad(p,c.SeasonYear,c.Day,12,League33.Khl);
                p.AppearanceDays.Add(c.Day);
                if(c.Sample27(p)!=i)throw new InvalidDataException("Duplicate appearance");
                if(new[]{1,5,15,30,50}.Contains(i))Narrow("games "+i);
            }
            for(int level=1;level<=3;level++)
            {
                var result=Decision231.Local(c,Order.Local(c,"department9").With(level));
                Check(result.Ok && c.Department9(c.Club)==level,"department "+level);
                Narrow("department "+level);
            }
            int scout=Array.FindIndex(ScoutProfile.Market,s=>c.AssignmentIssue(p,s,true)==null);
            if(scout<0)
            {
                scout=Array.FindIndex(ScoutProfile.Market,s=>c.HireIssue36(s)==null);
                Check(scout>=0 && Decision231.Local(c,Order.Local(c,"hire").With(scout)).Ok,"hire available scout");
            }
            var applied=Decision231.Local(c,Order.Local(c,"scoutDeep",p.Id).With(scout));
            Check(applied.Ok,"commission study "+applied.Text);
            var job=c.PendingV2(p);
            Check(job!=null && last.SequenceEqual(Potential(c,p)),"pending report");
            c.Day=job.ReadyDay;
            c.ScoutMorning36();
            Narrow("completed deep report");
            var ready=c.View31(p);
            Check(first!=c.Scenario8(p,skill,ready.Skills[skill],true) && PrivacyDesk9Test.Exact(ready,p)
                && c.Mid36(p)==p.Overall && c.Rating36(p)==p.Overall.ToString(),"skill forecast refined, current unchanged");
            int team=p.Team;
            p.Team=team+1;
            Check(PrivacyDesk9Test.Intervals(c.View31(p)) && c.Rating36(p).Contains("–") &&
                !c.View31(p).Development344.Contains("Потенциал"),"outgoing player, dated report only");
            p.Team=team;
            Check(PrivacyDesk9Test.Exact(c.View31(p),p),"incoming player exact on first day");
            c.Day+=Career.ScoutExpiryV2*3;
            var older=Potential(c,p);
            Check(older[1]-older[0]>last[1]-last[0] && PrivacyDesk9Test.Exact(c.View31(p),p),
                "aging report affects potential only");
        }

        static void Upgrade(string fixture,string root)
        {
            var file=Path.Combine(root,"old.xml");
            File.Copy(fixture,file);
            var c=Saves.Read(file);
            var squad=c.Players.Concat(c.Farm).Concat(c.Youth41).Concat(c.Reserve82)
                .Where(x=>x.Team==c.Club && !x.Retired && x.Profile31!=null).ToArray();
            Check(squad.Any() && squad.All(p=>PrivacyDesk9Test.Exact(c.View31(p),p) &&
                c.Rating36(p)==p.Overall.ToString() && c.Mid36(p)==p.Overall &&
                c.VisibleFit(p)==Hockey.Fit(p,c.Style).ToString()), "previous save copy, "+squad.Length+" club players");
            var next=Path.Combine(root,"updated.xml");
            Saves.Write(c,next);
            var loaded=Saves.Read(next);
            var a=squad.First();
            var b=loaded.FindPro(a.Id);
            Check(loaded.Potential(b)==c.Potential(a) && loaded.View31(b).Skills.SequenceEqual(c.View31(a).Skills)
                && loaded.Favorites26.Count==c.Favorites26.Count,"current save and reload");
        }

        [STAThread] static int Main(string[] args)
        {
            var root=Directory.CreateDirectory("artifacts/knowledge27-"+Guid.NewGuid().ToString("N")).FullName;
            Environment.SetEnvironmentVariable("HOCKEY_HOME",root);
            try
            {
                if(args.Length>0)Upgrade(args[0],root);
                var c=Career.New(0,5126,true);
                var player=c.Players.First(x=>c.OwnNow27(x) && !x.Relief && !x.InSystem && x.ReturnDay<=c.Day &&
                    x.Overall<84 && x.Position=="Нападающий" && x.Profile31!=null);
                var youth=c.Youth41.First(x=>c.OwnNow27(x) && x.Profile31!=null);
                Development33.GameLoad(youth,c.SeasonYear,c.Day,14,League33.Mhl);
                Check(c.Sample27(youth)==1,"MHL appearance counted");
                var traded=new Player{Position="Защитник",Team=c.Club};
                for(int i=1;i<=5;i++)Development33.GameLoad(traded,c.SeasonYear,i,12,League33.Khl);
                int start=c.Day;
                c.Day=traded.ClubEntryDay=10;
                int sample=c.Sample27(traded);
                c.Day+=5;
                Check(sample==5 && c.Sample27(traded)==sample,"no credit for idle days after a move");
                c.Day=start;
                Progress(c,player);
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }
}
