using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal partial class Office
    {
        internal void OpenLicensing7(int initial=0)
        {
            var current=Desks.OfType<LeagueDesk7>().FirstOrDefault();
            if(current!=null){current.Page(initial);Desk14.Raise(current);return;}
            var desk=new LeagueDesk7(game,Font,x=>Change(x),t=>
            {
                string message=Decision231.Local(game,Order.Local(game,"vacancy16").With(t,true)).Text;
                if(game.Club==t)
                {
                    string path=NewSlot(t,false);
                    Saves.Write(game,path);Activate(game,path);
                }
                else Desk14.Note(this,message);
            },()=>OpenFarm(3),()=>OpenLeague(),()=>pages.SelectedTab=economyPage,()=>OpenClub232("fund"));
            desk.Page(initial);
            ShowDesk(desk,desk.Reload);
        }
    }

    internal sealed partial class LeagueDesk7 : Form
    {
        static readonly Color Ink=Color.FromArgb(21,51,75),Blue=Color.FromArgb(20,93,136),
            Teal=Color.FromArgb(0,105,87),Red=Color.FromArgb(163,58,35),Pale=Color.FromArgb(236,243,248);
        readonly Career c;
        readonly Func<Func<string>,string> change;
        readonly Action<int> employ;
        readonly Action farm,khl,economy,openFund;
        readonly Label club=TextLine(14,true),date=TextLine(10,false),feedback=TextLine(9,false);
        readonly CheckBox enabled=new CheckBox{Text="Динамический состав лиг",AutoSize=true,ForeColor=Color.White};
        readonly TabControl tabs=new TabControl{Dock=DockStyle.Fill};
        bool loading;
        readonly Font bold;
        readonly ListView decisions=Grid(),journal=Grid(),fixtures=Grid(),standings=Grid();
        readonly TextBox detail=new TextBox{ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,BackColor=Color.White,
            BorderStyle=BorderStyle.FixedSingle,ForeColor=Ink,Font=new Font("Segoe UI",10)};
        readonly Label heading=TextLine(12,true),route=TextLine(13,true);
        readonly Label[] tiles=Enumerable.Range(0,4).Select(x=>TextLine(11,true)).ToArray();
        readonly FlowLayoutPanel controls=Buttons(),jobs=Buttons();
        readonly ComboBox year=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=135};
        readonly Button league;
        internal LeagueDesk7(Career career,Font font,Func<Func<string>,string> save,Action<int> accept,Action showFarm,Action showKhl,Action finance,Action fund=null)
        {
            openFund=fund; c=career;change=save;employ=accept;farm=showFarm;khl=showKhl;economy=finance;
            Text="Лицензирование и состав лиг";
            Font=new Font("Segoe UI",Math.Max(9,Math.Min(12,font.Size)));
            bold=new Font(Font,FontStyle.Bold);
            BackColor=Pale;ForeColor=Ink;ClientSize=new Size(1110,730);MinimumSize=new Size(835,615);
            StartPosition=FormStartPosition.CenterParent;
            AutoScaleMode=AutoScaleMode.None;
            var top=new TableLayoutPanel{Height=81,Dock=DockStyle.Top,BackColor=Ink,Padding=new Padding(13,5,14,7),ColumnCount=2,RowCount=2};
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));top.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            top.RowStyles.Add(new RowStyle(SizeType.Percent,60));top.RowStyles.Add(new RowStyle(SizeType.Percent,40));
            club.ForeColor=Color.White;date.ForeColor=Color.FromArgb(189,224,237);
            top.Controls.Add(club,0,0);top.Controls.Add(date,0,1);enabled.Anchor=AnchorStyles.Right;
            top.Controls.Add(enabled,1,0);top.SetRowSpan(enabled,2);
            feedback.Dock=DockStyle.Bottom;feedback.Height=40;feedback.Padding=new Padding(12,1,5,1);
            feedback.Text="Одиночная карьера   /   Суммы в млн ₽. Исходные данные ВХЛ и решения комиссии смоделированы.";
            tabs.Padding=new Point(16,6);
            Controls.Add(tabs);Controls.Add(feedback);Controls.Add(top);
            var review=Tab("Финансовая комиссия");
            var decisionsPage=Tab("Состав лиг");
            var games=Tab("Сезон клуба");
            var history=Tab("История");
            var stats=new TableLayoutPanel{Dock=DockStyle.Top,Height=83,ColumnCount=4,RowCount=1,Padding=new Padding(0,4,0,3)};
            for(int i=0;i<tiles.Length;i++)
            {
                var cell=tiles[i];
                stats.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,25));cell.BackColor=Pale;
                cell.Margin=new Padding(3);cell.Padding=new Padding(9,0,0,0);stats.Controls.Add(cell,i,0);
            }
            heading.Dock=DockStyle.Top;heading.Height=43;
            detail.Dock=DockStyle.Top;detail.Height=174;
            controls.Dock=DockStyle.Bottom;controls.Height=100;controls.AutoScroll=true;
            Columns(decisions,"Клуб|Сейчас|Решение|Основание",157,80,224,542);
            decisions.SelectedIndexChanged+=(o,e)=>{if(!loading && decisions.SelectedItems.Count==1)
                feedback.Text=decisions.SelectedItems[0].SubItems[0].Text+" · "+decisions.SelectedItems[0].SubItems[3].Text;};
            review.Controls.Add(decisions);review.Controls.Add(controls);review.Controls.Add(detail);review.Controls.Add(stats);review.Controls.Add(heading);
            route.Dock=DockStyle.Top;route.Height=85;route.Padding=new Padding(12,5,8,5);route.BackColor=Pale;
            var teamList=Grid();teamList.Name="clubs";
            Columns(teamList,"Клуб|Было|Сейчас|Конференция и дивизион|Фарм или партнёр",184,100,103,251,332);
            jobs.Dock=DockStyle.Bottom;jobs.Height=56;
            decisionsPage.Controls.Add(teamList);decisionsPage.Controls.Add(jobs);decisionsPage.Controls.Add(route);
            var gamesTools=Buttons();gamesTools.Dock=DockStyle.Top;gamesTools.Height=49;
            league=Button7("Открыть КХЛ",khl);gamesTools.Controls.Add(league);
            gamesTools.Controls.Add(Button7("ВХЛ и резерв",farm));
            gamesTools.Controls.Add(Button7("Экономика клуба",economy));
            var split=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1};
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,58));split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,42));
            Columns(fixtures,"Дата|Дома|Счёт|В гостях|Этап",96,125,70,126,150);
            Columns(standings,"№|Клуб|И|В|Шайбы|О",41,156,43,43,86,46);
            split.Controls.Add(fixtures,0,0);split.Controls.Add(standings,1,0);games.Controls.Add(split);games.Controls.Add(gamesTools);
            var histTools=Buttons();histTools.Dock=DockStyle.Top;histTools.Height=49;
            histTools.Controls.Add(new Label{Text="Сезон",AutoSize=true,Margin=new Padding(4,8,3,3)});histTools.Controls.Add(year);
            Columns(journal,"Сезон|Клуб|Лига|Дивизион|Решение комиссии на следующий сезон",100,157,94,208,464);
            history.Controls.Add(journal);history.Controls.Add(histTools);
            AddPanels73();
            enabled.CheckedChanged+=(o,e)=>{
                if(loading)return;
                change(()=>Decision231.Local(c,Order.Local(c,"dynamic24").With(enabled.Checked?1:0,true)).Text);
                Reload();
            };
            year.SelectedIndexChanged+=(o,e)=>{if(!loading)RenderHistory();};
            tabs.SelectedIndexChanged+=(o,e)=>{if(!loading)Reload();};
            Reload();
        }
        protected override void Dispose(bool disposing)
        {
            if(disposing)bold?.Dispose();
            base.Dispose(disposing);
        }
        TabPage Tab(string caption)
        {
            var p=new TabPage(caption){Padding=new Padding(12,8,12,8),BackColor=Color.White};
            tabs.TabPages.Add(p);return p;
        }
        static FlowLayoutPanel Buttons()=>new FlowLayoutPanel{AutoScroll=true,Padding=new Padding(0,4,0,0),BackColor=Color.White};
        static Label TextLine(float size,bool strong)=>new Label{Dock=DockStyle.Fill,Padding=new Padding(4,1,2,1),
            TextAlign=ContentAlignment.MiddleLeft,Font=new Font("Segoe UI",size,strong?FontStyle.Bold:FontStyle.Regular),AutoEllipsis=true};
        static ListView Grid()=>new ListView{View=View.Details,Dock=DockStyle.Fill,FullRowSelect=true,GridLines=false,MultiSelect=false,
            HideSelection=false,BorderStyle=BorderStyle.FixedSingle,HeaderStyle=ColumnHeaderStyle.Nonclickable,ShowItemToolTips=true,ForeColor=Ink};
        static void Columns(ListView grid,string labels,params int[] widths)
        {int i=0;foreach(string h in labels.Split('|'))grid.Columns.Add(h,widths[i++]);}
        static Button Button7(string caption,Action action,bool strong=false)
        {
            var b=new Button{Text=caption,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,FlatStyle=FlatStyle.Flat,
                Padding=new Padding(9,4,9,4),Margin=new Padding(3),BackColor=strong?Blue:Pale,ForeColor=strong?Color.White:Ink};
            b.FlatAppearance.BorderSize=0;b.Click+=(o,e)=>action();return b;
        }
        void Row(ListView grid,bool focus,params object[] values)
        {
            var item=new ListViewItem(values.Select(x=>Convert.ToString(x)).ToArray());
            item.ToolTipText=string.Join("   ·   ",values);
            if(focus){item.BackColor=Color.FromArgb(211,240,234);item.Font=bold;item.ForeColor=Teal;}
            else if(grid.Items.Count%2!=0)item.BackColor=Color.FromArgb(245,248,251);
            grid.Items.Add(item);
        }
        static void Empty(FlowLayoutPanel p){while(p.Controls.Count>0)p.Controls[0].Dispose();}
        internal void Page(int index){tabs.SelectedIndex=index;Reload();}
        internal void Reload()
        {
            if(loading || IsDisposed)return;
            loading=true;
            try
            {
                enabled.Checked=c.Dynamic7;
                club.Text=Hockey.Clubs[c.Club]+"    /    "+c.LeagueName7(c.Club)+"     ·     "+Career.SeasonName(c.SeasonYear);
                date.Text=c.Date.ToString("dd.MM.yyyy")+"     /     КХЛ  "+c.Khl7().Length+" клубов     /     ВХЛ  "+c.Vhl7().Length+" клубов";
                if(tabs.SelectedIndex==0)RenderReview();
                if(tabs.SelectedIndex==1)RenderTeams();
                if(tabs.SelectedIndex==2)RenderGames();
                if(tabs.SelectedIndex>=4)Render73();
                if(tabs.SelectedIndex==3)
                {
                    if(year.Items.Count!=c.SeasonYear-2025)
                    {
                        year.Items.Clear();
                        for(int y=c.SeasonYear;y>=2026;y--)year.Items.Add(Career.SeasonName(y));
                        year.SelectedIndex=0;
                    }
                    RenderHistory();
                }
            }
            finally{loading=false;}
        }
        void RenderReview()
        {
            Empty(controls);decisions.Items.Clear();
            if(Nhl82.Is(c.Club)){heading.Text="Комиссия КХЛ";detail.Text="Для клубов НХЛ действует отдельный регламент.";return;}
            if(!c.Dynamic7 && !c.Active65)
            {
                heading.Text="Динамический состав лиг выключен";heading.ForeColor=Ink;
                detail.Text="Включите флажок вверху для ежегодной проверки клубов. Переходы вступают в силу 1 августа. При отключении текущий состав замораживается.";
                string[] steps={"15 января\nОценка","1 марта\nДокументы","15 марта\nПересмотр","15 апреля\nРешение"};
                for(int i=0;i<4;i++){tiles[i].Text=steps[i];tiles[i].ForeColor=Ink;}
                return;
            }
            var r=c.Review7Now;
            bool final=r?.Stage==4;
            int y=c.SeasonYear+1;
            var v=(final?r.Cases.FirstOrDefault(x=>x.Team==c.Club):null)??c.Evaluate7(c.Club);
            string stage=r==null?(c.Date>new DateTime(c.SeasonYear+1,3,1)?"Следующая проверка в новом сезоне":"Прогноз"):new[]{"","Предварительная оценка","Исправление замечаний","Повторная проверка","Решение совета"}[r.Stage];
            heading.Text=(c.Dynamic7?"":"Приём в КХЛ выключен · ")+stage+"    /    "+Career.SeasonName(y)+"     ·     "+
                (c.Case20(c.Club)==null?v.Decision:c.Label20(c.Club));
            heading.ForeColor=v.Hard?Red:Teal;
            tiles[0].Text=(v.Entry?.Approved==true?"С пакетом / план":"Гарантии и касса / план")+"\n"+Money(v.Coverage21)+" / "+Money(v.Plan);
            tiles[1].Text="Долг / поток\n"+Money(v.Debt)+" / "+Money(v.Flow);
            tiles[2].Text="Места / требование\n"+v.Seats.ToString("N0")+" / "+v.MinSeats.ToString("N0");
            tiles[3].Text="Состояние / база\n"+v.Condition.ToString("0")+" / "+v.Base+"  из 100";
            tiles[0].ForeColor=v.Coverage21<v.Plan?Red:Teal;tiles[1].ForeColor=v.Flow<0?Red:Ink;
            tiles[2].ForeColor=v.Seats<v.MinSeats?Red:Ink;tiles[3].ForeColor=v.Condition<55?Red:Ink;
            detail.Text=v.Finance16!=null?(final?"С 1 августа · "+r.Summary+"\r\n":"")+c.CaseText16(v):
                (final?"С 1 августа · "+r.Summary:r?.Stage==3?"Решение 15 апреля":r==null && c.Date>new DateTime(y,3,1)?"Срок подачи документов прошёл":"Срок исправления до 15 марта "+y+" г.")+
                "   /   "+v.Reason+"\r\nОбязательства по зарплатам "+Money(v.Future)+"   ·   пол КХЛ "+Money(v.Floor)+
                "   ·   задержки выплат "+(v.Arrears<0?"нет данных":Money(v.Arrears))+"   ·   вратари "+v.Goalies+"   ·   полевые "+v.Skaters+
                "\r\nФинансовый директор    /    "+v.Advice;
            if(c.Case20(c.Club)!=null && !c.Suspended16(c.Club))detail.Text=c.Status20(c.Club)+"\r\n"+detail.Text;
            IEnumerable<Verdict7> list=r==null?new[]{v}:r.Cases.Select(x=>x.Team==c.Club?v:x);
            foreach(var x in list.OrderByDescending(x=>x.Team==c.Club).ThenByDescending(x=>x.Candidate?x.Offered && x.Ready:x.Hard).ThenBy(x=>x.Candidate).ThenByDescending(x=>x.Offered))
                Row(decisions,x.Team==c.Club,Hockey.Clubs[x.Team],c.LeagueName7(x.Team),x.Decision,x.Team==c.Club?x.Reason:"Индивидуальные условия доступны клубу");
            if(!final && !(r==null && c.Date>new DateTime(y,3,1)))
            {
                var f=c.File7(c.Club);
                if(c.Dynamic7 && c.Case20(c.Club)==null && v.Candidate && c.Date<=new DateTime(y,3,1))Action7(f.Wants?"Отозвать заявку":c.Suspended16(c.Club)?"Вернуться в ВХЛ":"Подать заявку в КХЛ","bid",true);
                if(c.Active65 && c.Dynamic7 && c.Lower7(c.Club) && c.Case20(c.Club)==null && c.Date<=new DateTime(y,3,1) && c.Rating21(c.Club))
                    Action7(f.Support21?"Отказаться от поддержки":"Заявка с поддержкой","support21",true);
                if(c.TrancheText16(c.Club)!=null)Action7("Запросить досрочный взнос","advance",true);
                if(!f.Rented)Action7("Запасная арена · 45 млн","rent",v.Condition<55 || v.Seats<v.MinSeats);
                if(!f.Economy)Action7("Сократить расходы","economy");
                if(v.Debt==0 && !c.Limited20(c.Club) && !c.Suspended16(c.Club) && (!c.Active65 || c.Finance65[c.Club].Loans==0))Action7("Кредит · 120 млн","loan");
                else if(v.Debt>0 && !c.Leagues.Files.Any(x=>x.Team==c.Club && x.Rescheduled))Action7("Рассрочка долга · 2 млн","reschedule");
                if(v.Due>0||v.Arrears>0)Action7("Погасить просрочку","pay");
                var offer=c.Suspended16(c.Club)?null:c.Offers6(c.Club).Where(d=>d.Covers(y)).OrderByDescending(d=>d.Annual).FirstOrDefault();
                if(offer!=null)controls.Controls.Add(Button7("Спонсор · "+Money(offer.Annual)+" млн/год",()=>
                {
                    Confirm(offer.Name+" · "+offer.Location+" до июля "+(offer.Until+1)+". Цель по заполняемости "+offer.Target+"%. Заключить договор?",
                        ()=>feedback.Text=change(()=>Decision231.ClubLocal(c,"partners/"+ClubBoard23.SponsorKey231(offer))));
                }));
            }
            if(c.HasFundDesk16(c.Club) && openFund!=null)controls.Controls.Add(Button7("Фонд КХЛ",openFund,true));
            if(c.Suspended16(c.Club))controls.Controls.Add(Button7("Выбрать клуб",()=>Page(1),true));
            controls.Controls.Add(Button7("Экономика клуба",economy));
        }
        void Confirm(string text,Action yes)=>Desk14.Ask(this,"Решение менеджера",text,yes);
        void Action7(string label,string kind,bool strong=false)
        {
            controls.Controls.Add(Button7(label,()=>
            {
                var order=c.LicenseOrder16(kind);
                string terms=kind=="support21"?(c.File7(c.Club).Support21?"Оставить заявку на повышение за свой счёт.":Career.Terms21):
                    kind=="advance"?c.TrancheText16(c.Club):kind=="loan"?"24 месяца, 5 млн ₽ в месяц и 1% остатка.":kind=="reschedule"?
                    "Основной платёж 2,5 млн ₽, проценты сохраняются.":kind=="economy"?
                    "Своя база, экономичный проезд и тариф на выручку.":kind=="rent"?"Оплата сразу за следующий сезон.":"";
                Confirm(label+"? "+terms,()=>feedback.Text=change(()=>Decision231.Local(c,order).Text));
            },strong));
        }
        static string Money(long x)=>(x/1000000.0).ToString("N1");
        void RenderTeams()
        {
            var grid=(ListView)tabs.TabPages[1].Controls["clubs"];
            grid.Items.Clear();Empty(jobs);
            var active=c.FieldFor7();
            var future=c.Dynamic7?c.Review7Now?.Plan:null;
            var target=future??active;
            int y=target?.Year??c.SeasonYear;
            route.Text=Career.SeasonName(y)+"     /     "+(future==null?"Действующие участники":"Утверждено на 1 августа")+
                "\r\n"+(target?.News??"Базовый состав лиг. Повышение за место в таблице не предусмотрено.");
            var k=target?.K??c.Khl7();
            var v=target?.V??c.Vhl7();
            var prior=c.Khl7(y-1);
            grid.Columns[1].Text=y==2026?"До старта":Career.SeasonName(y-1);grid.Columns[2].Text=Career.SeasonName(y);
            var links=target!=null && (target.Custom||target.ManagedLinks)?target.Links:Affiliate.All.Where(a=>a.Parent>=0)
                .Select(a=>new Link7{Parent=a.Parent,Affiliate=a.Id,Limit=a.Limit}).ToList();
            foreach(int t in k.Concat(v).Concat(target?.Paused16??Array.Empty<int>()).OrderByDescending(t=>prior.Contains(t)!=k.Contains(t)).ThenByDescending(t=>t==c.Club))
            {
                bool was=prior.Contains(t),now=k.Contains(t);
                string farmText=now?string.Join(", ",links.Where(l=>l.Parent==t).Select(l=>Affiliate.NameOf(l.Affiliate))):
                    string.Join(", ",links.Where(l=>l.Affiliate==Registry7.VId(t)).Select(l=>Hockey.Clubs[l.Parent]));
                Row(grid,t==c.Club || was!=now,Hockey.Clubs[t],y==2026?"—":c.LeagueName7(t,y-1),now?"КХЛ":v.Contains(t)?"ВХЛ":"Приостановлен",
                    now?(target?.Division(t)??(c.West7(t)?"Запад":"Восток")):"—",farmText==""?"—":farmText);
            }
            jobs.Controls.Add(Button7("Сезон клуба",()=>Page(2),true));
            foreach(var j in c.Vacancies7())
                jobs.Controls.Add(Button7("Вакансия · "+Hockey.Clubs[j.Team],()=>
                {
                    int from=c.Club,day=c.Day;
                    Confirm("Перейти в "+Hockey.Clubs[j.Team]+"? Будет создан отдельный слот. Отчёты и переписка останутся в прежнем клубе.",()=>{if(from==c.Club && day==c.Day)employ(j.Team);else feedback.Text="Данные изменились. Проверьте вакансии."; });
                }));
        }
        void RenderGames()
        {
            int y=c.SeasonYear,t=c.Club;
            bool v=c.Lower7(t);int rank=0;
            fixtures.Items.Clear();standings.Items.Clear();
            if(c.Suspended16(t))return;
            if(v)
            {
                int id=Registry7.VId(t);
                foreach(var g in c.VhlSchedule41(y).Where(x=>x.Home==id || x.Away==id).OrderBy(x=>x.Day))
                    Row(fixtures,g.Day==c.Day,c.DateOf(g.Day),Affiliate.NameOf(g.Home),g.A+g.B==0?"—":g.A+":"+g.B+(g.Extra?" ОТ":""),
                        Affiliate.NameOf(g.Away),Career.StageName(g.Stage+1));
                foreach(var r in c.VhlTable(y))
                    Row(standings,r.Id==id,++rank,Affiliate.NameOf(r.Id),r.Games,r.Wins,r.For+"–"+r.Against,r.Points);
            }
            else
            {
                var results=c.SeasonMatches(y).Where(x=>x.Stage>0 && (x.Home==t||x.Visitors==t)).ToLookup(x=>x.Day);
                foreach(var f in c.Fixtures7(t,y).Where(x=>x.Home==t || x.Away==t))
                {
                    var g=results[f.Day].FirstOrDefault();
                    Row(fixtures,f.Day==c.Day,c.DateOf(f.Day),Hockey.Clubs[f.Home],g==null?"—":g.Score[0]+":"+g.Score[1],Hockey.Clubs[f.Away],Career.StageName(1));
                }
                foreach(var g in results.SelectMany(x=>x).Where(x=>x.Stage>1))
                    Row(fixtures,g.Day==c.Day,c.DateOf(g.Day),Hockey.Clubs[g.Home],g.Score[0]+":"+g.Score[1],Hockey.Clubs[g.Visitors],Career.StageName(g.Stage));
                foreach(var r in c.Standings())
                    Row(standings,r.Club==t,++rank,Hockey.Clubs[r.Club],r.Played,r.Wins+r.Overtime+r.Shootouts,r.For+"–"+r.Against,r.Points);
            }
            var own=standings.Items.Cast<ListViewItem>().FirstOrDefault(i=>i.SubItems[1].Text==Hockey.Clubs[t]);
            own?.EnsureVisible();
            var upcoming=fixtures.Items.Cast<ListViewItem>().FirstOrDefault(i=>i.SubItems[2].Text=="—");
            if(upcoming!=null)fixtures.TopItem=fixtures.Items[Math.Max(0,upcoming.Index-3)];
        }
        void RenderHistory()
        {
            journal.Items.Clear();
            int y=c.SeasonYear-Math.Max(0,year.SelectedIndex);
            var r=c.Leagues?.Reviews.Find(x=>x.Year==y);
            foreach(int t in c.Khl7(y).Concat(c.Vhl7(y)).Concat(c.FieldFor7(y)?.Paused16??Array.Empty<int>()).OrderByDescending(t=>t==c.Club))
            {
                var d=r?.Cases.FirstOrDefault(x=>x.Team==t);
                Row(journal,t==c.Club,Career.SeasonName(y),Hockey.Clubs[t],c.LeagueName7(t,y),c.FieldFor7(y)?.Division(t)??"—",
                    d==null?"—":d.Decision+(t==c.Club?" · "+d.Reason:""));
            }
        }
    }
}
