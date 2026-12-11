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
        readonly string[] views={"Карта арен","Продажи","Инвестиции","Финансы","Переезды"};
        readonly Button[] sections=new Button[5];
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
                "     •     Под потолком  "+(950-game.Payroll(game.Club))+" млн ₽     •     Билет  "+b.Ticket+" ₽";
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
                info.Text=a.City+"  ·  UTC+"+a.Zone+"\r\n"+a.Name+"\r\n\r\nВместимость   "+game.Capacity(t).ToString("N0")+
                    "\r\nСостояние   "+venue.Condition.ToString("F0")+"/100\r\nЗаполняемость   "+fill+
                    "\r\nБилет   "+b.Ticket+" ₽\r\nМеста на парковке   "+b.Parking+"\r\nЦена участка   "+game.ProjectPrice(t,1)+" млн ₽"+
                    "\r\n\r\nОт базы клуба   "+LeagueData.Distance(game.Club,t).ToString("N0")+" км"+
                    ((t==0||t==21)?"\r\nОбщая арена СКА и «Драконов».":"")+
                    "\r\n\r\nСостояние, спрос и цены заданы для игры. Выберите клуб на карте или в списке.";
            };
            map.SelectClub=t=>list.SelectedIndex=t;
            economyBody.Controls.Add(map);economyBody.Controls.Add(details);
            list.SelectedIndex=selectedArena;
        }
        void RenderSales(ClubAccount b){
            var left=Column();var right=Column();right.Dock=DockStyle.Right;right.Width=Math.Max(285,economyBody.Width*4/10);
            var prices=new[]{b.Ticket,b.Food,b.Drink,b.Shirt,b.ParkingFee};
            var names=new[]{"Билет","Еда","Напиток","Джерси","Парковка"};
            int[] low={200,100,50,1000,50},high={10000,1500,1000,15000,3000};
            var fields=new NumericUpDown[5];
            for(int i=0;i<prices.Length;i++){
                var row=Row();var title=Line(names[i]);title.AutoSize=false;title.Width=130;
                fields[i]=new NumericUpDown{Minimum=low[i],Maximum=high[i],Value=prices[i],Increment=i==3?250:50,Width=110};
                row.Controls.Add(title);row.Controls.Add(fields[i]);row.Controls.Add(Line("₽"));left.Controls.Add(row);
            }
            var sponsor=new ComboBox{Width=240,DropDownStyle=ComboBoxStyle.DropDownList};
            sponsor.Items.AddRange(Career.SponsorNames);sponsor.SelectedIndex=b.Sponsor;
            left.Controls.Add(Line("Реклама на домашнем матче"));left.Controls.Add(sponsor);
            var apply=new Button{AutoSize=true,Text="Применить цены и условия"};
            apply.Click+=(s,e)=>Change(()=>{
                b.Ticket=(int)fields[0].Value;b.Food=(int)fields[1].Value;b.Drink=(int)fields[2].Value;
                b.Shirt=(int)fields[3].Value;b.ParkingFee=(int)fields[4].Value;b.Sponsor=sponsor.SelectedIndex;
                return "Условия продаж сохранены.";
            });
            left.Controls.Add(apply);
            var next=game.Schedule(game.SeasonYear).FirstOrDefault(f=>f.Day>game.Day && f.Home==game.Club);
            var series=game.Series.FirstOrDefault(x=>x.Champion()<0 && x.Venue()==game.Club);
            int stage=1;
            if(next==null && series!=null){
                next=new Fixture{Day=series.NextDay(),Home=game.Club,Away=series.Home==game.Club?series.Away:series.Home};stage=series.Stage;
            }
            int width=right.Width-42;
            right.Controls.Add(Line("Прогноз при выбранных ценах",width));
            if(next!=null){
                var estimate=Line("",width);
                right.Controls.Add(estimate);
                Action preview=()=>{
                    var terms=new ClubAccount{Ticket=(int)fields[0].Value,Food=(int)fields[1].Value,Drink=(int)fields[2].Value,
                        Shirt=(int)fields[3].Value,ParkingFee=(int)fields[4].Value,Parking=b.Parking,Shops=b.Shops,Sponsor=sponsor.SelectedIndex};
                    var quote=game.Gate(game.Club,next.Away,next.Day,stage,false,terms);
                    var win=game.Gate(game.Club,next.Away,next.Day,stage,true,terms);
                    estimate.Text=game.DateOf(next.Day)+" · "+Hockey.Clubs[next.Away]+"\r\n"+quote.Crowd.ToString("N0")+" из "+quote.Capacity.ToString("N0")+
                    " мест\r\nБилеты   "+Rubles(quote.Tickets)+"\r\nЕда и напитки   "+Rubles(quote.Food+quote.Drinks)+
                    "\r\nМерч   "+Rubles(quote.Merch)+"\r\nПарковка   "+Rubles(quote.Parking)+"\r\nРасходы   "+Rubles(quote.Costs)+
                    "\r\nИтог с рекламой   "+Rubles(quote.Net)+(win.Net==quote.Net?"":"\r\nПри победе   "+Rubles(win.Net));
                };
                foreach(var field in fields)field.ValueChanged+=(s,e)=>preview();
                sponsor.SelectedIndexChanged+=(s,e)=>preview();preview();
            }else right.Controls.Add(Line("Ближайшая домашняя игра ещё не назначена.",width));
            right.Controls.Add(Line("Партнёр платит 1,05 млн ₽ за игру, 140 ₽ за зрителя или 1,95 млн ₽ за победу и 0,25 млн ₽ за поражение.",width));
            economyBody.Controls.Add(left);economyBody.Controls.Add(right);
        }
        void RenderInvestments(ClubAccount b){
            var rows=Column();economyBody.Controls.Add(rows);
            rows.Controls.Add(Line(Arena.All[game.Club].Name+"  ·  "+game.Capacity(game.Club).ToString("N0")+" мест  ·  состояние "+
                game.Building(game.Club).Condition.ToString("F1")+"/100  ·  свободно участков "+(b.Plots-b.UsedPlots)+" из "+b.Plots+"  ·  парковка "+b.Parking+"  ·  торговля "+b.Shops+"/3"));
            rows.Controls.Add(Line("Ремонт поддерживает спрос. Первую парковку можно купить сразу. Следующая парковка или расширение трибун занимает один участок. Дополнительные точки увеличивают продажи еды и мерча."));
            for(int i=0;i<Career.Projects.Length;i++){
                int type=i;string reason=game.ProjectLimit(game.Club,i);int price=game.ProjectPrice(game.Club,i);
                var row=Row();
                var button=new Button{Text=Career.Projects[i],Width=295,Height=36,Enabled=reason.Length==0};
                button.Click+=(s,e)=>{
                    if(MessageBox.Show(this,Career.Projects[type]+" за "+price+" млн ₽?","Инвестиция клуба",MessageBoxButtons.YesNo)==DialogResult.Yes)
                        Change(()=>game.Invest(type));
                };
                row.Controls.Add(button);row.Controls.Add(Line(price+" млн ₽   "+reason));rows.Controls.Add(row);
            }
            rows.Controls.Add(Line("В этой версии объекты доступны сразу после покупки. Содержание за месяц — 140 тыс. ₽ за участок и 750 ₽ за парковочное место."));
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
            item("Финансирование и реклама",entries.Sum(x=>x.Partners));item("Оклады",-entries.Sum(x=>x.Salary));
            item("Арена и закупки",-entries.Sum(x=>x.Costs));item("Поездки",-entries.Sum(x=>x.Travel));
            item("Вложения",-entries.Sum(x=>x.Investment));item("Сделки и штаб",entries.Sum(x=>x.Other));item("Итог",entries.Sum(x=>x.Net));
            totals.Controls.Add(Line("Учёт с "+game.DateOf(b.Opened)+". Оклады и финансирование проводятся первого числа.",255));
            var list=FinanceList(new[]{"Дата","Операция","Зрители","Итог, млн ₽"},new[]{99,271,80,112});
            foreach(var j in entries.Reverse()){
                var row=new ListViewItem(new[]{game.DateOf(j.Day),j.Description,j.Crowd==0?"":j.Crowd.ToString("N0"),(j.Net/1000000d).ToString("+0.00;-0.00;0")});
                row.ForeColor=j.Net<0?Color.Maroon:Color.DarkGreen;
                row.ToolTipText="Билеты "+Rubles(j.Tickets)+" · еда "+Rubles(j.Food)+" · напитки "+Rubles(j.Drinks)+" · партнёры "+Rubles(j.Partners)+" · мерч "+Rubles(j.Merch)+" · парковка "+Rubles(j.Parking);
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
            foreach(var j in b.Journal.Where(x=>x.Travel>0).Reverse())table.Items.Add(new ListViewItem(new[]{game.DateOf(j.Day),j.Description,Rubles(j.Travel)}));
            economyBody.Controls.Add(table);economyBody.Controls.Add(header);
        }
    }
}
