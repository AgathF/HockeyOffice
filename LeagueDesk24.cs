using System;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using static HockeyOffice.ClubUi;

namespace HockeyOffice
{
    internal sealed partial class PlayerRow
    {
        public int LoanTo24=-1;
        public bool Rights24;
        internal bool Plays24(int t)=>!Rights24 && (LoanTo24>=0?LoanTo24:Team)==t;
    }
    internal sealed partial class Overview { public Board24 Leagues24; }
    internal sealed class Board24
    {
        public int[] Upper,Lower,Partners;
        public string League,Review,Partnership,LicenseKey16,Early16;
        public bool Paused16,Control16,Recovery20;
        public bool Dynamic,Bid,Linked,CanSupport21,Support21;
        public int Limit;
        public string[] Requests,Labels;
    }
    internal static partial class Projection
    {
        internal static Board24 Board24(Career c,Manager m)
        {
            if(!c.World73)return null;
            int t=c.Club;
            if(Nhl82.Is(t))return NhlBoard82(c,t);
            bool lower=c.Lower7(t);
            var link=lower?c.LinkFor73(t):null;
            var offers=c.Pacts24.Where(x=>x.To==t && !x.Friendly && x.Until>=c.Day).ToArray();
            var active=c.Farms7().Where(a=>a.Parent>=0 && (a.Parent==t || Registry7.VSlot(a.Id)==t));
            var rows=new List<string>{c.Status73(t)};
            foreach(var a in active)
            {
                var group=c.Farm.Where(p=>p.AffiliateId==a.Id && !p.JuniorRights).ToArray();
                var l=c.LinkFor73(Registry7.VSlot(a.Id));
                rows.Add(a.Name+" · занято "+group.Length+" из "+a.Limit+" · до июля "+(l.Through+1));
                rows.AddRange(group.Select(p=>p.Name+" · договор и оклад у "+Hockey.Clubs[p.Team]+
                    (p.WaiverUntil>c.Day?" · отказы до "+c.DateOf(p.WaiverUntil):p.ReturnDay>c.Day?" · травма":p.AssignedDay>=c.Day?" · со следующего дня":" · в заявке")));
            }
            rows.AddRange(c.Pacts24.Where(x=>x.Friendly && x.To==t && x.Until==c.Day).Select(x=>"Приглашение сегодня · "+Hockey.Clubs[x.From]+" · выберите этот клуб и нажмите «Сыграть»."));
            var review=new List<string>{c.Dynamic7?"Динамика включена · приём заявок до 1 марта, исправления до 15 марта, решение 15 апреля.":"Приём в КХЛ выключен. Хост может включить ежегодный пересмотр."};
            if(c.Active65)review.Add("При провале санации возможны перевод в ВХЛ и год паузы. "+(c.Suspended16(t)?"":c.Status20(t)));
            var live=c.Evaluate7(t);
            if(c.Dynamic7 || c.Active65)
            {
                var verdict=c.Review7Now?.Stage==4?c.Review7Now.Cases.FirstOrDefault(x=>x.Team==t):live;
                if(verdict!=null)
                {
                    review.Add(c.CaseText16(verdict));
                    review.Add("Финансирование "+Career.Amount41(verdict.Coverage21)+" / "+Career.Amount41(verdict.Plan)+" млн ₽. "+verdict.Advice);
                }
            }
            var seasons=c.Window72(t);
            var avg=c.Average72(live,seasons);
            var shares=Career.Shares23(avg);
            review.Add("Индекс сейчас · "+(live.Index72<0?"пока нет данных":Career.IndexText23(live.Index72)+" из 100")+
                " · сезонов "+seasons.Length+"/3. "+Career.Sources23(seasons));
            if(live.Index72>=0)review.Add(string.Join("    ",Enumerable.Range(0,7).Where(i=>shares[i]>0)
                .Select(i=>Career.Names72[i]+" "+shares[i].ToString("0.#")+"%  "+avg[i].ToString("0.0"))));
            foreach(var y in seasons)review.Add(Career.SeasonName(y.Year)+" · "+y.League+(y.Archive23?" · архив":" · карьера")+"   "+
                string.Join("    ",Enumerable.Range(0,7).Where(i=>y.Mark[i]>=0).Select(i=>Career.Names72[i]+" "+y.Mark[i].ToString("0.0"))));
            return new Board24{Upper=c.Khl7(),Lower=c.Vhl7(),League=c.LeagueName7(t),Dynamic=c.Dynamic7,Bid=c.File7(t).Wants,
                CanSupport21=c.CanChangeSupport23(live),Support21=c.File7(t).Support21,
                LicenseKey16=c.LicenseKey16(t),Early16=c.TrancheText16(t),Control16=c.Active65,Recovery20=c.Case20(t)!=null,Paused16=c.Suspended16(t),
                Linked=link!=null,Limit=link?.Limit??10,Review=string.Join("\r\n",review),Partnership=string.Join("\r\n",rows),
                Partners=!lower?Array.Empty<int>():link==null?c.Partners73(t):new[]{link.Parent},
                Requests=offers.Select(x=>x.Id).ToArray(),Labels=offers.Select(x=>Hockey.Clubs[x.From]+" · "+x.Limit+" мест · "+x.Years+" сез.").ToArray()};
        }
    }

    internal sealed partial class CoopDesk
    {
        TabPage leagues24;
        void Pages24()=>leagues24=Page("Лиги");
        void Render24(Overview v)
        {
            var b=v.Leagues24;
            if(b==null){Tabs.TabPages.Remove(leagues24);return;}
            var page=leagues24;
            while(page.Controls.Count>0)page.Controls[0].Dispose();
            bool low=b.Lower.Contains(v.Club);
            void Send(Order o,string prompt)
            {
                if(Busy || offline || State==null || State.Club!=v.Club || State.Next!=v.Next || State.League.Version!=v.League.Version)return;
                if(DeskCommands231.Confirm(this,"Клуб · "+Team(v.Club),prompt))Send23(o);
            }
            var info=TextArea();info.Text=b.Review+"\r\n\r\n"+b.Partnership;info.WordWrap=true;
            page.Controls.Add(info);
            if(Nhl82.Is(v.Club))
            {
                page.Text="НХЛ";
                var options=Row(Button("Заявка и ведомость",()=>OpenNhl82(false),true),
                    Button("Обмены НХЛ",()=>OpenNhl82(true)),Button("Обзор лиг",ShowSeason));
                if(v.Draft84!=null)options.Controls.Add(Button("Драфт и права НХЛ",OpenDraft84));
                if(host)options.Controls.Add(Button(b.Dynamic?"Отключить динамику КХЛ / ВХЛ":"Включить динамику КХЛ / ВХЛ",
                    ()=>Send(Order.Make(v,"dynamic24").With(b.Dynamic?0:1,true),"Изменить пересмотр состава российских лиг для всей партии?")));
                page.Controls.Add(options);
                return;
            }
            if(low)
            {
                var partner=Choice(b.Partners.Select(Team),205);
                var years=Number(1,3,1);var slots=Number(1,40,b.Limit);
                void Offer(bool end)
                {
                    if(!end && partner.SelectedIndex<0){Info("Нет свободных партнёров.",true);return;}
                    var o=Order.Make(v,"affiliation").With(end?-1:b.Partners[partner.SelectedIndex],end);
                    o.Amount=(int)slots.Value;o.Years=(int)years.Value;
                    Send(o,end?"Завершить партнёрство и вернуть командированных?":"Предложить "+o.Amount+" мест на "+o.Years+" сез.?");
                }
                var actions=Row(Label("Партнёр"),partner,Label("Мест"),slots,Label("Сезонов"),years,Button(b.Linked?"Продлить":"Предложить",()=>Offer(false)));
                if(b.Linked)actions.Controls.Add(Button("Стать независимым",()=>Offer(true)));
                page.Controls.Add(actions);
            }
            else if(b.Requests.Length>0)
            {
                var pick=Choice(b.Labels,340);
                void Reply(bool ok)=>Send(Order.Make(v,"linkReply24",b.Requests[pick.SelectedIndex]).With(confirm:ok),ok?"Согласовать партнёрство?":"Отклонить условия?");
                page.Controls.Add(Row(pick,Button("Согласовать",()=>Reply(true)),Button("Отказать",()=>Reply(false))));
            }
            var license=Row();
            void Action(string title,string key,string text)=>license.Controls.Add(Button(title,()=>{
                var order=Order.Make(v,"license24",key).Confirmed();
                order.Arg=b.LicenseKey16; Send(order,text);
            }));
            if(host)license.Controls.Add(Button(b.Dynamic?"Отключить динамику":"Включить динамику",
                ()=>Send(Order.Make(v,"dynamic24").With(b.Dynamic?0:1,true),"Изменить пересмотр состава обеих лиг для всей партии?")));
            if(b.Dynamic || b.Control16)
            {
                if(b.Early16!=null)Action("Досрочный взнос","advance",b.Early16);
                if(b.Dynamic && !b.Recovery20 && b.Paused16)Action(b.Bid?"Отозвать заявку":"Возврат в ВХЛ","bid","Изменить заявку ВХЛ?");
                if(b.Dynamic && !b.Recovery20 && low)Action(b.Bid?"Отозвать заявку":"Заявка в КХЛ","bid",b.Bid?"Снять заявку?":"Подать заявку на повышение?");
                if(b.CanSupport21)Action(b.Support21?"Без поддержки":"С поддержкой","support21",
                    b.Support21?"Оставить заявку за свой счёт?":Career.Terms21+" Подать заявку?");
                Action("Аренда","rent","Заплатить 45 млн ₽ за запасную арену?");
                Action("Экономия","economy","Перейти на экономичный проезд, свою базу и тариф на выручку?");
                Action("Перенос платежей","reschedule","Заплатить 2 млн ₽ за уменьшение платежа до 2,5 млн ₽ в месяц?");
                Action("Погасить долг","pay","Погасить доступную просрочку?");
            }
            page.Controls.Add(license);
            var teams=(low?b.Lower:b.Upper).Where(t=>t!=v.Club).ToArray();
            var rival=Choice(teams.Select(Team),210);
            page.Controls.Add(Row(Label("Товарищеская игра"),rival,Button("Сыграть",()=>{
                int t=teams[rival.SelectedIndex];
                Send(Order.Make(v,"exhibition24").With(Registry7.Keys[t],true),"Сыграть сегодня с «"+Team(t)+"»? Для клуба человека требуется взаимное приглашение.");
            }),Button("Обзор лиг",ShowSeason,true)));
        }

        void LeagueDialog24(PlayerRow player)
        {
            if(Market82(player))return;
            if(player==null || State.Leagues24==null || player.Team<0)return;
            if(player.LoanTo24>=0){Info("Командирован. Права и договор у «"+Team(player.Team)+"». Для сделки нужен отзыв.",true);return;}
            if(player.Team==State.Club){Info("Свои права и резерв доступны в разделе развития.");return;}
            var order=Order.Make(State,"leagueTrade",player.Id);order.Seller=player.Team;
            var amount=Number(0,10000,Math.Max(1,(int)fee.Value));
            if(player.Rights24)
            {
                if(!Edit23("Права · "+player.Name,Stack23(Row(Label("Компенсация, млн ₽"),amount),
                    Row(Label("Только права. Для заявки потребуется отдельный договор."))),"Проверить",640,245))return;
                order.Option=1;order.Fee=(int)amount.Value;Quote23(order);return;
            }
            if(Busy || offline)return;
            poll.Stop();
            try
            {
                if(Package24(this,State.League.Players,order,amount))Quote23(order);
            }
            finally { if(!IsDisposed && !offline && !hotseat && !Busy)poll.Start(); }
        }
        internal static bool Package24(Form owner,PlayerRow[] pool,Order order,NumericUpDown amount,Action<Form> local=null)
        {
            var panel=new TableLayoutPanel{ColumnCount=2,RowCount=4,Padding=new Padding(5)};
            var salary=Number(0,250,0);var term=Number(1,4,2);var role=Choice(Hockey.Roles,188);
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
            panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));panel.RowStyles.Add(new RowStyle(SizeType.Percent,100));panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            TradeTable424 Group(int club,int col)
            {
                var list=new TradeTable424{Name=col==0?"Take24":"Give24"};
                if(owner is CoopDesk coop)coop.Bind23(list);
                foreach(var p in pool.Where(x=>x.Team==club && x.LoanTo24<0 && !x.Rights24).OrderByDescending(x=>x.Id==order.Target).ThenByDescending(x=>x.Rating))
                    list.AddRow(p,p.Id==order.Target);
                panel.Controls.Add(Label((col==0?"Получаем из «":"Отдаём из «")+Team(club)+"» · млн ₽ · Сортировка по заголовкам",10,true),col,0);
                panel.Controls.Add(list,col,1);return list;
            }
            var take=Group(order.Seller,0);var give=Group(order.Club,1);
            var bar=Row(Label("Клубу, млн ₽"),amount,Label("До трёх с каждой стороны. Для нескольких входящих нужен обмен."));
            panel.Controls.Add(bar,0,2);panel.SetColumnSpan(bar,2);
            var recipient=Label("Первому игроку, млн ₽");
            void ShowRecipient()
            {
                var first=take.Picks.FirstOrDefault();
                recipient.Text=(first==null?"Первому игроку":first.Text)+", млн ₽";
            }
            take.HandleCreated+=(s,e)=>take.BeginInvoke(new Action(ShowRecipient));
            take.ItemChecked+=(s,e)=>{if(take.Visible && take.FindForm()?.Visible==true)ShowRecipient();};
            var terms=Row(recipient,salary,Label("Лет"),term,role,Label("0 — условия агента, как для остальных."));
            panel.Controls.Add(terms,0,3);panel.SetColumnSpan(terms,2);
            return Editor24(owner,"Рынок лиг · покупка или пакет",panel,"Сверить договоры",1480,620,()=>{
                order.Amount=(int)salary.Value;
                if(order.Amount>0){order.Role=role.SelectedIndex;order.Years=(int)term.Value;}else order.Role=order.Years=0;
                order.Take=take.Ids();order.Give=give.Ids();order.Target=order.Take.FirstOrDefault();order.Fee=(int)amount.Value;
                if(order.Give.Length==0)order.Give=null;
                return order.Take.Length>0 && order.Take.Length<=3 && (order.Give?.Length??0)<=3 && (order.Take.Length==1 || order.Give!=null);
            },local);
        }
    }
}
