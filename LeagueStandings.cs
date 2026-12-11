using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    sealed class LeagueStandings : UserControl
    {
        readonly DataGridView grid=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,
            AllowUserToDeleteRows=false,AllowUserToResizeRows=false,RowHeadersVisible=false,MultiSelect=false,
            SelectionMode=DataGridViewSelectionMode.FullRowSelect,BackgroundColor=Color.White,BorderStyle=BorderStyle.None,
            AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal};
        readonly RadioButton[] choices;
        TableRow[] standings;
        internal LeagueStandings(){
            Dock=DockStyle.Fill;
            var options=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true,Padding=new Padding(5)};
            choices=new[]{"Общая таблица","Запад","Восток"}.Select(t=>new RadioButton{
                Text=t,AutoSize=true,Appearance=Appearance.Button,Margin=new Padding(3),TextAlign=ContentAlignment.MiddleCenter}).ToArray();
            foreach(var button in choices){options.Controls.Add(button);button.CheckedChanged+=(s,e)=>{if(button.Checked)Render();};}
            choices[0].Checked=true;
            string[] headings={"Место","Клуб","Конференция","И","В","ВО","ВБ","Шайбы","Очки","Плей-офф"};
            int[] weights={53,143,107,36,36,36,36,66,50,83};
            for(int i=0;i<headings.Length;i++){
                var col=new DataGridViewTextBoxColumn{HeaderText=headings[i],FillWeight=weights[i],MinimumWidth=i==1?105:32,
                    SortMode=DataGridViewColumnSortMode.NotSortable};
                grid.Columns.Add(col);
            }
            grid.GridColor=Color.FromArgb(195,204,212);grid.RowTemplate.Height=26;
            var note=new Label{Dock=DockStyle.Bottom,Height=37,Padding=new Padding(5),Text="В плей-офф выходят первые восемь клубов Запада и первые восемь клубов Востока."};
            Controls.Add(grid);Controls.Add(options);Controls.Add(note);
        }
        internal void ShowRows(TableRow[] rows){standings=rows;Render();}
        void Render(){
            if(standings==null)return;
            int view=Array.FindIndex(choices,b=>b.Checked);
            bool started=standings.Any(r=>r.Played>0);
            int west=0,east=0;
            grid.Rows.Clear();
            for(int i=0;i<standings.Length;i++){
                var r=standings[i];bool isWest=Fixture.West.Contains(r.Club);
                int rank=isWest?++west:++east;
                if(view!=0 && isWest!=(view==1))continue;
                bool inside=rank<=8;
                int row=grid.Rows.Add(started?(view==0?i+1:rank).ToString():"—",Hockey.Clubs[r.Club],
                    (isWest?"Запад":"Восток")+(started?" · "+rank:""),r.Played,r.Wins,r.Overtime,r.Shootouts,
                    r.For+":"+r.Against,r.Points,started?(inside?"В зоне":"За чертой"):"—");
                var current=grid.Rows[row];
                if(view!=0 && row==7)current.DividerHeight=3;
                if(started){
                    current.DefaultCellStyle.BackColor=inside?Color.White:Color.FromArgb(250,234,228);
                    if(row>0 && !Equals(grid.Rows[row-1].Cells[9].Value,current.Cells[9].Value))
                        grid.Rows[row-1].DividerHeight=3;
                }
            }
            grid.ClearSelection();
        }
    }
}

