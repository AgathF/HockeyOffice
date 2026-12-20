using System;
using System.IO;
using System.Linq;

namespace HockeyOffice
{
    internal static class Rc7Career
    {
        static void Check(bool success,string detail)
        {
            if(!success)throw new InvalidDataException("RC7 career · "+detail);
        }

        // Exercise the new profile on a detached copy. Leave opening players and
        // career randomness untouched for the remaining checks in the same world.
        internal static void Run(Career c)
        {
            var source=c.FindPro("vhl15802");
            Check(source!=null && source.BirthYear==1989 && source.DisplayAge344(Fixture.Start)==36 &&
                source.DisplayAge344(new DateTime(2026,12,27))==36 &&
                source.DisplayAge344(new DateTime(2026,12,28))==37 && source.AgeIn(2026)==37,
                "calendar birthday and unchanged season convention");
            var current=c.FindPro("khl20955");
            Check(current?.Letter64==2 && c.Appointment344(current).Contains("championat.com") &&
                c.FindPro("lis")?.Letter64==0 && Market6.Captain("lis",1) && !Market6.Captain("lis",0),
                "current letter, prior club and source");
            Check(Development33.Curve("g_hands")==Curve33.Motor &&
                Development33.Curve("g_concentration")==Curve33.Mind &&
                Development33.Curve("g_recovery")==Curve33.Burst &&
                Development33.Curve("g_balance")==Curve33.Power, "physiology curves");
            var v=new PlayerProfileV1 { Schema=3,Model="generated-3",Kind="G",
                Points=(byte[])source.Profile31.Points.Clone(),Recovery344=source.Profile31.Recovery344 };
            var p=new Player { Id="rc7-age",BirthYear=1989,Team=c.Club,Position="Вратарь",PeakAge=27,
                Fatigue=70,Profile31=v };
            Skills341.Refresh(p);
            string visible=c.DevelopmentText(p);
            int level=p.Overall, baseRecovery=v.Recovery344;
            v.Recovery344=baseRecovery>50?1:99;
            Skills341.Refresh(p);
            Check(p.Overall==level && c.DevelopmentText(p)==visible &&
                p.NaturalFitness==(v.Mark("g_endurance")+v.Recovery344+1)/2, "private recovery");
            v.Recovery344=baseRecovery;
            Skills341.Refresh(p);
            int aged=Math.Max(1,baseRecovery-Development33.Loss(p,c.SeasonYear,"g_recovery"));
            c.AgeForTest33(p);
            var prior=(byte[])v.Points.Clone();
            c.AgeForTest33(p);
            Check(aged<baseRecovery && v.Recovery344==aged && prior.SequenceEqual(v.Points), "single aging step");
            Development33.Recover(p,c.SeasonYear,c.Day,0,1,0,false);
            double after=p.Fatigue;
            Development33.Recover(p,c.SeasonYear,c.Day,0,1,0,false);
            Check(after<70 && p.Fatigue==after && p.Progress33.LastRest==c.Day, "one rest per day");
            p.Teamwork=78; p.Discipline=82; p.HockeySense=75;
            p.Leadership=1;
            double candidate=Career.CoachingBasis344(p);
            p.Leadership=99;
            Check(candidate==(23*78+22*82+20*75)/65.0 && Career.CoachingBasis344(p)==candidate,
                "coaching basis independent of legacy mark");
            Console.WriteLine("PASS RC7 calendar age, letters, private physiology, aging, recovery and coach basis");
        }
    }
}
