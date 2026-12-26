using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal partial class Office
    {
        private Form DealWindow42(string title, int width, int height)
        {
            return new Form { Text=title, Font=Font, BackColor=Color.FromArgb(241,246,250),
                ForeColor=Color.FromArgb(21,51,81), ClientSize=new Size(width,height),
                MinimumSize=new Size(Math.Min(800,width),500), Padding=new Padding(12) };
        }

        static TextBox ReviewBox42()
        {
            return new TextBox { ReadOnly=true, Multiline=true, ScrollBars=ScrollBars.Vertical,
                BackColor=Color.White, ForeColor=Color.FromArgb(21,51,81), BorderStyle=BorderStyle.FixedSingle,
                Dock=DockStyle.Fill, TabStop=false };
        }

        static Button DealButton42(string caption)
        {
            var button=new Button { Text=caption, AutoSize=true, MinimumSize=new Size(110,34),
                BackColor=Color.FromArgb(16,77,125), ForeColor=Color.White, FlatStyle=FlatStyle.Flat };
            button.EnabledChanged+=(s,e)=>button.BackColor=button.Enabled ? Color.FromArgb(16,77,125) : Color.FromArgb(218,229,238);
            return button;
        }

        private void OpenSwap(Player target)
        {

            if(target!=null && game.Desk73(target.Team,game.Club)){OfferDesk73(target);return;}
            if (target==null || target.Team<0 || target.Team==game.Club)
            {
                reply.Text="Выберите хоккеиста другого клуба КХЛ.";
                return;
            }
            PackageWindow42(target.Team,new[]{target},Array.Empty<Player>(),0,null);
        }

        private void OpenPackage42(ClubMessage letter)
        {
            var q=game.FromLetter42(letter);
            if (q.Us==null)
            {
                Desk14.Note(this,q.Issue,"Предложение обмена");
                return;
            }
            PackageWindow42(q.Partner,q.Take,q.Give,q.Fee,letter);
        }

        private void PackageWindow42(int partner, Player[] take, Player[] give, int payment, ClubMessage letter)
        {
            string title="Обмен · "+Hockey.Clubs[partner]+(letter==null ? "" : " · предложение от "+History5.Date(letter.Day));
            if (letter==null && take.Length==1) title+=" · "+take[0].Name;
            if (letter!=null && FocusDesk14(Desks.FirstOrDefault(x=>x.Name=="Letter42" && x.Tag==letter))) return;
            var dialog=DealWindow42(title,1140,710);
            if(letter!=null){dialog.Name="Letter42";dialog.Tag=letter;}
            int day=game.Day;
            var layout=new TableLayoutPanel { Dock=DockStyle.Fill, ColumnCount=2, RowCount=6 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
            foreach (int h in new[]{36,0,96,44,124,48})
                layout.RowStyles.Add(new RowStyle(h==0 ? SizeType.Percent : SizeType.Absolute,h==0 ? 100 : h));
            dialog.Controls.Add(layout);
            void Across(Control control,int row)
            {
                layout.Controls.Add(control,0,row);
                layout.SetColumnSpan(control,2);
            }
            ListView Roster(int team,int column,Player[] marked)
            {
                var header=new Label { Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,
                    Text=(column==0 ? "Отдаём" : "Получаем")+"   ·   "+Hockey.Clubs[team]+"   ·   млн ₽" };
                layout.Controls.Add(header,column,0);
                var list=new ListView { View=View.Details, CheckBoxes=true, FullRowSelect=true, MultiSelect=false,
                    HideSelection=false, Dock=DockStyle.Fill, ShowItemToolTips=true, Name=column==0 ? "Give42" : "Take42" };
                list.Columns.Add("Хоккеист",198);
                list.Columns.Add("Роль",58);
                list.Columns.Add("Ценность",78);
                list.Columns.Add("Зарплата",86);
                list.Columns.Add("До",98);
                foreach (var p in game.Players.Where(x=>x.Team==team && !x.Retired && !x.InSystem && !x.Relief)
                    .OrderByDescending(x=>marked.Contains(x)).ThenBy(x=>x.Position).ThenBy(x=>x.Name))
                {
                    bool ok=game.Available42(p,team);
                    string role=p.Position=="Вратарь" ? "ВР" : p.Position=="Защитник" ? "З" : "Н";
                    var item=new ListViewItem(new[]{p.Name,role,game.PriceG41(p,game.Club).Club.ToString("0.0"),
                        game.VisibleWage41(p),game.ContractText41(p)+(p.NextTerm41>0 ? " +" +p.NextTerm41 : "")})
                        { Tag=p, Checked=marked.Contains(p), ToolTipText=ok ? p.Name : "Недоступен · резерв, договор или пауза после перехода" };
                    if (!ok) item.ForeColor=Color.DimGray;
                    list.Items.Add(item);
                }
                list.Resize+=(s,e)=>list.Columns[0].Width=Math.Max(152,list.ClientSize.Width-345);
                layout.Controls.Add(list,column,1);
                return list;
            }
            var ours=Roster(game.Club,0,give);
            var theirs=Roster(partner,1,take);
            var left=ReviewBox42();
            var right=ReviewBox42();
            layout.Controls.Add(left,0,2);
            layout.Controls.Add(right,1,2);
            var paymentRow=new FlowLayoutPanel { Dock=DockStyle.Fill,WrapContents=false,AutoScroll=true };
            var payer=Choice(new[]{"Платим мы","Платит соперник"});
            payer.Width=170;
            payer.SelectedIndex=payment<0 ? 1 : 0;
            var cash=Number(0,10000);
            cash.Value=Math.Abs(payment);
            var card=DealButton42("Карточка игрока");
            var counterOffer=DealButton42("Встречные условия");
            paymentRow.Controls.AddRange(new Control[]{payer,cash,new Label{Text="млн ₽",AutoSize=true,Padding=new Padding(0,6,6,0)},card,counterOffer});
            Across(paymentRow,3);
            var advice=ReviewBox42();
            Across(advice,4);
            var actions=new FlowLayoutPanel { Dock=DockStyle.Fill,FlowDirection=FlowDirection.RightToLeft };
            var submit=DealButton42("Отправить предложение");
            var close=DealButton42("Закрыть");
            actions.Controls.AddRange(new Control[]{submit,close});
            Across(actions,5);
            close.Click+=(s,e)=>dialog.Close();
            dialog.CancelButton=close;
            Player selected=take.FirstOrDefault();
            PackageQuote42 current=null;
            int? counterFee=null;
            Player[] Picks(ListView list) => list.CheckedItems.Cast<ListViewItem>().Select(x=>(Player)x.Tag).ToArray();
            string Summary(Player[] players)
            {
                double value=players.Sum(p=>game.PriceG41(p,game.Club).Club);
                return "Игроков "+players.Length+"   ·   ценность для нас ≈ "+value.ToString("0.0")+" млн ₽\r\n"
                    +string.Join(", ",players.Select(p=>p.Name));
            }
            void RefreshQuote()
            {
                if (dialog.IsDisposed) return;
                counterFee=null;
                counterOffer.Enabled=false;
                submit.Enabled=false;
                if (day!=game.Day || letter!=null && (!string.IsNullOrEmpty(letter.Resolution) || game.Day>letter.Day+5))
                {
                    advice.Text="Дата или ответ изменились. Откройте переговоры заново.";
                    return;
                }
                var outgoing=Picks(ours);
                var incoming=Picks(theirs);
                left.Text=Summary(outgoing);
                right.Text=Summary(incoming);
                current=Decision231.Package23(game,partner,incoming.Select(p=>p.Id).ToArray(),outgoing.Select(p=>p.Id).ToArray(),(int)cash.Value*(payer.SelectedIndex==0 ? 1 : -1));
                var q=current;
                if (q.Us==null) { advice.Text=q.Issue; return; }
                bool hidden=incoming.Any(p=>game.PrivatePay41(p));
                string Money(long rub) => hidden ? "≈"+(Math.Round(rub/20000000.0)*20).ToString("0") : Career.Amount41(rub);
                var side=q.Us;
                string verdict=side.Required+q.Fee>3 ? "уступаем в цене" : side.Required+q.Fee< -3 ? "получаем выгоду" : "равноценный обмен";
                advice.Text="Наш штаб · "+verdict+". "+side.Need+"   "+Hockey.Clubs[partner]+" · "+q.Them.Need
                    +"\r\nБюджет "+Career.Amount41(game.Money(game.Club))+" → "+Career.Amount41(side.Money)
                    +" · минимум "+Money(side.Budget.Low)+" · изменение годовых расходов "+Money(side.After.Payroll-game.AnnualWages(game.Club))
                    +"\r\nПосле заявки · потолок "+Money(side.After.Cap)+" / "+game.SalaryCap
                    +" · зарплаты к полу "+Money(side.After.Floor)+" / "+game.SalaryFloor+" млн ₽"
                    +(hidden ? " · оценки до уточнения зарплат" : "")
                    +"\r\n"+(q.Issue ?? Career.Payment42(q.Fee)+". Договоры и продления переходят вместе с игроками.");
                submit.Enabled=q.Issue==null;
            }
            foreach (var list in new[]{ours,theirs})
            {
                list.SelectedIndexChanged+=(s,e)=>{ if (list.SelectedItems.Count>0) selected=(Player)list.SelectedItems[0].Tag; };
                list.ItemChecked+=(s,e)=>RefreshQuote();
            }
            payer.SelectedIndexChanged+=(s,e)=>RefreshQuote();
            cash.ValueChanged+=(s,e)=>RefreshQuote();
            card.Click+=(s,e)=>OpenProfile(selected,dialog);
            counterOffer.Click+=(s,e)=>{
                if (!counterFee.HasValue) return;
                int fee=counterFee.Value;
                payer.SelectedIndex=fee<0 ? 1 : 0;
                cash.Value=Math.Abs(fee);
                RefreshQuote();
            };
            submit.Click+=(s,e)=>{
                var q=current;
                if (!submit.Enabled || q==null) return;
                if (!q.Accepted)
                {
                    int ask=q.Minimum+Math.Max(1,Math.Abs(q.Minimum)/12);
                    string reason=q.Them.Need;
                    if (Math.Abs(ask)<=10000 && Decision231.Package23(game,partner,q.Take.Select(x=>x.Id).ToArray(),q.Give.Select(x=>x.Id).ToArray(),ask).Accepted)
                    {
                        counterFee=ask;
                        counterOffer.Enabled=true;
                        reason+=" Встречные условия · "+Career.Payment42(ask)+".";
                    }
                    else reason+=" Измените состав пакета или уменьшите встречную доплату.";
                    advice.Text="Отказ · "+reason+"\r\n"+string.Join("\r\n",advice.Lines.Where(line=>!line.StartsWith("Отказ · ")));
                    return;
                }
                Desk14.Ask(dialog,"Подтверждение","Провести обмен?\r\n"+left.Text+"\r\n⇄\r\n"+right.Text+"\r\n"+Career.Payment42(q.Fee),()=>{
                    string result=Decide231(Package231(partner,q.Take,q.Give,q.Fee,letter).Confirmed(),new Reviewed231{Package=q});
                    if(q.Take.All(p=>p.Team==game.Club))dialog.Close();
                    else advice.Text=result;
                },()=>submit.Enabled && current!=null && q.Fee==current.Fee && q.Take.SequenceEqual(current.Take) && q.Give.SequenceEqual(current.Give));
            };
            RefreshQuote();
            ShowDesk(dialog,RefreshQuote);
        }

        private void OpenRelease42(Player player)
        {
            string title="Расторжение · "+player.Name;
            if (FocusPlayerDesk42(title,player)) return;
            var dialog=DealWindow42(title,665,515);
            dialog.Tag=player.Id;
            var mode=Choice(new[]{"По инициативе клуба","По соглашению сторон"});
            mode.Width=238;
            mode.SelectedIndex=0;
            var percent=Number(0,100);
            percent.Value=75;
            var agent=DealButton42("Условия агента");
            var row=new FlowLayoutPanel { Dock=DockStyle.Top, Height=50, WrapContents=false, AutoScroll=true };
            row.Controls.AddRange(new Control[]{mode,percent,new Label{AutoSize=true,Text="% пособия",Padding=new Padding(0,5,0,0)},agent});
            var details=ReviewBox42();
            var buttons=new FlowLayoutPanel { Dock=DockStyle.Bottom, Height=46, FlowDirection=FlowDirection.RightToLeft };
            var confirm=DealButton42("Подтвердить расторжение");
            var cancel=DealButton42("Закрыть");
            cancel.Click+=(s,e)=>dialog.Close();
            buttons.Controls.AddRange(new Control[]{confirm,cancel});
            dialog.Controls.Add(details);
            dialog.Controls.Add(row);
            dialog.Controls.Add(buttons);
            dialog.CancelButton=cancel;
            ReleaseQuote42 quote=null;
            void UpdateTerms()
            {
                bool mutual=mode.SelectedIndex==1;
                percent.Enabled=mutual;
                var q=Decision231.ReleaseTerms(game,player,mutual,(int)percent.Value);
                quote=q;
                confirm.Enabled=q.Issue==null && q.Team==game.Club;
                agent.Enabled=mutual && q.Ask>0 && q.Ask<=100;
                if (q.Departure==null || q.Team!=game.Club) { details.Text=q.Issue ?? "Игрок сменил клуб."; return; }
                string M(long n) => Career.Amount41(n);
                var before=game.Limits41(q.Team,registered:true);
                details.Text=player.Name+"  ·  "+game.Date.ToString("dd.MM.yyyy")+"  ·  суммы в млн ₽\r\n"
                    +"Договор до 31.05."+q.Departure.End+" · остаток зарплаты "+M(q.Guaranteed)
                    +"\r\nСтавка "+(q.Farm ? "второй команды" : "основы")+" · "+q.Rate+"% от "+M(q.Unpaid)+" и 20% от "+M(q.Later)
                    +(mutual ? "\r\nВаше предложение · "+q.Percent+"% от предела. "+(q.Ask<=100 ? "Агент просит "+q.Ask+"%." : "Агент против расторжения.") : "")
                    +"\r\n\r\nСегодня · пособие "+M(q.Now)
                    +"\r\nУже начисленная зарплата остаётся в ведомости."
                    +(q.Future>0 ? "\r\nС 01.06."+(game.FinanceYear41+1)+" ещё "+M(q.Future)+" за "+(12*(q.Departure.End-game.FinanceYear41-1))+" мес. равными долями." : "")
                    +"\r\nБюджет "+M(game.Money(q.Team))+" → "+M(q.Cash)+" · минимум ≈ "+M(q.Low)
                    +"\r\nПосле заявки · потолок "+M(before.Cap)+" → "+M(q.Cap)+" / "+game.SalaryCap
                    +"\r\nЗарплаты к полу "+M(before.Floor)+" → "+M(q.Floor)+" / "+game.SalaryFloor
                    +"\r\n\r\nИгрок станет неограниченно свободным агентом. При возврате с 21 года до конца старого договора в зачёт идёт большая ставка за каждый сезон."
                    +"\r\n\r\n"+(q.Issue ?? "К выплате за весь срок "+q.Cost.ToString("N0")+" ₽.");
            }
            mode.SelectedIndexChanged+=(s,e)=>UpdateTerms();
            percent.ValueChanged+=(s,e)=>UpdateTerms();
            agent.Click+=(s,e)=>percent.Value=quote.Ask;
            confirm.Click+=(s,e)=>{
                var offer=quote;
                Desk14.Ask(dialog,"Подтверждение",offer.Terms+"\r\nРасторгнуть договор с игроком "+player.Name+"?",()=>{
                    var decision=NewOrder231("release",player,offer.Percent,true);
                    decision.Role=offer.Mutual?1:0;
                    string result=Decide231(decision,new Reviewed231{Release=offer});
                    if(player.Team<0)dialog.Close();else details.Text=result;
                },()=>confirm.Enabled && quote.Terms==offer.Terms && quote.Mutual==offer.Mutual && quote.Percent==offer.Percent);
            };
            UpdateTerms();
            ShowDesk(dialog,UpdateTerms);
        }
    }
}
