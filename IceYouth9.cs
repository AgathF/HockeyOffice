using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        bool ReadyMhl9(Player p)=>YouthAllowed9(p) && p.ReturnDay<=Day && p.AssignedDay<=Day &&
            p.WaiverUntil==0 && p.LastFarmGame!=Day && !p.AppearanceDays.Contains(Day) &&
            p.Progress33?.LastGame!=Day && p.Progress33?.LastIce343!=Day && p.Progress33?.LastRest!=Day;

        internal bool YouthDepth9(Player p)
        {
            int required=Keeper42(p)?2:p.Position=="Защитник"?6:12;
            return Youth41.Count(x=>x!=p && x.JuniorClub41==p.JuniorClub41 && x.Position==p.Position &&
                YouthAllowed9(x) && x.ReturnDay<=Day && x.WaiverUntil==0)>=required;
        }

        // Recreate the current season index from the ledger on first access.
        int youthYear9,youthSize9;
        readonly Dictionary<string,List<JuniorStat41>> youthForm9=new Dictionary<string,List<JuniorStat41>>();
        List<JuniorStat41> YouthLines9(string id)
        {
            if(youthYear9!=SeasonYear || youthSize9>JuniorStats41.Count)
            {
                youthForm9.Clear();
                youthSize9=0;
                youthYear9=SeasonYear;
            }
            while(youthSize9<JuniorStats41.Count)
            {
                var s=JuniorStats41[youthSize9++];
                if(s.Year!=SeasonYear)continue;
                if(!youthForm9.TryGetValue(s.Id,out var list))youthForm9.Add(s.Id,list=new List<JuniorStat41>());
                list.Add(s);
            }
            return youthForm9.TryGetValue(id,out var rows)?rows:null;
        }

        static void FormMhl9(JuniorShift41 shift)
        {
            var s=shift.Stat;
            double pulse=shift.Goalie
                ? .10*(s.Shots-shift.PriorShots82)-(s.Against-shift.PriorAgainst82)
                : (s.Goals-shift.PriorGoals82+s.Assists-shift.PriorAssists82)*15.0/shift.Minutes
                    -(shift.Defence?.23:.49);
            s.Recent9=(int)Math.Round(.8*s.Recent9+20*Measurements.Bound(pulse,-1,1));
        }

        internal double YouthTrust9(Player p)
        {
            var records=YouthLines9(p.Id);
            if(records==null)return 0;
            double weighted=0;
            int total=0;
            foreach(var s in records)
            {
                if(s.Games<=0 || s.Minutes<=0)continue;
                // Do not infer on-ice events in a pre-G9.3 box score.
                double attack=s.Observed9>0?(s.TeamGoals9+24.0)/(s.Observed9+8):3;
                double pressure=s.Observed9>0?(s.TeamAgainst9+24.0)/(s.Observed9+8):3;
                bool d=p.Position=="Защитник";
                double rate=(.83*s.Goals+s.Assists)*60.0/s.Minutes;
                double offense=rate*3/attack-(d?.95:1.9);
                double defense=s.Observed9==0?0:pressure-s.OnAgainst9*60.0*s.Games/(s.Minutes*s.Observed9);
                double raw=Keeper42(p)?(s.Shots*.10-s.Against)*60/s.Minutes*1.9:
                    d?.65*offense+1.15*defense:1.15*offense+.45*defense;
                weighted+=s.Games*Measurements.Bound(raw+.009*s.Recent9,-5,5);
                total+=s.Games;
            }
            return weighted/(total+(Keeper42(p)?9:14));
        }

        void YouthTraining9()
        {
            foreach(var group in Youth41.GroupBy(x=>new{x.Team,x.JuniorClub41}))
            {
                var staff=YouthStaff9(group.Key.Team,group.Key.JuniorClub41);
                foreach(var p in group)
                {
                    if(p.Retired || p.Progress33?.LastRest==Day)continue;
                    if(p.Progress33?.LastGame==Day || p.AppearanceDays.Contains(Day) || p.LastFarmGame==Day)
                    {
                        if(p.RehabDays>0)p.RehabDays--;
                        p.Acclimate();
                        Recover63(p,0,0,true);
                        p.ConditionBody(true,false,0);
                        continue;
                    }
                    int old=p.TrainingFocus;
                    try
                    {
                        if(old<0 && YouthTrust9(p)<-.45)
                            p.TrainingFocus=Keeper42(p)?3:p.Position=="Защитник"?4:2;
                        ReserveMorning33(p,staff);
                    }
                    finally{p.TrainingFocus=old;}
                }
            }
        }

        // A projected role is a comparison with observable competition. Physical
        // readiness carries little weight and never disqualifies a smaller player.
        double YouthMargin9(int t,Player p)
        {
            var others=Players.Where(x=>x!=p && x.Team==t && !x.Retired && x.Position==p.Position &&
                !x.Relief && x.ReturnDay<=Day && x.WaiverUntil==0).Select(x=>MarketRating36(t,x))
                .OrderByDescending(x=>x).ToArray();
            int slots=RoleSlots(p.Position);
            double cut=others.Length>=slots?others[slots-1]:Math.Min(68,others.DefaultIfEmpty(68).Min());
            double size=Keeper42(p)?(p.HeightCm-183)/10.0:(p.WeightKg-79)/9.0;
            double adapted=p.Team==t?.04*p.Fatigue+.4*Math.Abs(p.ClockGap)+.2*p.RehabDays:0;
            return MarketRating36(t,p)+YouthTrust9(p)+Measurements.Bound(size,-1,1)-adapted-cut;
        }

        internal string YouthTip9(Player p)
        {
            int t=Club;
            string facts="Доверие МХЛ "+YouthTrust9(p).ToString("+0.0;-0.0;0.0")+" · ";
            if(t<0 || Lower7(t) || Nhl82.Is(t))return facts+"Сравните с игроками своего амплуа.";
            double gap=YouthMargin9(t,p);
            string role=Keeper42(p)?(gap>=2?"старты в КХЛ":"запас в КХЛ"):
                gap>=2?"КХЛ, около "+(p.Position=="Защитник"?19:15)+" мин":gap>=-2?"КХЛ, 3–6 мин":"вне состава КХЛ";
            string recommendation=gap>=2?"есть место в основе":
                MarketRating36(t,p)>=68?"полная роль ВХЛ полезнее редких смен":"сохранить практику в первом звене МХЛ";
            if(p.Called9 && gap< -2)recommendation="рассмотрите возврат в МХЛ для игровой практики";
            string issue=p.Team==t?Movement9(t,p,!p.Called9):null;
            return facts+role+" · "+recommendation+(issue==null?"":" · "+issue);
        }

        internal void YouthReview9()
        {
            if(!World73 || Day%14!=0 || Date.Month>=4 && Date.Month<=8)return;
            foreach(int t in Playing16.Where(x=>!Managed(x) && !Lower7(x) && !Nhl82.Is(x)))
            {
                var held=Players.Where(p=>p.Team==t && p.Called9).ToArray();
                var back=held.FirstOrDefault(p=>Day-p.AssignedDay>=21 &&
                    p.AppearanceDays.Count(x=>x>=Day-14)<(Keeper42(p)?1:3) &&
                    Players.Count(x=>x!=p && x.Team==t && x.Position==p.Position &&
                        !x.Retired && x.ReturnDay<=Day && !x.Relief && x.WaiverUntil==0)>=RoleSlots(p.Position)+1 &&
                    YouthMargin9(t,p)<-2 && Movement9(t,p,false)==null);
                if(back!=null){Move9(t,back,false);continue;}
                if(held.Length>=2)continue;
                var pick=Youth41.Where(p=>p.Team==t && Day-p.AssignedDay>=14 && p.LastFarmGame!=Day &&
                        YouthLines9(p.Id)?.Sum(s=>s.Games)>=5 && YouthAllowed9(p))
                    .Select(p=>new{p,margin=YouthMargin9(t,p)})
                    .Where(x=>x.margin>=2 && YouthDepth9(x.p))
                    .OrderByDescending(x=>x.margin).FirstOrDefault(x=>Movement9(t,x.p,true)==null);
                if(pick!=null)Move9(t,pick.p,true);
            }
        }
    }
}
