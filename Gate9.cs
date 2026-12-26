using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        internal static bool ForeignClub9(int t)=>t==8 || t==9 || t==21;
        internal bool ForeignPlayer9(Player p)=>ForeignQuota.Counts(p,SeasonYear);
        internal static bool RussianEligible9(Player p)=>ForeignQuota.Russia9(p);

        internal bool KhlAge9(int t,Player p)
        {
            int age=p.AgeIn(SeasonYear);
            return age>=18 || age==17 && (!ForeignClub9(t) || p.Medical9);
        }

        // Article 40 applies to the club list, not to the subset dressing today.
        // Old slots do not certify every citizenship. Refuse a proven shortage
        // without assigning a nationality to players with incomplete records.
        internal bool KhlLocals9(int t,IEnumerable<Player> registered)
        {
            if(!ForeignClub9(t))return true;
            string host=t==8?"Казахстан":t==9?"Беларусь":"Китай";
            return ForeignQuota.Unique(registered.Where(p=>!p.Retired && KhlAge9(t,p)))
                .Where(p=>ForeignQuota.Local9(p,host)!=false).Take(10).Count()==10;
        }

        // Add an eligible reserve after the regular groups have been formed.
        // Registration alone awards no shifts, experience or appearances.
        MatchSelection Dress9(int team,MatchSelection s,Player[] forwards,Player[] defence)
        {
            if(!World73 || !Khl7().Contains(team) || s.Keepers.Length<2)return s;
            var extra=forwards.Concat(defence).Except(s.Skaters)
                .Where(p=>p.AgeIn(SeasonYear)<=20 && (ForeignClub9(team) || RussianEligible9(p)))
                .OrderBy(p=>p.AgeIn(SeasonYear)>19);
            foreach(var p in extra)
            {
                if(s.Forwards.Length+s.Defenders.Length>=20)break;
                if(KhlSheet9(team,s.All.Concat(new[]{p}).ToArray())!=null)continue;
                if(p.Position=="Защитник")s.Defenders=s.Defenders.Concat(new[]{p}).ToArray();
                else s.Forwards=s.Forwards.Concat(new[]{p}).ToArray();
            }
            return s;
        }

        // Re-read the club's list for the actual protocol. A saved starter or
        // a proposed line is not an entitlement to dress an unavailable player.
        internal string KhlProtocol9(int t,PeriodGame match)
        {
            if(!World73 || !Khl7().Contains(t))return null;
            int side=match.Home==t?0:1;
            var rows=match.Squad.Where(x=>x.Side==side).ToArray();
            var ids=new HashSet<string>(rows.Select(x=>x.Id),StringComparer.Ordinal);
            var team=Players.Where(x=>x.Team==t && !x.InSystem && !x.Retired).ToArray();
            var dressed=team.Where(x=>ids.Contains(x.Id)).ToArray();
            if(match.Day!=Day || match.TeamAt(side)!=t || ids.Count!=rows.Length || dressed.Length!=rows.Length ||
                dressed.Any(p=>rows.Single(x=>x.Id==p.Id).Goalie!=Keeper42(p)))
                return "КХЛ · состав в протоколе устарел.";
            if(!KhlLocals9(t,team))return "КХЛ · проверьте гражданство в основной заявке.";
            return KhlSheet9(t,dressed);
        }

        // Art. 42. A U19 also qualifies for the U20 slot but cannot occupy both.
        internal string KhlSheet9(int t,Player[] players)
        {
            if(players.Any(p=>p.Team!=t || p.InSystem || p.Retired || !KhlAge9(t,p) || !Available15(p)))
                return "КХЛ · проверьте возраст, медицинский допуск и доступность игроков.";
            if(players.Select(ForeignQuota.Key).Distinct().Count()!=players.Length)
                return "КХЛ · игрок заявлен дважды.";
            int goalies=players.Count(Keeper42),field=players.Length-goalies;
            if(goalies<2 || goalies>3 || field<13 || field>20)
                return "КХЛ · нужны 13–20 полевых игроков и 2–3 вратаря.";
            if(!ForeignClub9(t))
            {
                if(players.Count(ForeignPlayer9)>ForeignQuota.Limit)return "КХЛ · на матч допускается до пяти легионеров.";
                if(players.Count(p=>Keeper42(p) && ForeignPlayer9(p))>1)return ForeignQuota.KeeperWarning;
            }
            if(field>18)
            {
                var juniors=players.Where(p=>!Keeper42(p) && p.AgeIn(SeasonYear)<=20 &&
                    (ForeignClub9(t) || RussianEligible9(p))).ToArray();
                if(juniors.Length<field-18 || field==20 && !juniors.Any(p=>p.AgeIn(SeasonYear)<=19))
                    return "КХЛ · дополнительные полевые места до 19 и до 20 лет, в российском клубе с допуском за сборную России.";
            }
            return null;
        }
    }
}
