using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal partial class Office
    {
        readonly TabPage stats21=new TabPage("Статистика");
        readonly ListView table21=StatsList21("Таблица лиги"), fixtures21=StatsList21("Матчи клуба");
        readonly HashSet<Control> diagnostic21=new HashSet<Control>();
        Label season21,matchTitle21;
        Button friendly21;
        int Division21=>Nhl82.Is(game.Club)?3:game.Lower7(game.Club)?1:0;

        static ListView StatsList21(string title)
        {
            return new ListView{View=View.Details,Dock=DockStyle.Fill,FullRowSelect=true,AccessibleName=title,
                HideSelection=false,MultiSelect=false,HeaderStyle=ColumnHeaderStyle.Nonclickable,BorderStyle=BorderStyle.FixedSingle};
        }

        void ClubCalendar21()
        {
            if(game==null)return;
            if(game.HasNhl82 || game.World73)OpenSeason82(game.SeasonYear,Division21,game.Club);
            else if(game.Lower7(game.Club))OpenLicensing7(2);
            else OpenLeague();
        }

        void BuildStatistics21()
        {
            var panel=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=5,Padding=new Padding(10)};
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,48));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,52));
            foreach(float h in new[]{12,8,59,9,12})panel.RowStyles.Add(new RowStyle(SizeType.Percent,h));
            stats21.Controls.Add(panel);
            Label caption(string text,int col,int row)
            {
                var label=new Label{Dock=DockStyle.Fill,Text=text,TextAlign=ContentAlignment.MiddleLeft,
                    ForeColor=ClubUi.Ink,Padding=new Padding(6,0,0,0)};
                panel.Controls.Add(label,col,row);
                return label;
            }
            season21=caption("",0,0);
            season21.BackColor=ClubUi.Ink;
            season21.ForeColor=Color.White;
            panel.SetColumnSpan(season21,2);
            caption("Регулярный чемпионат",0,1);
            caption("Последние и ближайшие матчи клуба",1,1);
            panel.Controls.Add(table21,0,2);
            panel.Controls.Add(fixtures21,1,2);
            foreach(string header in new[]{"№","Клуб","И","В","Шайбы","Очки"})table21.Columns.Add(header);
            foreach(string header in new[]{"Дата","Хозяева","Счёт","Гости"})fixtures21.Columns.Add(header);
            void size(ListView list,params int[] percentages)
            {
                int space=Math.Max(0,list.ClientSize.Width-SystemInformation.VerticalScrollBarWidth-4);
                for(int i=0;i<percentages.Length;i++)list.Columns[i].Width=space*percentages[i]/100;
            }
            table21.Resize+=(s,e)=>size(table21,8,40,9,9,21,13);
            fixtures21.Resize+=(s,e)=>size(fixtures21,22,32,14,32);
            TermHelp21.Mark(caption("И — игры   ·   В — победы",0,3),
                "В таблице учтена регулярная часть сезона. В графе «Шайбы» сначала указаны забитые, затем пропущенные.");
            caption("Дважды нажмите на счёт для просмотра.   * Технический результат.",1,3);
            fixtures21.ItemActivate+=(s,e)=>{
                if(fixtures21.SelectedItems.Count==0)return;
                var g=fixtures21.SelectedItems[0].Tag as GameRow;
                if(g==null)return;
                if(g.Future24){ClubCalendar21();return;}
                var replay=g.Key==null?null:Projection.Replay(game,g.Key);
                if(replay!=null)ShowDesk(new CoopReplay(replay));
                else Desk14.Note(this,"Для этой игры сохранён только итоговый счёт.");
            };
            var actions=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=4,RowCount=1,Margin=Padding.Empty};
            panel.Controls.Add(actions,0,4);
            panel.SetColumnSpan(actions,2);
            Button command(string title,Action click)
            {
                actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,25));
                var b=new Button{Dock=DockStyle.Fill,Text=title,FlatStyle=FlatStyle.Flat,
                    ForeColor=Color.White,BackColor=blue,Margin=new Padding(3,5,3,5)};
                b.Click+=(s,e)=>click();actions.Controls.Add(b);return ClubUi.ActiveColor(b,blue);
            }
            command("Календарь клуба",ClubCalendar21);
            command("Лиги и сезоны",Overview24);
            command("История карьеры",()=>HistoryWindow5());
            friendly21=command("Контрольный матч",()=>{
                if(!pages.TabPages.Contains(matchTab))pages.TabPages.Add(matchTab);
                pages.SelectedTab=matchTab;
                RenderPreview();
            });
            nextFixture.Cursor=Cursors.Hand;
            nextFixture.AccessibleDescription="Открыть календарь клуба";
            nextFixture.Click+=(s,e)=>ClubCalendar21();
            matchTab.BackColor=Color.White;
            SetMode21();
        }

        void FillStatistics21()
        {
            if(pages.SelectedTab!=stats21 || game==null || season21==null)return;
            var data=Projection.Year(game,game.SeasonYear);
            var d=data.Divisions.FirstOrDefault(x=>x.League==(Division21==3?History5.N:Division21==1?History5.V:History5.K));
            friendly21.Enabled=!Nhl82.Is(game.Club);
            friendly21.Text=friendly21.Enabled?"Контрольный матч":"НХЛ · по календарю";
            table21.BeginUpdate();fixtures21.BeginUpdate();
            try
            {
                table21.Items.Clear(); fixtures21.Items.Clear();
                season21.Text=Hockey.Clubs[game.Club]+"    ·    "+Career.SeasonName(game.SeasonYear);
                if(d==null){season21.Text+="    ·    Нет данных о лиге";return;}
                season21.Text+="    ·    "+d.League;
                ListViewItem clubRow=null;
                for(int i=0;i<d.Table.Length;i++)
                {
                    var r=d.Table[i];
                    var row=new ListViewItem(new[]{r.Played==0?"—":(i+1).ToString(),Hockey.Clubs[r.Club],r.Played.ToString(),
                        r.Wins.ToString(),r.Goals+"–"+r.Against,r.Points.ToString()});
                    table21.Items.Add(row);
                    if(r.Club!=game.Club)continue;
                    clubRow=row;
                    row.BackColor=Color.FromArgb(210,242,235);
                    season21.Text+=r.Played==0?"    ·    Регулярный чемпионат ещё не начался":
                        "    ·    Место "+(i+1)+"    ·    Игр "+r.Played+"    ·    Побед "+r.Wins+
                        "    ·    Очков "+r.Points+"    ·    Шайбы "+r.Goals+"–"+r.Against;
                }
                var dates=d.Calendar.Where(g=>g.Home==game.Club || g.Away==game.Club).OrderBy(g=>g.Day).ToArray();
                var recent=dates.Where(g=>!g.Future24).Reverse().Take(5).Reverse();
                bool next=true;
                foreach(var g in recent.Concat(dates.Where(g=>g.Future24).Take(5)))
                {
                    var row=new ListViewItem(new[]{game.DateOf(g.Day),Hockey.Clubs[g.Home],
                        g.Future24?"—":g.Goals+":"+g.Against+(g.Forfeit?"*":""),Hockey.Clubs[g.Away]}){Tag=g};
                    if(next && g.Future24){row.BackColor=Color.FromArgb(210,242,235);next=false;}
                    fixtures21.Items.Add(row);
                }
                if(dates.Length==0)fixtures21.Items.Add(new ListViewItem(new[]{"—","Нет матчей"}));
                clubRow?.EnsureVisible();
            }
            finally{table21.EndUpdate();fixtures21.EndUpdate();}
        }

        void SetMode21()
        {
            bool test=TesterView21.Enabled;
            foreach(var c in diagnostic21)c.Visible=test;
            matchTitle21.Text=test?"Прогноз на 60 минут":"Контрольный матч";
            matchTab.Text=test?"Матч-центр":"Контрольный матч";
            if(test && !pages.TabPages.Contains(matchTab))pages.TabPages.Add(matchTab);
            if(!test && pages.TabPages.Contains(matchTab))
            {
                if(pages.SelectedTab==matchTab)pages.SelectedTab=stats21;
                pages.TabPages.Remove(matchTab);
                ResetVisits();
            }
            RenderPreview();
        }

        void ChangeMode21()
        {
            if(!TesterView21.Enabled)
                foreach(var f in Desks.Where(d=>d.Name=="Tester21").ToArray())f.Close();
            SetMode21();
            if(game==null)return;
            Preserve14(this,()=>RefreshAll(Selected?.Id));
            RefreshDesks();
            ScaleWorkspace();
        }
    }
}
