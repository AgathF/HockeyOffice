using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using static HockeyOffice.ClubUi;

namespace HockeyOffice
{
    // All list items, including sort keys, are built from visible strings.
    internal sealed partial class SkillWindow31 : Form
    {
        internal readonly SortableTable Detail=new SortableTable(), Ranking=new SortableTable();
        internal readonly ComboBox Role, FocusChoice;
        readonly Label header, note, selection;
        readonly TextBox filter=Field(155,65);
        readonly TabControl pages=new TabControl { Dock=DockStyle.Fill };
        readonly bool goalie;
        readonly Role31[] roles;
        readonly Skill31[] defs;
        readonly string id;
        readonly Button save;
        string opponent;
        Dictionary<string,PlayerRow> people;
        Dictionary<string,CardInfo> cards;
        bool updating;

        static void SetList(SortableTable list,string[] titles,int[] widths)
        {
            list.View=View.Details; list.FullRowSelect=true;list.GridLines=false;
            list.MultiSelect=false;list.Dock=DockStyle.Fill;list.HideSelection=false;
            list.BorderStyle=BorderStyle.None;list.ForeColor=Ink;
            for(int i=0;i<titles.Length;i++) list.Columns.Add(titles[i],widths[i]);
        }

        internal SkillWindow31(PlayerRow player,Action<int> practice,Action previous=null)
        {
            id=player.Id;
            goalie=player.Position=="Вратарь";
            roles=Skills31.Roles.Where(r=>r.Goalie==goalie).ToArray();
            defs=Skills31.For(goalie);
            Style(this,"Характеристики и роли",820,610);
            MinimumSize=new Size(540,405);
            header=Banner(player.Name);
            note=ClubUi.Label(""); note.Dock=DockStyle.Top; note.AutoSize=false; note.Height=48;
            note.TextAlign=ContentAlignment.MiddleLeft; note.Padding=new Padding(12,2,6,2);
            var main=new TabPage("Навыки") {BackColor=Color.White,Padding=new Padding(8)};
            var ranking=new TabPage("Роли и сравнение") {BackColor=Color.White,Padding=new Padding(8)};
            pages.TabPages.Add(main);pages.TabPages.Add(ranking);
            SetList(Detail,new[]{"Группа","Навык",player.Name,"Сравнение"},new[]{125,268,190,190});
            SetList(Ranking,new[]{"Хоккеист","Клуб","Общий","По роли","Оценка"},new[]{211,175,79,134,268});
            selection=ClubUi.Label("Выберите второго игрока на вкладке «Роли и сравнение».");
            selection.ForeColor=Mint; selection.Dock=DockStyle.Top;
            Role=Choice(roles.Select(r=>r.Name),176);
            Role.SelectedIndex=Array.FindIndex(roles,r=>r.Key==(goalie?"G":"PP"));
            Role.SelectedIndexChanged+=(a,b)=>DrawRanking();
            filter.TextChanged+=(a,b)=>DrawRanking();
            var choose=ClubUi.Button("Сравнить",Choose,true);
            Ranking.DoubleClick+=(a,b)=>Choose();
            Ranking.KeyDown+=(a,b)=>{if(b.KeyCode==Keys.Enter)Choose();};
            ranking.Controls.Add(Ranking);
            ranking.Controls.Add(Row(ClubUi.Label("Роль"),Role,ClubUi.Label("Поиск"),filter,choose));
            main.Controls.Add(Detail);main.Controls.Add(selection);
            FocusChoice=Choice(new[]{"Выбор штаба"}.Concat(defs.Select(d=>d.Name)),212);
            save=ClubUi.Button("Назначить",()=>{
                if(!updating && FocusChoice.SelectedIndex>=0 && cards[id].Focus!=null) practice(FocusChoice.SelectedIndex-1);
            },true);
            var foot=Row(ClubUi.Label("Тренировки"),FocusChoice,save);
            if(previous!=null)foot.Controls.Add(ClubUi.Button("Базовые навыки",previous));
            foot.Dock=DockStyle.Bottom;
            Controls.Add(pages);Controls.Add(foot);Controls.Add(note);Controls.Add(header);
            Resize+=(a,b)=>{selection.MaximumSize=new Size(Math.Max(100,ClientSize.Width-30),0);};
            FormClosed+=(a,b)=>{ cards=null;people=null; };
        }
        internal void Populate(IEnumerable<PlayerRow> rows,IEnumerable<CardInfo> views)
        {
            updating=true;
            people=rows.Where(p=>(p.Position=="Вратарь")==goalie).ToDictionary(p=>p.Id,StringComparer.Ordinal);
            cards=views.Where(x=>people.ContainsKey(x.Id)).ToDictionary(x=>x.Id,StringComparer.Ordinal);
            if(!cards.ContainsKey(id)) { Close();return; }
            var card=cards[id];
            header.Text=people[id].Name+"    /    "+people[id].Rating+"    ·    "+Visible31.Hand(card,goalie);
            note.Text=card.Observed+"     ·     Стартовая оценка приближённая.\r\n"+
                "Умения оцениваются от 1 до 99. Нажмите на заголовок столбца для сортировки.";
            FocusChoice.Enabled=save.Enabled=card.Focus!=null;
            FocusChoice.SelectedIndex=card.Focus==null ? -1 : Array.FindIndex(defs,d=>d.Key==card.Focus)+1;
            if(opponent!=null && !cards.ContainsKey(opponent)) opponent=null;
            DrawDetail();DrawRanking();
            updating=false;
        }

        void Choose()
        {
            if(Ranking.SelectedItems.Count==0)return;
            opponent=(string)Ranking.SelectedItems[0].Tag;
            if(opponent==id)opponent=null;
            DrawDetail(); pages.SelectedIndex=0;
        }
        internal void Compare(string other) { opponent=other;DrawDetail(); }
        void DrawDetail()
        {
            var a=cards[id];
            var b=opponent==null?null:cards[opponent];
            selection.Text=b==null?"Для сравнения выберите игрока на вкладке «Роли и сравнение».":
                people[opponent].Name+"   ·   "+b.Observed+"   ·   "+Visible31.Hand(b,goalie);
            Detail.BeginUpdate();
            try
            {
                Detail.ClearSort();Detail.Items.Clear();
                Detail.Columns[3].Text=b==null?"Сравнение":people[opponent].Name;
                foreach(var d in defs)
                    Detail.Items.Add(new ListViewItem(new[]{d.Group,d.Name,a.Skills[d.Key],b==null?"—":b.Skills[d.Key]})
                        { BackColor=d.Index%2==0?Paper:Color.White });
                foreach(var r in roles)
                    Detail.Items.Add(new ListViewItem(new[]{"Роль",r.Name,Visible31.Display(Visible31.RoleBand(a,r)),
                        b==null?"—":Visible31.Display(Visible31.RoleBand(b,r))}) { ForeColor=Mint });
            }
            finally { Detail.EndUpdate(); }
        }
        void DrawRanking()
        {
            if(cards==null || Role.SelectedIndex<0) return;
            var role=roles[Role.SelectedIndex];
            var shown=people.Values.Where(p=>cards.ContainsKey(p.Id) && (p.Name+" "+Team(p.Team)).IndexOf(
                filter.Text.Trim(),StringComparison.CurrentCultureIgnoreCase)>=0)
                .Select(p=>new{P=p,Band=Visible31.RoleBand(cards[p.Id],role)})
                .OrderByDescending(x=>x.Band==null?-1:x.Band[0]).ThenBy(x=>x.P.Name);
            Ranking.BeginUpdate();
            try
            {
                Ranking.ClearSort();Ranking.Items.Clear();
                Ranking.Columns[3].Text=role.Name;
                foreach(var item in shown)
                {
                    var p=item.P;
                    Ranking.Items.Add(new ListViewItem(new[]{p.Name,Team(p.Team),p.Rating.ToString(),
                        Visible31.Display(item.Band),cards[p.Id].Observed}) { Tag=p.Id,BackColor=p.Id==id?Color.FromArgb(205,241,231):Color.White });
                }
            }
            finally { Ranking.EndUpdate(); }
        }
    }

    internal partial class Office
    {
        string Side31(Player p)
        {
            var viewer=currentPositions as ManagerPositions31;
            string sideNote=null;
            var view=viewer?.CardFor(p,out sideNote);
            if(view==null) return Visible31.Hand(new CardInfo(),p.Position=="Вратарь");
            return Visible31.Hand(view,p.Position=="Вратарь")+(sideNote==null?"":" ("+sideNote+")")+"   ·   "+view.Observed;
        }
        internal static PlayerRow Summary31(Player p)
        {
            return new PlayerRow {Id=p.Id,Name=p.Name,Position=p.Position,Team=p.Team,Rating=p.Overall};
        }
        void OpenAttributes(Player p)
        {
            if(p==null) return;
            var f=new SkillWindow31(Summary31(p),k=>{
                if(p.Team!=game.Club || p.Profile31==null || p.Retired)return;
                string old=p.Profile31.Focus;
                p.Focus31(k<0?null:p.Profile31.Keys[k].Key);
                try { Saves.Write(game,activeSave); }
                catch(Exception ex) { p.Focus31(old);MessageBox.Show(this,ex.Message,"Тренировка не изменена"); }
                RefreshDesks();
            },()=>OpenLegacyAttributes(p));
            f.ApplyIntensity418=k=>{
                int old=p.Intensity418;
                if(p.Team!=game.Club || p.Retired)return;
                game.Prescribe418(p,k);
                try { Saves.Write(game,activeSave); }
                catch(Exception ex) { p.Intensity418=old;MessageBox.Show(this,ex.Message,"Нагрузка не изменена"); }
                RefreshDesks();
            };
            Action refresh=()=>{
                var group=game.Everyone31().Where(x=>x==p || (!x.Retired && (x.Position=="Вратарь")==(p.Position=="Вратарь") &&
                    (x.Team==game.Club || game.Players.Contains(x) || game.Reports.Any(r=>r.PlayerId==x.Id)))).ToList();
                if(!group.Contains(p))group.Add(p);
                f.Populate(group.Select(Summary31),group.Select(game.View31));
                if(!f.IsDisposed) f.RefreshGrowth33(game,p);
            };
            refresh();ShowDesk(f,refresh);
        }
    }
}
