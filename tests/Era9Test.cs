using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Diagnostics;
using System.Text;
namespace HockeyOffice
{
    internal static class Era9Test
    {
        [STAThread] public static int Main(string[] args)
        {
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            int seed=args.Length>0?int.Parse(args[0]):5126;
            int count=args.Length>1?int.Parse(args[1]):15;
            string root=Directory.CreateDirectory("artifacts/era9-"+seed+"-"+Guid.NewGuid().ToString("N")).FullName;
            Environment.SetEnvironmentVariable("HOCKEY_HOME",root);
            Console.WriteLine(root);
            try
            {
                var c=Career.NewOffice31(0,seed,solo73:true);
                c.AuditEra9(root,count);
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }

    public partial class Career
    {
        // A conditional adult workload. Do not invent appearances in official ledgers.
        void WorkEra9()
        {
            foreach(var group in Players.Concat(Farm).Concat(Reserve82).Where(p=>p.Team>=0 &&
                !p.Retired && !p.Relief && p.ReturnDay<=Day && p.AgeIn(SeasonYear)<31).GroupBy(p=>p.Team))
            {
                int t=group.Key;
                var staff=TeachingStaff41(t);
                foreach(var role in group.GroupBy(x=>x.Position))
                {
                    int rank=0;
                    foreach(var p in role.OrderByDescending(x=>Estimate9(t,x)).ThenBy(x=>x.Id,StringComparer.Ordinal))
                    {
                        bool bench=p.InSystem || Reserve82.Contains(p);
                        bool core=!bench && ++rank<=RoleSlots(p.Position);
                        int games=bench?28:core?48:18;
                        if(Keeper42(p))games=games*2/3;
                        var league=Nhl82.Is(t)?League33.Nhl:Lower7(t) || bench?League33.Vhl:League33.Khl;
                        double scale=PracticeSpeed41(staff,p);
                        double unit=MatchUnits9(p,Development33.NormalMinutes(p.Position),league,Development33.Anchor(league),scale);
                        for(int i=0;i<4;i++)
                        {
                            Earn33(p,true,unit*games*.25);
                            Earn33(p,false,25*scale);
                        }
                    }
                }
            }
        }

        void ReadinessEra9(StreamWriter file,int seed)
        {
            foreach(string league in new[]{"KHL","VHL","NHL","MHL"})
            {
                int[] clubs=league=="KHL"?Khl7().ToArray():league=="VHL"?Vhl7():league=="NHL"?Nhl82.Teams:
                    JuniorData41.Clubs.Keys.OrderBy(x=>x).ToArray();
                var unique=new Dictionary<string,Player>();
                int[] shortByRole=new int[3];
                int below=0,thin=0,red=0,unpaid=0,high=0;
                long cash=0,debt=0,wages=0;
                string[] roles={"Вратарь","Защитник","Нападающий"};
                foreach(int t in clubs)
                {
                    var team=league=="MHL"?Youth41.Where(p=>p.JuniorClub41==t && YouthAllowed9(p)).ToArray():
                        league=="NHL"?Main82(t).Where(Ready88).ToArray():DomesticPool15(t);
                    bool missing=false;
                    for(int i=0;i<3;i++)
                    {
                        int gap=Math.Max(0,RoleSlots(roles[i])-team.Count(x=>x.Position==roles[i]));
                        shortByRole[i]+=gap;
                        if(gap>0)missing=true;
                    }
                    if(missing)thin++;
                    if(Shortage15(team)!="")below++;
                    foreach(var p in team)unique[p.Id]=p;
                    if(league=="MHL")continue;
                    cash+=Money(t);debt+=Accounts[t].Debt;wages+=AnnualWages(t);
                    if(Money(t)<0)red++;
                    if(Accounts[t].Unpaid73>0)unpaid++;
                    if(Nhl82.Is(t)?Count82(t,CapYear82).Used>Count82(t,CapYear82).Limit(CapYear82):
                        Limits41(t,registered:true).Cap>Cap73(t)*Million41)high++;
                }
                var pool=unique.Values.ToArray();
                var levels=pool.Select(x=>x.Overall).OrderBy(x=>x).ToArray();
                int q(double fraction)=>levels.Length==0?0:levels[(int)((levels.Length-1)*fraction)];
                decimal scale=league=="NHL"?10000000m:1000000m;
                file.WriteLine(string.Join(",",seed,SeasonYear,league,clubs.Length,pool.Length,
                    pool.Count(p=>p.AgeIn(SeasonYear)<=23),pool.Count(p=>p.AgeIn(SeasonYear)>=35),
                    pool.Count(p=>p.School9),levels.DefaultIfEmpty().Average().ToString("F2"),q(.05),q(.5),q(.95),q(1),
                    levels.Count(v=>v>=90),levels.Count(v=>v>=93),shortByRole[0],shortByRole[1],shortByRole[2],thin,below,
                    cash/scale,debt/scale,wages/scale,red,unpaid,high));
            }
        }

        internal void AuditEra9(string root,int count)
        {
            if(!World73 || !HasNhl82 || Playing16.Count()!=84)throw new InvalidDataException("opening field");
            DelegateDepth=true;
            int seed=BargainingSeed;
            using(var seasons=new StreamWriter(Path.Combine(root,"world.csv"),false,Encoding.UTF8){AutoFlush=true})
            using(var roles=new StreamWriter(Path.Combine(root,"roles.csv"),false,Encoding.UTF8){AutoFlush=true})
            {
                seasons.WriteLine("seed,august,year_elapsed_ms,save_bytes,read_ok,save_read_ms,mhl_played,mhl_technical,mhl_intake,left_school,main,farm,reserve_nhl,unsigned_nhl,free,search,outside,archive,retired_total,staff_candidates,interns,certified,school_posts,pro_alumni,head_alumni,staff_exits,pro_posts,pro_vacancies,head_vacancies,duplicate_pro_posts,duplicate_staff,duplicate_players");
                roles.WriteLine("seed,august,league,clubs,available,age_u24,age_35plus,school_flag,mean,p05,p50,p95,max,ovr90,ovr93,goalie_gap,def_gap,forward_gap,thin,below_2_5_10,cash_m,debt_m,wages_m,negative_cash,unpaid,over_limit");
                for(int i=0;i<=count;i++)
                {
                    var watch=Stopwatch.StartNew();
                    int technical=0,played=0,added=0,left=0;
                    if(i>0)
                    {
                        int first=August(SeasonYear),last=August(SeasonYear+1);
                        var ids=new HashSet<string>(Youth41.Select(x=>x.Id));
                        for(Day=first;Day<last;Day++)
                        {
                            int md=Date.Month*100+Date.Day;
                            if(md==602 || md==627 || md==701)DraftDay84();
                            if(md==601)ReviewDeals41();
                            JobDay9();
                            if(Date.Day==1 || Date.Day==8 || Date.Day==9)YouthDayMarket9();
                            if(Date.Day==1 || Date.Day==15)SearchDay9();
                            if(md==701 || md==928)FinanceDay82();
                            if(md==531 || md==731){ExpireStaff();ResolveStaff23();}
                            if(md==331)WorkEra9();
                            YouthDay41();
                        }
                        var games=JuniorGames41.Where(x=>x.Year==SeasonYear).ToArray();
                        technical=games.Count(x=>x.Missing9!=0);
                        played=games.Length-technical;
                        OpenNewSeason(true);
                        added=Youth41.Count(x=>!ids.Contains(x.Id));
                        left=ids.Count-Youth41.Count(x=>ids.Contains(x.Id));
                    }
                    long elapsed=watch.ElapsedMilliseconds;
                    watch.Restart();
                    long bytes=0;
                    int read=0;
                    if(i==0 || i==3 || i==count || i%5==0)
                    {
                        var path=Path.Combine(root,"world-"+SeasonYear+".xml");
                        Saves.Write(this,path);
                        bytes=new FileInfo(path).Length;
                        try
                        {
                            var copy=Saves.Read(path);
                            if(copy.SeasonYear!=SeasonYear || copy.Day!=Day || copy.Youth41.Count!=Youth41.Count ||
                               copy.Outside9.Count!=Outside9.Count || copy.Exits9.Count!=Exits9.Count ||
                               copy.Graduates.Count!=Graduates.Count || copy.JuniorGames41.Count!=JuniorGames41.Count)
                                throw new InvalidDataException("reload counts differ");
                            read=1;
                        }
                        catch(Exception e){read=-1;Console.WriteLine("LOAD "+SeasonYear+" "+e);}
                    }
                    long io=bytes>0?watch.ElapsedMilliseconds:0;
                    var alumni=Graduates.Where(x=>x.FromId!=null).ToArray();
                    var names=new HashSet<string>(alumni.Select(x=>x.Name));
                    var staff=StaffDeals.Where(x=>x.Until>Day && x.Role>=0 && x.Role<5 && Named18(x.Name)).ToArray();
                    var positions=staff.GroupBy(x=>new{x.Club,x.Role}).ToArray();
                    int vacancies=5*Playing16.Count()-positions.Length;
                    int dupStaff=staff.GroupBy(x=>x.Name).Sum(x=>x.Count()-1)+
                        alumni.Select(x=>x.FromId).Concat(StaffExits9.Select(x=>x.FromId)).GroupBy(x=>x).Sum(g=>g.Count()-1)+
                        Jobs9.Where(x=>x.End<0 && !string.IsNullOrEmpty(x.FromId)).GroupBy(x=>x.FromId).Sum(g=>g.Count()-1);
                    int dupPlayers=Everyone31().Concat(Outside9).Concat(Reserve82).Concat(Draft84.Unsigned).Select(x=>x.Id)
                        .Concat(Exits9.Select(x=>x.Id)).GroupBy(x=>x).Sum(g=>g.Count()-1);
                    string row=string.Join(",",seed,SeasonYear,elapsed,bytes,read,io,played,technical,added,left,
                        Players.Count(p=>!p.Retired && p.Team>=0),Farm.Count+Independent41.Count,Reserve82.Count,Draft84.Unsigned.Count,
                        Players.Count(p=>!p.Retired && p.Team<0),Players.Count(x=>x.Search9>0),Outside9.Count,Exits9.Count,Retirements,
                        PeopleMarket.Where(x=>Named18(x.Name) && x.Role!=5).Select(x=>x.Name).Distinct().Count(),
                        alumni.Count(x=>!x.Certified9),alumni.Count(x=>x.Certified9),Jobs9.Count(x=>x.End<0 && x.School>0),
                        staff.Count(x=>names.Contains(x.Name)),staff.Count(x=>x.Role==0 && names.Contains(x.Name)),StaffExits9.Count,
                        staff.Length,vacancies,Playing16.Count()-positions.Count(x=>x.Key.Role==0),
                        staff.Length-positions.Length,dupStaff,dupPlayers);
                    seasons.WriteLine(row);Console.WriteLine(row);
                    ReadinessEra9(roles,seed);
                }
            }
        }
    }
}
