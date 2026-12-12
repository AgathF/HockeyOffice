using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal sealed class ClubBid
    {
        internal int Buyer,Value;
        internal string Reason;
        internal bool Available {get{return Reason==null;}}
    }
    public partial class Career
    {
        internal ClubBid BuyingPrice(Player p,int buyer){
            int slots=p.Position=="Вратарь"?2:p.Position=="Защитник"?6:12;
            var peers=Players.Where(x=>x.Team==buyer&&x.Position==p.Position)
                .Select(x=>TradeValue(x,buyer)).OrderByDescending(x=>x).ToArray();
            double margin=TradeValue(p,buyer)-(peers.Length<slots?65:peers[slots-1]);
            int value=BidFor(p,buyer,margin);
            string reason=!CanRegister(buyer,p)?ForeignQuota.KeeperWarning:Payroll(buyer)+CapCharge(p)>SalaryCap?"Нет места под потолком":
                Cash[buyer]<value+ProtectedFunds(buyer)?"Нужен резерв бюджета":peers.Length>=slots && margin<=.6+.018*(FinanceSkill(buyer)-60)?"Позиция укомплектована":
                p.Position=="Вратарь"&&Players.Count(x=>x.Team==p.Team&&x.Position==p.Position)==1?"Последний вратарь клуба":null;
            return new ClubBid{Buyer=buyer,Value=value,Reason=reason};
        }
        internal string SellTo(Player p,int buyer){
            if(p==null||p.InSystem||p.Relief||p.Team!=Club||!Hockey.Teams.Contains(buyer)||buyer==Club)return "Переход недоступен.";
            var bid=BuyingPrice(p,buyer);if(!bid.Available)return bid.Reason;
            Cash[Club]+=bid.Value;Cash[buyer]-=bid.Value;MovePlayer(p,buyer);Unlock(35);if(bid.Value>=50)Unlock(36);TrackDevelopment();
            EndPlayerCommitments(p);p.ClubEntryDay=Day;p.AppearanceDays.Clear();p.TrustOwner=p.TrustCoach=50;p.ReviewFrom=Day;p.RoleReview=null;
            Talks.RemoveAll(t=>t.PlayerId==p.Id);SwapTalks.RemoveAll(t=>t.PlayerId.Split('/').Contains(p.Id));
            foreach(var m in Inbox.Where(m=>m.Subject=="Предложение обмена" && string.IsNullOrEmpty(m.Resolution) && (m.PlayerId==p.Id||m.OfferedId==p.Id)))m.Resolution="Игрок сменил клуб";
            if(NextStartingGoalie==p.Id)NextStartingGoalie=null;
            string message=p.Name+" переходит из клуба "+Hockey.Clubs[Club]+" в "+Hockey.Clubs[buyer]+" за "+bid.Value+" млн ₽.";
            Log(message);return message;
        }
    }
    partial class Office
    {
        void OpenClubBids(Player p){
            if(p==null||p.Team!=game.Club)return;
            {
                var f=new Form{Text=p.Name+" · оценки клубов",ClientSize=new Size(650,485),Font=Font,StartPosition=FormStartPosition.CenterParent};
                var list=new SortableTable{Dock=DockStyle.Fill};SetupTable(list);
                list.Columns.Add("Клуб",150);list.Columns.Add("Оценка, млн ₽",125);list.Columns.Add("Возможность перехода",270);
                foreach(var bid in Hockey.Teams.Where(t=>t!=game.Club).Select(t=>game.BuyingPrice(p,t)).OrderByDescending(b=>b.Available).ThenByDescending(b=>b.Value))
                    list.Items.Add(new ListViewItem(new[]{Hockey.Clubs[bid.Buyer],bid.Value.ToString(),bid.Reason??"Готов купить"}){Tag=bid});
                var sell=new Button{Dock=DockStyle.Bottom,Height=38,Text="Продать выбранному клубу",Enabled=false};
                list.SelectedIndexChanged+=(s,e)=>sell.Enabled=list.SelectedItems.Count==1&&((ClubBid)list.SelectedItems[0].Tag).Available;
                sell.Click+=(s,e)=>{var bid=(ClubBid)list.SelectedItems[0].Tag;
                    if(MessageBox.Show(f,"Продать "+p.Name+" в "+Hockey.Clubs[bid.Buyer]+" за "+bid.Value+" млн ₽ с сохранением контракта?",
                        "Продажа игрока",MessageBoxButtons.YesNo,MessageBoxIcon.Question)==DialogResult.Yes){
                        Change(()=>game.SellTo(p,bid.Buyer));f.Close();}
                };
                f.Controls.Add(list);f.Controls.Add(sell);
                f.Controls.Add(new Label{Dock=DockStyle.Top,Height=58,Padding=new Padding(5),Text=game.MarketSummary(p)});
                ShowDesk(f);
            }
        }
    }
}
