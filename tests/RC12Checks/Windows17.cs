using System;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using static Acceptance17.Read17;

namespace HockeyOffice
{
    // Typed read-only views. The shipping assembly computes the rules, tables and payroll.
    internal static class Windows17
    {
        internal static readonly DateTime Epoch=(DateTime)Get(GameType("Fixture"),"Start");
        internal static int August(int year)=>(int)Call(typeof(Career),"August",year);
        internal static bool IsNorth(int t)=>(bool)Call(GameType("Nhl82"),"Is",t);
        internal static int Slot(int id)=>(int)Call(GameType("Registry7"),"VSlot",id);
        internal static int VId(int t)=>(int)Call(GameType("Registry7"),"VId",t);
        internal static decimal Scale(int t)=>(decimal)Call(GameType("ClubMoney86"),"Scale",t);
        internal static int AgeIn(this Player p,int y)=>(int)Call(p,"AgeIn",y);
        internal static int FormTier(this Player p)=>(int)Call(p,"FormTier");
        internal static bool Covers(this Sponsor6 d,int y)=>(bool)Call(d,"Covers",y);
        internal static List<MatchPlayer> SummaryRoster(this PeriodGame g)=>(List<MatchPlayer>)Call(g,"SummaryRoster");
        internal static int TeamAt(this PeriodGame g,int side)=>(int)Call(g,"TeamAt",side);
        internal static bool Compact(this PeriodGame g)=>(bool)Get(g,"SummaryOnly");
        internal static bool Dynamic(this Career c)=>(bool)Get(c,"Dynamic7");
        internal static IEnumerable<int> Offices(this Career c)=>(IEnumerable<int>)Get(c,"Offices7");
        internal static IEnumerable<int> Playing(this Career c)=>(IEnumerable<int>)Get(c,"Playing16");
        internal static void Validate65(this Career c)=>Call(c,"Validate65");
        internal static bool Lower7(this Career c,int t)=>(bool)Call(c,"Lower7",t);
        internal static bool Suspended16(this Career c,int t)=>(bool)Call(c,"Suspended16",t);
        internal static string LeagueName7(this Career c,int t,int y=0)=>(string)Call(c,"LeagueName7",t,y);
        internal static IEnumerable<Player> LowerRoster7(this Career c,int id)=>(IEnumerable<Player>)Call(c,"LowerRoster7",id);
        internal static IEnumerable<Player> Eligible73(this Career c,int t)=>(IEnumerable<Player>)Call(c,"Eligible73",t);
        internal static IEnumerable<Player> Everyone31(this Career c)=>(IEnumerable<Player>)Call(c,"Everyone31");
        internal static int KeeperLimit64(this Career c,int t)=>(int)Call(c,"KeeperLimit64",t);
        internal static int Cap73(this Career c,int t)=>(int)Call(c,"Cap73",t);
        internal static long Minimum41(this Career c,int t)=>(long)Call(c,"Minimum41",t);
        internal static long Money(this Career c,int t)=>(long)Call(c,"Money",t);
        internal static long Reserved14(this Career c,int t)=>(long)Call(c,"Reserved14",t);
        internal static long AnnualCash82(this Career c,int t)=>(long)Call(c,"AnnualCash82",t);
        internal static int Parent14(this Career c,int t)=>(int)Call(c,"Parent14",t);
        internal static DateTime Registration41(this Career c,int t,int y)=>(DateTime)Call(c,"Registration41",t,y);
        internal static bool CountsAt64(this Career c,int t,Player p)=>(bool)Call(c,"CountsAt64",t,p);
        internal static string PauseDraft84(this Career c)=>(string)Call(c,"PauseDraft84");
        internal static string RegistrationForAdvance15(this Career c,int t)=>(string)Call(c,"RegistrationForAdvance15",t);
        internal static string CheckRegistration82(this Career c,int t)=>(string)Call(c,"CheckRegistration82",t);
        internal static IEnumerable<PeriodGame> MatchesOn(this Career c,int d)=>(IEnumerable<PeriodGame>)Call(c,"MatchesOn",d);
        internal static IEnumerable<PeriodGame> SeasonMatches(this Career c,int y)=>(IEnumerable<PeriodGame>)Call(c,"SeasonMatches",y);
        internal static VhlLine[] VhlTable(this Career c,int y)=>(VhlLine[])Call(c,"VhlTable",y);
        internal static bool NorthFree14Test(this Career c,Player p)=>(bool)Call(c,"NhlMarket82",p);
        internal static Player[] Signed14Test(this Career c,int t)=>((IEnumerable<Player>)Call(c,"Main82",t)).ToArray();
        internal static Player[] Reserves14Test(this Career c,int t)=>((IEnumerable<Player>)Call(c,"Subs82",t)).ToArray();
        internal static int[] Availability14Test(this Career c,int t)
        {
            var a=(c.Lower7(t)?c.Eligible73(t).Where(p=>p.LastFarmGame!=c.Day &&
                (p.AffiliateId==0 || p.AssignedDay<c.Day)):c.Players.Where(p=>p.Team==t && !p.Retired))
                .Where(p=>p.ReturnDay<=c.Day && p.WaiverUntil==0).ToArray();
            return new[]{a.Count(p=>p.Position=="Вратарь"),a.Where(p=>p.Position!="Вратарь")
                .Select(p=>Call(GameType("ForeignQuota"),"Key",p)).Distinct().Count()};
        }
        internal static class Rules
        {
            static readonly Type Type=GameType("NhlRules82");
            internal static int Team(string id)=>(int)Call(Type,"Team",id);
            internal static int Year(DateTime date)=>(int)Call(Type,"Year",date);
            internal static long Upper(int y)=>(long)Call(Type,"Upper",y);
            internal static long Lower(int y)=>(long)Call(Type,"Lower",y);
            internal static long SummerLimit(int y)=>(long)Call(Type,"SummerLimit",y);
            internal static DateTime Filing(int y)=>(DateTime)Call(Type,"Filing",y);
            internal static DateTime Deadline(int y)=>(DateTime)Call(Type,"Deadline",y);
        }
        internal sealed class Amounts
        {
            internal readonly object Value;
            internal Amounts(object v){Value=v;}
            internal long Cap=>(long)Get(Value,"Cap");
            internal long Floor=>(long)Get(Value,"Floor");
            internal int Active=>(int)Get(Value,"Active");
            internal long Low=>(long)Get(Value,"Low");
            internal long High=>(long)Get(Value,"High");
            internal long Used=>(long)Get(Value,"Used");
            internal long Relief=>(long)Get(Value,"Relief");
            internal long Carry=>(long)Get(Value,"Carry");
            internal long Exception=>(long)Get(Value,"Exception");
            internal long Kept=>(long)Get(Value,"Kept");
            internal long Bought=>(long)Get(Value,"Bought");
            internal long Over=>(long)Get(Value,"Over");
            internal long Bonuses=>(long)Get(Value,"Bonuses");
            internal long Cash=>(long)Get(Value,"Cash");
            internal long SummerCharge=>(long)Get(Value,"SummerCharge");
            internal long Limit(int y)=>(long)Call(Value,"Limit",y);
        }
        static int CapYear(Career c)=>(int)Get(c,"CapYear82");
        internal static long Carry12(this Career c,int t)=>(long)Call(c,"Carry88",t,CapYear(c)+1);
        internal static int Max12(this Career c)=>(int)Call(c,"MaxActive82",CapYear(c));
        internal static Amounts North12(this Career c,int t)=>new Amounts(Call(c,"Count82",t,CapYear(c)));
        internal static Amounts Limits41(this Career c,int t,bool? registered=null)=>
            new Amounts(Call(c,"Limits41",t,null,null,0,0,registered));
        internal static string LegalRecall12(this Career c,int t,Amounts now)
        {
            int y=CapYear(c);
            if(now.Active>=c.Max12() || c.Date>new DateTime(y+1,4,10))return "";
            var subs=c.Reserves14Test(t);
            foreach(var p in subs.Where(q=>(bool)Call(c,"Ready88",q))){
                var after=new Amounts(Call(c,"Count82",t,y,c.Signed14Test(t).Concat(new[]{p}),subs.Where(q=>q!=p)));
                if(after.Exception<=now.Exception && Call(c,"Valid82",after.Value,y)==null)return p.Id;
            }
            return "";
        }
        internal static string PlayoffIssue82(this Career c,int team,out long cost)
        {
            object[] a={team,0L};var s=(string)Call(c,"PlayoffIssue82",a);cost=(long)a[1];return s;
        }
        internal static Date7 DateOf(object f)=>new Date7{Day=(int)Get(f,"Day"),Home=(int)Get(f,"Home"),Away=(int)Get(f,"Away")};
        internal static Date7[] Schedule(this Career c,int y)=>Items(Call(c,"Schedule",y)).Select(DateOf).ToArray();
        internal static Date7[] NhlSchedule82(this Career c,int y)=>Items(Call(c,"NhlSchedule82",y)).Select(DateOf).ToArray();
        internal static Date7[] LowerCalendar14Test(this Career c,int y)
        {
            var field=(Field7)Call(c,"FieldFor7",y);
            if(field.Custom)return field.Lower.Select(f=>new Date7{Day=August(y)+f.Day,Home=f.Home,Away=f.Away}).ToArray();
            return ((int[][])Get(GameType("Career+VhlSource41"),"Dates")).Select(r=>(VhlGame)Call(c,"VhlFixture41",r,y))
                .Select(f=>new Date7{Day=f.Day,Home=Slot(f.Home),Away=Slot(f.Away)}).ToArray();
        }
        internal sealed class Stat
        {
            readonly object Value;
            internal Stat(object v){Value=v;}
            internal string Id=>(string)Get(Value,"Id");
            internal string League=>(string)Get(Value,"League");
            internal string Role=>(string)Get(Value,"Role");
            internal int Age=>(int)Get(Value,"Age");
            internal int Stage=>(int)Get(Value,"Stage");
            internal int Goals=>(int)Get(Value,"Goals");
            internal int Against=>(int)Get(Value,"Against");
            internal int Side=>(int)Get(Value,"Side");
            internal int Saves=>(int)Get(Value,"Saves");
            internal int Shots=>(int)Get(Value,"Shots");
            internal int Assists=>(int)Get(Value,"Assists");
            internal int Ice=>(int)Get(Value,"Ice");
            internal bool Goalie=>(bool)Get(Value,"Goalie");
            internal int Club=>(int)Get(Value,"Club");
            internal int Played=>(int)Get(Value,"Played");
            internal int Wins=>(int)Get(Value,"Wins");
            internal int Overtime=>(int)Get(Value,"Overtime");
            internal int Shootouts=>(int)Get(Value,"Shootouts");
            internal int For=>(int)Get(Value,"For");
            internal int Points=>(int)Get(Value,"Points");
            internal int Games=>(int)Get(Value,"Games");
            internal int Seconds=>(int)Get(Value,"Seconds");
            internal int Pim=>(int)Get(Value,"Pim");
        }
        static Stat[] Stats(object a)=>Items(a).Select(x=>new Stat(x)).ToArray();
        internal static Stat[] Unpack(string sheet)=>Stats(Call(GameType("Sheets24"),"Unpack",sheet));
        internal static Stat[] Standings(this Career c,int y)=>Stats(Call(c,"Standings",y));
        internal static Stat[] NhlStandings82(this Career c,int y)=>Stats(Call(c,"NhlStandings82",y));
        internal static Stat[] YearStats(Career c,int y)=>Stats(Get(Activator.CreateInstance(GameType("YearStats5"),
            BindingFlags.NonPublic|BindingFlags.Instance,null,new object[]{c,y},null),"Totals"));
        internal static readonly (string Id,string Currency)[] Profiles=Items(Get(GameType("Terms65"),"All"))
            .Select(x=>((string)Get(x,"Id"),(string)Get(x,"Currency"))).ToArray();
    }
}
