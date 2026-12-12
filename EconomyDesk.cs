using System;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;

namespace HockeyOffice
{
    partial class Office
    {
        readonly TabPage economyPage=new TabPage("Экономика"){BackColor=Color.White};
        readonly Panel economyBody=new Panel{Dock=DockStyle.Fill};
        readonly Label summary=new Label{Dock=DockStyle.Top,Height=38,ForeColor=Color.White,BackColor=Color.FromArgb(22,62,85),TextAlign=ContentAlignment.MiddleLeft};
        int section,selectedArena=-1,statementYear;
        Career shownCareer;
        readonly string[] views={"Карта арен","Продажи","Инвестиции","Финансы","Переезды","Стратегия","Прогноз","Болельщики и штаб","Бюджет"};
        readonly Button[] sections=new Button[9];
        static string Rubles(long amount){return (amount/1000000.0).ToString("N2")+" млн ₽";}
        void BuildEconomy(){
            var menu=new FlowLayoutPanel{AutoSize=true,Dock=DockStyle.Top,Padding=new Padding(5,2,5,2)};
            for(int i=0;i<views.Length;i++){
                int index=i;
                var b=new Button{Text=views[i],AutoSize=true,FlatStyle=FlatStyle.Flat,Padding=new Padding(6,1,6,1)};
                b.FlatAppearance.BorderSize=0;
                b.Click+=(s,e)=>{section=index;RenderEconomy();};
                menu.Controls.Add(b);sections[i]=b;
            }
            economyPage.Controls.Add(economyBody);economyPage.Controls.Add(menu);economyPage.Controls.Add(summary);
            pages.TabPages.Add(economyPage);
            pages.SelectedIndexChanged+=(s,e)=>RenderEconomy();
        }
        void RenderEconomy(){
            if(game==null||pages.SelectedTab!=economyPage)return;
            if(shownCareer!=game){selectedArena=game.Club;statementYear=0;shownCareer=game;}
            game.Reconcile(game.Club);
            var b=game.Accounts[game.Club];
            summary.Text="   "+Hockey.Clubs[game.Club]+"     •     Счёт  "+Rubles(game.Money(game.Club))+
                "     •     Под потолком  "+(game.SalaryCap-game.Payroll(game.Club))+" млн ₽     •     Билет  "+b.Ticket+" ₽";
            for(int i=0;i<sections.Length;i++){
                sections[i].BackColor=i==section?Color.FromArgb(217,235,244):Color.White;
                sections[i].ForeColor=Color.FromArgb(20,66,92);
            }
            economyBody.SuspendLayout();
            try{
                while(economyBody.Controls.Count>0)economyBody.Controls[0].Dispose();
                if(section==0)RenderMap();
                if(section==1)RenderSales(b);
                if(section==2)RenderInvestments(b);
                if(section==3)RenderStatement(b);
                if(section==4)RenderTrips(b);
                if(section==5)RenderPlan(b);
                if(section==6)RenderForecast(b);
                if(section==7)RenderSupport(b);
                if(section==8)RenderBudget(b);
            }finally{economyBody.ResumeLayout(true);}
        }
        static Label Line(string text,int width=750){
            return new Label{Text=text,AutoSize=true,MaximumSize=new Size(width,0),Margin=new Padding(5,6,4,5),ForeColor=Color.FromArgb(30,60,78)};
        }
        static FlowLayoutPanel Column(){
            return new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,AutoScroll=true,WrapContents=false,Padding=new Padding(10)};
        }
        static FlowLayoutPanel Row(){
            return new FlowLayoutPanel{AutoSize=true,WrapContents=false,Margin=new Padding(2)};
        }
        void RenderMap(){
            var map=new ClubMap();var details=Column();details.Dock=DockStyle.Right;
            details.Width=Math.Max(265,Math.Min(375,economyBody.Width/3));
            var list=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=details.Width-45};
            list.Items.AddRange(Hockey.Teams.Select(t=>(t+1)+" · "+Hockey.Clubs[t]).ToArray());
            var info=Line("",details.Width-48);
            details.Controls.Add(list);details.Controls.Add(info);
            list.SelectedIndexChanged+=(s,e)=>{
                int t=list.SelectedIndex;if(t<0)return;
                selectedArena=map.Selected=t;map.Invalidate();
                var a=Arena.All[t];var b=game.Accounts[t];var venue=game.Building(t);
                var gates=b.Journal.Where(j=>j.Capacity>0 && j.Day>=Career.August(game.SeasonYear)).ToArray();
                string fill=gates.Length==0?"Пока нет домашних игр":gates.Average(j=>j.Crowd/(double)j.Capacity).ToString("P1")+" за "+gates.Length+" игр";
                var profile=Career.ProfileFor(t);
                info.Text=a.City+"  ·  UTC+"+a.Zone+"\r\n"+a.Name+"\r\n"+profile.ArenaInfo+
                    "\r\n"+ClubProfile.RightsNames[profile.Rights]+" • "+Rubles(game.MatchRent(t))+" за матч"+
                    "\r\n"+profile.Source+" • поддержка "+Rubles(game.AnnualSupport(t))+" в год"+
                    "\r\nЦель • топ-"+profile.Target+"   Доверие "+b.Trust+"/100\r\n\r\nВместимость   "+game.Capacity(t).ToString("N0")+
                    "\r\nСостояние   "+venue.Condition.ToString("F0")+"/100\r\nЗаполняемость   "+fill+
                    "\r\nБилет   "+b.Ticket+" ₽\r\nМеста на парковке   "+b.Parking+"\r\nЦена участка   "+game.ProjectPrice(t,1)+" млн ₽"+
                    "\r\n\r\nОт базы клуба   "+LeagueData.Distance(game.Club,t).ToString("N0")+" км"+
                    ((t==0||t==21)?"\r\nОбщая арена СКА и «Драконов».":"")+
                    "\r\n\r\nДеньги, права и состояние — игровые оценки. Источники в docs/Economy-0.30.md.";
            };
            map.SelectClub=t=>list.SelectedIndex=t;
            economyBody.Controls.Add(map);economyBody.Controls.Add(details);
            list.SelectedIndex=selectedArena;
        }
        void RenderSales(ClubAccount b){
            var left=Column();var right=Column();right.Dock=DockStyle.Right;right.Width=Math.Max(285,economyBody.Width*4/10);
            var prices=new[]{b.Ticket,b.Food,b.Drink,b.Shirt,b.ParkingFee};
            Heading(left,"Базовые цены на домашних матчах");
            var budget=new Button{AutoSize=true,Text="Сравнить режимы  •  "+Career.PricePlans[b.PricePlan]};
            budget.Click+=(s,e)=>{section=8;RenderEconomy();};left.Controls.Add(budget);
            var names=new[]{"Билет","Еда","Напиток","Джерси","Парковка"};
            var units=new[]{"место • стандарт","порция","стакан","одна игровая форма","одно авто за матч"};
            int[] low={200,100,50,1000,50},high={10000,1500,1000,15000,3000};
            var fields=new NumericUpDown[5];
            for(int i=0;i<prices.Length;i++){
                var row=Row();var title=Line(names[i]);title.AutoSize=false;title.Size=new Size(104,Math.Max(24,Font.Height+4));
                fields[i]=new NumericUpDown{Minimum=low[i],Maximum=high[i],Value=prices[i],Increment=i==3?250:50,Width=110};
                fields[i].AccessibleName=names[i]+", рублей за "+units[i];
                row.Controls.Add(title);row.Controls.Add(fields[i]);row.Controls.Add(Line("₽  /  "+units[i]));left.Controls.Add(row);
            }
            var sponsor=new ComboBox{Width=310,DropDownStyle=ComboBoxStyle.DropDownList,Margin=new Padding(3,3,3,12)};
            sponsor.FontChanged+=(s,e)=>sponsor.MinimumSize=new Size(310,sponsor.PreferredHeight);
            sponsor.Items.AddRange(Career.SponsorNames);sponsor.SelectedIndex=b.Sponsor;
            left.Controls.Add(Line("Реклама на домашнем матче"));left.Controls.Add(sponsor);
            var apply=new Button{AutoSize=true,Text="Применить цены и условия"};
            apply.Click+=(s,e)=>Change(()=>{
                b.Ticket=(int)fields[0].Value;b.Food=(int)fields[1].Value;b.Drink=(int)fields[2].Value;
                b.Shirt=(int)fields[3].Value;b.ParkingFee=(int)fields[4].Value;b.Sponsor=sponsor.SelectedIndex;
                return "Условия продаж сохранены.";
            });
            left.Controls.Add(apply);
            var fares=Line("",390);
            Action sectorPrices=()=>{long v=(long)fields[0].Value;fares.Text="Билет • эконом "+v*65/100+" ₽   /   стандарт "+v+" ₽   /   премиум "+v*210/100+" ₽";};
            fields[0].ValueChanged+=(s,e)=>sectorPrices();sectorPrices();left.Controls.Add(fares);
            left.Controls.Add(Line("Кнопка сохраняет базовые цены и договор. Режим расчёта билетов выбирайте в «Бюджете». Скидка на абонемент сохраняется отдельно.",395));
            left.Controls.Add(Line(b.Parking==0?"Парковки у клуба пока нет. Сначала постройте её в разделе «Инвестиции».":"Парковочных мест • "+b.Parking,385));
            fields[4].Enabled=b.Parking>0;
            left.Controls.Add(Line("Сектора • эконом 65%, стандарт 100%, премиум 210% базовой цены.",350));
            if(b.PassYear==game.SeasonYear)left.Controls.Add(Line("Зарезервировано по абонементам • "+b.PassCount+" мест.",350));
            else{
                left.Controls.Add(Line("Абонементы продаются 25 августа. Скидка на 34 игры",350));
                var discount=new NumericUpDown{Minimum=0,Maximum=35,Increment=5,Width=68,Value=b.Discount};
                var passes=Line("",350);
                Action update=()=>passes.Text="Скидка на полный пакет • "+discount.Value+"%";
                var save=new Button{Text="Сохранить скидку",AutoSize=true};
                save.Click+=(s,e)=>Change(()=>{b.Discount=(int)discount.Value;return "Скидка сохранена.";});
                discount.ValueChanged+=(s,e)=>update();update();
                var row=Row();row.Controls.Add(discount);row.Controls.Add(Line("%"));row.Controls.Add(save);
                left.Controls.Add(row);left.Controls.Add(passes);
            }
            var next=game.Schedule(game.SeasonYear).FirstOrDefault(f=>f.Day>game.Day && f.Home==game.Club);
            var series=game.Series.FirstOrDefault(x=>x.Champion()<0 && x.Venue()==game.Club);
            int stage=1;
            if(next==null && series!=null){
                next=new Fixture{Day=series.NextDay(),Home=game.Club,Away=series.Home==game.Club?series.Away:series.Home};stage=series.Stage;
            }
            int width=right.Width-42;
            Heading(right,"Ближайшая домашняя игра");
            if(next!=null){
                right.Controls.Add(Line(game.DateOf(next.Day)+" · "+Hockey.Clubs[next.Away]+(Career.Derby(game.Club,next.Away)?" • дерби":"")+(stage>1?" • плей-офф":""),width));
                var sale=b.Orders.Find(x=>x.Day==next.Day);
                if(sale!=null)right.Controls.Add(Line("Уже куплено разовых билетов • "+sale.Seats.Sum()+" на "+Rubles(sale.Revenue),width));
            }else right.Controls.Add(Line("Пока не назначена.",width));
            right.Controls.Add(Line("В регулярке продажи идут за 7, 3 и 1 день и в день игры. Новая цена действует только на оставшиеся места.",width));
            Heading(right,"Финансовый советник");
            int[] suggested;
            right.Controls.Add(Line(game.AdvisorNote(next,stage,out suggested),width));
            if(suggested!=null){
                var preview=new Button{Text="Подставить цены советника",AutoSize=true};
                preview.Click+=(s,e)=>{for(int i=0;i<fields.Length;i++)if(fields[i].Enabled)fields[i].Value=suggested[i];};
                right.Controls.Add(preview);
                right.Controls.Add(Line("Проверьте значения слева и нажмите «Применить цены и условия».",width));
            }
            var hire=new Button{Text="Рынок штаба • советники",AutoSize=true};
            hire.Click+=(s,e)=>OpenStaffMarket(5);right.Controls.Add(hire);
            Heading(right,"Последние матчи • цена в день игры и касса");
            foreach(var e in b.Journal.Where(x=>x.Capacity>0).Reverse().Take(6))
                right.Controls.Add(Line(game.DateOf(e.Day)+" · "+Hockey.Clubs[e.Opponent]+"   "+(e.Price>0?e.Price+" ₽":"—")+"   "+e.Crowd+"/"+e.Capacity+"   "+Rubles(e.Tickets),width));
            if(b.LastGate<0)right.Controls.Add(Line("История появится после первого матча.",width));
            right.Controls.Add(Line("Партнёр платит 1,05 млн ₽ за игру, 140 ₽ за зрителя или 1,95 млн ₽ за победу и 0,25 млн ₽ за поражение.",width));
            economyBody.Controls.Add(left);economyBody.Controls.Add(right);
        }
        void RenderSupport(ClubAccount b){
            var rows=Column();economyBody.Controls.Add(rows);
            Heading(rows,"Болельщики • лояльность "+b.Loyalty.ToString("F1")+" / 100");
            rows.Controls.Add(Line("На спрос влияют звёзды обеих команд, календарь и важность игры. Болельщики запоминают цены. Лояльность меняется после домашних игр и влияет на спонсорские предложения."));
            var promo=new Button{Text=b.Campaign>0?"Реклама • осталось игр "+b.Campaign:"Реклама на три домашних матча • 3 млн ₽",AutoSize=true,Enabled=b.Campaign==0};
            promo.Click+=(s,e)=>Change(()=>game.Promote());rows.Controls.Add(promo);
            Heading(rows,"Медицинский штаб");
            rows.Controls.Add(Line("Расширенный штаб сокращает сроки новых травм и набора формы. Условия фиксируются на 90 дней, оплата ежемесячно в содержании клуба."+(game.Day<b.MedicalUntil?" Смена с "+game.DateOf(b.MedicalUntil):"")));
            Choice(rows,new[]{"Штатный • включён","Расширенный • +1,5 млн ₽","Клиника • +3 млн ₽"},b.Medics,"Закрепить",game.Day>=b.MedicalUntil,j=>{
                if(j==b.Medics)return "Штаб без изменений.";
                b.Medics=j;b.MedicalUntil=game.Day+90;return "Штаб выбран.";
            });
            Heading(rows,"Медицинский отчёт");
            if(!game.Players.Any(x=>x.Team==game.Club&&(x.ReturnDay>game.Day||x.RehabDays>0)))rows.Controls.Add(Line("Травмированных и восстанавливающихся игроков нет."));
            foreach(var p in game.Players.Where(x=>x.Team==game.Club&&(x.ReturnDay>game.Day||x.RehabDays>0)))
                rows.Controls.Add(Line(p.Name+" • "+game.HealthText(p)));
        }
        void RenderInvestments(ClubAccount b){
            var rows=Column();economyBody.Controls.Add(rows);
            rows.Controls.Add(Line(Arena.All[game.Club].Name+"  ·  "+game.Capacity(game.Club).ToString("N0")+" мест  ·  состояние "+
                game.Building(game.Club).Condition.ToString("F1")+"/100  ·  свободно участков "+(b.Plots-b.UsedPlots)+" из "+b.Plots+"  ·  парковка "+b.Parking+"  ·  торговля "+b.Shops+"/3"));
            rows.Controls.Add(Line(ClubProfile.RightsNames[Career.ProfileFor(game.Club).Rights]+". "+(b.Work<0?"Активных проектов нет.":Career.Projects[b.Work]+" • ввод "+game.DateOf(b.Completion))));
            rows.Controls.Add(Line("Ремонт поддерживает спрос. Для первой парковки участок не нужен. Следующая парковка или расширение трибун занимает один участок. Дополнительные точки увеличивают продажи еды и мерча."));
            for(int i=0;i<Career.Projects.Length;i++){
                int type=i;string reason=game.ProjectLimit(game.Club,i);int price=game.ProjectPrice(game.Club,i);
                var row=Row();
                var button=new Button{Text=Career.Projects[i],Width=295,Height=36,Enabled=reason.Length==0};
                button.Click+=(s,e)=>{
                    if(MessageBox.Show(this,Career.Projects[type]+" за "+price+" млн ₽?","Инвестиция клуба",MessageBoxButtons.YesNo)==DialogResult.Yes)
                        Change(()=>game.Invest(type));
                };
                row.Controls.Add(button);row.Controls.Add(Line(price+" млн ₽ • "+game.ProjectDays(game.Club,type)+" дн.   "+reason));rows.Controls.Add(row);
            }
            rows.Controls.Add(Line("Оплата при заказе, эффект после завершения. Содержание за месяц — 140 тыс. ₽ за участок и 750 ₽ за парковочное место."));
            if(Career.ProfileFor(game.Club).Rights<=1){
                var concert=new Button{Text="Организовать концерт",AutoSize=true,Enabled=game.EventAllowed(game.Club)};
                concert.Click+=(s,e)=>Change(()=>game.HoldEvent());
                rows.Controls.Add(concert);
                rows.Controls.Add(Line("Раз в месяц вне кубковой весны. Нужны два свободных дня до и после. Состояние арены снизится на 0,95."));
            }
        }
        static ListView FinanceList(string[] columns,int[] widths){
            var list=new ListView{View=View.Details,Dock=DockStyle.Fill,FullRowSelect=true,GridLines=false,HideSelection=false};
            for(int i=0;i<columns.Length;i++)list.Columns.Add(columns[i],widths[i]);return list;
        }
        void RenderStatement(ClubAccount b){
            int year=statementYear==0?game.SeasonYear:statementYear;
            var filter=new ComboBox{Dock=DockStyle.Top,DropDownStyle=ComboBoxStyle.DropDownList};
            for(int y=game.SeasonYear;y>=2026;y--)filter.Items.Add(Career.SeasonName(y));
            filter.SelectedIndex=game.SeasonYear-year;
            filter.SelectedIndexChanged+=(s,e)=>{statementYear=game.SeasonYear-filter.SelectedIndex;RenderEconomy();};
            var entries=b.Journal.Where(j=>j.Day>=Career.August(year)&&j.Day<Career.August(year+1)).ToArray();
            var totals=Column();totals.Dock=DockStyle.Right;totals.Width=300;
            Action<string,long> item=(label,value)=>totals.Controls.Add(Line(label+"   "+Rubles(value),256));
            item("Билеты",entries.Sum(x=>x.Tickets));item("Еда и напитки",entries.Sum(x=>x.Food+x.Drinks));
            item("Мерч",entries.Sum(x=>x.Merch));item("Парковка",entries.Sum(x=>x.Parking));
            item("Абонементы",entries.Sum(x=>x.Passes));
            item("Учредители",entries.Sum(x=>x.Founder));item("Регион",entries.Sum(x=>x.Region));
            item("Спонсоры и реклама",entries.Sum(x=>x.Partners));item("Лига",entries.Sum(x=>x.League));
            item("Арендаторы и концерты",entries.Sum(x=>x.Events));
            item("Аренда и доля оператора",-entries.Sum(x=>x.Rent+x.Settlement));
            item("Аппарат клуба",-entries.Sum(x=>x.StaffCost));item("База и обеспечение",-entries.Sum(x=>x.Operations));
            item("Страхование и сервис",-entries.Sum(x=>x.Insurance));item("Премии",-entries.Sum(x=>x.Bonus));
            item("Сборы",-entries.Sum(x=>x.Camp));item("Проживание",-entries.Sum(x=>x.Lodging));
            item("Проценты",-entries.Sum(x=>x.Interest));item("Кредит и погашение",entries.Sum(x=>x.DebtFlow));
            item("Оклады",-entries.Sum(x=>x.Salary));
            item("Арена и закупки",-entries.Sum(x=>x.Costs));item("Поездки",-entries.Sum(x=>x.Travel));
            item("Вложения",-entries.Sum(x=>x.Investment));item("Сделки и штаб",entries.Sum(x=>x.Other));item("Итог",entries.Sum(x=>x.Net));
            totals.Controls.Add(Line("Учёт с "+game.DateOf(b.Opened)+". Оклады и поддержка в конце месяца. Итог показывает движение денег с учётом займов.",255));
            var list=FinanceList(new[]{"Дата","Операция","Зрители","Итог, млн ₽"},new[]{99,271,80,112});
            foreach(var j in entries.Reverse()){
                var row=new ListViewItem(new[]{game.DateOf(j.Day),j.Description,j.Crowd==0?"":j.Crowd.ToString("N0"),(j.Net/1000000d).ToString("+0.00;-0.00;0")});
                row.ForeColor=j.Net<0?Color.Maroon:Color.DarkGreen;
                row.ToolTipText="Аренда и комиссия "+Rubles(j.Rent+j.Settlement)+" · билеты "+Rubles(j.Tickets)+" · еда "+Rubles(j.Food)+" · напитки "+Rubles(j.Drinks)+" · партнёры "+Rubles(j.Partners)+" · мерч "+Rubles(j.Merch)+" · парковка "+Rubles(j.Parking);
                list.Items.Add(row);
            }
            list.ShowItemToolTips=true;
            economyBody.Controls.Add(list);economyBody.Controls.Add(totals);economyBody.Controls.Add(filter);
        }
        void RenderTrips(ClubAccount b){
            var players=game.Players.Where(p=>p.Team==game.Club).ToArray();
            var next=game.NextClubGame();int venue=next.Home;
            int at=players.GroupBy(p=>p.Origin).OrderByDescending(g=>g.Count()).First().Key;
            var header=new Label{Dock=DockStyle.Top,Height=82,Padding=new Padding(9),Text="Сейчас   "+Arena.All[at].City+
                "    ·    Следующий матч   "+game.DateOf(next.Day)+" в городе "+Arena.All[venue].City+"    ·    "+LeagueData.Distance(at,venue).ToString("N0")+" км по прямой"+
                "\r\nСдвиг внутренних часов в среднем   "+players.Average(p=>Math.Abs(p.ClockGap)).ToString("F1")+" ч. Адаптация — один час за сутки. Индивидуальные значения есть в тренировках."};
            var table=FinanceList(new[]{"Дата выезда","Маршрут","Затраты"},new[]{135,465,170});
            foreach(var j in b.Journal.Where(x=>x.Travel+x.Lodging>0).Reverse())table.Items.Add(new ListViewItem(new[]{game.DateOf(j.Day),j.Description,Rubles(j.Travel+j.Lodging)}));
            economyBody.Controls.Add(table);economyBody.Controls.Add(header);
        }
    }
}
