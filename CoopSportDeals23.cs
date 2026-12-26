using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using static HockeyOffice.ClubUi;

namespace HockeyOffice
{
    internal sealed partial class CoopDesk
    {
        void Negotiate23(PlayerRow p,bool discussion)=>Negotiate64(p,discussion,0);
        void Negotiate64(PlayerRow p,bool discussion,int initialYears)=>Inspect23(p,card=>{
            if(Market82(p))return;
            bool own=p.Team==State.Club;
            var kind=discussion?"role":own?"renew":"offer";
            var prior=State.Offers.FirstOrDefault(b=>b.Player==p.Id && b.Buyer==State.Club && b.Take==null);
            if(prior==null && card.LastSalary>0 && card.LastYears>=1 && card.LastYears<=4)
                prior=new BidInfo { Salary=card.LastSalary,Cut29=card.LastCut29,Term=card.LastYears,Fee=card.LastFee,Role=card.LastRole };
            var salary=Number(1,250,Math.Min(250,Math.Max(1,prior?.Salary??(p.Wage>0?p.Wage:(int)wage.Value))));
            if(!discussion && !Nhl82.Is(State.Club) && (own || p.Team<0))
            {
                Pay29.Configure(salary,true,State.Leagues24?.Lower.Contains(State.Club)==true);
                salary.Value=Math.Max(salary.Minimum,Math.Min(250m,prior!=null?Pay29.Value(prior.Salary,prior.Cut29):
                    own && p.Wage>0?Pay29.Value(p.Wage,p.Cut29):wage.Value));
            }
            var term=Number(1,4,initialYears>0?initialYears:prior?.Term??(int)years.Value);
            var price=Number(0,10000,prior?.Fee??(int)fee.Value);
            var promise=Choice(Hockey.Roles,230);
            promise.SelectedIndex=prior?.Role??(kind=="renew"?card.RenewalRole64:null)??role.SelectedIndex;
            var note=TextArea();
            void Terms()
            {
                note.Text=Career.RoleTerms42(p.Position,promise.SelectedIndex)+"\r\n\r\n"+
                    card.Contract+"\r\n"+card.Request+"\r\n"+card.Talk;
            }
            promise.SelectedIndexChanged+=(s,e)=>Terms();Terms();
            var panel=new Panel();panel.Controls.Add(note);
            if(!discussion)
            {
                var money=Row(ClubUi.Label(Nhl82.Is(State.Club)?"Оклад, ×100 тыс. USD/год":"Оклад, млн ₽/год"),salary,ClubUi.Label("Сезонов"),term);
                if(!own && p.Team>=0)money.Controls.AddRange(new Control[]{ClubUi.Label("Клубу, млн ₽"),price});
                panel.Controls.Add(money);
            }
            panel.Controls.Add(Row(ClubUi.Label("Обещание по договору"),promise));
            if(!Edit23("Переговоры · "+p.Name,panel,"Получить предварительный ответ",710,435))return;
            Preview231(Order.Make(State,kind,p.Id).Salary29(p.Team,Pay29.Input(salary),
                (int)term.Value,promise.SelectedIndex,own || discussion?0:(int)price.Value));
        });

        void Release23(PlayerRow p)
        {
            var basis=Choice(new[]{"Инициатива клуба","Соглашение сторон"},230);
            var percent=Number(0,100,100);percent.Enabled=false;
            basis.SelectedIndexChanged+=(s,e)=>percent.Enabled=basis.SelectedIndex==1;
            var panel=Stack23(Row(basis),Row(ClubUi.Label("Доля пособия по соглашению, %"),percent),
                Row(ClubUi.Label("Хост рассчитает пособие и проверит лимиты до подтверждения.")));
            if(!Edit23("Расторжение · "+p.Name,panel,"Рассчитать",610,260))return;
            var o=Order.Make(State,"release",p.Id);o.Role=basis.SelectedIndex;o.Option=(int)percent.Value;Quote23(o);
        }

        void Sell23(PlayerRow p)
        {
            var clubs=State.Sport.Buyers;
            if(clubs.Length==0)return;
            var club=Choice(clubs.Select(Team),300);
            if(!Edit23("Продажа · "+p.Name,Stack23(Row(ClubUi.Label("Покупатель"),club),
                Row(ClubUi.Label("Клуб ИИ оценит договор и потребность в игроке."))),"Узнать цену",570,190))return;
            var o=Order.Make(State,"sell",p.Id);o.Seller=clubs[club.SelectedIndex];Quote23(o);
        }

        string BidName23(BidInfo b)
        {
            string item=b.Details24!=null?(b.Approved24?"К регистрации · ":"Рынок лиг · ")+NameOf(b.Player):b.Take==null ? NameOf(b.Player) : "Обмен "+b.Take.Length+" ⇄ "+b.Give.Length;
            return (b.Sender23==State.Club?"↑ ":"↓ ")+(b.Counter && !b.Approved24?"Встречное · ":"")+item;
        }
        string BidText23(BidInfo b)
        {
            if(b.Details24!=null)return b.Details24+"\r\nСрок · "+Date(b.Until);
            string content;
            if(b.Take!=null)
            {
                bool direct=State.Club==b.Buyer;
                content="Получаем · "+string.Join(", ",(direct?b.Take:b.Give).Select(NameOf))+
                    "\r\nОтдаём · "+string.Join(", ",(direct?b.Give:b.Take).Select(NameOf))+
                    "\r\n"+Career.Payment42(direct?b.Fee:-b.Fee)+". Договоры остаются в силе.";
            }
            else content=NameOf(b.Player)+" → "+Team(b.Buyer)+"\r\nКомпенсация "+b.Fee+" млн ₽"+
                (b.Buyer==State.Club?"\r\nОклад "+Pay29.Text(b.Salary,b.Cut29)+" млн ₽ за сезон · "+b.Term+" г. · "+Hockey.Roles[b.Role]:"");
            return content+"\r\nДо "+Date(b.Until)+(b.Sender23==State.Club?" · ожидаем ответа":" · ваше решение");
        }
        void BidDetails23()
        {
            if(Selected(bids) is BidInfo b)MessageBox.Show(this,BidText23(b),"Заявка");
        }
        void CounterOffer23()
        {
            if(!(Selected(bids) is BidInfo b))return;
            if(b.Approved24){Info(b.Sender23==State.Club?"Чтобы изменить условия, сначала отзовите заявку.":"Оба клуба согласовали условия. Регистрация при смене дня.");return;}
            if(b.Sender23==State.Club)
            {
                if(b.Take==null && Person23(b.Player)!=null)Negotiate23(Person23(b.Player),false);
                else Info("Дождитесь ответа или отзовите заявку.");
                return;
            }

            if(b.Take!=null && b.Details24==null){PackageDialog23(b.Buyer,null,b);return;}
            var price=Number(0,10000,b.Fee);
            if(!Edit23("Встречная цена",Stack23(Row(ClubUi.Label(BidText23(b))),Row(ClubUi.Label("Клубу, млн ₽"),price)),
                "Предложить",610,285))return;
            var o=Order.Make(State,"counter",b.Id);o.Fee=(int)price.Value;Send23(o);
        }

        void MailCounter23()
        {
            var m=Selected(inbox) as Letter;
            if(m==null || !m.Exchange){Info("Выберите действующее предложение клуба.",true);return;}
            int team=Array.IndexOf(Hockey.Clubs,m.From);
            if(team<0){Info("Не удалось определить клуб.",true);return;}
            PackageDialog23(team,null,new BidInfo{Id=m.Key23,Give=m.Take??new[]{m.Offered},Take=m.Give??new[]{m.Player},Fee=-m.Payment});
        }

        void PackageDialog23(int partner,string wanted,BidInfo reply=null)
        {
            if(Nhl82.Is(partner) || Nhl82.Is(State.Club))
            {
                if(Nhl82.Is(partner) && Nhl82.Is(State.Club))OpenNhl82(true,wanted);
                else OpenInternational85(wanted);
                return;
            }
            if(State.Leagues24!=null && (State.Leagues24.Lower.Contains(partner) || State.Leagues24.Lower.Contains(State.Club))){LeagueDialog24(Person23(wanted));return;}
            var box=new TableLayoutPanel{ColumnCount=2,RowCount=3,Padding=new Padding(5)};
            box.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));box.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
            box.RowStyles.Add(new RowStyle(SizeType.AutoSize));box.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            box.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            ListView Side(int team,string label,int col,string[] selected)
            {
                var list=Table("Хоккеист|230","Амплуа|125","Рейт.|70","Оклад|72");
                list.CheckBoxes=true;
                foreach(var p in State.League.Players.Where(x=>x.Team==team).OrderByDescending(x=>x.Rating))
                {
                    var item=Item(p,p.Name,p.Position,Rating82(p),p.Wage>0?Pay29.Text(p.Wage,p.Cut29):"н/д");
                    list.Items.Add(item);
                    item.Checked=selected.Contains(p.Id);
                }
                box.Controls.Add(ClubUi.Label(label+" · "+Team(team),10,true),col,0);
                box.Controls.Add(list,col,1);
                return list;
            }
            var take=Side(partner,"Получаем",0,reply?.Give??new[]{wanted});
            var give=Side(State.Club,"Отдаём",1,reply?.Take??Array.Empty<string>());
            var cost=Number(-10000,10000,reply==null?0:-reply.Fee);
            var bar=Row(ClubUi.Label("Доплата, млн ₽"),cost,ClubUi.Label("Плюс — платим мы. Минус — платит другой клуб."));
            box.Controls.Add(bar,0,2);box.SetColumnSpan(bar,2);
            string[] Ids(ListView list)=>list.CheckedItems.Cast<ListViewItem>().Select(row=>((PlayerRow)row.Tag).Id).ToArray();
            var o=Order.Make(State,"package");o.Seller=partner;o.Ref23=reply?.Id;
            if(!Edit23("Обмен с сохранением договоров",box,"Проверить условия",1060,620,()=>{
                o.Trade(partner,Ids(take),Ids(give),(int)cost.Value,reply?.Id);
                return o.Take.Length>0 && o.Give.Length>0 && o.Take.Length<=40 && o.Give.Length<=40;
            }))return;
            Quote23(o);
        }
    }
}
