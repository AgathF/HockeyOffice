using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal static class OutsideMarket
    {
        internal static readonly string[][] Rows=LeagueData.ReadRows("OutsideCoaches.csv");
        internal static string[] CardRow(string[] r){
            return new[]{r[0]}.Concat(r[4].Split(' ')).Concat(new[]{"",r[5],
                "Старт рынка: "+r[1]+(r[2]==""?"":" · "+r[2])+". Условия переезда, оклад и готовность к переговорам заданы для игровой карьеры.",r[6]}).ToArray();
        }
        internal static StaffCandidate Candidate(string[] r){
            var card=CoachCard.Find(r[0]);
            return new StaffCandidate(r[0],0,card.Communication,int.Parse(r[3]),card.Preferred==0?0:1){Origin=r[1],Employer=r[2]};
        }
    }
    public partial class Career
    {
        public List<string> ReleasedOutside=new List<string>();
        internal string MarketOrigin(StaffCandidate p){return ReleasedOutside.Contains(p.Name)?"Свободен":p.Origin;}
        internal int MovePremium(StaffCandidate p){
            string league=MarketOrigin(p);
            return league=="НХЛ"?80:league=="Швейцария"?45:league=="Германия"||league=="Финляндия"?35:0;
        }
        internal int OutsideFee(StaffCandidate p){
            string league=MarketOrigin(p);
            return league=="Свободен"?0:league=="ВХЛ"?p.Price/3:p.Price/2;
        }
        internal bool CanApproach(StaffCandidate p){
            int premium=MovePremium(p);if(premium==0)return true;
            // Each club gets a stable answer for this 90-day window, including after reload.
            int seed=BargainingSeed;
            unchecked{foreach(char c in p.Name)seed=seed*31+c;seed=seed*31+Club*101+Day/90;}
            int window=90*(Day/90);
            var results=Games.Where(g=>g.Stage>0&&g.Period==3&&g.Day<window&&(g.Home==Club||g.Visitors==Club)).OrderByDescending(g=>g.Day).Take(12).ToArray();
            int bonus=results.Length<6?0:(int)Math.Round(20*(results.Average(g=>g.Score[g.Home==Club?0:1]>g.Score[g.Home==Club?1:0]?1.0:0)-.5));
            return new Random(seed).Next(100)>=(premium==80?80:35)-bonus;
        }
        internal int RequestedStaffSalary(StaffCandidate p){return (int)Math.Ceiling(p.Price*(1+MovePremium(p)/100.0));}
        internal string ExternalTerms(StaffCandidate p){
            var league=MarketOrigin(p);
            return league+(league=="Свободен"?"":" · "+p.Employer)+"   |   Оклад "+p.Price+" млн ₽ + надбавка за переезд "+MovePremium(p)+"% = "+RequestedStaffSalary(p)+" млн ₽/год. Компенсация "+OutsideFee(p)+" млн ₽."+
                (CanApproach(p)?"":" Сейчас агент отклонил переезд. Новый контакт с "+DateOf(90*(Day/90+1))+".");
        }
        internal string HireOutside(StaffCandidate p,int salary){
            if(p==null||p.Origin==null||!Candidates.Contains(p)||StaffDeals.Any(d=>d.Name==p.Name))return "Специалист недоступен.";
            if(!CanApproach(p))return ExternalTerms(p);
            if(salary<RequestedStaffSalary(p))return "Встречный запрос — "+RequestedStaffSalary(p)+" млн ₽ в год.";
            int fee=OutsideFee(p);
            if((long)salary+fee>Cash[Club])return "Клубу не хватает средств на оклад и компенсацию.";
            var old=StaffDeals.FirstOrDefault(d=>d.Club==Club&&d.Role==0);
            if(old!=null)EndStaffContract(old);
            Cash[Club]-=salary+fee;
            StaffDeals.Add(new StaffContract{Name=p.Name,Role=0,Club=Club,Previous=70,Salary=salary,Until=Day+365});
            if(!ReleasedOutside.Contains(p.Name))ReleasedOutside.Add(p.Name);
            string result=p.Name+" возглавил "+Hockey.Clubs[Club]+". Оклад "+salary+" млн ₽, компенсация "+fee+" млн ₽.";
            Log(result);return result;
        }
    }
    partial class Office
    {
        string OfferOutside(StaffCandidate p){
            using(var f=new Form{Text="Переговоры · "+p.Name,Font=Font,ClientSize=new Size(540,180),StartPosition=FormStartPosition.CenterParent}){
                var info=new Label{Dock=DockStyle.Top,Height=100,Text=game.ExternalTerms(p)+(game.MovePremium(p)>0?" Надбавка моделирует переезд и неопределённость международного контракта.":""),Padding=new Padding(8)};
                var pay=new NumericUpDown{Minimum=1,Maximum=2000,Value=game.RequestedStaffSalary(p),Dock=DockStyle.Top};
                var send=new Button{Dock=DockStyle.Bottom,Height=38,Text="Предложить годовой оклад, млн ₽",Enabled=game.CanApproach(p)};
                string result="";send.Click+=(s,e)=>{result=Change(()=>game.HireOutside(p,(int)pay.Value));info.Text=result;
                    if(game.HeadName(game.Club)==p.Name)f.Close();};
                f.Controls.Add(pay);f.Controls.Add(info);f.Controls.Add(send);f.ShowDialog(this);return result;
            }
        }
    }
}
