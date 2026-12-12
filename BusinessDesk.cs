using System;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;

namespace HockeyOffice
{
    partial class Office
    {
        static void Heading(FlowLayoutPanel panel,string title){
            var label=Line(title,405);label.ForeColor=Color.FromArgb(0,98,125);
            label.Font=new Font(SystemFonts.MessageBoxFont,FontStyle.Bold);
            panel.Controls.Add(label);
        }
        void Choice(FlowLayoutPanel rows,string[] items,int selected,string text,bool enabled,Func<int,string> apply){
            var row=Row();
            var options=new ComboBox{Width=252,DropDownStyle=ComboBoxStyle.DropDownList,Enabled=enabled};
            options.Items.AddRange(items);options.SelectedIndex=Math.Max(0,selected);
            var button=new Button{Text=text,AutoSize=true,Enabled=enabled};
            button.Click+=(s,e)=>Change(()=>apply(options.SelectedIndex));
            row.Controls.Add(options);row.Controls.Add(button);rows.Controls.Add(row);
        }
        void RenderPlan(ClubAccount b){
            int i=game.Club;var p=Career.ProfileFor(i);
            var grid=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,AutoScroll=true};
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            var a=Column();var c=Column();grid.Controls.Add(a,0,0);grid.Controls.Add(c,1,0);economyBody.Controls.Add(grid);
            int w=Math.Max(315,economyBody.Width/2-58);
            Heading(a,"01    Цели и бюджет • "+Career.SeasonName(game.SeasonYear));
            a.Controls.Add(Line(p.Source+"\r\nЦель — топ-"+p.Target+" регулярки. Доверие "+b.Trust+"/100."+
                "\r\nУчредители и регион   "+Rubles(game.AnnualSupport(i))+" в год"+
                "\r\nИгроки   "+Rubles(game.AnnualWages(i))+" в год • начислено к выплате "+Rubles(b.Accrued)+
                "\r\nАппарат клуба   "+Rubles(game.AnnualStaff(i))+" в год"+
                "\r\nБаза и обеспечение   "+Rubles(game.AnnualOperations(i))+" в год"+
                "\r\nСодержание   "+Rubles(game.MonthlyUpkeep(i))+" в месяц",w));
            if(!string.IsNullOrEmpty(b.Review))a.Controls.Add(Line(b.Review,w));
            Heading(a,"02    Генеральный партнёр");
            var partner=Career.Sponsors[i];
            a.Controls.Add(Line("Партнёр из открытых источников • "+partner[1]+". "+
                (partner[3]=="0"?"Сумма неизвестна.":"Исторический ориентир для отдельной сделки • "+partner[2]+", оценка "+partner[3]+" млн ₽.")+
                " Ниже игровые предложения. На ставку влияют лояльность и звёзды.",w));
            if(b.Agreement>=0)a.Controls.Add(Line(Career.PartnerOptions[b.Agreement]+" до июля "+(b.ThroughSeason+1)+
                ". Гарантия в год "+Rubles(game.PartnerBase(i,b.Agreement))+".",w));
            else a.Controls.Add(Line("До 25 августа выберите контракт. По умолчанию действует гарантия. Условия фиксируются сразу.",w));
            for(int j=0;j<3;j++){
                if(b.Agreement>=0 && j!=b.Agreement)continue;
                a.Controls.Add(Line(Career.PartnerOptions[j]+"   "+Rubles(game.PartnerBase(i,j))+
                    (j==1?" + 225 ₽ за зрителя":j==2?" + "+Rubles(game.PartnerAdd(i,2,0,true))+" за домашнюю победу":""),w));
            }
            if(b.Agreement<0)Choice(a,Career.PartnerOptions,0,"Подписать",true,j=>game.ContractPartner(i,j));
            Heading(a,"03    Ликвидность");
            a.Controls.Add(Line("Долг   "+Rubles(b.Debt)+" • "+b.DebtMonths+" мес. до погашения. Дней в минусе   "+b.RedDays+
                ". Овердрафт 1,8% в месяц. Кредит на 24 месяца под 1% в месяц, основной долг по 5 млн ₽.",w));
            var credit=new Button{AutoSize=true,Text="Взять кредит 120 млн ₽",Enabled=b.Debt==0};
            credit.Click+=(s,e)=>{if(MessageBox.Show(this,"Оформить кредит на 24 месяца?","Кредит",MessageBoxButtons.YesNo)==DialogResult.Yes)Change(()=>game.Borrow());};
            a.Controls.Add(credit);
            Heading(c,"04    Права на арену");
            c.Controls.Add(Line(p.ArenaInfo+"\r\n"+ClubProfile.RightsNames[p.Rights]+". "+(i==0?"Доходы от матчей «Драконов» за вычетом расходов получает оператор.":"Условия на сезон можно выбрать до 26 августа."),w));
            if(p.Rights>0){
                for(int j=0;j<3;j++){
                    if(!game.CanLease(i)&&b.Lease!=j)continue;
                    c.Controls.Add(Line((j+1)+". "+Career.LeasePlans[j]+" • "+Rubles(game.MatchRent(i,j))+" за матч + "+game.Share(i,j)+"% надбавки премиум, маржи питания и парковки.",w));
                }
                if(game.CanLease(i))Choice(c,Career.LeasePlans,b.Lease,"Закрепить",true,j=>game.SignLease(j));
            }
            Heading(c,"05    Предсезонка • 8–21 августа");
            for(int j=0;j<3;j++)c.Controls.Add(Line(Career.Camps[j]+"   "+Rubles(game.CampCost(i,j))+
                " • прогресс тренировок +"+(j*12)+"% • восстановление +"+(j*.8).ToString("F1"),w));
            Choice(c,Career.Camps,b.CampMode,"Выбрать",b.CampYear!=game.SeasonYear,j=>{b.CampMode=j;return "План сборов сохранён.";});
            Heading(c,"06    Переезды и ночёвки");
            c.Controls.Add(Line("Экономичный рейс дешевле на 21%, дорожная усталость выше на 25%. Прямой дороже на 24%, усталость ниже на 22%. Уровень гостиниц также меняется. На коротких маршрутах команда едет автобусом.",w));
            Choice(c,Career.TransportOptions,b.Transport,"Выбрать",true,j=>{b.Transport=j;return "Условия поездок изменены.";});
        }
        void RenderForecast(ClubAccount b){
            var rows=Column();economyBody.Controls.Add(rows);
            int i=game.Club;
            Heading(rows,"План на 30 дней • с "+game.DateOf(game.Day+1));
            rows.Controls.Add(Line("Расчёт при текущих ценах, составе и маршруте. Учитываются запланированные матчи регулярки. Сравните сценарии для следующих домашних игр. В прогноз не входят новые сделки, бонусы за выездные победы, будущие серии плей-офф, выплаты лиги и концерты."));
            var table=FinanceList(new[]{"Статья","Базовый","Слабый спрос","Высокий спрос"},new[]{310,155,155,155});
            table.Dock=DockStyle.None;table.Width=805;table.Height=330;
            var forecast=new[]{game.Outlook(1),game.Outlook(.80),game.Outlook(1.15)};
            string[] names={"Сейчас на счёте","Поддержка и партнёры","Абонементы","Домашние матчи после расходов","Оклады, сервис и обеспечение","Содержание арены","Поездки, отели и сборы","Обслуживание кредита","Прогноз остатка"};
            for(int j=0;j<names.Length;j++){
                var item=new ListViewItem(new[]{names[j]}.Concat(forecast.Select(r=>Rubles(r[j]))).ToArray());
                if(j==names.Length-1)item.BackColor=forecast[0][j]<0?Color.MistyRose:Color.LightCyan;
                table.Items.Add(item);
            }
            rows.Controls.Add(table);
            rows.Controls.Add(Line("План по последним шести играм или нормативу арены. Абонементы по нормативу. Сценарии −20% и +15%. Новые цены в плане не учитываются. Горизонт ограничен 31 июля."));
            Heading(rows,"Зарплаты игроков");
            var payroll=FinanceList(new[]{"Хоккеист","Оклад клуба","Коммерческая часть","В потолке"},new[]{264,151,186,153});
            payroll.Dock=DockStyle.None;payroll.Width=805;payroll.Height=295;
            foreach(var p in game.Players.Where(x=>x.Team==i).OrderByDescending(x=>x.Wage)){
                int commercial=p.Signed?0:p.OpeningCommercial;
                payroll.Items.Add(new ListViewItem(new[]{p.Name,(p.Wage-commercial)+" млн ₽",commercial+" млн ₽",game.CapCharge(p)+" млн ₽"}));
            }
            rows.Controls.Add(payroll);
            rows.Controls.Add(Line("Подписные бонусы в потолке   "+game.SigningCharge(i)+" млн ₽. Резерв прочих окладов   "+game.OtherPayroll[i]+" млн ₽ в год. Рекламную часть оплачивает партнёр. На оклады дополнительно начисляется 14% на сопровождение и страхование."));
        }
    }
}
