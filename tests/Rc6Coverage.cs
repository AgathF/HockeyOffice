using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;

namespace HockeyOffice
{
    internal static class Rc6Coverage
    {
        static IEnumerable<string> Rows(Career c)
        {
            var pool=c.Players.Concat(c.Reserve82).Select(p=>new{p,team=p.Team,kind="roster"}).Concat(
                c.Farm.Where(p=>!p.Relief && !p.Retired).Select(p=>{
                    bool loan=p.AffiliateId>0 && c.Loan24(p,Registry7.VSlot(p.AffiliateId));
                    return new{p,team=loan?Registry7.VSlot(p.AffiliateId):p.Team,kind=loan?"loan":"farm"};
                }));
            return pool.Select(x=>string.Join(";",x.p.Id,x.p.Name,x.p.Team,x.team,x.team<0?"FA":Hockey.Clubs[x.team],
                x.team<0?"FA":Nhl82.Is(x.team)?"NHL":c.Lower7(x.team)?"VHL":"KHL",x.p.Position,x.p.BirthYear,
                ForeignQuota.Country(x.p),x.p.NhlCountry82,x.kind,
#if RC5_BASELINE
                "",""));
#else
                ForeignQuota.Evidence64(x.p),ForeignQuota.Conflict64(x.p)?1:0));
#endif
        }

        [STAThread] static int Main(string[] args)
        {
            Console.OutputEncoding=Encoding.UTF8;
            var home=Environment.GetEnvironmentVariable("HOCKEY_HOME");
            if(string.IsNullOrEmpty(home))throw new InvalidOperationException("Run the isolated RC6 study.");
            var members=CoopChecks.People(3);
            members[0].Club=0;
            members[1].Club=NhlRules82.Team("CHI");
            members[2].Club=Registry7.Lower.First();
            string[] rows;
            using(var s=Session.Create(Path.Combine(home,"country.hcoop"),3,false,members,4204))
                rows=Rows(s.Model).ToArray();
#if RC5_BASELINE
            File.WriteAllLines(Path.Combine(home,"Roster.csv"),new[]{"id;name;Team;playingTeam;club;league;position;birthYear;country;nhl;kind"}
                .Concat(rows.Select(x=>string.Join(";",x.Split(';').Take(11)))),Encoding.UTF8);
            return 0;
#else
            if(args.Length>0)using(var old=Session.Load(args[0]))
            {
                if(!Rows(old.Model).OrderBy(x=>x).SequenceEqual(rows.OrderBy(x=>x)))
                    throw new InvalidDataException("Opening roster differs from the RC5 copy.");
                Console.WriteLine("PASS RC5 migration · identical clubs, loans, identities and country display for "+rows.Length);
            }
            File.WriteAllLines(Path.Combine(home,"Roster64.csv"),new[]{"id;name;Team;playingTeam;club;league;position;birthYear;country;nhl;kind;evidence;conflict"}.Concat(rows),Encoding.UTF8);
            var baseline=Path.Combine(home,"before.csv");
            if(!File.Exists(baseline))return 0;
            var oldRows=File.ReadLines(baseline).Skip(1).Select(x=>x.Split(';')).ToDictionary(x=>x[0]);
            var data=rows.Select(x=>x.Split(';')).ToArray();
            if(data.Length!=oldRows.Count || data.Select(x=>x[0]).Distinct().Count()!=data.Length ||
                data.Any(x=>!oldRows[x[0]].Take(8).SequenceEqual(x.Take(8)) || oldRows[x[0]][10]!=x[10]))
                throw new InvalidDataException("RC5 identities do not match.");
            var result=new List<string>{"Лига;Группа;Клуб;Игроков;Страна RC5;Страна RC6;Гражданство;Спортивная страна;Биография;Реестр RC5;Справочник RC5;Без страны;Расхождения (в составе итогов);Игровая академия"};
            string Row(string league,string kind,string name,string[][] g)
            {
                int count(string k)=>g.Count(x=>x[11]==k);
                return string.Join(";",league,kind,name,g.Length,g.Count(x=>oldRows[x[0]][8]!=""),g.Count(x=>x[8]!=""),
                    count("citizen"),count("sport"),count("bio"),count("registry"),count("directory"),count("missing"),
                    g.Count(x=>x[12]=="1"),g.Count(x=>x[0].StartsWith("academy-",StringComparison.Ordinal)));
            }
            foreach(var group in data.GroupBy(x=>new{league=x[5],kind=x[10]}).OrderBy(x=>x.Key.kind).ThenBy(x=>x.Key.league))
            {
                var key=group.Key;
                string label=key.kind=="loan"?"Командированы":key.kind=="farm"?"Резерв академии":key.league=="FA"?"Свободные агенты":
                    key.league=="NHL"?"Основа и резерв":"Состав";
                string total=Row(key.league,label,"Итого",group.ToArray());
                result.Add(total);
                Console.WriteLine(total);
                if(key.league!="FA")foreach(var club in group.GroupBy(x=>x[4]).OrderBy(x=>x.Key,StringComparer.Ordinal))
                    result.Add(Row(key.league,label,club.Key,club.ToArray()));
            }
            if(data.Count(x=>x[5]=="KHL" && x[10]=="roster" && oldRows[x[0]][8]=="")!=417 ||
                data.Any(x=>x[8]=="" && !x[0].StartsWith("academy-",StringComparison.Ordinal)))
                throw new InvalidDataException("Recheck missing country.");
            File.WriteAllLines(Path.Combine(home,"RC6-Coverage.csv"),result,Encoding.UTF8);
            return 0;
#endif
        }
    }
}
