using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using static HockeyOffice.ClubUi;

namespace HockeyOffice
{
    // Bounded, manager-specific projection. No list of other offices or database
    // of player profiles accompanies a card or a comparison request.
    internal sealed class WatchColumn36
    {
        public string Name, Rating, Club;
        public CardInfo Card;
    }

    internal static partial class Projection
    {
        internal static WatchColumn36[] WatchColumns36(Career c,Player subject)
        {
            return c.Watchlist.AsEnumerable().Reverse().Distinct().Where(id=>id!=subject.Id)
                .Select(c.ScoutTarget36).Where(p=>p!=null && p.Team!=c.Club && !p.Relief && !p.Retired &&
                    p.Profile31!=null && (p.Position=="Вратарь")==(subject.Position=="Вратарь"))
                .Take(4).Select(p=>new WatchColumn36{Name=p.Name,Rating=c.Rating36(p),
                    Club=c.ClubNameV2(p),Card=c.View31(p)}).ToArray();
        }
    }

    internal sealed partial class SkillWindow31
    {
        internal WatchColumn36[] Shortlist36;
        TabPage watchPage36;
        ListView watchTable36;

        void DrawWatch36(Role31 grade)
        {
            if(Shortlist36==null || Shortlist36.Length==0)
            {
                if(watchPage36!=null)
                {
                    pages.TabPages.Remove(watchPage36);
                    watchPage36.Dispose();watchPage36=null;watchTable36=null;
                }
                return;
            }
            if(watchPage36==null)
            {
                watchPage36=new TabPage("Список наблюдения"){BackColor=Paper};
                watchTable36=new ListView{Name="WatchComparison36",Dock=DockStyle.Fill,View=View.Details,
                    BorderStyle=BorderStyle.None,ForeColor=Ink,FullRowSelect=true,MultiSelect=false,
                    HeaderStyle=ColumnHeaderStyle.Nonclickable,ShowItemToolTips=true};
                var caption=ClubUi.Label("Текущий игрок и до четырёх последних добавленных "+
                    (goalie?"вратарей":"полевых игроков")+". Синим выделены ключевые навыки выбранной роли.");
                caption.Dock=DockStyle.Top;caption.Padding=new Padding(8,7,5,7);
                watchPage36.Controls.Add(watchTable36);
                watchPage36.Controls.Add(caption);
                pages.TabPages.Add(watchPage36);
            }
            var main=new WatchColumn36{Name=people[id].Name,Rating=RatingText36(people[id]),Club=Club(people[id]),Card=cards[id]};
            var list=new[]{main}.Concat(Shortlist36).ToArray();
            var table=watchTable36;
            void Row36(string label,Func<WatchColumn36,string> value,bool key=false,string hint=null)
            {
                var cells=new[]{label}.Concat(list.Select(value)).ToArray();
                table.Items.Add(new ListViewItem(cells){
                    BackColor=key?Color.FromArgb(224,241,255):table.Items.Count%2==0?Paper:Color.White,
                    ForeColor=key?Color.FromArgb(0,79,161):Ink,ToolTipText=hint??label});
            }
            table.BeginUpdate();
            try
            {
                table.Clear();table.Columns.Add("Показатель");
                foreach(var c in list)table.Columns.Add(c.Name);
                Row36("Клуб и лига",x=>x.Club);
                Row36("Возраст",x=>x.Card.AgeText344??"—");
                Row36("Рейтинг",x=>x.Rating);
                Row36(goalie?"Ловушка":"Хват",x=>x.Card.Hand=="L"?(goalie?"левая":"левый"):
                    x.Card.Hand=="R"?(goalie?"правая":"правый"):"нет данных");
                Row36("По роли · "+Role.Text,x=>Visible31.Display(Visible31.RoleBand(x.Card,grade)),true);
                var keys=grade.FactorsV2.Take(3).Select(x=>x.Key).ToArray();
                foreach(var d in defs.OrderByDescending(d=>keys.Contains(d.Index)))
                    Row36(d.Name,x=>x.Card.Skills[d.Key],keys.Contains(d.Index),SkillGuideV2.Hint(d));
                FitList(table);
            }
            finally {table.EndUpdate();}
        }
    }
}
