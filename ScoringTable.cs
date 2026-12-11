using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal sealed class ScoringTable : UserControl
    {
        readonly DataGridView table=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,
            AllowUserToDeleteRows=false,AllowUserToResizeRows=false,RowHeadersVisible=false,MultiSelect=false,
            SelectionMode=DataGridViewSelectionMode.FullRowSelect,BackgroundColor=Color.White,BorderStyle=BorderStyle.None,
            CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal};
        readonly ComboBox position=Filter("Все полевые","Нападающие","Защитники","Вратари");
        readonly ComboBox phase=Filter("Регулярный чемпионат","Плей-офф");
        readonly ComboBox club=Filter(new[]{"Все клубы"}.Concat(Hockey.Clubs).ToArray());
        IEnumerable<PeriodGame> season;
        static ComboBox Filter(params string[] values){
            var box=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=194};
            box.Items.AddRange(values);box.SelectedIndex=0;return box;
        }
        internal ScoringTable(){
            Dock=DockStyle.Fill;
            var filters=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true};
            foreach(var box in new[]{phase,position,club}){
                filters.Controls.Add(box);box.SelectedIndexChanged+=(s,e)=>DrawRows();
            }
            Controls.Add(table);Controls.Add(filters);
        }
        internal void ShowSeason(IEnumerable<PeriodGame> matches){season=matches;DrawRows();}
        void DrawRows(){
            if(season==null)return;
            bool goalie=position.SelectedIndex==3;
            var stats=season.Where(m=>m.Period==3 && !m.Forfeit && (phase.SelectedIndex==0?m.Stage==1:m.Stage>=2))
                .SelectMany(m=>m.Squad.Where(p=>p.Played && p.Goalie==goalie &&
                    (club.SelectedIndex==0||m.TeamAt(p.Side)==club.SelectedIndex-1) &&
                    (position.SelectedIndex!=1||!p.Defender) && (position.SelectedIndex!=2||p.Defender))
                    .Select(p=>new{Player=p,Team=m.TeamAt(p.Side)})).GroupBy(x=>x.Player.Id);
            table.SuspendLayout();
            try{
                table.Rows.Clear();table.Columns.Clear();
                string[] titles=goalie?new[]{"Вратарь","Клуб","И","Броски","Сейвы","Проп.","%ОБ","КН","Мин"}:
                    new[]{"Игрок","Клуб","И","Г","П","О","Броски","Штр","Мин"};
                for(int i=0;i<titles.Length;i++){
                    var col=new DataGridViewTextBoxColumn{HeaderText=titles[i],Width=i==0?185:i==1?160:65,SortMode=DataGridViewColumnSortMode.Automatic};
                    if(i>=2){col.ValueType=typeof(double);col.DefaultCellStyle.Format=goalie&&(i==6||i==7)?"F2":"F0";}
                    col.DefaultCellStyle.NullValue="—";table.Columns.Add(col);
                }
                foreach(var group in stats){
                    var players=group.Select(x=>x.Player).ToArray();
                    string teams=string.Join(", ",group.Select(x=>Hockey.Clubs[x.Team]).Distinct());
                    double seconds=players.Sum(x=>x.IceSeconds);
                    if(goalie){
                        double saves=players.Sum(x=>x.Saves),against=players.Sum(x=>x.Against),shots=saves+against;
                        table.Rows.Add(players[0].Name,teams,(double)players.Length,shots,saves,against,
                            shots>0?(object)(100*saves/shots):null,seconds>0?(object)(3600*against/seconds):null,seconds/60);
                    }else{
                        double goals=players.Sum(x=>x.Goals),assists=players.Sum(x=>x.Assists);
                        table.Rows.Add(players[0].Name,teams,(double)players.Length,goals,assists,goals+assists,
                            (double)players.Sum(x=>x.Shots),(double)players.Sum(x=>x.Minutes),seconds/60);
                    }
                }
                table.Sort(table.Columns[goalie?6:5],System.ComponentModel.ListSortDirection.Descending);
                table.ClearSelection();
            }finally{table.ResumeLayout(true);}
        }
    }
}
