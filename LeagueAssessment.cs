using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    internal static class LeagueAssessment
    {
        internal static readonly ILookup<string,string[]> Samples=LeagueData.ReadRows("LeagueSkillInputs.csv").ToLookup(r=>r[0]);
        internal static readonly Dictionary<string,string[]> Pay=LeagueData.ReadRows("LeaguePay.csv").ToDictionary(r=>r[0]);
        static readonly Dictionary<string,double> Speed=new Dictionary<string,double>{
            {"sim100141",39.1},{"sim100363",38.9},{"sim100245",38.5},{"sim100224",38.2},{"sim100093",38},{"sim100067",38}};
        // KHL smart puck, 29 Oct 2026: measured peak speed is one component of skating.
        // Sport-Express official-season tables: counts and minutes, no inference of fitness from points.
        static double Num(string s){return s.Length==0?0:LeagueData.Number(s);}
        static int Blend(int prior,double target,double confidence){
            return (int)Math.Round(prior+confidence*(Math.Max(53,Math.Min(97,target))-prior));
        }
        internal static void Rate(Player p){
            var rows=Samples[p.Id].ToArray();
            if(rows.Length>0){
                bool keeper=p.Position=="Вратарь",defence=p.Position=="Защитник";
                Func<int,double> total=i=>rows.Sum(r=>Num(r[i])*(r[1]=="2025"?.75:1));
                double gp=total(2),minutes=total(7)/60;
                double confidence=minutes/(minutes+420);
                if(keeper){
                    double stopping=78+500*((total(6)+350*.915)/(total(5)+350)-.915);
                    foreach(int i in new[]{1,3,4})p.Attributes[i]=Blend(p.Attributes[i],stopping,confidence*.58);
                }else if(minutes>0){
                    double scale=60/minutes;
                    double finishing=68+1.15*total(5)*scale+55*(total(3)+4)/(total(5)+45)+4*total(3)*scale;
                    p.Attributes[1]=Blend(p.Attributes[1],finishing,.72*confidence);
                    p.Attributes[2]=Blend(p.Attributes[2],68+13*total(4)*scale,.72*confidence);
                    if(rows.Any(r=>r[8]!=""))p.Attributes[5]=Blend(p.Attributes[5],67+4*total(8)*scale,.52*confidence);
                    if(rows.Any(r=>r[9]!=""))p.Attributes[4]=Blend(p.Attributes[4],72+(defence?1:2.4)*total(9)*scale,.32*confidence);
                    if(total(10)>0)p.FaceoffRating=(int)Math.Round(Math.Min(96,Math.Max(52,75+115*((total(11)+40)/(total(10)+80)-.5))));
                }
                p.Overall=People.Rating(p.Position,p.Attributes);
                int age=p.AgeIn(2026);
                double minutesPerGame=minutes/Math.Max(1,gp);
                double usage=keeper?minutesPerGame/6:minutesPerGame/2;
                double upside=Math.Max(0,Math.Min(21,(27-age)*1.5+usage-5));
                double forecast=p.Overall+upside;
                p.Ceiling=Math.Min(99,Math.Max(p.Overall,Blend(p.Ceiling,forecast,.65*confidence)));
            }
            double speed;
            if(Speed.TryGetValue(p.Id,out speed))p.Attributes[0]=Blend(p.Attributes[0],89+(speed-38)*4,.65);
            p.Overall=People.Rating(p.Position,p.Attributes);
            p.Ceiling=Math.Max(p.Overall,p.Ceiling);
        }
        internal static string Basis(Player p){
            var rows=PlayerModel.Stats[ForeignQuota.Key(p)].ToArray();
            string basis=rows.Length==0?(SeasonReview.For(p.Id)!=null?"Подробный отчёт 2025/26":"Стартовый профиль и доступная история"):
                "Статистика СЭ · "+string.Join(" + ",rows.Select(r=>r[1]+"/"+(int.Parse(r[1])+1)%100+" ("+r[2]+" игр)"));
            if(Speed.ContainsKey(p.Id))basis+=" · КХЛ "+Speed[p.Id].ToString("F1")+" км/ч";
            return basis;
        }
        internal static void OpeningPay(Player p){
            string[] r;
            if(!Pay.TryGetValue(p.Id,out r)||p.Team!=int.Parse(r[1]))return;
            // "bonus" in the SE page payload is the displayed base salary. Conditional bonuses excluded.
            // Barabanov: separate guaranteed commercial 24m, SE article 2439984, in addition to base 100m.
            int salary=(int)Math.Round(Num(r[2])),commercial=(int)Math.Round(Num(r[3]));
            p.Wage=salary+commercial;p.OpeningCommercial=commercial;p.OpeningExempt=r[4]=="1";
            p.Source="СЭ, оценка за 2026/27 · база "+r[2]+" млн ₽"+(commercial==0?" · рекламная часть не раскрыта":" + коммерческая часть "+commercial+" млн ₽")+" · "+r[5];
        }
    }
    public partial class Player{
        public int FaceoffRating,OpeningCommercial;
        public bool OpeningExempt;
        public int TrainingFocus=-1;
    }
    public partial class MatchPlayer{public int FaceoffRating;}
    public partial class Career{
        internal void AssessOpeningRoster(){
            foreach(var p in Players.Where(p=>p.Team>=0)){LeagueAssessment.Rate(p);LeagueAssessment.OpeningPay(p);}
            foreach(int team in Hockey.Teams){
                var roster=Players.Where(p=>p.Team==team).ToArray();
                int known=roster.Sum(p=>CapCharge(p));
                if(known>950){
                    var estimates=roster.Where(p=>!LeagueAssessment.Pay.ContainsKey(p.Id) && p.Source!=null &&
                        (p.Source.Contains("заданы для игры") || p.Source.Contains("игровые"))).OrderByDescending(p=>p.Wage).ToArray();
                    int adjustable=estimates.Sum(p=>p.Wage-1);
                    double fraction=Math.Min(1,(known-950)/(double)Math.Max(1,adjustable));
                    foreach(var player in estimates){
                        int cut=Math.Min(known-950,(int)Math.Ceiling((player.Wage-1)*fraction));
                        player.Wage-=cut;known-=cut;
                    }
                }
                OtherPayroll[team]=Math.Min(OtherPayroll[team],Math.Max(0,950-known));
            }
        }
        internal int CapCharge(Player p){
            if(p.Relief)return 0;
            if(p.Signed)return p.Wage;
            if(p.OpeningExempt && SeasonYear==2026)return 0;
            return Math.Max(0,p.Wage-p.OpeningCommercial);
        }
    }
}
