using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    partial class Office
    {
        readonly Label quotaSummary=new Label{TextAlign=ContentAlignment.MiddleLeft};
        string PositionLabel(Player p){return game.IsForeign(p)?"Л · "+p.Position:p.Position;}
        string ForeignNote(Player p){
            if(!game.IsForeign(p))return "Не занимает место легионера";
            var note="Легионер · "+ForeignQuota.Country(p);
            if(p.Team>=0&&!ForeignQuota.Applies(p.Team))note+=" · в этом клубе без лимита";
            if(p.Team!=game.Club && !game.CanRegister(game.Club,p))note+="\r\n"+ForeignQuota.KeeperWarning;
            return note;
        }
        string QuotaText(MatchSelection selected){
            int count=game.ClubForeign().Count();
            string total="В клубе "+count+"   ·   В заявке "+selected.All.Count(game.IsForeign);
            return ForeignQuota.Applies(game.Club)?
                total+" из "+ForeignQuota.Limit+"   ·   Вратари "+selected.Keepers.Count(game.IsForeign)+" из 1":
                total+"   ·   Российский лимит не действует";
        }
        void OpenForeignDesk(){
            const string title="Легионеры";
            if(FocusDesk(title))return;
            var form=new Form{Text=title,ClientSize=new Size(822,422),MinimumSize=new Size(640,350),Font=Font,BackColor=BackColor};
            var header=new Label{Dock=DockStyle.Top,Height=54,BackColor=ink,ForeColor=Color.White,
                Padding=new Padding(14,0,0,0),TextAlign=ContentAlignment.MiddleLeft};
            var list=new SortableTable{Dock=DockStyle.Fill};SetupTable(list);
            list.Columns.Add("Хоккеист",210);list.Columns.Add("Страна",120);list.Columns.Add("Амплуа",125);
            list.Columns.Add("Уровень",85);list.Columns.Add("Заявка на сегодня",245);
            var note=new Label{Dock=DockStyle.Bottom,Height=74,Padding=new Padding(12,7,10,0)};
            var open=new Button{Dock=DockStyle.Bottom,Height=38,Text="Открыть карточку игрока",BackColor=blue,ForeColor=Color.White,FlatStyle=FlatStyle.Flat};
            open.Click+=(s,e)=>OpenProfile(SelectedFrom(list),form);
            list.ItemActivate+=(s,e)=>open.PerformClick();
            list.SelectedIndexChanged+=(s,e)=>open.Enabled=SelectedFrom(list)!=null;
            Action refresh=()=>{
                var selected=game.ClubSelection();
                bool limited=ForeignQuota.Applies(game.Club);
                var club=game.ClubForeign().OrderByDescending(p=>selected.All.Contains(p)).ThenBy(p=>p.Name).ToArray();
                var keep=SelectedFrom(list);
                header.Text=Hockey.Clubs[game.Club]+"   /   "+game.DateOf(game.Day)+"      "+QuotaText(selected);
                list.BeginUpdate();list.Items.Clear();
                foreach(var p in club){
                    bool playing=selected.All.Contains(p);
                    bool keeper=p.Position=="Вратарь";
                    bool full=limited && (selected.All.Count(game.IsForeign)>=ForeignQuota.Limit || keeper && selected.Keepers.Any(game.IsForeign));
                    string status=playing?(keeper?(p==selected.Keepers[0]?"В заявке · старт":"В заявке · запасной"):"В заявке"):
                        p.ReturnDay>game.Day?"Травма до "+game.DateOf(p.ReturnDay):full?"Резерв · лимит заполнен":"Резерв · выбор тренера";
                    var row=new ListViewItem(new[]{p.Name,ForeignQuota.Country(p),p.Position,p.Overall.ToString(),status}){Tag=p,
                        ForeColor=playing?Color.Teal:p.ReturnDay>game.Day?Color.Firebrick:Color.SlateGray};
                    list.Items.Add(row);row.Selected=p==keep;
                }
                list.EndUpdate();
                if(list.SelectedItems.Count==0 && list.Items.Count>0)list.Items[0].Selected=true;
                open.Enabled=SelectedFrom(list)!=null;
                note.Text=(club.Length==0?"В клубе нет легионеров. ":"")+(limited?
                    "На матч можно заявить до пяти легионеров. Среди них может быть не более одного вратаря, включая запасного. Полевых игроков в клубе может быть больше. Состав пересчитывается перед матчем.":
                    "Здесь показаны игроки, которые заняли бы место легионера при переходе в российский клуб. Для вашего клуба российская квота не действует.");
            };
            form.Controls.AddRange(new Control[]{list,header,note,open});
            ShowDesk(form,refresh);refresh();
        }
    }
}
