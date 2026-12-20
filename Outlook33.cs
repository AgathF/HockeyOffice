using System;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal static class Outlook33
    {
        // Scenario from visible inputs alone. No exact ceiling, match RNG, or future observations.
        internal static string Band(string visible, string key, string position, int age, int overall,
            double opportunity, bool peak)
        {
            if (string.IsNullOrEmpty(visible) || visible=="?") return "Нет оценки";
            string[] pair=visible.Split('–');
            int low,high;
            if(!int.TryParse(pair[0],out low) || !int.TryParse(pair.Last(),out high)) return "Нет оценки";
            var curve=Development33.Curve(key);
            if(curve==Curve33.Trait) return visible;
            double pivot=Player.ReferencePeak344(position);
            double center=(low+high)*.5, best=center;
            double level=overall;
            for (int i=1;i<=(peak ? 10 : 2);i++)
            {
                double rate=Development33.AgeRate(curve,age+i,pivot,pivot,72,0);
                double change = rate>0 ? Math.Min(3.0,rate*Development33.Learning(level,10)*opportunity*.85) : rate;
                level+=change;
                center+=change;
                best=Math.Max(best,center);
            }
            double projected=peak ? best : center;
            double spread=(high-low)*.5 + (position=="Вратарь" ? 1 : 0) + (peak ? 4 : 2);
            return Math.Max(1,Math.Min(98,(int)Math.Floor(projected-spread)))+"–"+
                Math.Max(2,Math.Min(99,(int)Math.Ceiling(projected+spread)));
        }

        // Regress short usage samples towards a comparable regular role.
        internal static double Opportunity(Player p)
        {
            var log=p.Progress33;
            if (log==null) return .85;
            int n=log.Appearances+log.Misses;
            double equivalent=(log.SecondsK+log.SecondsN84+log.SecondsV+log.SecondsM)/60.0 / Development33.NormalMinutes(p.Position);
            double shrink=p.Position=="Вратарь" ? 24 : 12;
            double usage=(equivalent+.70*shrink)/(n+shrink+.15*log.ReservePractices84);
            return .40+.65*Math.Min(1,usage);
        }
    }

    internal sealed partial class SkillWindow31
    {
        private TabPage growth;
        private ComboBox intensity;
        internal Action<int> ApplyIntensity418;
        private SortableTable projection;
        private TextBox history;

        internal void RefreshGrowth33(Career career, Player p)
        {
            if (p.Team!=career.Club || p.Retired || p.Profile31==null)
            {
                if(growth!=null) { pages.TabPages.Remove(growth); growth.Dispose(); growth=null; }
                return;
            }
            if (growth==null)
            {
                growth=new TabPage("Развитие") {BackColor=Color.White, Padding=new Padding(8)};
                projection=new SortableTable();
                SetList(projection,new[]{"Навык","Сейчас","Через 2 сезона","Пик за 10 сезонов"},new[]{248,93,136,157});
                history=new TextBox { ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,
                    Dock=DockStyle.Fill,BackColor=Color.White,ForeColor=ClubUi.Ink,BorderStyle=BorderStyle.None };
                var split=new TableLayoutPanel { Dock=DockStyle.Fill, ColumnCount=1, RowCount=2 };
                split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
                split.RowStyles.Add(new RowStyle(SizeType.Percent,56));
                split.RowStyles.Add(new RowStyle(SizeType.Percent,44));
                split.Controls.Add(projection,0,0);
                split.Controls.Add(history,0,1);
                growth.Controls.Add(split);
                intensity=ClubUi.Choice(Career.Loads418,192);
                var set=ClubUi.Button("Применить",()=>ApplyIntensity418?.Invoke(intensity.SelectedIndex-1),true);
                var row=ClubUi.Row(ClubUi.Label("Нагрузка"),intensity,set);
                row.Dock=DockStyle.Top;
                growth.Controls.Add(row);
                pages.TabPages.Add(growth);
            }
            intensity.SelectedIndex=p.Intensity418+1;
            var card=cards[id];
            double usage=Outlook33.Opportunity(p);
            history.Text=career.DevelopmentText(p)+"\r\n"+career.Notes33(p)+
                "\r\nДиапазоны рассчитаны по возрасту и игровой практике. Рост возможен при наличии запаса. "+
                "Пик в таблице показывает лучший уровень навыка в этом сценарии.";
            projection.BeginUpdate();
            try
            {
                projection.Items.Clear();
                foreach(var d in defs)
                {
                    string value=card.Skills[d.Key];
                    Func<bool,string> band=peak=>Outlook33.Band(value,d.Key,p.Position,p.DisplayAge344(career.Date),p.Overall,usage,peak);
                    projection.Items.Add(new ListViewItem(new[]{d.Name,value,band(false),band(true)})
                        {BackColor=d.Index%2==0?ClubUi.Paper:Color.White});
                }
            }
            finally { projection.EndUpdate(); }
        }
    }
}
