using System;

namespace HockeyOffice
{
    public partial class Career
    {
        internal string MarketScoutGrade(int team,string position){return ScoutSkill(team,position).ToString();}
        internal string MarketDirectorGrade(int team){return FinanceSkill(team).ToString();}
    }

    public partial class PeriodGame
    {
        public string[] ExtraId=new string[2];

        // Frozen in the match sheet. Decisions cannot reroll on save or at a tick boundary.
        int Mastery(int side){
            return BenchSkill[side]>0?Math.Min(100,BenchSkill[side]):75;
        }
        double ErrorAtBench(int side,int decision){
            uint n=unchecked((uint)Seed+0x9e3779b9u*(uint)(1+2*decision+side));
            n=unchecked((n^(n>>16))*0x7feb352du);
            n=unchecked((n^(n>>15))*0x846ca68bu);
            n^=n>>16;
            return (n/2147483648.0-1)*(100-Mastery(side));
        }
        internal int PullWindow(int side,int deficit){
            if(deficit!=1&&deficit!=2)return 0;
            int system=Systems[side];
            int risk=system==2?16:system==1?6:system==3?-14:0;
            int baseTime=(int)Benchmarks[deficit==1?"pull_1":"pull_2"];
            // This opens the search for safe possession, not necessarily the actual substitution.
            int plan=baseTime+20+risk+(BenchProfile[side]==0?10:-5)
                +(Flexibility[side]-75)/2+(Stage>=2?15:0);
            int read=(int)Math.Round((Mastery(side)-75)*(deficit==2?.55:.20)+ErrorAtBench(side,0)*.85);
            return Math.Max(60,Math.Min(300,plan+read));
        }
        internal double TacticalChoice(int side,MatchPlayer p){
            double skill;
            switch(Systems[side]){
                case 0:skill=.43*p.PassSkill+.34*p.PuckControl+.23*p.Release;break;
                case 1:skill=.48*p.Skating+.37*p.Release+.15*p.PassSkill;break;
                case 2:skill=.43*p.Strength+.30*p.Release+.27*p.Skating;break;
                default:skill=.38*p.Positioning+.32*p.PassSkill+.30*p.Release;break;
            }
            double weight=Math.Max(.15,Math.Min(.8,(Mastery(side)-45)*.015));
            double load=Math.Max(0,p.IceSeconds-1080)/180.0;
            return (1-weight)*p.AttackSkill+weight*(skill-load)+.12*p.PowerSkill;
        }
        internal double KeeperUrgency(int side,double poor,int against,int burst,double gap,int deficit,int t){
            double read=(Mastery(side)-75)/25.0;
            double trigger=Systems[side]==2?.09:Systems[side]==3?-.08:0;
            // More experienced coaches trust shot quality over the raw number of goals.
            return (.54+.13*read)*poor+(.29-.10*read)*(against-3)+.19*(deficit-2)
                +(burst>=3?.46:0)+(.014+.005*read)*gap
                +trigger+.004*(Flexibility[side]-75)-.00019*t+.006*ErrorAtBench(side,1);
        }
    }
}
