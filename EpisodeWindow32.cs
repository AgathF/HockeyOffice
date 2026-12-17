using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    // One exhibition, two simulations. No calls to the slot, coach or network workflows.
    internal sealed class EpisodeWindow32 : Form
    {
        readonly ComboBox home=new ComboBox(), away=new ComboBox();
        readonly NumericUpDown seed=new NumericUpDown();
        readonly Label result=new Label(), foot=new Label();
        readonly DataGridView totals=Grid(), special=Grid(), shots=Grid();
        internal readonly TabControl Pages=new TabControl();
        readonly Button calculate=new Button();
        static readonly Color Ink=Color.FromArgb(22,44,69), Accent=Color.FromArgb(0,104,101);
        readonly Career career;
        public EpisodeWindow32()
        {
            Text="HockeyOffice  ·  0.42 RC1   /   G3.2   ·   Сравнение моделей";
            Font=new Font("Segoe UI",10f);
            BackColor=Color.White;
            ForeColor=Ink;
            StartPosition=FormStartPosition.CenterScreen;
            ClientSize=new Size(1090,710);
            MinimumSize=new Size(820,570);
            AutoScaleMode=AutoScaleMode.Font;
            var layout=new TableLayoutPanel{ Dock=DockStyle.Fill,ColumnCount=1,RowCount=5,Padding=new Padding(16,12,16,10) };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            foreach(int height in new[]{46,55,43,0,66})
                layout.RowStyles.Add(new RowStyle(height==0?SizeType.Percent:SizeType.Absolute,height==0?100:height));
            Controls.Add(layout);
            layout.Controls.Add(new Label{Text="Матч КХЛ    /    Сравнение моделей",Dock=DockStyle.Fill,
                Font=new Font("Segoe UI",16f,FontStyle.Bold),TextAlign=ContentAlignment.MiddleLeft},0,0);
            var choices=new FlowLayoutPanel { Dock=DockStyle.Fill,WrapContents=false,AutoScroll=true,Padding=new Padding(0,4,0,0) };
            layout.Controls.Add(choices,0,1);
            foreach(var combo in new[]{home,away})
            {
                combo.DropDownStyle=ComboBoxStyle.DropDownList;
                combo.Items.AddRange(Hockey.OpeningClubs);
                combo.Width=180;
                combo.AccessibleName=combo==home?"Хозяева":"Гости";
                combo.SelectedIndex=combo==home?0:1;
                choices.Controls.Add(combo);
                if(combo==home) choices.Controls.Add(new Label { Text="—", AutoSize=true,Margin=new Padding(3,6,3,3) });
            }
            choices.Controls.Add(new Label { Text="Seed", AutoSize=true,Margin=new Padding(10,6,2,3) });
            seed.Minimum=1; seed.Maximum=99999999; seed.Value=42191; seed.Width=99;
            choices.Controls.Add(seed);
            calculate.Text="Сравнить";
            calculate.FlatStyle=FlatStyle.Flat;
            calculate.FlatAppearance.BorderSize=0;
            calculate.ForeColor=Color.White; calculate.BackColor=Accent;
            calculate.Size=new Size(126,31); calculate.Margin=new Padding(14,1,1,1);
            calculate.Click+=(sender,e)=>Compare(home.SelectedIndex,away.SelectedIndex,(int)seed.Value);
            choices.Controls.Add(calculate); AcceptButton=calculate;
            result.TextAlign=ContentAlignment.MiddleLeft; result.Font=new Font(Font,FontStyle.Bold);
            result.BackColor=Ink; result.ForeColor=Color.White; result.Dock=DockStyle.Fill;
            result.Padding=new Padding(10,0,4,0); result.Margin=new Padding(3,0,3,6);
            layout.Controls.Add(result,0,2);
            Pages.Dock=DockStyle.Fill;
            layout.Controls.Add(Pages,0,3);
            AddPage("Показатели",totals,"Показатель","База · дома","База · гости","G3.2 · дома","G3.2 · гости");
            AddPage("Спецбригады",special,"Модель","Команда","Состав","Время","Пасы","Бр.","Голы","xG","xG/60","xGA/60");
            AddPage("Броски в створ",shots,"Прогон","Время","Команда","Состав","Эпизод","xG","P базы","P G3.2","Итог");
            totals.Columns[0].MinimumWidth=224;
            special.Columns[1].FillWeight=170;
            special.Columns[1].MinimumWidth=139;
            special.Columns[2].MinimumWidth=71;
            special.Columns[3].MinimumWidth=62;
            special.Columns[4].MinimumWidth=90;
            special.Columns[5].MinimumWidth=46;
            special.Columns[8].MinimumWidth=65;
            special.Columns[9].MinimumWidth=75;
            shots.Columns[2].FillWeight=160;
            shots.Columns[2].MinimumWidth=137;
            shots.Columns[4].FillWeight=170;
            shots.Columns[4].MinimumWidth=116;
            shots.Columns[6].MinimumWidth=69;
            shots.Columns[8].MinimumWidth=86;
            foreach(var grid in new[]{special,shots})
            {
                grid.Columns[0].MinimumWidth=70;
                grid.Font=new Font("Segoe UI",9f);
                grid.DefaultCellStyle.Padding=new Padding(3,0,1,0);
            }
            foot.Dock=DockStyle.Fill;
            foot.TextAlign=ContentAlignment.MiddleLeft;
            foot.Font=new Font("Segoe UI",9.25f);
            layout.Controls.Add(foot,0,4);
            Pages.SelectedIndexChanged+=(sender,e)=>Explain();
            career=Career.New(0,42191); career.CompareOnly418=true;
            Compare(0,1,42191);
        }

        static DataGridView Grid()
        {
            var g=new DataGridView { Dock=DockStyle.Fill,BackgroundColor=Color.White,BorderStyle=BorderStyle.None,
                ReadOnly=true,RowHeadersVisible=false,AllowUserToAddRows=false,AllowUserToDeleteRows=false,
                AllowUserToResizeRows=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode=DataGridViewSelectionMode.FullRowSelect,MultiSelect=false,EnableHeadersVisualStyles=false,
                ColumnHeadersHeight=37,CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal,
                GridColor=Color.FromArgb(220,229,234),ColumnHeadersBorderStyle=DataGridViewHeaderBorderStyle.None };
            g.ColumnHeadersDefaultCellStyle.BackColor=Color.FromArgb(224,235,240);
            g.ColumnHeadersDefaultCellStyle.ForeColor=Ink;
            g.DefaultCellStyle.Padding=new Padding(5,0,2,0);
            g.DefaultCellStyle.SelectionBackColor=Color.FromArgb(209,238,233);
            g.DefaultCellStyle.SelectionForeColor=Ink;
            g.AlternatingRowsDefaultCellStyle.BackColor=Color.FromArgb(246,249,251);
            g.RowTemplate.Height=29;
            return g;
        }
        void AddPage(string title,DataGridView grid,params string[] captions)
        {
            var page=new TabPage("  "+title+"  "){Padding=new Padding(5)};
            page.Controls.Add(grid);
            Pages.TabPages.Add(page);
            foreach(string text in captions)
                grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText=text,MinimumWidth=62,
                    SortMode=DataGridViewColumnSortMode.NotSortable });
        }
        void Explain()
        {
            foot.Text=Pages.SelectedIndex==1?
                "Большинство и меньшинство определяются по числу полевых. Игра со снятым вратарём выделена отдельно. "+
                "xG/60 и xGA/60 показывают опасность созданных и допущенных моментов за 60 минут. Короткие отрезки ненадёжны.":
                Pages.SelectedIndex==2?
                "xG оценивает момент без рейтингов. В двух столбцах P показаны шансы гола на одном броске. Исход определяет модель прогона. "+
                "Звёздочка означает, что атакующая команда сняла вратаря. Штрафные броски и серии исключены.":
                "Составы и seed одинаковы. После первого расхождения эпизоды могут различаться. "+
                "xG относится к броскам в створ при наличии вратаря. Это экспериментальная оценка. Карьера не сохраняется.";
        }

        static string Number(double? x) { return x.HasValue?x.Value.ToString("F2"):"—"; }
        static string Ratio(int a,int b) { return b==0?"—":a+" / "+b; }
        static EpisodeTotals32 Sum(EpisodeModel32 m,int side)
        {
            var t=new EpisodeTotals32();
            for(int i=0;i<4;i++)
            {
                var s=m.Totals[side,i];
                t.Shots+=s.Shots; t.Goals+=s.Goals; t.Xg+=s.Xg; t.Completed+=s.Completed; t.Attempts+=s.Attempts;
                t.DrawWins+=s.DrawWins; t.Retained+=s.Retained; t.Recoveries+=s.Recoveries;
                t.Exits+=s.Exits; t.Cross+=s.Cross; t.BoardLoss+=s.BoardLoss; t.Frozen+=s.Frozen; t.Rebounds+=s.Rebounds;
            }
            return t;
        }
        internal void Compare(int host,int guest,int key)
        {
            if(host==guest)
            {
                result.Text="Выберите два разных клуба.";
                foreach(var grid in new[]{totals,special,shots}) grid.Rows.Clear();
                return;
            }
            UseWaitCursor=true;
            try
            {
                var all=new EpisodeTotals32[4];
                var score=new string[2];
                foreach(var grid in new[]{totals,special,shots}) grid.Rows.Clear();
                for(int i=0;i<2;i++)
                {
                    string mode=i==0?"База":"G3.2";
                    var g=career.CreateMatch(host,guest,new[]{Hockey.StartingStyle[host],Hockey.StartingStyle[guest]},
                                             new Player[2],true,key);
                    g.Stage=1;
                    var m=new EpisodeModel32(career,g,i==1);
                    while(g.NextPeriod()) {}
                    m.Finish();
                    score[i]=mode+"    "+string.Join(" : ",g.Score)+(g.Shootout?"  Б":g.OvertimeSeconds>0?"  ОТ":"");
                    for(int side=0;side<2;side++)
                    {
                        all[2*i+side]=Sum(m,side);
                        for(int j=0;j<4;j++)
                        {
                            var s=m.Totals[side,j];
                            var rival=m.Totals[1-side,j==1?2:j==2?1:j];
                            special.Rows.Add(mode,Hockey.OpeningClubs[g.TeamAt(side)],new[]{"Равные","Бол.","Мен.","Снят ВР"}[j],
                                MatchPlayer.Clock(s.Seconds),Ratio(s.Completed,s.Attempts),s.Shots,s.Goals,
                                Number(s.Xg),Number(s.Rate60),Number(rival.Rate60));
                        }
                    }
                    foreach(var s in g.ShotLog)
                    {
                        ShotEstimate32 f;
                        if(!m.Forecasts.TryGetValue(s,out f)) continue;
                        string kind=s.Rebound?"Добивание":f.Lateral?"После перевода":s.AfterPass?"После паса":"С игры";
                        int row=shots.Rows.Add(mode,MatchPlayer.Clock(s.Second),Hockey.OpeningClubs[g.TeamAt(s.Side)],
                            f.For+" × "+f.Against+(f.Extra?" *":""),kind,f.Xg.ToString("F3"),f.Base.ToString("P2"),f.Adjusted.ToString("P2"),
                            s.Goal?"Гол":s.Frozen?"Фиксация":"Отскок");
                        if(s.Goal) shots.Rows[row].DefaultCellStyle.ForeColor=Accent;
                    }
                }
                result.Text=Hockey.OpeningClubs[host]+"  —  "+Hockey.OpeningClubs[guest]+"       |       "+score[0]+"       |       "+score[1]+"       ·       "+key;
                void Row(string title,Func<EpisodeTotals32,string> get)
                {
                    totals.Rows.Add(title,get(all[0]),get(all[1]),get(all[2]),get(all[3]));
                }
                Row("Ожидаемые голы, xG",s=>Number(s.Xg));
                Row("Броски в створ по вратарю",s=>s.Shots.ToString());
                Row("Голы с этих бросков",s=>s.Goals.ToString());
                Row("Пасы точно / всего",s=>Ratio(s.Completed,s.Attempts));
                Row("Поперечные пасы",s=>s.Cross.ToString());
                Row("Выходы пасом из зоны",s=>s.Exits.ToString());
                Row("Неточные пасы от борта",s=>s.BoardLoss.ToString());
                Row("Выиграно вбрасываний",s=>s.DrawWins.ToString());
                Row("Владение после выигрыша",s=>Ratio(s.Retained,s.DrawWins));
                Row("Владение после точки",s=>s.Recoveries.ToString());
                Row("Броски на добивании",s=>s.Rebounds.ToString());
                Row("Фиксации соперника",s=>s.Frozen.ToString());
                foreach(var grid in new[]{totals,special,shots}) grid.ClearSelection();
                Explain();
            }
            finally { UseWaitCursor=false; }
        }
        internal int ShotCount { get {return shots.Rows.Count;} }
    }
}
