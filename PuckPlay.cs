using System;
using System.Linq;

namespace HockeyOffice
{
    public partial class PeriodGame
    {
        public bool LiveModel;
        public int Elapsed,Owner=-1;
        public int[] BenchProfile=new int[2],Systems=new int[2],PeriodStart=new int[2];
        public int[] ControlSeconds=new int[2],PassAttempts=new int[2],CompletedPasses=new int[2];
        public int LooseSeconds;
        public string Carrier,LastPass,SecondPass;
        public string[] HomeIceIds=new string[0],AwayIceIds=new string[0];
        public string[] HomeIce=new string[0],AwayIce=new string[0];
        void Possession(int side){if(DetailedActions && side>=0 && side!=ReboundSide)ReboundSide=-1;Owner=side;Carrier=LastPass=SecondPass=null;}
        // Each interval has its own reproducible stream, independent of playback speed or saving.
        Random Interval(int t){
            uint h=unchecked((uint)Seed+0x9e3779b9u*(uint)(1+t/5));
            unchecked{h^=h>>16;h*=0x85ebca6bu;h^=h>>13;h*=0xc2b2ae35u;h^=h>>16;}
            return new Random((int)(h&0x7fffffff));
        }
        int MovePuck(Random random,MatchPlayer[][] active,int box){
            if(Owner<0){
                LooseSeconds+=5;
                double home=.5+(Systems[0]==0?.035:0)-(Systems[1]==0?.035:0)+(box==0?-.12:box==1?.12:0);
                Possession(random.NextDouble()<home?0:1);return -1;
            }
            int side=Owner;var group=active[side];ControlSeconds[side]+=5;
            var player=group.FirstOrDefault(p=>p.Id==Carrier)??Pick(random,group,p=>p.ShotSkill);
            if(player==null){Possession(-1);return -1;}Carrier=player.Id;
            if(random.NextDouble()<(Systems[side]==0?.80:.68) && group.Length>1){
                PassAttempts[side]++;
                double accuracy=PassAccuracy(player.PassSkill,UseShotMatchups?active[1-side].Average(p=>p.LaneReading):78,box,side);
                if(random.NextDouble()>=accuracy){Possession(random.Next(3)==0?-1:1-side);return -1;}
                CompletedPasses[side]++;var target=Pick(random,group.Where(p=>p!=player).ToArray(),p=>p.ShotSkill);
                SecondPass=LastPass;LastPass=player.Id;Carrier=target.Id;
            }else if(random.NextDouble()<.23){Possession(1-side);return -1;}
            return side;
        }
        static double PassAccuracy(double passing,double laneReading,int box,int side){
            return Math.Min(.95,.70+.002*(passing-50)-.0018*(laneReading-78)+(box==side?-.08:box>=0?.035:0));
        }
        internal void BalanceShotOpportunities()
        {
            // Possession can be loose or held by either side. Estimate even-strength chances per tick.
            // Styles already affect forecast scoring rates. Keep their possession and shot counts in the live sheet.
            double startHome=.5+(Systems[0]==0?.035:0)-(Systems[1]==0?.035:0);
            double[] shot=new double[2],loose=new double[2],turn=new double[2];
            for(int side=0;side<2;side++){
                var skaters=Squad.Where(p=>p.Side==side&&!p.Goalie).ToArray();
                if(UseShotMatchups)
                    FinishingReference[side]=skaters.Sum(p=>p.ShotSkill*(.7*p.Release+.3*p.PuckControl))/skaters.Sum(p=>p.ShotSkill);
                double passSkill=skaters.Average(p=>p.PassSkill);
                double pass=Systems[side]==0?.80:.68;
                double reading=UseShotMatchups?Squad.Where(p=>p.Side!=side&&!p.Goalie).Average(p=>p.LaneReading):78;
                double miss=pass*(1-PassAccuracy(passSkill,reading,-1,side));
                double giveaway=(1-pass)*.23;
                shot[side]=(1-miss-giveaway)*.117;
                double conversion=Rates[side]/28.8;
                loose[side]=miss/3+shot[side]*(1+conversion)/2;
                turn[side]=giveaway+miss*2/3+shot[side]*(1-conversion)/2;
            }
            double awayToHome=(turn[0]+loose[0]*(1-startHome))/(turn[1]+loose[1]*startHome);
            double relativeAway=awayToHome*shot[1]/shot[0];
            ShotConversion=new[]{(1+relativeAway)/2,(1+1/relativeAway)/2};
        }
        string CreditPasses(MatchPlayer[] skaters,MatchPlayer shooter){
            var helpers=new[]{LastPass,SecondPass}.Where(id=>id!=null&&id!=shooter.Id).Distinct()
                .Select(id=>skaters.FirstOrDefault(p=>p.Id==id)).Where(p=>p!=null).ToArray();
            foreach(var p in helpers)p.Assists++;
            return string.Join(", ",helpers.Select(p=>p.Name));
        }
        public int ClockSeconds {get{return (LiveModel?Elapsed:Period*1200)+OvertimeSeconds;}}
        public string LiveNumbers(){
            if(!LiveModel)return "Владение и передачи для этого протокола не записывались.";
            int total=ControlSeconds.Sum();
            string possession=total==0?"—":string.Format("{0:F1}% / {1:F1}%",100.0*ControlSeconds[0]/total,100.0*ControlSeconds[1]/total);
            string[] pass=new string[2];
            for(int i=0;i<2;i++)pass[i]=CompletedPasses[i]+" / "+PassAttempts[i]+(PassAttempts[i]==0?"":" ("+(100.0*CompletedPasses[i]/PassAttempts[i]).ToString("F0")+"%)");
            return "Владение шайбой "+possession+ "  ·  без контроля "+MatchPlayer.Clock(LooseSeconds)+
                "\r\nПередачи (точные / попытки)   "+pass[0]+"     —     "+pass[1];
        }
    }
}

