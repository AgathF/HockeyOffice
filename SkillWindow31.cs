using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using static HockeyOffice.ClubUi;
using static HockeyOffice.SkillGuideV2;
using Section=HockeyOffice.ProfileSheetV2.Section;

namespace HockeyOffice
{
    internal sealed partial class SkillWindow31 : Form
    {
        internal readonly SortableTable Detail=new SortableTable(), Ranking=new SortableTable();
        internal readonly ComboBox Role, FocusChoice;
        readonly Label header, note, selection;
        readonly TextBox filter=Field(155,65);
        readonly TabControl pages=new TabControl { Dock=DockStyle.Fill };
        readonly bool goalie;
        readonly Role31[] roles, grades;
        readonly Skill31[] defs;
        readonly string id;
        readonly Button save,clear,table,compare;
        readonly PositionMap ice=new PositionMap { Dock=DockStyle.Fill };
        readonly ProfileSheetV2 metrics=new ProfileSheetV2(), jobs=new ProfileSheetV2();
        readonly ComboBox pool=Choice(new[]{"Все клубы","Мой состав","Рынок","Свободные агенты","В наблюдении"});
        internal Func<IEnumerable<PlayerRow>> Candidates36;
        internal Func<string,CardInfo> Preview36;
        internal Action<string> Select36;
        internal HashSet<string> Watched36;
        internal string Opponent36=>opponent;
        readonly Dictionary<string,CardInfo> previews36=new Dictionary<string,CardInfo>(StringComparer.Ordinal);
        PlayerRow[] candidates36;
        readonly Tactic42[] tasks36;
        internal readonly Button Scout;
        internal Action ScoutClick;
        internal Func<string,string> StateLine,Money,Stats,Contract,ClubName;
        internal int Home=-1;
        string opponent;
        Dictionary<string,PlayerRow> people;
        Dictionary<string,CardInfo> cards;
        bool updating,tabular;
        int Unit { get {return Font.Height;} }

        internal static void SetList(SortableTable list,string[] titles,int[] widths)
        {
            list.View=View.Details; list.FullRowSelect=true;list.GridLines=false;
            list.MultiSelect=false;list.Dock=DockStyle.Fill;list.HideSelection=false;
            list.BorderStyle=BorderStyle.None;list.ForeColor=Ink;list.ShowItemToolTips=true;
            for(int i=0;i<titles.Length;i++) list.Columns.Add(titles[i],widths[i]);
        }
        internal static void FitList(ListView list)
        {
            if(list.Columns.Count==0)return;
            list.BeginUpdate();
            try
            {
                foreach(ColumnHeader col in list.Columns)
                {
                    int w=TextRenderer.MeasureText(col.Text+" ▲",list.Font).Width+12;
                    foreach(ListViewItem row in list.Items)
                        if(row.SubItems.Count>col.Index)
                            w=Math.Max(w,TextRenderer.MeasureText(row.SubItems[col.Index].Text,list.Font).Width+16);
                    col.Width=w;
                }
                int remaining=list.ClientSize.Width-SystemInformation.VerticalScrollBarWidth-
                    list.Columns.Cast<ColumnHeader>().Sum(c=>c.Width);
                if(remaining>0) foreach(ColumnHeader col in list.Columns)col.Width+=remaining/list.Columns.Count;
            }
            finally {list.EndUpdate();}
        }

        internal SkillWindow31(PlayerRow player,Action<string> practice,Action previous=null,Action seasons=null)
        {
            id=player.Id;
            goalie=player.Position=="Вратарь";
            roles=Skills31.Roles.Where(r=>r.Applies344(player.Position)).ToArray();
            tasks36=Tactic42.For(player.Position);
            grades=roles.Concat(tasks36.Select(t=>t.Grade)).ToArray();
            defs=Skills31.For(goalie);
            Style(this,"Характеристики  ·  "+player.Name,1100,820);
            AutoScaleMode=AutoScaleMode.None;
            var work=Screen.PrimaryScreen.WorkingArea;
            Size=new Size(Math.Min(work.Width,Unit*66),Math.Min(work.Height,Unit*47));
            MinimumSize=new Size(Math.Min(work.Width,Unit*39),Math.Min(work.Height,Unit*29));
            header=Banner(player.Name);
            header.Height=Unit*2+10;
            EventHandler fitHeader=(s,e)=>header.Height=Math.Max(Unit*2+10,TextRenderer.MeasureText(header.Text,
                header.Font,new Size(Math.Max(100,ClientSize.Width-32),3000),TextFormatFlags.WordBreak).Height+14);
            header.TextChanged+=fitHeader;ClientSizeChanged+=fitHeader;
            note=ClubUi.Label(""); note.Padding=new Padding(14,6,5,6);
            note.Dock=DockStyle.Fill;note.TextAlign=ContentAlignment.MiddleLeft;
            var identity=new TableLayoutPanel { Dock=DockStyle.Top, AutoSize=true, BackColor=Color.White,
                ColumnCount=2,RowCount=1,Margin=Padding.Empty };
            identity.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            identity.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,Unit*17));
            identity.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            ice.Size=new Size(Unit*17,Unit*7);
            ice.MinimumSize=new Size(0,Unit*7);
            identity.Controls.Add(note,0,0);identity.Controls.Add(ice,1,0);
            identity.SizeChanged+=(s,e)=>note.MaximumSize=new Size(Math.Max(100,identity.ClientSize.Width-Unit*17-8),0);
            var main=new TabPage("Характеристики"){BackColor=Paper};
            var ranking=new TabPage("Игровые специализации"){BackColor=Paper};
            pages.TabPages.Add(main);pages.TabPages.Add(ranking);
            pages.Padding=new Point(Unit,Unit/3);
            SetList(Detail,new[]{"Группа","Навык",player.Name,"Сравнение"},new[]{205,305,185,185});
            Ranking.Name="ComparePlayersV2";
            SetList(Ranking,new[]{"Хоккеист","Клуб","Общий","По специализации","Оценка"},new[]{212,175,79,165,280});
            selection=ClubUi.Label("",9,true);
            selection.ForeColor=Blue; selection.Dock=DockStyle.Top;
            selection.Padding=new Padding(12,5,8,5);
            Role=Choice(roles.Select(Title).Concat(tasks36.Select(t=>t.Title)),Unit*12);
            Role.Name="Role342";
            Role.AccessibleName="Выбрать роль для подсветки и сравнения";
            Role.SelectedIndex=Array.FindIndex(roles,r=>r.Key==(goalie?"G":player.Position=="Защитник"?"D":"F"));
            Role.SelectedIndexChanged+=(a,b)=>{
                if(cards==null || Role.SelectedIndex<0)return;
                DrawDetail();
                if(Ranking.Parent!=null)DrawRanking();
            };
            filter.TextChanged+=(a,b)=>DrawRanking();
            pool.SelectedIndexChanged+=(a,b)=>DrawRanking();
            Role.DropDownWidth=Math.Max(Role.Width,17*Unit);
            filter.Width=10*Unit;pool.Width=Unit*11;
            compare=ClubUi.Button("Сравнить",Choose,true);
            Ranking.DoubleClick+=(a,b)=>Choose();
            Ranking.KeyDown+=(a,b)=>{if(b.KeyCode==Keys.Enter)Choose();};
            main.Controls.Add(metrics);main.Controls.Add(Detail);Detail.Visible=false;
            ranking.Controls.Add(jobs);
            FocusChoice=Choice(new[]{"Выбор штаба"}.Concat(defs.Select(d=>d.Name)),14*Unit);
            save=ClubUi.Button("Назначить",()=>{
                if(!updating && FocusChoice.SelectedIndex>=0 && cards[id].Focus!=null) practice(
                    FocusChoice.SelectedIndex==0 ? null : defs[FocusChoice.SelectedIndex-1].Key);
            },true);
            var foot=Row(ClubUi.Label("Тренировки"),FocusChoice,save);
            if(previous!=null)foot.Controls.Add(ClubUi.Button("Прогноз и телосложение",previous));
            foot.Dock=DockStyle.Bottom;
            var choose=ClubUi.Button("Сравнить",Pick,true);choose.Name="CompareV2";
            clear=ClubUi.Button("Убрать второго",()=>Compare(null));
            table=ClubUi.Button("Таблица",()=>{
                pages.SelectedIndex=0;
                tabular=!tabular;Detail.Visible=tabular;metrics.Visible=!tabular;
                if(tabular)FitList(Detail);
                table.Text=tabular?"По группам":"Таблица";
            });
            Scout=ClubUi.Button("",()=>ScoutClick?.Invoke(),true); Scout.Visible=false;
            var buttons=Row(ClubUi.Label("Роль"),Role,choose,clear,table,Scout);
            if(seasons!=null)buttons.Controls.Add(ClubUi.Button("Статистика по сезонам",seasons));
            Controls.Add(pages);Controls.Add(selection);Controls.Add(buttons);Controls.Add(foot);
            Controls.Add(identity);Controls.Add(header);
            Resize+=(a,b)=>selection.MaximumSize=new Size(Math.Max(100,ClientSize.Width-20),0);
            FormClosed+=(a,b)=>{ cards=null;people=null; };
            Disposed+=(a,b)=>{Ranking.Dispose();filter.Dispose();pool.Dispose();compare.Dispose();};
        }

        internal void Populate(IEnumerable<PlayerRow> rows,IEnumerable<CardInfo> views)
        {
            updating=true;
            people=rows.Where(x=>(x.Position=="Вратарь")==goalie).ToDictionary(x=>x.Id,StringComparer.Ordinal);
            previews36.Clear();
            cards=views.Where(x=>people.ContainsKey(x.Id)).ToDictionary(x=>x.Id,StringComparer.Ordinal);
            if(!cards.ContainsKey(id)) { Close();return; }
            var card=cards[id];var p=people[id];
            header.Text=p.Name+"    /    "+Club(p)+"    ·    "+(card.AgeText344??AgeText(p.Age))+"    ·    Рейтинг  "+RatingText36(p)+
                (string.IsNullOrEmpty(card.CountryNote)?"":"    /    "+card.CountryNote);
            ice.SetVisible(card,p.Position);
            note.Text=p.Position+"   ·   "+Positions(card)+"   ·   "+Visible31.Hand(card,goalie)+
                "\r\n"+(StateLine?.Invoke(id)??"Состояние и форма не переданы")+
                "\r\n"+(card.Focus==null?card.Observed:"Точные оценки штаба   ·   "+card.Observed.Split('·').Last().Trim())+
                "\r\nСпециализации   ·   "+Leaders(card,goalie)+
                "\r\nКонтрактная роль   ·   "+(Contract?.Invoke(id)??"нет сведений")+
                (card.Development344==null?"":"\r\n"+card.Development344);
            FocusChoice.Enabled=save.Enabled=card.Focus!=null;
            FocusChoice.SelectedIndex=card.Focus==null ? -1 : Array.FindIndex(defs,d=>d.Key==card.Focus)+1;
            FocusChoice.Parent.Visible=card.Focus!=null || FocusChoice.Parent.Controls.Count>3;
            FocusChoice.Visible=save.Visible=FocusChoice.Parent.Controls[0].Visible=card.Focus!=null;
            if(opponent!=null && !cards.ContainsKey(opponent)) opponent=null;
            DrawDetail();
            if(Ranking.Parent!=null && Ranking.FindForm() is Form picker)
                Office.Preserve14(picker,DrawRanking);
            updating=false;
        }
        string Club(PlayerRow p) {return ClubName?.Invoke(p.Id)??p.Group36??Team(p.Team);}
        string RatingText36(PlayerRow p)=>p.RatingText36??(p.Team==Home && Home>=0?p.Rating.ToString():"—");
        internal void Pick()
        {
            if(candidates36!=null){Desk14.Raise(Ranking.FindForm());return;}
            if(cards==null)return;
            // Build a shortlist only on request, never while opening a profile or
            // refreshing after a command. Detailed stats are fetched for the pair.
            candidates36=(Candidates36?.Invoke()??people.Values).Where(x=>x.Id!=id &&
                (x.Position=="Вратарь")==goalie).ToArray();
            var f=new Form();
            {
                Style(f,"Выбор для сравнения",950,525);
                f.AutoScaleMode=AutoScaleMode.None;
                f.Size=new Size(Math.Min(Width,Unit*59),Math.Min(Height,Unit*30));
                var grade=Choice(Role.Items.Cast<string>(),Role.Width);
                grade.SelectedIndex=Role.SelectedIndex;
                grade.SelectedIndexChanged+=(s,e)=>Role.SelectedIndex=grade.SelectedIndex;
                var row=Row(ClubUi.Label("Поиск"),filter,pool,grade,compare);
                f.MinimumSize=new Size(Unit*36,Unit*19);
                pool.Visible=Home>=0;
                f.Controls.Add(Ranking);f.Controls.Add(row);
                f.ActiveControl=filter;
                f.Shown+=(s,e)=>DrawRanking();
                f.AcceptButton=compare;
                f.FormClosing+=(s,e)=>{
                    row.Controls.Remove(filter);row.Controls.Remove(pool);
                    row.Controls.Remove(compare);f.Controls.Remove(Ranking);
                    candidates36=null;previews36.Clear();Preview36=null;
                };
                Desk14.Lifetime(this,f);
                Desk14.Open(this,f);
            }
        }
        internal void ReloadCandidates14()
        {
            if(candidates36==null || Candidates36==null)return;
            previews36.Clear();
            candidates36=Candidates36().Where(x=>x.Id!=id && (x.Position=="Вратарь")==goalie).ToArray();
        }
        void Choose()
        {
            if(Ranking.SelectedItems.Count==0)return;
            string other=(string)Ranking.SelectedItems[0].Tag;
            Ranking.FindForm()?.Close();
            if(Select36!=null)Select36(other);
            else Compare(other);
        }
        internal void Compare(string other)
        {
            if(other!=null && other!=id && !cards.ContainsKey(other) && Select36!=null)
            {
                Select36(other);return;
            }
            opponent=other!=null && other!=id && cards.ContainsKey(other)?other:null;
            DrawDetail(true);
        }
        Section Bio(string key,string mark)
        {
            var p=people[key];var c=cards[key];
            string money=Money?.Invoke(key)??(p.Wage>0?p.Wage.ToString():"—");
            string best=BestTactic344(c);
            return new Section(mark+"    "+p.Name+"   /   "+RatingText36(p)+"   ·   "+(c.AgeText344??AgeText(p.Age)),
                Club(p)+"  ·  "+p.Position+"  ·  "+Positions(c)+"\r\n"+
                Visible31.Hand(c,goalie)+"  ·  Зарплата "+money+(money=="—"?"":money.StartsWith("$",StringComparison.Ordinal)?" млн USD / год":" млн ₽ / год")+"\r\n"+
                (best==null?"":"По навыкам лучше всего подходит роль «"+best+"»\r\n")+
                (Stats?.Invoke(key)??"Нет статистики")+"\r\n"+c.Observed+
                (c.Development344==null?"":"\r\n"+c.Development344),mark=="А"?Blue:Mint);
        }
        void DrawDetail(bool reset=false)
        {
            var a=cards[id];
            var b=opponent==null?null:cards[opponent];
            var grade=grades[Role.SelectedIndex];
            DrawWatch36(grade);
            var keySkills=grade.FactorsV2.Take(3).ToDictionary(x=>x.Key,x=>x.Value);
            string Score(CardInfo c)
            {
                if(c.Position344!=null && !grade.Applies344(c.Position344))return "роль другого амплуа";
                var band=Visible31.RoleBand(c,grade);
                if(c.Focus!=null && band!=null && band[0]==band[1])return (band[0]/100m).ToString("F2");
                return Visible31.Display(band);
            }
            string Traits(CardInfo c)=>c.Traits342??(goalie?"Нет наблюдений о взаимодействии с защитой":"Нет наблюдений о стиле борьбы и инициативе");
            string traits=b==null?"Особенности   ·   "+Traits(a):
                "Особенности А   ·   "+Traits(a)+"\r\nОсобенности Б   ·   "+Traits(b);
            if(b==null && BestTactic344(a) is string best)
                traits="Тактическая роль по навыкам   ·   "+best+"\r\n"+traits;
            clear.Visible=b!=null;
            string roleUse=Role.SelectedIndex<roles.Length?Uses[grade.Key]:tasks36[Role.SelectedIndex-roles.Length].Task;
            string weights36=string.Join("   ·   ",grade.FactorsV2.Take(3).Select(x=>defs[x.Key].Name+" "+grade.Percent344(x.Value)));
            selection.Text=b==null?"По роли   "+Score(a)+"    ·    "+roleUse+"\r\nСиним выделены    "+weights36+"    ·    Наведите курсор на навык":
                "По роли    А   "+people[id].Name+"   "+Score(a)+"     /     Б   "+people[opponent].Name+"   "+Score(b)+"      ·      Δ минимальный перевес     ≈ диапазоны пересекаются"+
                "\r\n"+Differences344(defs,a,b)+"    ·    Синим выделены ключевые навыки роли";
            var body=new List<Section>();
            var special=new List<Section>();
            if(b!=null)
            {
                body.Add(Bio(id,"А"));body.Add(Bio(opponent,"Б"));special.AddRange(body);
            }
            else
            {
                body.Add(new Section("Сильные стороны",Edge(a,goalie,true),Mint));
                body.Add(new Section("Слабые стороны",Edge(a,goalie,false),Color.FromArgb(157,76,23)));
            }
            Detail.BeginUpdate();
            try
            {
                Detail.ClearSort();Detail.Items.Clear();
                Detail.Columns[3].Text=b==null?"Сравнение":people[opponent].Name;
                int column=0;
                foreach(var group in goalie?Net:SkillGuideV2.Field)
                {
                    var block=new Section(group[0].Group);
                    foreach(var d in group)
                    {
                        string av=a.Skills[d.Key], bv=b?.Skills[d.Key];
                        int weight;
                        bool key=keySkills.TryGetValue(d.Index,out weight);
                        string hint=Hint(d)+(key?"\r\n"+grade.Name+" · вес "+grade.Percent344(weight):"");
                        block.Add(d.Name,av,bv,hint,key:key);
                        Detail.Items.Add(new ListViewItem(new[]{d.Group,d.Name,av,bv??"—"})
                            { BackColor=d.Index%2==0?Paper:Color.White,ForeColor=key?Color.FromArgb(0,87,185):Ink,ToolTipText=hint });
                    }
                    if(!goalie && column==2)
                        block.Add("Катание · среднее",Skating(a),b==null?null:Skating(b),
                            "Среднее скорости, ускорения и манёвренности. Не даёт дополнительного веса в рейтинге.",summary:true);
                    body.Insert(column++,block);
                }
                foreach(var r in roles.OrderByDescending(x=>Visible31.RoleBand(a,x)?[0]??-1))
                {
                    string av=Visible31.Display(Visible31.RoleBand(a,r));
                    string bv=b==null?null:!r.Applies344(people[opponent].Position)?"—":Visible31.Display(Visible31.RoleBand(b,r));
                    string hint=RoleInfo(a,r);
                    if(b!=null)hint="А   "+hint+"\r\n\r\nБ   "+RoleInfo(b,r);
                    var block=new Section(Title(r),Uses[r.Key]);
                    var weights=r.FactorsV2.Select(x=>defs[x.Key]).ToArray();
                    string explanation=string.Join("   ·   ",r.FactorsV2.Take(3).Select(x=>defs[x.Key].Name+" "+r.Percent344(x.Value)));
                    block.Add("По навыкам",av,bv,hint,explanation+"\r\n"+(b==null?"":"А   ·   ")+"Сильнее   "+Edge(a,goalie,true,weights,1)+
                        "    /    Слабее   "+Edge(a,goalie,false,weights,1)+(b==null?"":"\r\nБ   ·   Сильнее   "+Edge(b,goalie,true,weights,1)+"    /    Слабее   "+Edge(b,goalie,false,weights,1)));
                    special.Add(block);
                    Detail.Items.Add(new ListViewItem(new[]{"Специализация",Title(r),av,bv??"—"}){ ForeColor=Mint,ToolTipText=hint });
                }
            }
            finally { Detail.EndUpdate(); }
            metrics.Present(body,b!=null,reset,traits);jobs.Present(special,b!=null,reset);
            if(tabular)FitList(Detail);
        }
        void DrawRanking()
        {
            if(cards==null || Role.SelectedIndex<0) return;
            var role=grades[Role.SelectedIndex];
            if(candidates36==null)return;
            CardInfo Preview(string key)
            {
                if(cards.TryGetValue(key,out var card) || previews36.TryGetValue(key,out card))return card;
                return previews36[key]=Preview36?.Invoke(key);
            }
            bool Included(PlayerRow p)=>pool.SelectedIndex==0 || (pool.SelectedIndex==1?p.Team==Home:
                pool.SelectedIndex==2?p.Team!=Home:pool.SelectedIndex==3?p.Team<0:Watched36?.Contains(p.Id)==true);
            string query=filter.Text.Trim();
            var shown=candidates36.Where(p=>Included(p) &&
                (p.Name+" "+Club(p)).IndexOf(query,StringComparison.CurrentCultureIgnoreCase)>=0)
                .Select(p=>new{P=p,Card=Preview(p.Id)})
                .Select(x=>new{x.P,x.Card,Band=x.Card==null?null:Visible31.RoleBand(x.Card,role)})
                .OrderByDescending(x=>x.Band==null?-1:x.Band[0]).ThenBy(x=>x.P.Name);
            Ranking.BeginUpdate();
            try
            {
                Ranking.ClearSort();Ranking.Items.Clear();
                Ranking.Columns[3].Text=Title(role);
                foreach(var item in shown)
                {
                    var p=item.P;
                    string label=item.Card?.Observed??"По запросу";
                    if(Watched36?.Contains(p.Id)==true)label="В наблюдении · "+label;
                    Ranking.Items.Add(new ListViewItem(new[]{p.Name,Club(p),RatingText36(p),
                        Visible31.Display(item.Band),label}) { Tag=p.Id,BackColor=p.Team==Home && Home>=0?Color.FromArgb(225,246,241):Color.White });
                }
            }
            finally { Ranking.EndUpdate(); }
            if(Ranking.Items.Count<=100)FitList(Ranking);
            else
            {
                int[] widths={13,16,5,11,26};
                for(int i=0;i<widths.Length;i++)Ranking.Columns[i].Width=Unit*widths[i];
            }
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
            return new PlayerRow {Id=p.Id,Name=p.Name,Position=p.Position,Team=p.Team};
        }
        void OpenAttributes(Player p)
        {
            if(p==null) return;
            var opened=Desks.OfType<SkillWindow31>().FirstOrDefault(w=>!w.IsDisposed && w.Tag as string==p.Id);
            if(opened!=null)
            {
                if(opened.WindowState==FormWindowState.Minimized)opened.WindowState=FormWindowState.Normal;
                opened.Activate();return;
            }
            Action refresh;
            var f=DetailWindow342(p,out refresh);
            ShowDesk(f,refresh);
        }
        void OpenCompare36(Player p)
        {
            if(p==null)return;
            OpenAttributes(p);
            Desks.OfType<SkillWindow31>().FirstOrDefault(f=>!f.IsDisposed && f.Tag as string==p.Id)?.Pick();
        }
        SkillWindow31 DetailWindow342(Player p,out Action refresh)
        {
            var f=new SkillWindow31(Summary31(p),k=>Training231(p,NewOrder231("focus",p).Focus344(k)),()=>OpenLegacyAttributes(p),()=>OpenPlayerHistory(p));
            BindPlayerActions42(f.Ranking);
            f.Tag=p.Id;
            f.InstallTactics42((phase,key)=>Training231(p,NewOrder231("tactic",p,phase,arg:key)));
            f.ApplyIntensity418=k=>Training231(p,NewOrder231("intensity",p,k));
            PlayerRow Row36(Player person)
            {
                var row=Summary31(person);
                row.Age=person.DisplayAge344(game.Date);
                row.Group36=game.ClubNameV2(person);
                game.RatingBand36(person,out int low,out int high);
                row.RatingText36=low==high?low.ToString():low+"–"+high;
                row.Rating=(low+high)/2;
                return row;
            }
            f.Candidates36=()=>{
                var roster=game.Everyone31().Concat(game.Reserve82).Where(x=>!x.Retired && !x.Relief &&
                    (x.Position=="Вратарь")==(p.Position=="Вратарь")).ToDictionary(x=>x.Id);
                f.Preview36=key=>game.View31(roster[key]);
                return roster.Values.Select(Row36);
            };
            var report=ClubUi.Button("Отчёт",()=>OpenScoutReportV2(p));
            f.Scout.Parent.Controls.Add(report);
            void ShowPair36(string other)
            {
                var second=Projection.Inspectable36(game,game.Club,other);
                var group=second==null || second==p || (second.Position=="Вратарь")!=(p.Position=="Вратарь")
                    ?new[]{p}:new[]{p,second};
                var views=group.Select(x=>Projection.Compare23(game,x)).ToArray();
                var existing=game.Best(p);
                report.Visible=p.Team!=game.Club && existing!=null;
                f.Shortlist36=Projection.WatchColumns36(game,p);
                f.Watched36=new HashSet<string>(game.Watchlist,StringComparer.Ordinal);
                SportPresentation231.Compare(f,game.Club,group.Select(Row36),
                    views,()=>OpenScoutPickerV2(p),p.Team!=game.Club && !p.Retired && !p.Relief,
                    game.PendingV2(p)!=null?game.ScoutCaptionV2(p):existing==null?"Назначить скаута":"Повторный анализ");
                if(f.IsDisposed)return;
                if(group.Length==2 && f.Opponent36!=second.Id)f.Compare(second.Id);
                f.RefreshGrowth33(game,p);
                f.Tactical.Refresh42(game,p,views[0]);
            }
            f.Select36=ShowPair36;
            refresh=()=>{
                f.ReloadCandidates14();
                ShowPair36(f.Opponent36);
            };
            refresh();
            return f;
        }
    }
}
