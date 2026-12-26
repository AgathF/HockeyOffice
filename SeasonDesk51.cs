using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal sealed class SeasonDesk51 : Form
    {
        readonly bool goalie;
        readonly SortableTable table;
        readonly Label info, count;
        readonly ComboBox stage, competition;
        readonly Font bold;
        readonly Color ink=Color.FromArgb(21,51,80);
        readonly Color accent=Color.FromArgb(7,94,153);
        readonly Color pale=Color.FromArgb(229,241,250);
        SeasonLine51[] data;
        bool refreshing;

        internal SeasonDesk51(string name,string position,Font font)
        {
            Name="SeasonDesk51"; Text=name+" · Статистика по сезонам";
            goalie=position=="Вратарь";
            Font=font;ForeColor=ink;BackColor=Color.White;StartPosition=FormStartPosition.CenterParent;
            MinimumSize=new Size(650,375);ClientSize=new Size(goalie?1180:1080,505);
            bold=new Font(font,FontStyle.Bold);
            var titleFont=new Font(font.FontFamily,Math.Max(13f,font.Size+4),FontStyle.Bold);
            Disposed+=(s,e)=>{bold.Dispose();titleFont.Dispose();};
            var title=new Label{Dock=DockStyle.Top,Height=54,Padding=new Padding(16,0,0,0),Font=titleFont,
                BackColor=ink,ForeColor=Color.White,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true,
                UseMnemonic=false,Text=name+"    /    "+position};
            var toolbar=new FlowLayoutPanel{Dock=DockStyle.Top,Padding=new Padding(9,6,6,6),AutoSize=true,
                WrapContents=true,BackColor=Color.FromArgb(242,247,251)};
            ComboBox Filter(int width)
            {
                var combo=new ComboBox{Width=width,DropDownStyle=ComboBoxStyle.DropDownList,DropDownWidth=240};
                combo.SelectedIndexChanged+=(s,e)=>Render();
                toolbar.Controls.Add(combo);return combo;
            }
            competition=Filter(172);stage=Filter(167);
            count=new Label{AutoSize=true,ForeColor=accent,Font=bold,Margin=new Padding(17,7,3,4)};
            toolbar.Controls.Add(count);
            table=new SortableTable{Name="SeasonLines51",Dock=DockStyle.Fill,FullRowSelect=true,HideSelection=false,
                MultiSelect=false,ForeColor=ink,View=View.Details,BorderStyle=BorderStyle.None,ShowItemToolTips=true};
            string[] headings=("Сезон|Команда|Лига|Стадия|И|"+(goalie?
                "Старты|Время|Бр|ОБ|ПШ|% ОБ|КН|Сухие":"Г|П|О|Штр|Бр|+/−|Время")).Split('|');
            int[] widths=goalie?new[]{92,206,92,126,49,82,91,65,66,59,80,61,73}:
                new[]{96,221,100,130,54,49,49,49,61,59,62,100};
            for(int i=0;i<headings.Length;i++)
                table.Columns.Add(headings[i],widths[i],i>=4?HorizontalAlignment.Right:HorizontalAlignment.Left);
            var lineHeight=new ImageList{ImageSize=new Size(1,Math.Max(26,font.Height+7))};
            table.SmallImageList=lineHeight;
            Disposed+=(s,e)=>lineHeight.Dispose();
            table.SelectedIndexChanged+=(s,e)=>Explain();
            var guide=new Label{Dock=DockStyle.Bottom,Height=35,TextAlign=ContentAlignment.MiddleLeft,
                Padding=new Padding(12,0,0,0),BackColor=Color.FromArgb(244,248,251),ForeColor=ink,AutoEllipsis=true,
                Text=(goalie?"Бр — по воротам   ·   ОБ — отражено   ·   КН — пропущено за 60 минут":"Штр — минуты штрафа   ·   Бр — броски в створ")+
                    "   ·   Время — мин:сек   ·   — нет данных   ·   * неполный этап"};
            info=new Label{Dock=DockStyle.Bottom,Height=43,BackColor=pale,ForeColor=ink,
                TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(12,0,10,0),UseMnemonic=false,AutoEllipsis=true};
            Controls.Add(table);Controls.Add(info);Controls.Add(guide);Controls.Add(toolbar);Controls.Add(title);
        }

        internal void Present(SeasonLine51[] lines)
        {
            data=lines;refreshing=true;
            void Fill(ComboBox b,string all,string[] items)
            {
                var keep=b.SelectedItem;
                b.Items.Clear();b.Items.Add(all);b.Items.AddRange(items);
                b.SelectedIndex=keep!=null && b.Items.Contains(keep)?b.Items.IndexOf(keep):0;
            }
            Fill(competition,"Все лиги",data.Select(x=>x.League).Distinct().OrderBy(x=>x).ToArray());
            Fill(stage,"Все стадии",data.Select(x=>x.Stage).Distinct().ToArray());
            refreshing=false;Render();
        }

        void Explain()
        {
            if(table.SelectedItems.Count==0)
            {
                info.Text=table.Items.Count>0?"Выберите сезон и команду.":"За выбранный период нет подтверждённых матчей.";
                return;
            }
            var x=(SeasonLine51)table.SelectedItems[0].Tag;
            info.Text=Career.SeasonName(x.Year)+"   ·   "+x.League+"   ·   "+x.Stage+"   ·   "+
                (String.IsNullOrEmpty(x.Team)?"Без разбивки по командам":x.Team)+(TesterView21.Enabled?"   ·   "+x.Source:"")+
                (x.Partial?"   ·   Только известные матчи":"");
        }

        void Render()
        {
            if(refreshing || data==null)return;
            var rows=data.Where(x=>(competition.SelectedIndex==0 || x.League==competition.Text) &&
                (stage.SelectedIndex==0 || x.Stage==stage.Text)).ToArray();
            count.Text="Сезонов    "+rows.Select(x=>x.Year).Distinct().Count()+"       Матчей в выборке    "+
                rows.Where(x=>!x.Total).Sum(x=>x.Games);
            table.BeginUpdate();
            try
            {
                table.Items.Clear();table.ClearSort();
                foreach(var x in rows)
                {
                    bool returned=rows.Any(y=>y!=x && y.Year==x.Year && y.League==x.League && y.Stage==x.Stage && y.Team==x.Team);
                    string team=String.IsNullOrEmpty(x.Team)?"—":x.Team+(returned?"  ·  "+x.Stint:"");
                    object[] extra=goalie?new object[]{x.Starts,Clock(x),x.Shots,x.Saves,x.Against,
                        x.Percentage?.ToString("F2"),x.Average?.ToString("F2"),x.Shutouts}:
                        new object[]{x.Goals,x.Assists,x.Goals+x.Assists,x.Penalty,x.Shots,x.Plus?.ToString("+0;-0;0"),Clock(x)};
                    var cells=new object[]{Career.SeasonName(x.Year),team,x.League,x.Stage+(x.Partial?" *":""),x.Games}
                        .Concat(extra).Select(o=>o?.ToString()??"—").ToArray();
                    var item=new ListViewItem(cells){Tag=x,ToolTipText=team+(TesterView21.Enabled?"   ·   "+x.Source:"")+
                        (x.Partial?"   ·   Неполные данные":"")};
                    if(x.Total){item.BackColor=pale;item.ForeColor=accent;item.Font=bold;}
                    else if(table.Items.Count%2!=0)item.BackColor=Color.FromArgb(245,248,252);
                    if(x.Partial)
                    {
                        item.UseItemStyleForSubItems=false;
                        item.SubItems[3].ForeColor=Color.FromArgb(145,74,0);
                    }
                    table.Items.Add(item);
                }
            }
            finally{table.EndUpdate();}
            if(table.Items.Count>0)table.Items[0].Selected=true;
            Explain();
        }
        static string Clock(SeasonLine51 x)=>x.Seconds>0?MatchPlayer.Clock(x.Seconds.Value):null;
    }
}
