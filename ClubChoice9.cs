using System;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        internal int[] Perceived9(int t,Player p)
        {
            var a=new int[6];
            for(int i=0;i<6;i++)a[i]=Attribute9(t,p,i);
            return a;
        }

        internal int KnownFit9(int t,Player p,int style)=>
            Hockey.Weighted(Perceived9(t,p),Hockey.Priorities(p.Position,style));

        internal int Reading9(int team,Player p,string key)
        {
            MarkBand9(team,p,key,out int lo,out int hi);
            return (lo+hi)/2;
        }

        internal byte[] StaffMarks9(int team,Player p)
        {
            if(p?.Profile31==null)return null;
            return IntelMarks9(team,p);
        }

        internal EpisodeSkills32 Tactics9(int t,Player p)
        {
            var marks=StaffMarks9(t,p);
            return new EpisodeSkills32(new LiveSkill418{Schema344=3,Map=IntelMap9(t,p),
                Recovery344=marks==null?0:72,Points=marks},Keeper42(p),PublicPositions32.Hand(this,p));
        }

        double StaffGroup9(CoachCard c,Player p,int t)
        {
            if(c==null)return 0;
            int age=p.AgeIn(SeasonYear);
            int grade=age<=22?c.Youth:age>=32?c.Veterans:75;
            if(Estimate9(t,p)>=86)grade=grade==75?c.Stars:(grade+c.Stars)/2;
            return grade-75;
        }

        void ObserveStart9(Player p)
        {
            if(p.Opening==null || p.Team<0)return;
            Band9(p.Team,p,out int low,out int high);
            p.Opening.Observer9=p.Team+1;
            p.Opening.Low9=low;
            p.Opening.High9=high;
            p.Opening.Baseline9=Perceived9(p.Team,p);
        }

        void CompareStart9(ProgressRow row)
        {
            var p=row.P;
            if(OwnNow27(p) && p.Opening.Team==Club && p.Opening.Rating>0 && p.Opening.Skills?.Length==6)
            {
                row.CurrentBand9=p.Overall.ToString();
                row.StartBand9=p.Opening.Rating.ToString();
                row.EstimateChange9=p.Overall-p.Opening.Rating;
                row.Last9=p.Attributes;
                row.Initial9=p.Opening.Skills;
                return;
            }
            row.Last9=OwnNow27(p)?p.Attributes:Perceived9(Club,p);
            RatingBand36(p,out int lo,out int hi);
            row.CurrentBand9=Range(lo,hi);
            var first=p.Opening;
            bool known=first.Observer9==Club+1 && first.Baseline9?.Length==6 && first.Low9<first.High9;
            row.StartBand9=known?Range(first.Low9,first.High9):"нет замера";
            row.EstimateChange9=known?(lo+hi)/2-(first.Low9+first.High9)/2:0;
            row.Initial9=known?first.Baseline9:row.Last9;
        }
    }
}
