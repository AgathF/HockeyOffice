using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    public partial class Career
    {
        internal string UnlinkMentor42(string student)
        {
            if (Mentoring.RemoveAll(x=>x.Club==Club && x.Student==student)==0)
                return "У игрока уже нет наставника.";
            return "Наставничество завершено. Прогресс ученика и отношения сохранены.";
        }
    }

    internal partial class Office
    {
        private Form PlayerDialog42(string title,Player p,int width,int height)
        {
            return new Form {Text=title+" · "+p.Name,Font=Font,BackColor=Color.FromArgb(242,247,251),
                ClientSize=new Size(width,height),MinimumSize=new Size(Math.Min(width,545),385),
                StartPosition=FormStartPosition.CenterParent,Tag=p.Id };
        }

        private Label Heading42(string text)
        {
            return new Label {Text=text,Dock=DockStyle.Top,BackColor=ink,ForeColor=Color.White,
                Padding=new Padding(15,4,10,4),TextAlign=ContentAlignment.MiddleLeft,UseMnemonic=false,
                Height=Math.Max(54,Font.Height*2+10),AutoEllipsis=true};
        }

        private Button Primary42(string caption)
        {
            return new Button {Text=caption,AutoSize=true,FlatStyle=FlatStyle.Flat,BackColor=blue,ForeColor=Color.White,
                Padding=new Padding(12,5,12,5),Cursor=Cursors.Hand};
        }

        private void TalkWindow42(Player p,Feedback42 initial)
        {
            var dialog=PlayerDialog42("Разговор о форме",p,650,460);
            dialog.Name="FormTalk42";
            var top=Heading42(p.Name+"    /    "+p.Position+"    ·    "+game.Date.ToString("dd.MM.yyyy"));
            var report=new TextBox { ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,
                BackColor=Color.White,ForeColor=ink,BorderStyle=BorderStyle.None,Dock=DockStyle.Fill,TabStop=false };
            var topics=Choice(new[]{"Похвалить за форму","Поддержать после спада","Вместе разобрать спад"});
            topics.Dock=DockStyle.Fill;
            topics.SelectedIndex=(int)initial;
            var preview=new Label {Dock=DockStyle.Fill,ForeColor=ink,TextAlign=ContentAlignment.MiddleLeft};
            var response=new TextBox {ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,TabStop=false,
                Dock=DockStyle.Fill,ForeColor=ink,BackColor=dialog.BackColor,BorderStyle=BorderStyle.None};
            var ok=Primary42("Сказать");
            ok.Name="Say42";
            ok.Anchor=AnchorStyles.Right;
            var layout=new TableLayoutPanel {Dock=DockStyle.Fill,Padding=new Padding(16,12,16,10),RowCount=4,ColumnCount=2};
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent,53));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute,Math.Max(68,Font.Height*3+9)));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent,47));
            layout.Controls.Add(report,0,0); layout.SetColumnSpan(report,2);
            layout.Controls.Add(topics,0,1); layout.Controls.Add(ok,1,1);
            layout.Controls.Add(preview,0,2); layout.SetColumnSpan(preview,2);
            layout.Controls.Add(response,0,3); layout.SetColumnSpan(response,2);
            dialog.Controls.Add(layout);
            dialog.Controls.Add(top);
            int day=game.Day;
            string result=null;
            Action refresh=()=>{
                if (day!=game.Day || Resolve42(p.Id)!=p || !game.Players.Contains(p) || p.Team!=game.Club)
                { dialog.Close(); return; }
                var form=game.ReviewForm42(p);
                report.Text=form.Summary ?? "Оцениваются завершённые матчи, в которых игрок выходил на лёд.";
                string task=p.Position=="Вратарь"?"игру после отскоков":
                    p.Position=="Защитник"?"выход из зоны под давлением":"создание моментов у ворот";
                preview.Text=topics.SelectedIndex==0 ?
                    (form.Strong && p.Position=="Защитник"?"«Хочу отметить твою работу в обороне. Так держать!»":
                    "«Хорошая серия. Я ценю то, как ты справляешься со своей задачей».") :
                    topics.SelectedIndex==1 ? "«Последние игры дались нелегко. Я верю в тебя. Скажи, чем мы можем помочь»." :
                    "«Предлагаю вместе с тренером разобрать "+task+". Как ты сам видишь последние матчи?»";
                ok.Enabled=topics.Enabled=result==null && form.Block==null;
                response.Text=result ?? form.Block ?? "Выберите тему. Следующий разговор о форме возможен через неделю и после двух новых выходов.";
            };
            topics.SelectedIndexChanged+=(s,e)=>refresh();
            ok.Click+=(s,e)=>{
                if (game.Day!=day || Resolve42(p.Id)!=p) { dialog.Close(); return; }
                result=Change(()=>game.DiscussForm42(p,(Feedback42)topics.SelectedIndex));
                response.Text=result;
                ok.Enabled=topics.Enabled=false;
            };
            refresh();
            ShowDesk(dialog,refresh);
        }

        private void RemoveMentor42(Player p)
        {
            var pair=game.Mentoring.FirstOrDefault(m=>m.Club==game.Club && m.Student==p.Id);
            if (pair==null) return;
            ConfirmAction42(p,"Снять наставника "+Resolve42(pair.Mentor)?.Name+"? Совместных занятий · "+pair.Sessions+
                ". Прогресс сохранится.",()=>game.UnlinkMentor42(p.Id));
        }

        private void MentorWindow42(Player pupil)
        {
            var f=PlayerDialog42("Назначить наставника",pupil,990,516);
            f.Name="Mentors42";
            var grid=new SortableTable {Dock=DockStyle.Fill,MultiSelect=false,FullRowSelect=true,HideSelection=false,
                View=View.Details,BorderStyle=BorderStyle.None,BackColor=Color.White};
            string[] columns={"Наставник","Возраст","Амплуа","Лидерство","Сильные стороны","Связь","Ученик"};
            int[] widths={178,83,115,98,220,88,173};
            for (int i=0;i<columns.Length;i++) grid.Columns.Add(columns[i],widths[i]);
            var ok=Primary42("Назначить");
            var footer=new FlowLayoutPanel { Dock=DockStyle.Bottom,AutoSize=true,Padding=new Padding(9,3,9,7),
                FlowDirection=FlowDirection.RightToLeft };
            footer.Controls.Add(ok);
            var note=new TextBox {Dock=DockStyle.Bottom,Height=Math.Max(88,Font.Height*4+10),ReadOnly=true,
                ForeColor=ink,BackColor=f.BackColor,Multiline=true,BorderStyle=BorderStyle.None,ScrollBars=ScrollBars.Vertical};
            f.Controls.Add(grid); f.Controls.Add(note); f.Controls.Add(footer);
            f.Controls.Add(Heading42(pupil.Name+"   /   "+pupil.Position+"   ·   "+(game.Date.Year-pupil.BirthYear)+
                " г.     |     Один ученик у наставника, разница от 8 лет"));
            Func<Player> pick=()=>grid.SelectedItems.Count==1 ? Resolve42(RowId42(grid.SelectedItems[0].Tag)) : null;
            Func<Player,int> bond=m=>game.BondLevel(game.Bond(m.Id,pupil.Id));
            Func<Player,bool> available=m=>m!=null && game.CanMentor(m,pupil) && bond(m)>=-6 && game.Players.Contains(m);
            Action describe=()=>{
                var m=pick();
                ok.Enabled=available(m);
                if (m==null) { note.Text="Выберите свободного наставника. Серым отмечены занятые игроки и конфликтующие пары.";return; }
                bool same=m.Position==pupil.Position;
                int strong=Enumerable.Range(0,6).OrderByDescending(i=>m.Attributes[i]-pupil.Attributes[i]).First();
                string area=same && m.Attributes[strong]>pupil.Attributes[strong] ?
                    (m.Position=="Вратарь"?Hockey.GoalieSkills:Hockey.Skills)[strong] : "взаимодействие с партнёрами";
                note.Text=(!ok.Enabled ? (bond(m)<-6?"Сначала нужно уладить разногласия.":"У наставника уже есть ученик.") :
                    m.Name+"  ·  Можно поработать над темой «"+area+"».")+
                    "\r\nСовместные занятия ускоряют общий прогресс. Влияют отношения и командная игра наставника ("+m.Teamwork+
                    "). Каждые пять занятий укрепляют связь."+(m.ReturnDay>game.Day?" Сейчас наставник травмирован.":"");
            };
            Action draw=()=>{
                if (pupil.Team!=game.Club || !game.Players.Contains(pupil) || game.Date.Year-pupil.BirthYear>23 ||
                    game.Mentoring.Any(x=>x.Student==pupil.Id && x.Club==game.Club)) { f.Close(); return; }
                string id=pick()?.Id;
                grid.BeginUpdate();
                grid.ClearSort();
                grid.Items.Clear();
                foreach (var m in game.Players.Where(x=>x.Team==game.Club && !x.Retired && !x.Relief &&
                    x.BirthYear>0 && pupil.BirthYear-x.BirthYear>=8)
                    .OrderByDescending(available).ThenByDescending(x=>x.Position==pupil.Position)
                    .ThenByDescending(x=>x.Teamwork).ThenByDescending(x=>x.Leadership))
                {
                    var existing=game.Mentoring.FirstOrDefault(x=>x.Mentor==m.Id && x.Club==game.Club);
                    string[] skills=m.Position=="Вратарь"?Hockey.GoalieSkills:Hockey.Skills;
                    string strengths=String.Join(", ",Enumerable.Range(0,6).OrderByDescending(i=>m.Attributes[i]).Take(2).Select(i=>skills[i]));
                    var row=new ListViewItem(new[]{m.Name,(game.Date.Year-m.BirthYear).ToString(),m.Position,m.Leadership.ToString(),
                        strengths,bond(m).ToString("+0;-0;0"),existing==null?"Свободен":Resolve42(existing.Student)?.Name ?? "Занят"})
                        { Tag=m,ForeColor=available(m)?ink:Color.DimGray,ToolTipText=strengths };
                    grid.Items.Add(row);
                }
                grid.EndUpdate();
                if (grid.Items.Count>0) FocusRow42(grid,id ?? RowId42(grid.Items[0].Tag));
                describe();
                if (!grid.Items.Cast<ListViewItem>().Any(i=>available(i.Tag as Player)))
                    note.Text="Свободных кандидатов сейчас нет. Нужен партнёр минимум на восемь лет старше без конфликта и другого ученика.";
            };
            grid.ShowItemToolTips=true;
            grid.SelectedIndexChanged+=(s,e)=>describe();
            ok.Click+=(s,e)=>{
                var m=pick();
                if (!available(m)) { draw();return; }
                string result=Change(()=>game.LinkMentor(m,pupil));
                if (!f.IsDisposed) note.Text=result;
                else MessageBox.Show(this,result,pupil.Name);
            };
            f.Shown+=(s,e)=>draw();
            ShowDesk(f,draw);
        }
    }
}
