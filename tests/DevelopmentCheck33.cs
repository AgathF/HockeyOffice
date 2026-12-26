using System;
using System.Linq;
using System.IO;
using System.Text;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Globalization;
using HockeyOffice;

namespace HockeyOffice
{
    // Private entry points exposed only in the study build.
    public partial class Career
    {
        internal void EarnForTest33(Player p, double units) { Earn33(p,false,units); }
        internal void AgeForTest33(Player p) { AgeSeason33(p); }
        internal void AcademyForTest33() { AcademyYear41(); }
        internal void AIForTest33() { FarmMorning(); }
    }
}

internal static class DevelopmentCheck33
{
    static int checks;
    static readonly string[] positions={"Нападающий","Защитник","Вратарь"};
    static void Check(bool value,string label)
    {
        checks++;
        if(!value) throw new InvalidDataException(label);
    }
    static Player Model(string pos,int level=65,int age=18,int i=0)
    {
        var p=new Player { Id="g33-"+i, Team=0, Position=pos, Name="Тест", BirthYear=2026-age, Overall=level,
            Ceiling=98,Attributes=Enumerable.Repeat(level,6).ToArray(),HeightCm=185,BaseWeightKg=85,
            NaturalFitness=75,HockeySense=level,InjuryRisk=50,PeakAge=pos=="Вратарь"?28:pos=="Защитник"?26:25,
            FaceoffRating=level,Discipline=68,Teamwork=70,Leadership=66 };
        p.Initialize31(0);
        return p;
    }
    static void Curves(Career c)
    {
        var keys=new List<string>{"key;position;curve;channel;age18;age25;age30;age36"};
        foreach(bool goalie in new[]{false,true})
        foreach(var skill in Skills31.For(goalie))
        {
            var p=Model(goalie ? positions[2] : positions[0]);
            if(!goalie)
            {
                var defender=Model(positions[1]);
                var defence=new[]{18,25,30,36}.Select(age=>Development33.Rate(defender,2026+age-18,skill.Key));
                keys.Add(string.Join(";",skill.Key,"D",Development33.Curve(skill.Key),skill.Channel,
                    string.Join(";",defence.Select(x=>x.ToString("F3")))));
            }
            var rates=new[]{18,25,30,36}.Select(age=>Development33.Rate(p,2026+age-18,skill.Key)).ToArray();
            keys.Add(string.Join(";",skill.Key,goalie?"G":"F",Development33.Curve(skill.Key),skill.Channel,
                string.Join(";",rates.Select(x=>x.ToString("F3")))));
            Check(rates[0]>=rates[3] && rates.All(x=>x>=-4.5 && x<=3.2),"curve "+skill.Key);
            p.Focus31(skill.Key);
            byte before=p.Profile31.Points[skill.Index];
            for(int i=1;i<=26 && before==p.Profile31.Points[skill.Index];i++)
            {
                c.Day=i;
                c.EarnForTest33(p,24);
            }
            Check(before<p.Profile31.Points[skill.Index],"focus "+skill.Key);
            Check(p.Overall==Skills341.Round(Skills341.Level(p)),"OVR");
        }
        Check(keys.Count==77 && keys.Skip(1).Select(x=>x.Split(';')[0]).Distinct().Count()==48,"48 keys, two skater roles");
        File.WriteAllLines("curves33.csv",keys);
        c.Day=0;
        var old=Model(positions[0],80,37);
        Check(old.AgingRate(2026,0)<old.AgingRate(2026,2),"old motor vs reading");
        c.AgeForTest33(old);
        var digest=Wire.Json().Serialize(old.Progress33)+string.Join(",",old.Attributes);
        c.AgeForTest33(old);
        Check(digest==Wire.Json().Serialize(old.Progress33)+string.Join(",",old.Attributes),"annual duplicate");
        var cap=Model(positions[0],78);
        cap.Ceiling=cap.Overall;
        c.EarnForTest33(cap,99);
        c.IceGrowth33(cap,30,League33.Khl,80);
        Check(cap.Overall==cap.Ceiling && cap.PracticeProgress==0 && cap.MinutesCredit==0,"cap");
        Check(Development33.Challenge(88,62)<Development33.Challenge(88,84) &&
              Development33.Challenge(60,84)<Development33.Challenge(60,62),"opponent suitability");
        Console.WriteLine("OK 28 + 20 named skills, training, ageing, cap and opponent suitability");
    }
    // Synthetic paired training blocks. No simulated matches, transfers or roster quotas.
    static int TimeToFive(Career c,string pos,int start,int i)
    {
        var p=Model(pos,start,18,i);
        for(int d=1;d<=365*9;d++)
        {
            c.Day=d;
            c.SeasonYear=2026+(d-1)/365;
            if(d%365==1 && d>1) c.AgeForTest33(p);
            int slot=(d-1)%365;
            bool play=slot<240 && slot%4==0;
            if(play)
            {
                double minutes=Development33.NormalMinutes(pos);
                Development33.GameLoad(p,c.SeasonYear,d,minutes,League33.Khl);
                c.IceGrowth33(p,minutes,League33.Khl,78);
            }
            int load=play || slot%4==1 || slot>=324 ? 0 : 2;
            Development33.Recover(p,c.SeasonYear,d,load,1,0,play);
            if(load==2) c.EarnForTest33(p,1);
            if(p.Overall>=start+5) return d;
        }
        return -1;
    }
    static void Paired(Career c)
    {
        var samples=new List<string>{"position;pair;days60to65;days85to90"};
        foreach(var pos in positions)
        {
            int faster=0, reached=0;
            for(int i=1;i<=16;i++)
            {
                int lo=TimeToFive(c,pos,60,i);
                int hi=TimeToFive(c,pos,85,i);
                if(hi>0) reached++;
                if(lo>0 && (hi<0 || lo<hi)) faster++;
                samples.Add(string.Join(";",pos,i,lo,hi));
            }
            Check(faster>=13,"progress ordering "+pos);
            Console.WriteLine("{0}: low earlier {1}/16, high reached {2}/16",pos,faster,reached);
        }
        File.WriteAllLines("paired33.csv",samples);
        c.Day=0; c.SeasonYear=2026;
    }
    static void Minutes(Career c)
    {
        foreach(string pos in positions)
        {
            var group=Enumerable.Range(0,6).Select(i=>Model(pos)).ToArray();
            for(int day=1;day<=120;day++)
            {
                c.Day=day;
                for(int i=0;i<group.Length;i++)
                {
                    var p=group[i];
                    bool match=day%3==0;
                    var league=i==1 ? League33.Vhl : League33.Khl;
                    double minutes=i<=1 ? Development33.NormalMinutes(pos) : i==2 ? 1 : 0;
                    if(i==4) p.ReturnDay=125;
                    if(i==5) p.RehabDays=10;
                    if(match)
                    {
                        Development33.GameLoad(p,2026,day,minutes,league);
                        Development33.Opportunity(p,2026,day,minutes);
                        c.IceGrowth33(p,minutes,league,Development33.Anchor(league));
                    }
                    Development33.Recover(p,2026,day,0,0,0,match && minutes>0);
                }
            }
            var gains=group.Select(p=>p.Attributes.Sum()-390).ToArray();
            Console.WriteLine(pos+" 40 fixtures, channel sum K/V/1min/bench/injury/rehab: "+string.Join("/",gains));
            double cameo=gains[2]+group[2].MinutesCredit/105;
            Console.WriteLine("Cameo vs bench incl. credit: {0:F2} vs {1}",cameo,gains[3]);
            Check(gains[0]>cameo && gains[1]>cameo && cameo>gains[3] && group[3].MinutesCredit==0,"minute response");
            Check(gains[3]<0 && gains[4]==0 && gains[5]==0,"no hidden inactivity penalty");
            Check(group[3].Progress33.Misses==40 && group[4].Progress33.Misses==0,"eligible fixture accounting");
            Check(group[0].Progress33.SecondsK>0 && group[1].Progress33.SecondsV>0,"league seconds");
            Check(group[3].Rhythm<group[4].Rhythm && group[4].Rhythm>=0,"bench form");
        }
        c.Day=0;
        var sk=Model(positions[0]); var g=Model(positions[2]);
        for(int j=0;j<15;j++)
        {
            Development33.Opportunity(sk,2026,j,0);
            Development33.Opportunity(g,2026,j,0);
        }
        Check(sk.Progress33.RustLosses==1 && g.Progress33.RustLosses==0,"reserve goalie");
        for(int j=16;j<90;j++) Development33.Recover(g,2026,j,0,0,0,false);
        Check(g.Progress33.RustLosses==0 && g.Progress33.Misses==15,"calendar break");
    }
    static void Load(Career c)
    {
        var rows=new List<string>{"position;minutes;fatigue;form;efficiency;risk;injuryProbability"};
        foreach(string pos in positions)
        {
            double prior=0;
            foreach(double minutes in new[]{1,Development33.NormalMinutes(pos),2*Development33.NormalMinutes(pos)})
            {
                var p=Model(pos);
                Development33.GameLoad(p,2026,1,minutes,League33.Khl);
                var sk=new MatchPlayer{IceSeconds=(int)(60*minutes),Goalie=pos==positions[2]};
                int risk=Development33.MatchRisk(p,1);
                rows.Add(string.Join(";",pos,minutes,p.Fatigue.ToString("F3"),p.Rhythm.ToString("F3"),
                    p.Efficiency().ToString("F5"),risk,Health.Probability(sk,risk).ToString("F6")));
                Check(p.Fatigue>prior && p.Fatigue<=100 && p.Rhythm>50,"dose response");
                prior=p.Fatigue;
            }
        }
        File.WriteAllLines("load33.csv",rows);
        var days=Enumerable.Range(0,4).Select(i=>Model(positions[0])).ToArray();
        for(int k=0;k<4;k++)
        {
            var p=days[k]; p.Fatigue=60; p.Rhythm=70;
            for(int d=1;d<=7;d++)
            {
                Development33.Recover(p,2026,d,k,0,0,false);
                c.EarnForTest33(p,new[]{0,.4,1,1.55}[k]);
            }
            Console.WriteLine("load {0} week fatigue {1:F2}, rhythm {2:F2}, credit {3:F2}",k,p.Fatigue,p.Rhythm,p.PracticeProgress);
        }
        Check(days[0].Fatigue<days[2].Fatigue && days[2].Fatigue<days[3].Fatigue &&
            days[0].PracticeProgress==0 && days[2].PracticeProgress>0 && days[0].Rhythm<days[2].Rhythm,"training or rest");
        var fresh=Model(positions[1]); var aged=Model(positions[1],65,36);
        var med=Model(positions[1]); var flight=Model(positions[1]); flight.ClockGap=7;
        foreach(var p in new[]{fresh,aged,med,flight}) { p.Fatigue=60; Development33.Recover(p,2026,1,0,p==med ? 3 : 0,0,false); }
        Check(aged.Fatigue>fresh.Fatigue && fresh.Fatigue>med.Fatigue && flight.Fatigue>fresh.Fatigue,"age, medics, travel");
        double same=fresh.Fatigue;
        Development33.Recover(fresh,2026,1,0,3,3,false);
        Check(fresh.Fatigue==same,"no double rest");
        var dense=Model(positions[2]);
        for(int d=1;d<=5;d++)
        {
            Development33.GameLoad(dense,2026,d,60,League33.Khl);
            Development33.Recover(dense,2026,d,0,0,0,true);
        }
        Check(Development33.MatchRisk(dense,5)>dense.InjuryRisk && dense.Fatigue>70,"back to back");
        Check(Development33.Form(80.01)-Development33.Form(79.99)<.0002,"80 boundary");
        Check(Development33.Form(50)==1 && Development33.Form(100)==1.05,"neutral and cap");
    }
    static void Decisions(Career c)
    {
        var g=Model(positions[2],71);
        var sorted=new[]{Model(positions[2],87,i:1),Model(positions[2],68,i:2)};
        // Supply the visible comparison independently from hidden talent.
        foreach(var p in sorted.Concat(new[]{g}))c.PublicIntel9(p);
        g.Press9[0]=71;
        sorted[0].Press9[0]=87;
        sorted[1].Press9[0]=68;
        string why;
        Check(!c.PreferCall33(g,sorted,2026,out why),"avoid third goalie");
        Console.WriteLine("71 vs 87/68: "+why);
        g.Ceiling=72;
        Check(!c.PreferCall33(g,sorted,2026,out why),"same choice without hidden talent");
        Check(c.PreferCall33(g,sorted.Take(1).ToArray(),2026,out why),"cover vacancy");
        Console.WriteLine("71 vs 87/vacancy: "+why);
        int before=c.FarmCalls;
        c.Day=8;
        var roster=c.Players.Where(x=>x.Team==c.Club).Select(x=>x.Id).ToArray();
        c.AIForTest33();
        Check(roster.SequenceEqual(c.Players.Where(x=>x.Team==c.Club).Select(x=>x.Id)),"no managed moves");
        Console.WriteLine("AI calls at day 8: "+(c.FarmCalls-before));
    }
    static void Desk(Career c)
    {
        foreach(string position in positions)
        {
            var p=c.Players.First(x=>x.Team==0 && x.Position==position);
            var other=c.Players.First(x=>x.Team==1 && x.Position==position);
            string forecast=c.SkillOutlook(p,1,false);
            int ceiling=p.Ceiling;
            p.Ceiling=99;
            Check(forecast==c.SkillOutlook(p,1,false),"ceiling leak");
            p.Ceiling=ceiling;
            string saved=Wire.Json().Serialize(c.View31(p));
            using(var f=new SkillWindow31(Office.Summary31(p),n=>{}))
            {
                f.Populate(new[]{Office.Summary31(p)},new[]{c.View31(p)});
                f.RefreshGrowth33(c,p);
                var tabs=f.Controls.OfType<TabControl>().Single();
                Check(tabs.TabCount==3,"growth tab missing");
                var panel=tabs.TabPages[2].Controls.OfType<TableLayoutPanel>().Single();
                Check(panel.Controls.OfType<SortableTable>().Single().Items.Count==p.Profile31.Keys.Length,"all projections");
                Check(panel.Controls.OfType<TextBox>().Single().Text.Contains("Форма"),"explanations");
                int team=p.Team;p.Team=1;
                f.RefreshGrowth33(c,p);
                Check(tabs.TabCount==2,"no retained private page");
                p.Team=team;
            }
            Check(saved==Wire.Json().Serialize(c.View31(p)) && !c.Notes33(other).Contains("Минуты за сезон"),"read-only or privacy");
        }
    }
    static string Digest(Career c)
    {
        return Wire.Hash(string.Join("\n",c.Everyone31().Select(p=>string.Join("|",p.Id,p.Overall,p.Rhythm,p.Fatigue,
            p.MinutesCredit,p.PracticeProgress,Wire.Json().Serialize(p.Progress33),Wire.Json().Serialize(p.Profile31)))));
    }
    static void Integration(Career c)
    {
        int initial=c.Youth41.Count;
        var game=c.CreateMatch(0,1,new[]{1,2},new Player[2],true,7741);
        while(game.Period<3) Check(c.PlayPeriod(game),"played period");
        foreach(var sk in game.Squad.Where(s=>s.IceSeconds>0))
            Check(c.Players.Single(p=>p.Id==sk.Id).Progress33.SecondsK==sk.IceSeconds,"actual TOI");
        string before=Digest(c);
        c.MatchLoad(game);
        Check(Digest(c)==before,"repeated postgame");
        for(int d=32;d<=46;d++)
        {
            c.Day=d;
            c.OnlyVhlDay41();
            c.OnlyVhlDay41();
        }
        foreach(var p in c.Youth41.Concat(c.VhlPlayers41()))
        {
            int v=c.VhlStats.Where(x=>x.Id==p.Id).Sum(x=>x.Minutes);
            int m=c.JuniorStats41.Where(x=>x.Id==p.Id).Sum(x=>x.Minutes);
            Check(p.Progress33.SecondsV==60*v && p.Progress33.SecondsM==60*m,"reserve TOI");
        }
        Check(c.JuniorStats41.Any() && c.VhlStats.Any(),"both leagues");
        Console.WriteLine("15 days: {0} VHL, {1} MHL games",c.VhlGames.Count,c.JuniorGames41.Count);
        var grad=c.Youth41.First(p=>p.Team==0 && p.AgeIn(2026)>=18 && p.LastFarmGame<c.Day && p.MinutesCredit>0);
        double credit=grad.MinutesCredit;
        string data=Wire.Json().Serialize(grad.Profile31);
        c.Graduate41(grad);
        Check(c.Youth41.Count==initial-1 && c.Farm.Contains(grad) && grad.MinutesCredit==credit &&
            data==Wire.Json().Serialize(grad.Profile31),"MHL to VHL");
        string file=Path.Combine(Path.GetTempPath(),"development-"+Guid.NewGuid().ToString("N")+".xml");
        Saves.Write(c,file);
        var copy=Saves.Read(file);
        Check(Digest(copy)==Digest(c),"HM44 roundtrip");
        copy.Day=c.Day=47;copy.OnlyVhlDay41();c.OnlyVhlDay41();
        Check(Digest(copy)==Digest(c),"deterministic continuation");
        Desk(copy);
        var log=copy.Players.First(x=>x.Progress33!=null).Progress33;
        log.Acute=double.NaN;
        try { copy.ValidateProfiles31(); Check(false,"nonfinite load"); }
        catch(InvalidDataException ex) { Check(ex.Message.Contains("развития"),"invalid log"); }
        var juniors=c.Youth41.Where(p=>p.AgeIn(2026)==20).ToArray();
        c.SeasonYear=2027;c.Day=Career.August(2027);
        c.OnlyVhlYear41();
        c.ValidateProfiles31();
        int retained=juniors.Count(p=>c.Farm.Contains(p)||c.Independent41.Contains(p));
        int left=juniors.Count(p=>c.VhlMoves41.Any(x=>x.Id==p.Id && x.To==0));
        Check(retained+left==juniors.Length,"unexplained exits");
        Console.WriteLine("Isolated graduation after short sample: {0} age 20, {1} in VHL, {2} recorded exits",juniors.Length,retained,left);
    }
    static void MatchSamples()
    {
        var rows=new List<string>{"home;away;rhythm;efficiency;shots;homeControlSeconds;homeXG;homeChance;homeSaves;goals;injuries"};
        foreach(int i in new[]{0,2,4})
        foreach(double level in new[]{50,79.99,80.01,95})
        {
            var c=Career.New(0,42191);
            int a=new[]{0,2,20}[i/2], b=new[]{1,8,3}[i/2];
            foreach(var p in c.Players.Where(x=>x.Team==a)) p.Rhythm=level;
            var game=Series321.Match(c,i);
            game.Stage=0; // PlayPeriod is the exhibition entry point.
            while(game.Period<3) Check(c.PlayPeriod(game),"sample");
            var shots=game.ShotLog.Where(s=>s.Side==0).ToArray();
            rows.Add(string.Join(";",a,b,level,Development33.Form(level).ToString("F6"),game.ShotLog.Count,
                game.ControlSeconds[0],shots.Sum(x=>x.Chance).ToString("F3"),
                shots.Select(x=>x.Chance).DefaultIfEmpty().Average().ToString("F4"),
                game.Squad.Where(x=>x.Side==0).Sum(x=>x.Saves),string.Join("-",game.Score),c.Injuries.Count));
        }
        File.WriteAllLines("matches33.csv",rows);
    }
    [STAThread] public static void Main()
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        var c=Career.New(0,42191);
        Curves(c); Paired(c); Minutes(c); Load(c); Decisions(c);
        Integration(Career.New(0,42191));
        MatchSamples();
        Console.WriteLine("PASS G3.3: "+checks+" checks");
    }
}
