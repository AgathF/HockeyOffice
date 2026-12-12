using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;

namespace HockeyOffice
{
    partial class Office : Form
    {
        Career game;
        readonly Func<int,string> savePath;
        bool refreshing;
        readonly Color ink=Color.FromArgb(26,43,61), blue=Color.FromArgb(28,82,118);
        readonly ComboBox club=Choice(Hockey.Clubs), style=Choice(Hockey.Styles), role=Choice(Hockey.Roles);
        readonly NumericUpDown wage=Number(1,300), years=Number(1,4), fee=Number(0,300),signing=Number(0,30);
        readonly ListView players=new SortableTable();
        readonly Label header=new Label(), finances=new Label(), card=new Label(), staff=new Label(), terms=new Label();
        readonly TextBox reply=new TextBox();
        readonly LinkLabel journal=new LinkLabel(),letterBody=new LinkLabel();
        readonly Button send=new Button();
        readonly ComboBox mailCategory=Choice(new[]{"Все обращения","Трансферы","Запросы тренера","Запросы игроков","Сообщения игроков","Службы клуба"});
        static int MailCategory(ClubMessage m){
            switch(m.Subject){
                case "Предложение обмена":case "Ответ по предложению":case "Решение по контракту":case "Переговоры завершены":case "Конкуренция за игрока":return 1;
                case "Запрос на усиление":case "План на сборы":case "Ответ по игровой системе":return 2;
                case "Обещанная роль":case "Разговор о работе с тренером":case "После подписания":return 3;
                case "Итог разговора":case "Взаимопонимание в звене":return 4;
                default:return 5;
            }
        }
        readonly ListView roster=new SortableTable(), letters=new SortableTable();
        readonly ComboBox positionFilter=Choice(new[]{"Все амплуа","Нападающий","Защитник","Вратарь"});
        readonly Label rosterCard=new Label(), rosterNote=new Label();
        readonly ComboBox newsDay=new ComboBox { DropDownStyle=ComboBoxStyle.DropDownList };
        readonly TabPage inbox=new TabPage("Входящие клуба");
        readonly TabPage scouting=new TabPage("Скауты");
        readonly TabPage tactics=new TabPage("Звенья");
        readonly ListView lines=new SortableTable();
        readonly Label lineReply=new Label();
        readonly ComboBox response=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Visible=false};
        readonly ListBox specialists=new ListBox();
        Player scoutTarget;
        readonly Label targetName=new Label();
        readonly TabPage recruiting=new TabPage("Интересы и отчёты");
        readonly ComboBox shortlistMode=Choice(new[]{"В интересах","Готовые отчёты"});
        readonly TextBox marketQuery=new TextBox{MaxLength=80};
        readonly TextBox nameFilter=new TextBox();
        readonly ListView shortlist=new SortableTable(), assignments=new SortableTable();
        readonly Label shortlistNote=new Label(),activeTitle=new Label();
        readonly TextBox reportBody=new TextBox{Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,BackColor=Color.White};
        Button interest,shortlistInterest,shortlistAssign,shortlistProfile;
        readonly Label scoutDetails=new Label(),taskDetails=new Label(),scoutReply=new Label();
        Button hire,assign;
        Button answer,decline,counter,advanceDay;
        int lastClub=-1, lastDay=-1;
        readonly Panel viewport=new Panel{Dock=DockStyle.Fill,AutoScroll=true};
        readonly Panel canvas=new Panel();
        readonly ComboBox zoom=Choice(new[]{"85%","100%","125%","150%"});
        readonly Dictionary<Control,Rectangle> designBounds=new Dictionary<Control,Rectangle>();
        readonly Dictionary<ColumnHeader,int> columnSizes=new Dictionary<ColumnHeader,int>();
        Font normalFont, titleFont, sectionFont;
        float lastScale;
        bool layingOut;

        static ComboBox Choice(string[] values)
        {
            var box=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=152};
            box.Items.AddRange(values); box.SelectedIndex=0; return box;
        }
        static NumericUpDown Number(int low,int high)
        { return new NumericUpDown{Width=76,Minimum=low,Maximum=high,Value=low}; }
        static void Place(Control parent,Control child,int x,int y,int w,int h)
        { child.SetBounds(x,y,w,h); parent.Controls.Add(child); }
        static Label LabelAt(Control par,string label,int x,int y,int w,int h)
        { var l=new Label{Text=label}; Place(par,l,x,y,w,h); return l; }
        Button ActionAt(Control par,string caption,int x,int y,int w,EventHandler action)
        {
            var b=new Button{Text=caption,FlatStyle=FlatStyle.Flat,BackColor=blue,ForeColor=Color.White};
            b.FlatAppearance.BorderSize=0; b.Click+=action; Place(par,b,x,y,w,34); return b;
        }
        void Title(Label l,int size) { l.Font=new Font("Segoe UI",size,FontStyle.Bold); l.ForeColor=ink; }
        public Office() : this(Saves.FileFor, Saves.PreviousFileFor) {}
        readonly Func<int,string> previousSave;
        internal Office(Func<int,string> savePath,Func<int,string> previousSave=null)
        {
            this.savePath=savePath;this.previousSave=previousSave;
            Text="Клубный офис · КХЛ 0.40"; AutoScaleMode=AutoScaleMode.None;
            Font=new Font("Segoe UI",10); BackColor=Color.FromArgb(244,246,247);
            ClientSize=new Size(1040,690); MinimumSize=new Size(640,440); StartPosition=FormStartPosition.CenterScreen;
            Controls.Add(viewport); viewport.Controls.Add(canvas); canvas.Size=ClientSize;
            var bar=new Panel{BackColor=ink}; Place(canvas,bar,0,0,1040,76);
            header.Font=new Font("Segoe UI",16,FontStyle.Bold); header.ForeColor=Color.White;
            Place(bar,header,94,16,138,48);
            ActionAt(bar,"Карьера",227,18,103,(s,e)=>OpenCareerMenu()); Place(bar,club,345,24,158,32);
            advanceDay=ActionAt(bar,"Следующий день",517,18,161,(s,e)=>ManualDay(this));
            finances.ForeColor=Color.White; Place(bar,finances,690,9,236,63);
            var zoomLabel=LabelAt(bar,"Масштаб",940,4,87,22); zoomLabel.ForeColor=Color.White;
            zoom.SelectedIndex=1; Place(bar,zoom,940,29,83,30);
            BuildAgenda();
            var tabs=new TabControl(); Place(canvas,tabs,15,126,1010,549);
            var squad=new TabPage("Мой состав"); var market=new TabPage("Рынок"); var coaches=new TabPage("Тренерский штаб"); var history=new TabPage("Лента дня");
            foreach(var tab in new[]{squad,market,inbox,history,coaches,scouting,recruiting,tactics,matchTab}) { tab.BackColor=Color.White; tabs.TabPages.Add(tab); }
            InitNavigation(tabs,bar);BuildMatchDesk();BuildTraining(tabs);
            var squadTitle=LabelAt(squad,"Мой состав",16,12,260,38); Title(squadTitle,16);
            Place(squad,positionFilter,299,17,200,30);
            positionFilter.SelectedIndexChanged+=(s,e)=>{if(!refreshing && game!=null)RefreshAll(null);};
            roster.View=View.Details; roster.FullRowSelect=true; roster.HideSelection=false; roster.MultiSelect=false;
            roster.ShowItemToolTips=true;
            roster.Columns.Add("Хоккеист",157); roster.Columns.Add("Статус",84); roster.Columns.Add("До игры",71); roster.Columns.Add("Травма",146); roster.Columns.Add("№",38); roster.Columns.Add("Амплуа",111); roster.Columns.Add("Ур.",37).DisplayIndex=1; roster.Columns.Add("Освоение",87); roster.Columns.Add("млн ₽",60); roster.Columns.Add("Допуск",85);
            roster.Columns.Add("Рост, см",86);roster.Columns.Add("Вес, кг",78);
            Place(squad,roster,16,60,485,360); var description=new Panel{AutoScroll=true};Place(squad,description,520,60,328,303);
            rosterCard.AutoSize=true;rosterCard.MaximumSize=new Size(298,0);description.Controls.Add(rosterCard);
            Place(squad,portrait,851,62,112,150);
            portrait.Paint+=(s,e)=>{if(portrait.Image==null && portrait.Tag!=null){
                TextRenderer.DrawText(e.Graphics,"Фото пока нет",Font,portrait.ClientRectangle,Color.SlateGray,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
            }};
            ActionAt(squad,"Сменить номер",851,223,134,(s,e)=>EditNumber());
            Place(squad,rosterNote,16,425,480,51);
            ActionAt(squad,"История и статистика",16,482,265,(s,e)=>OpenPlayerHistory(SelectedFrom(roster)));
            ActionAt(squad,"Оценки клубов",294,482,204,(s,e)=>OpenClubBids(SelectedFrom(roster)));

            ActionAt(squad,"Выбрать скаута",520,376,215,(s,e)=>OpenScouts(tabs,SelectedFrom(roster)));
            ActionAt(squad,"Физическая форма",520,429,215,(s,e)=>OpenProgress(true));
            ActionAt(squad,"ВХЛ и резерв",748,429,205,(s,e)=>OpenFarm());
            ActionAt(squad,"Стили и условия",748,376,205,(s,e)=>OpenProfile(SelectedFrom(roster)));
            roster.SelectedIndexChanged+=(s,e)=>{if(!refreshing) ShowRosterCard();};

            
            ActionAt(squad,"Характеристики",520,482,210,(s,e)=>OpenAttributes(SelectedFrom(roster)));

            ActionAt(squad,"База КХЛ",748,482,205,(s,e)=>{
                string file=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"KHL_2026-08-01_research.json");
                if(!File.Exists(file)){MessageBox.Show(this,"Распакуйте файл базы рядом с приложением.","База КХЛ");return;}
                ShowDesk(new ResearchBook(file));
            });
            ActionAt(squad,"Выпускники школы",520,12,215,(s,e)=>OpenDraft());
            ActionAt(squad,"Динамика сезона",747,12,215,(s,e)=>OpenProgress());
            players.View=View.Details; players.FullRowSelect=true; players.MultiSelect=false; players.HideSelection=false;
            BuildMarket(market,tabs);
            ActionAt(coaches,"Раздевалка",351,25,172,(s,e)=>OpenRoom());
            var coachTitle=LabelAt(coaches,"Штаб клуба",22,23,193,44); Title(coachTitle,16);
            ActionAt(coaches,"Обсудить кандидата",745,25,229,(s,e)=>ConsultHead());
            ActionAt(coaches,"Досье тренера",540,25,190,(s,e)=>{var head=game.PeopleMarket.FirstOrDefault(x=>x.Name==game.HeadName(game.Club));if(head!=null)OpenEntity(this,head);else OpenStaffMarket(0);});
            Place(coaches,staff,23,81,946,221); Place(coaches,style,23,320,205,30);
            ActionAt(coaches,"Обсудить смену стиля",247,316,238,(s,e)=>{string result=Change(()=>game.AskStyle(style.SelectedIndex)); MessageBox.Show(this,result,"Ответ тренера");});
            ActionAt(coaches,"Встреча с психологом",530,316,245,(s,e)=>OpenPsychologist());
            ActionAt(coaches,"Рынок тренеров",791,316,177,(s,e)=>OpenStaffMarket());
            Place(coaches,staffRoles,23,373,925,136);
            ActionAt(coaches,"Легионеры",229,25,111,(s,e)=>OpenForeignDesk());
            Title(LabelAt(history,"События дня",16,14,400,40),16);
            Place(history,newsDay,16,63,175,30);
            
            PlaceLinkedText(history,journal,16,108,942,390);
            newsDay.SelectedIndexChanged+=(s,e)=>{if(!refreshing) ShowNews();};
            letters.View=View.Details; letters.FullRowSelect=true; letters.HideSelection=false; letters.MultiSelect=false;
            letters.Columns.Add("Дата",65); letters.Columns.Add("Отправитель",183); letters.Columns.Add("Тема",183); letters.Columns.Add("Статус",100);
            Place(inbox,mailCategory,15,17,277,30);
            ActionAt(inbox,"Прочитать все",303,13,245,(s,e)=>Change(()=>{foreach(var message in game.Inbox)message.Seen=true;return "Все сообщения отмечены прочитанными."; }));mailCategory.SelectedIndexChanged+=(s,e)=>{if(!refreshing)RefreshAll(null);};
            Place(inbox,letters,15,53,546,403); PlaceLinkedText(inbox,letterBody,568,24,408,265);
            answer=ActionAt(inbox,"Принять к сведению",580,344,202,(s,e)=>{
                var msg=SelectedLetter;
                if(msg!=null&&response.Visible&&response.Text=="Отстранить главного тренера"&&
                    MessageBox.Show(this,"Расторгнуть контракт с "+msg.CoachAtIssue+"? До нового назначения командой будет управлять и. о.","Смена тренера",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
                if(msg!=null) Change(()=>game.Respond(msg,msg.Subject=="Предложение обмена"?"Принять обмен":response.Visible?response.Text:AnswerFor(msg)));
            });
            decline=ActionAt(inbox,"Отказаться",794,344,155,(s,e)=>{
                var msg=SelectedLetter;
                if(msg!=null && msg.Subject=="Предложение обмена")Change(()=>game.Respond(msg,"Отказаться"));
            });
            decline.Visible=false;
            counter=ActionAt(inbox,"Контрпредложение",580,391,369,(s,e)=>OpenCounter(SelectedLetter));
            counter.Visible=false;
            Place(inbox,response,580,302,370,30);
            Title(LabelAt(tactics,"Решение главного тренера",16,12,650,40),16);
            SetupTable(lines);lines.Columns.Add("Место",120);lines.Columns.Add("Хоккеист",186);lines.Columns.Add("Амплуа",137);lines.Columns.Add("Освоение",95);lines.Columns.Add("Задача",135);
            Place(tactics,lines,16,66,715,343);
            Place(tactics,benchPolicy,749,72,225,243);
            lines.MouseMove+=(s,e)=>{var h=lines.HitTest(e.Location);lines.Cursor=h.Item!=null&&h.SubItem==h.Item.SubItems[1]?Cursors.Hand:Cursors.Default;};
            lines.MouseClick+=(s,e)=>{var h=lines.HitTest(e.Location);if(e.Button==MouseButtons.Left&&h.Item!=null&&h.SubItem==h.Item.SubItems[1])OpenProfile((Player)h.Item.Tag);};
            lines.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter&&SelectedFrom(lines)!=null)OpenProfile(SelectedFrom(lines));};
            lines.SelectedIndexChanged+=(s,e)=>{if(!refreshing && game!=null)DescribeSelection();};
            ActionAt(tactics,"Спецбригады",749,325,218,(s,e)=>ViewBrigades());
            ActionAt(tactics,"Попросить поднять игрока",16,427,280,(s,e)=>{var p=SelectedFrom(lines);if(p!=null)lineReply.Text=Change(()=>game.DiscussLine(p));});
            ActionAt(tactics,"Вероятности матча",323,427,215,(s,e)=>tabs.SelectedTab=matchTab);
            ActionAt(tactics,"Планы клубов",554,427,210,(s,e)=>OpenClubPlans());
            Place(tactics,lineReply,16,473,940,60);
            letters.SelectedIndexChanged+=(s,e)=>{if(!refreshing) ShowLetter();};
            Title(LabelAt(scouting,"Мои скауты",16,16,600,40),16);
            Place(scouting,specialists,16,67,230,112);

            Place(scouting,scoutDetails,265,68,680,85);
            hire=ActionAt(scouting,"Рынок скаутов",265,158,205,(s,e)=>OpenScoutMarket());
            Place(scouting,targetName,16,215,230,68);
            Place(scouting,taskDetails,265,213,690,59);
            assign=ActionAt(scouting,"Поручить наблюдение",265,278,205,(s,e)=>scoutReply.Text=Change(()=>{
                return game.Assign(scoutTarget,CurrentScout);
            }));
            Place(scouting,scoutReply,16,316,925,36);
            Place(scouting,activeTitle,16,355,930,25);
            SetupTable(assignments);
            assignments.Columns.Add("Хоккеист",270);assignments.Columns.Add("Скаут",310);assignments.Columns.Add("Отчёт к",160);
            Place(scouting,assignments,16,383,937,137);
            scoutOffer=ActionAt(scouting,"К переговорам",690,278,200,(s,e)=>ApproachPlayer(assignments.SelectedItems.Count>0?SelectedFrom(assignments):scoutTarget));
            assignments.SelectedIndexChanged+=(s,e)=>{var p=SelectedFrom(assignments)??scoutTarget;scoutOffer.Enabled=p!=null&&!p.Retired && p.Team!=game.Club;};
            
            specialists.SelectedIndexChanged+=(s,e)=>{if(!refreshing)ShowScout();};
            Title(LabelAt(recruiting,"Интересы и отчёты",16,12,600,40),16);
            Place(recruiting,shortlistMode,16,65,210,30);
            LabelAt(recruiting,"Поиск по имени",250,68,145,26);Place(recruiting,nameFilter,394,65,240,30);
            SetupTable(shortlist); shortlist.Columns.Add("Хоккеист",180);shortlist.Columns.Add("Клуб",120);shortlist.Columns.Add("Наблюдение",180);
            Place(recruiting,shortlist,16,115,525,320);Place(recruiting,reportBody,557,115,412,320);
            Place(recruiting,shortlistNote,16,443,945,32);
            shortlistInterest=ActionAt(recruiting,"Убрать из интересов",16,486,211,(s,e)=>Mark(ShortlistPlayer));
            shortlistAssign=ActionAt(recruiting,"Выбрать скаута",244,486,200,(s,e)=>OpenScouts(tabs,ShortlistPlayer));
            shortlistProfile=ActionAt(recruiting,"Стили и условия",461,486,205,(s,e)=>OpenProfile(ShortlistPlayer));
            shortOffer=ActionAt(recruiting,"К переговорам",690,486,220,(s,e)=>ApproachPlayer(ShortlistPlayer));
            shortlist.SelectedIndexChanged+=(s,e)=>{if(!refreshing)ShowShortlistPlayer();};
            shortlistMode.SelectedIndexChanged+=(s,e)=>{if(!refreshing)RefreshShortlist();};
            nameFilter.TextChanged+=(s,e)=>{if(!refreshing)RefreshShortlist();};
            tabs.SelectedIndexChanged+=(s,e)=>{ShowRosterCard(); Details(); ShowLetter();if(tabs.SelectedTab==recruiting)RefreshShortlist();};
            players.SelectedIndexChanged+=(s,e)=>{if(!refreshing&&Selected!=null){Defaults(); Details();}};
            foreach(var n in new[]{wage,years,fee,signing}) n.ValueChanged+=(s,e)=>Preview();
            role.SelectedIndex=1; role.SelectedIndexChanged+=(s,e)=>Preview();
            club.SelectedIndexChanged+=(s,e)=>{if(!refreshing) OpenCareer(club.SelectedIndex);};
            CaptureLayout(canvas);
            BuildEconomy();
            using(var graphics=CreateGraphics()){
                float dpi=graphics.DpiX/96f;
                var screen=Screen.FromControl(this).WorkingArea;
                ClientSize=new Size(Math.Min((int)(1040*dpi),screen.Width-32),
                    Math.Min((int)(690*dpi),screen.Height-72));
            }
            viewport.ClientSizeChanged+=(s,e)=>ScaleWorkspace();
            zoom.SelectedIndexChanged+=(s,e)=>ScaleWorkspace();
            int initial=Hockey.Teams.Where(t=>Latest(t)!=null).OrderByDescending(t=>File.GetLastWriteTimeUtc(Latest(t))).FirstOrDefault();
            OpenCareer(initial);
            Shown+=(s,e)=>{ScaleWorkspace();RefreshAll(null); Defaults(); Details();};
        }
        void CaptureLayout(Control parent)
        {
            foreach(Control c in parent.Controls)
            {
                if(!(c is TabPage)&&c!=rosterCard && c!=card && c!=terms && c!=journal && c!=letterBody)designBounds[c]=c.Bounds;
                var list=c as ListView;
                if(list!=null)foreach(ColumnHeader col in list.Columns)columnSizes[col]=col.Width;
                if(c is Panel || c is TabControl)CaptureLayout(c);
            }
        }
        void ScaleWorkspace()
        {
            if(layingOut || zoom.SelectedIndex<0 || viewport.ClientSize.Width<=0)return;
            layingOut=true;
            try {
                float dpi;using(var g=CreateGraphics())dpi=g.DpiX/96f;
                float scale=new[]{.85f,1f,1.25f,1.5f}[zoom.SelectedIndex]*dpi;
                // Keep controls readable on compact windows, then allow scrolling.
                var min=new Size((int)Math.Ceiling(940*scale),(int)Math.Ceiling(654*scale));
                viewport.AutoScrollMinSize=min;
                int width=Math.Max(min.Width,viewport.ClientSize.Width),height=Math.Max(min.Height,viewport.ClientSize.Height);
                double sx=width/1040.0,sy=height/690.0;
                canvas.SuspendLayout();
                try {
                    canvas.Size=new Size(width,height);
                    if(lastScale!=scale){
                        var oldNormal=normalFont;var oldTitle=titleFont;var oldSection=sectionFont;
                        normalFont=new Font("Segoe UI",10*scale/dpi);titleFont=new Font("Segoe UI",16*scale/dpi,FontStyle.Bold);
                        sectionFont=new Font("Segoe UI",17*scale/dpi,FontStyle.Bold);
                        canvas.Font=normalFont;
                        foreach(var c in designBounds.Keys.Where(c=>c.Font.Bold))c.Font=c==header?titleFont:sectionFont;
                        if(oldNormal!=null){oldNormal.Dispose();oldTitle.Dispose();oldSection.Dispose();}
                        lastScale=scale;
                    }
                    foreach(var pair in designBounds){
                        var b=UserBounds(pair.Key,pair.Value);
                        pair.Key.SetBounds((int)Math.Round(b.X*sx),(int)Math.Round(b.Y*sy),
                            (int)Math.Round(b.Width*sx),(int)Math.Round(b.Height*sy));
                    }
                    rosterCard.MaximumSize=new Size(Math.Max(60,rosterCard.Parent.ClientSize.Width-SystemInformation.VerticalScrollBarWidth-3),0);
                    foreach(var pair in columnSizes)pair.Key.Width=(int)Math.Round(pair.Value*sx);
                    foreach(ListViewItem row in lines.Items)row.SubItems[1].Font=LinkFont(lines.Font);
                } finally {canvas.ResumeLayout();}
            } finally {layingOut=false;}
        }
        protected override void Dispose(bool disposing)
        {
            if(disposing){DisposeNotifications();CloseDesks();Application.RemoveMessageFilter(this);}
            if(disposing && portrait.Image!=null){portrait.Image.Dispose();portrait.Image=null;}
            base.Dispose(disposing);
            if(disposing && normalFont!=null){normalFont.Dispose();titleFont.Dispose();sectionFont.Dispose();normalFont=null;}
        }
        void OpenFriendlySheet()
        {
            if(game.PendingFixtures){ManualDay(this);return;}
            if(game.Games.Any(m=>m.Day==game.Day)){OpenMatch();return;}
            {int day=game.Day;
            var dialog=new Form{Text="Контрольный матч · "+game.DateOf(game.Day),Font=Font,
                ClientSize=new Size(520,365),MinimumSize=new Size(420,340),StartPosition=FormStartPosition.CenterParent};
                var prompt=new Label{Dock=DockStyle.Top,Height=66,Padding=new Padding(10),Text=
                    "Отметьте только тех, кто выходил на лёд. За дату можно учесть один контрольный матч клуба. Сегодняшний протокол можно исправить."};
                var list=new CheckedListBox{Dock=DockStyle.Fill,CheckOnClick=true};
                var squad=game.Players.Where(p=>p.Team==game.Club && p.ReturnDay<=game.Day).OrderBy(p=>p.Name).ToList();
                foreach(var p in squad)list.Items.Add(p.Name,p.AppearanceDays.Contains(game.Day));
                var buttons=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=49,FlowDirection=FlowDirection.RightToLeft,Padding=new Padding(5)};
                var save=new Button{Text="Сохранить",AutoSize=true,DialogResult=DialogResult.OK};
                var cancel=new Button{Text="Отмена",AutoSize=true,DialogResult=DialogResult.Cancel};
                buttons.Controls.Add(save);buttons.Controls.Add(cancel);
                dialog.Controls.Add(list);dialog.Controls.Add(prompt);dialog.Controls.Add(buttons);
                dialog.AcceptButton=save;dialog.CancelButton=cancel;
                cancel.Click+=(s,e)=>dialog.Close();
                save.Click+=(s,e)=>{
                    if(game.Day==day&&!game.Games.Any(m=>m.Day==day))
                        Change(()=>{game.SaveFriendlyLineup(list.CheckedIndices.Cast<int>().Where(i=>squad[i].Team==game.Club).Select(i=>squad[i].Id));return "";});
                    dialog.Close();
                };
                ShowDesk(dialog,()=>{if(game.Day!=day||game.Games.Any(m=>m.Day==day))dialog.Close();});
            }
        }
        void OpenOdds()
        {
            {
                var dialog=new Form{Text="Вероятности за 60 минут",Font=Font,ClientSize=new Size(570,255),StartPosition=FormStartPosition.CenterParent};
                LabelAt(dialog,"Разница силы",15,15,152,29);
                var delta=Number(-30,30);delta.Value=10;Place(dialog,delta,15,54,100,30);
                LabelAt(dialog,"База голов на клуб",180,15,183,29);
                var baseline=Number(1,4);baseline.DecimalPlaces=1;baseline.Increment=.1m;baseline.Value=2.5m;Place(dialog,baseline,180,54,105,30);
                LabelAt(dialog,"Делитель разницы сил",360,15,205,29);
                var sensitivity=Number(30,100);sensitivity.Value=50;Place(dialog,sensitivity,360,54,105,30);
                var result=LabelAt(dialog,"",15,110,535,136);
                Action update=()=>{var o=MatchOdds.Calculate((int)delta.Value,(double)baseline.Value,(double)sensitivity.Value);
                    result.Text=string.Format("Ожидаемые голы   {0:F2}  /  {1:F2}\r\nПобеда первой   {2:P1}     Ничья   {3:P1}     Победа второй   {4:P1}\r\n\r\nЧем больше делитель, тем ближе шансы команд. Проценты относятся к основному времени.",o.HomeGoals,o.AwayGoals,o.HomeWin,o.Draw,o.AwayWin);};
                foreach(var input in new[]{delta,baseline,sensitivity})input.ValueChanged+=(s,e)=>update();
                update();ShowDesk(dialog);
            }
        }
        void OpenSwap(Player target)
        {
            if(target==null || target.Team<0){reply.Text="Для обмена выберите хоккеиста другого клуба.";return;}
            var own=game.Players.Where(p=>p.Team==game.Club).OrderBy(p=>p.Name).ToArray();
            if(own.Length==0)return;
            {
                var dialog=new Form{Text="Обмен · "+target.Name,Font=Font,ClientSize=new Size(490,190),StartPosition=FormStartPosition.CenterParent};
                LabelAt(dialog,"Кого предложить взамен",15,15,265,25);
                var pick=Choice(own.Select(p=>p.Name).ToArray());Place(dialog,pick,15,46,260,32);
                LabelAt(dialog,"Доплата, млн ₽",290,15,170,25);
                var cash=Number(0,Math.Max(0,game.Cash[game.Club]));Place(dialog,cash,290,46,135,32);
                LabelAt(dialog,"Действующие оклады переходят вместе с игроками.",15,86,455,35);
                var ok=ActionAt(dialog,"Отправить предложение",15,128,265,(s,e)=>{});
                dialog.AcceptButton=ok;
                int owner=target.Team;
                var status=LabelAt(dialog,"",15,174,455,84);dialog.ClientSize=new Size(490,270);
                ok.Click+=(s,e)=>{status.Text=Change(()=>target.Team==owner?game.ProposeSwap(target,own[pick.SelectedIndex],(int)cash.Value):"Игрок сменил клуб.");if(target.Team==game.Club)dialog.Close();};ShowDesk(dialog);
            }
        }
        void OpenAttributes(Player p)
        {
            if(p==null)return;
            {
                var dialog=new Form{Text=p.Name+" · Характеристики",Font=Font,ClientSize=new Size(744,535),MinimumSize=new Size(540,390),StartPosition=FormStartPosition.CenterParent};
                var table=new SortableTable{Dock=DockStyle.Fill};SetupTable(table);
                table.Columns.Add("Характеристика",235);table.Columns.Add("Сейчас",100);table.Columns.Add("Через 2 сезона",155);table.Columns.Add("Пик за 10 лет",162);
                bool goalie=p.Position=="Вратарь";
                var size=table.Groups.Add("size","Телосложение"+(p.HasMeasurements?"":" · игровая модель"));
                table.Items.Add(new ListViewItem(new[]{"Рост",p.HeightCm+" см","—","—"},size));
                table.Items.Add(new ListViewItem(new[]{"Вес",p.WeightKg.ToString("0.#")+" кг","—","—"},size));
                string[] names=goalie?Hockey.GoalieSkills:Hockey.Skills;
                string[] groups=goalie?new[]{"Вратарская техника","Вратарская техника","Пас","Вратарская техника","Позиционная игра","Вратарская техника"}:
                    new[]{"Катание и борьба","Атака","Пас и контроль","Пас и контроль","Защита","Катание и борьба"};
                for(int i=0;i<names.Length;i++){
                    if(table.Groups[groups[i]]==null)table.Groups.Add(groups[i],groups[i]);
                    table.Items.Add(new ListViewItem(new[]{names[i],game.Skill(p,i),game.SkillOutlook(p,i,false),game.SkillOutlook(p,i,true)},table.Groups[groups[i]]));
                }
                if(!goalie){
                    var situational=table.Groups.Add("situational","Игровые действия · расчётная оценка");
                    table.Items.Add(new ListViewItem(new[]{"Чтение линии передачи",game.VisibleAttribute(p,(int)Math.Round(SeasonReview.LaneReading(p))),"—","—"},situational));
                    table.Items.Add(new ListViewItem(new[]{"Бросок от синей",game.VisibleAttribute(p,(int)Math.Round(.8*p.Attributes[1]+.2*p.Attributes[3])),"—","—"},situational));
                }
                var mental=table.Groups.Add("mental","Игровые оценки поведения");
                int[] traits={p.Leadership,p.Discipline,p.Teamwork,p.Contact,p.Roughness,p.FightTendency,p.FoulRisk};
                string[] labels={"Лидерство","Дисциплина","Поддержка партнёров","Контактность","Грубость","Склонность к стычкам","Риск удаления"};
                for(int i=0;i<traits.Length;i++)table.Items.Add(new ListViewItem(new[]{labels[i],game.VisibleAttribute(p,traits[i]),"Нет прогноза","Нет прогноза"},mental));
                var basis=new TextBox{ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,Dock=DockStyle.Bottom,Height=151,Text=PlayerModel.Report(p),BackColor=Color.White};
                dialog.Controls.Add(table);dialog.Controls.Add(basis);ShowDesk(dialog);
            }
        }
        void OpenProfile(Player player,Form owner=null)
        {
            if(player==null)return;
            {
                var dialog=new Form{Text=player.Name+" · Стили и условия",Font=Font,MinimumSize=new Size(440,330),
                Size=new Size(Math.Min(Width,790),Math.Min(Height,550)),StartPosition=FormStartPosition.CenterParent};
                var body=new TextBox{ReadOnly=true,Multiline=true,Dock=DockStyle.Fill,ScrollBars=ScrollBars.Vertical,BackColor=Color.White};
                  var team=new Button{Dock=DockStyle.Top,Height=34};
                  team.Click+=(s,e)=>{if(player.Team>=0)OpenClub(player.Team,dialog);};
                  Action updateProfile=()=>{
                  team.Visible=player.Team>=0;
                  team.Text=player.Team<0?"":"Карточка клуба · "+Hockey.Clubs[player.Team];
                  var review=SeasonReview.For(player.Id);
                  body.Text=CardText(player)+"\r\n"+(player.Team==game.Club?"\r\n"+player.BodyReport()+"\r\n\r\n":"")+PositionStats.Current(game,player)+"\r\n"+(player.Position=="Вратарь"?"":"Отбор (55% силовая борьба, 45% оборона) "+string.Join("–",game.FilterBand(player,"Отбор"))+"\r\n")+
                      game.StyleAdvice(player)+"\r\n"+PlayerModel.Report(player)+"\r\n"+
                      (review==null?"":review.Note()+"\r\n")+"\r\n"+
                    string.Join("\r\n",Hockey.Styles.Select((s,i)=>s+"   · "+Hockey.StyleKeys(player.Position,i)+"   · совместимость "+game.VisibleFit(player,i)+"   · освоение "+game.FamiliarityText(player,i)+(i==game.Style?"   · текущая система":"")).ToArray())+
                    (player.Team==game.Club?"\r\n\r\n"+game.ObservationSummary(player)+
                        "\r\nКаждый день в клубе уточняет оценку. Выход на лёд даёт штабу столько же дополнительных наблюдений, сколько четыре дня на сборах.":"")+
                    "\r\n\r\nФинансовые условия\r\n"+(player.Team==game.Club?game.MarketSummary(player)+"\r\n\r\nДинамика сезона\r\n"+game.Progress(player).Detail(game):game.ReportTerms(player));};updateProfile();
                var historyButton=new Button{Text="История и статистика",Dock=DockStyle.Bottom,Height=36};
                  historyButton.Click+=(s,e)=>OpenPlayerHistory(player);dialog.Controls.Add(body);dialog.Controls.Add(historyButton);
                  var attrs=new Button{Text="Характеристики",Dock=DockStyle.Bottom,Height=33};
                  attrs.Click+=(s,e)=>OpenAttributes(player);dialog.Controls.Add(attrs);
                  dialog.Controls.Add(team);
                  body.Select(0,0);ShowDesk(dialog,updateProfile);
            }
        }
        ScoutProfile CurrentScout {get{return specialists.SelectedItem as ScoutProfile;}}
        static void SetupTable(ListView list)
        {list.View=View.Details;list.FullRowSelect=true;list.HideSelection=false;list.MultiSelect=false;}
        void Mark(Player p)
        { if(p!=null)Change(()=>{game.ToggleInterest(p);return "";}); }
        Player ShortlistPlayer {get{return SelectedFrom(shortlist);}}
        string MarkCaption(Player p)
        {return p!=null && game.Watchlist.Contains(p.Id)?"Убрать из интересов":"В список интересов";}
        void RefreshShortlist()
        {
            if(game==null)return;
            var previous=ShortlistPlayer;
            bool archive=shortlistMode.SelectedIndex==1;
            var reports=game.Reports.ToLookup(r=>r.PlayerId);
            var marked=new HashSet<string>(game.Watchlist);
            shortlist.BeginUpdate();shortlist.Items.Clear();
            foreach(var p in game.Players.Where(p=>!p.Retired && p.Name.IndexOf(nameFilter.Text.Trim(),StringComparison.CurrentCultureIgnoreCase)>=0).OrderBy(p=>p.Name)){
                var jobs=reports[p.Id];
                var latest=jobs.Where(r=>r.ReadyDay<=game.Day).OrderByDescending(r=>r.ReadyDay).FirstOrDefault();
                if(archive?latest==null:!marked.Contains(p.Id))continue;
                var active=jobs.FirstOrDefault(r=>r.ReadyDay>game.Day);
                string status=(!archive && active!=null)?"К "+game.DateOf(active.ReadyDay):
                    latest!=null?"Готов "+game.DateOf(latest.ReadyDay):"Без задания";
                var row=new ListViewItem(new[]{p.Name,p.Team<0?"Своб. агент":Hockey.Clubs[p.Team],status}){Tag=p};
                shortlist.Items.Add(row);if(p==previous)row.Selected=true;
            }
            if(shortlist.Items.Count>0 && !shortlist.Items.Cast<ListViewItem>().Any(i=>i.Selected))shortlist.Items[0].Selected=true;
            shortlist.EndUpdate();
            shortlistNote.Text=shortlist.Items.Count>0?"Хоккеистов в списке: "+shortlist.Items.Count:
                nameFilter.Text.Trim().Length>0?"По вашему запросу никого не найдено.":
                archive?"Здесь появятся хоккеисты с завершёнными отчётами.":"Отметьте интересующего хоккеиста на рынке.";
            ShowShortlistPlayer();
        }
        void ShowShortlistPlayer()
        {
            var p=ShortlistPlayer;
            shortOffer.Enabled=p!=null&&!p.Retired && p.Team!=game.Club;
            shortlistInterest.Enabled=shortlistAssign.Enabled=shortlistProfile.Enabled=p!=null;
            shortlistInterest.Text=MarkCaption(p);
            if(p==null){reportBody.Clear();return;}
            var reports=game.Reports.Where(r=>r.PlayerId==p.Id && r.ReadyDay<=game.Day).OrderByDescending(r=>r.ReadyDay);
            var parts=reports.Select(r=>"Отчёт от "+game.DateOf(r.ReadyDay)+" · "+r.Author+"\r\n"+
                (r.FinalTerms??"Финансовые условия в этом отчёте не указаны.")).ToList();
            var active=game.Reports.FirstOrDefault(r=>r.PlayerId==p.Id && r.ReadyDay>game.Day);
            if(active!=null && shortlistMode.SelectedIndex==0)parts.Insert(0,"Наблюдает "+active.Author+" · до "+game.DateOf(active.ReadyDay)+
                (active.PreliminaryTerms==null?"":"\r\nПредварительные условия\r\n"+active.PreliminaryTerms));
            reportBody.Text=p.Name+"\r\n\r\n"+(parts.Count==0?"Отчётов пока нет.":string.Join("\r\n\r\n",parts.ToArray()));
        }
        void OpenScouts(TabControl tabs,Player p)
        {
            if(p==null)return;
            tabs.SelectedTab=scouting;
            scoutTarget=p;specialists.SelectedItem=ScoutProfile.Market.Where(x=>game.EmployedThrough(x)>game.Day).OrderBy(x=>game.Working(x)!=null).ThenBy(x=>x.Span).FirstOrDefault();scoutReply.Text="";ShowScout();
        }
        void ShowScout()
        {
            if(game==null)return;var s=CurrentScout;
            var job=s==null?null:game.Working(s);
            scoutDetails.Text=s==null?"В штате нет скаутов. Свободные специалисты доступны на рынке.":(job==null?"Свободен":"Занят до "+game.DateOf(job.ReadyDay))+" · договор до "+game.DateOf(game.EmployedThrough(s))+"\r\nНаблюдение "+s.Days+" дн. · интервал оценки "+s.Span;
            targetName.Text=scoutTarget==null?"":"Кандидат на наблюдение\r\n"+scoutTarget.Name;
            string issue=game.AssignmentIssue(scoutTarget,s); taskDetails.Text=scoutTarget==null?"Чтобы поручить наблюдение, выберите хоккеиста на рынке, в составе или в списке интересов.":issue??("Отчёт ожидается "+game.DateOf(game.Day+s.Days)+".");
            assign.Enabled=issue==null;
            var chosen=SelectedFrom(assignments);assignments.BeginUpdate();assignments.Items.Clear();
            var pending=game.Reports.Where(r=>r.ReadyDay>game.Day).OrderBy(r=>r.ReadyDay);
            var currentLegacy=pending.FirstOrDefault(r=>r.Author==Report.LegacyService);
            foreach(var r in pending.Where(r=>r.Author!=Report.LegacyService || r==currentLegacy)){
                var p=game.Players.Find(x=>x.Id==r.PlayerId);
                if(p!=null){var row=new ListViewItem(new[]{p.Name,r.Author,game.DateOf(r.ReadyDay)}){Tag=p};assignments.Items.Add(row);row.Selected=p==chosen;}
            }
            assignments.EndUpdate();var candidate=SelectedFrom(assignments)??scoutTarget;scoutOffer.Enabled=candidate!=null&&candidate.Team!=game.Club;
            activeTitle.Text=assignments.Items.Count==0?"Сейчас никто не находится под наблюдением.":"Текущие наблюдения · "+assignments.Items.Count;
        }
        Player Selected { get { return players.SelectedItems.Count==0?null:players.SelectedItems[0].Tag as Player; } }
        static Player SelectedFrom(ListView list) {return list.SelectedItems.Count==0?null:(Player)list.SelectedItems[0].Tag;}
        ClubMessage SelectedLetter {get {return letters.SelectedItems.Count==0?null:(ClubMessage)letters.SelectedItems[0].Tag;}}
        static string AnswerFor(ClubMessage m)
        {
            if(m.Subject=="Взаимопонимание в звене")return "Совместная тренировка";
            if(m.Subject=="После подписания")return "Подтверждаю роль";
            if(m.Subject=="Запрос на усиление")return "Принято в работу";
            return "Принято к сведению";
        }
        void ShowLetter()
        {
            var m=SelectedLetter;MarkSeen(m);
            if(answer==null)return;
            answer.Enabled=m!=null && string.IsNullOrEmpty(m.Resolution);
            bool trade=m!=null && answer.Enabled && m.Subject=="Предложение обмена";
            decline.Visible=counter.Visible=trade;
            bool choice=m!=null && answer.Enabled && (m.Subject=="Обещанная роль"||m.Subject=="Разговор о работе с тренером");
            response.Visible=choice;
            if(choice){
                response.Items.Clear();
                response.Items.AddRange(m.Subject=="Разговор о работе с тренером"?new[]{"Согласовать пробу на три матча","Поддержать решение штаба","Отстранить главного тренера"}:new[]{"Обсудить с тренером","Поддержать выбор тренера"});
                response.SelectedIndex=0;
            }
            answer.Text=trade?"Принять обмен":choice?"Ответить":m==null?"Принять к сведению":AnswerFor(m);
            SetLinkedText(letterBody,m==null?"Нет выбранного обращения.":m.Sender+"\r\n"+m.Subject+"\r\n\r\n"+m.Body+
                (string.IsNullOrEmpty(m.Resolution)?"":"\r\n\r\nВаш ответ: "+m.Resolution),m!=null,m);
        }
        void ShowNews()
        {
            if(game==null||newsDay.SelectedIndex<0)return;
            var lines=game.News.Where(n=>n.Day==game.Day-newsDay.SelectedIndex).Select(n=>"•  "+n.Text).Reverse().ToArray();
            SetLinkedText(journal,lines.Length==0?"Событий за этот день пока нет.":string.Join("\r\n\r\n",lines));
        }
        void ShowRosterCard()
        {
            var p=SelectedFrom(roster);ShowPortrait(p); rosterCard.Text=p==null?"Выберите хоккеиста.":"№"+p.Jersey+" · "+CardText(p)+"\r\nУсталость "+p.Fatigue.ToString("F0")+"/100 · "+Career.FormNames[p.FormTier()]+"\r\n"+p.JetLagText()+"\r\nНастроение "+p.Morale.ToString("F1")+"/100\r\n"+PositionStats.Current(game,p)+"\r\n"+game.ObservationSummary(p)+
                (p.Signed?"\r\nДоверие владельцу "+p.TrustOwner+" · тренеру "+p.TrustCoach+"\r\n"+(p.RoleReview??"Проверка роли после трёх матчей."):"");
        }
        void OpenCareer(int idx)
        {
            string current=Latest(idx), target=current??savePath(idx);
            string source=current??(previousSave==null?null:previousSave(idx));
            try{
                var next=File.Exists(source)?Saves.Read(source):Career.New(idx);
                if(!File.Exists(target))Saves.Write(next,target);
                Activate(next,target);
            }catch(Exception ex){
                MessageBox.Show(this,ex.Message,"Не удалось открыть карьеру");
                if(game==null)Activate(Career.New(idx),NewSlot(idx,false));
                else {refreshing=true;club.SelectedIndex=game.Club;refreshing=false;}
            }
        }
        string Change(Func<string> action)
        {
            string id=Selected==null?null:Selected.Id, message=action();game.TrackOffice();
            try { Saves.Write(game,activeSave); }
            catch(Exception ex){ MessageBox.Show(this,"Сохранение не удалось: "+ex.Message); }
            RefreshAll(id);RefreshDesks(); if(!string.IsNullOrEmpty(message))reply.Text=message; return message;
        }
        void RefreshAll(string id)
        {
            LinkAwards();refreshing=true; header.Text=game.Date.ToString("dd.MM.yyyy");
            RefreshAgenda();
            if(lastClub!=game.Club)
            {
                lineReply.Text="";

                ResetMarket();positionFilter.SelectedIndex=0;scoutTarget=null;nameFilter.Clear();shortlistMode.SelectedIndex=0;
                scoutReply.Text="";
            }
            RefreshEmployed();
            finances.Text="Под потолком: "+(game.SalaryCap-game.Payroll(game.Club))+" млн ₽\r\nНа счету: "+game.Cash[game.Club]+" млн ₽";
            string ownId=lastClub==game.Club && SelectedFrom(roster)!=null?SelectedFrom(roster).Id:null;
            roster.BeginUpdate(); roster.Items.Clear();
            foreach(var p in game.Players.Where(p=>p.Team==game.Club && (positionFilter.SelectedIndex==0 || p.Position==positionFilter.Text)).OrderByDescending(p=>p.Overall).ThenBy(p=>p.Name))
            {
                bool injured=p.ReturnDay>game.Day;
                var injury=injured?game.Injuries.LastOrDefault(x=>x.PlayerId==p.Id && x.ReturnDay==p.ReturnDay):null;
                var item=new ListViewItem(new[]{p.Name,game.IsForeign(p)?"Легионер":"",injured?"≈ "+(p.ReturnDay-game.Day)+" дн.":"Готов",injured?(injury==null?"Повреждение":injury.Description):"—",p.Jersey.ToString(),p.Position,p.Overall.ToString(),game.FamiliarityText(p,game.Style),p.Wage.ToString(),p.ReturnDay>game.Day?game.DateOf(p.ReturnDay):"Готов",p.HeightCm.ToString(),p.WeightKg.ToString("0.#")});
                if(game.IsForeign(p)){item.UseItemStyleForSubItems=false;item.SubItems[1].ForeColor=Color.FromArgb(0,83,104);item.SubItems[1].BackColor=Color.FromArgb(211,240,244);}
                if(injured){
                    item.UseItemStyleForSubItems=false;item.SubItems[2].ForeColor=item.SubItems[3].ForeColor=Color.Firebrick;
                    item.ToolTipText=item.SubItems[3].Text+" · ожидаемый допуск "+game.DateOf(p.ReturnDay);
                }
                item.Tag=p; roster.Items.Add(item); if(p.Id==ownId)item.Selected=true;
            }
            if(roster.Items.Count>0&&!roster.Items.Cast<ListViewItem>().Any(i=>i.Selected))roster.Items[0].Selected=true;
            roster.EndUpdate();
            var selectedSquad=game.ClubSelection();
            var previous=SelectedFrom(lines);lines.BeginUpdate();lines.Items.Clear();
            foreach(var position in new[]{"Нападающий","Защитник","Вратарь"}){
                int i=0;
                foreach(var p in game.DepthChart(position,selectedSquad)){
                    string slot=!selectedSquad.All.Contains(p)?"Резерв":position=="Нападающий"?"Тройка "+(i/3+1)+" · "+(i%3+1):
                        position=="Защитник"?"Пара "+(i/2+1)+" · "+(i%2+1):"Вратарь № "+(i+1);
                    var row=new ListViewItem(new[]{slot,p.Name,PositionLabel(p),game.FamiliarityText(p,game.Style),slot=="Резерв"?"Резерв":Career.Assignment(game.HeadProfile(game.Club),position,i)}){Tag=p};
                    row.UseItemStyleForSubItems=false;row.SubItems[1].ForeColor=blue;
                    row.SubItems[1].Font=LinkFont(lines.Font);lines.Items.Add(row);if(previous==p)row.Selected=true;i++;
                }
            }
            lines.EndUpdate();DescribeSelection();ResetPreview();
            rosterNote.Text=Hockey.Clubs[game.Club]+" · "+game.Players.Count(p=>p.Team==game.Club)+" игроков · показано "+roster.Items.Count+"\r\nЛегионеры · "+QuotaText(selectedSquad);
            FillMarket(id); style.SelectedIndex=game.Style;
            staff.Text="Главный тренер: "+game.HeadName(game.Club)+"\r\nТекущий стиль: "+Hockey.Styles[game.Style]+"\r\n"+
                string.Join("\r\n",Hockey.Styles.Select((st,i)=>st+"   "+game.HeadStyle(game.Club,i)+"/100   ·   "+Hockey.StyleDetails[i]).ToArray())+
                "\r\nГибкость "+game.HeadFlex(game.Club)+" · Общение с составом "+game.HeadCommunication(game.Club)+
                 ". Общение и доверие состава влияют на исполнение тактики."; 
            var headCard=game.HeadCard(game.Club);
            if(headCard!=null)staff.Text+="\r\n"+headCard.Groups;
            var coaches=game.Staff[game.Club];
            staffRoles.Text=string.Format("Большинство   {0}/100  ·  две бригады для розыгрыша и завершения.\r\nМеньшинство   {1}/100  ·  две четвёрки для отбора и защиты ворот.\r\nТренер вратарей   {2}/100  ·  подготовка стартового и сменщика.\r\nПсихолог   {3}/100  ·  смягчает падение настроения от поражений и усталости, помогает восстановиться.\r\nПрофили специалистов и оценки — игровые.",coaches.PowerPlay,coaches.PenaltyKill,coaches.Goalkeeping,coaches.Psychology);
            var hires=game.StaffDeals.Where(d=>d.Club==game.Club&&d.Role>0&&(d.Role==5||!d.Name.Contains(" · "))).OrderBy(d=>d.Role).ToArray();
            if(hires.Length>0)staffRoles.Text+="\r\nКонтракты: "+string.Join(" · ",hires.Select(d=>StaffCandidate.Roles[d.Role]+" — "+d.Name));
            var selectedMessage=SelectedLetter; letters.BeginUpdate(); letters.Items.Clear();
            foreach(var m in game.Inbox.AsEnumerable().Reverse().Where(x=>mailCategory.SelectedIndex<=0||MailCategory(x)==mailCategory.SelectedIndex))
            {
                var date=game.Date.AddDays(m.Day-game.Day);
                var item=new ListViewItem(new[]{date.ToString("dd.MM"),m.Sender,m.Subject,!m.Seen?"Новое":string.IsNullOrEmpty(m.Resolution)?"Прочитано":"Отвечено"});
                item.Tag=m;if(!m.Seen)item.ForeColor=Color.Teal; letters.Items.Add(item); if(m==selectedMessage)item.Selected=true;
            }
            if(letters.Items.Count>0&&!letters.Items.Cast<ListViewItem>().Any(i=>i.Selected))letters.Items[0].Selected=true;
            letters.EndUpdate();
            CountUnread();
            if(lastDay!=game.Day || lastClub!=game.Club)
            {
                scoutReply.Text="";
                newsDay.BeginUpdate(); newsDay.Items.Clear();
                for(int i=0;i<=game.Day;i++)newsDay.Items.Add(game.Date.AddDays(-i).ToString("dd.MM.yyyy"));
                newsDay.SelectedIndex=0; newsDay.EndUpdate();
            }
            lastDay=game.Day; lastClub=game.Club;
            refreshing=false;
            if(Selected==null||Selected.Id!=id)Defaults();
            ShowRosterCard(); ShowLetter(); ShowNews(); Details(); ShowScout(); RefreshShortlist();ShowPractice();ApplyOfficeTools();RenderEconomy();
        }
        void FillMarket(string id)
        {
            players.BeginUpdate(); players.Items.Clear();
            foreach(var p in MarketSearch.Filter(game.Players.Where(p=>!p.Retired && p.Team!=game.Club).OrderByDescending(p=>game.AgentOffers.Any(o=>o.PlayerId==p.Id)).ThenBy(p=>p.Team<0?0:1).ThenByDescending(p=>p.Overall),marketQuery.Text))
            {
                if(marketPosition.SelectedIndex>0 && p.Position!=marketPosition.Text)continue;
                int system=marketStyle.SelectedIndex>0?marketStyle.SelectedIndex-1:game.Style;
                if(marketStyle.SelectedIndex>0 && !game.MeetsStyle(p,system,(int)minFit.Value))continue;
                string assessment="—";
                if(MeasureFilter){
                    decimal value=marketSkill.Text=="Рост, см"?p.HeightCm:(decimal)Math.Round(p.WeightKg,1);
                    if(value<minSkill.Value||value>maxSkill.Value)continue;
                    assessment=value.ToString("0.#");
                }else if(marketSkill.SelectedIndex>0){
                    var band=game.FilterBand(p,marketSkill.Text);
                    if(band==null||band[0]<minSkill.Value||band[1]>maxSkill.Value)continue;
                    assessment=band[0]+"–"+band[1];
                }
                var item=new ListViewItem(new[]{p.Name,p.Team<0?"Своб. агент":Hockey.Clubs[p.Team],PositionLabel(p),p.Overall.ToString(),game.VisibleFit(p,system),assessment});
                
                item.Tag=p; players.Items.Add(item);
                if(p.Id==id||(id==null&&players.Items.Count==1)) item.Selected=true;
            }
            if(players.Items.Count>0&&!players.Items.Cast<ListViewItem>().Any(i=>i.Selected))players.Items[0].Selected=true;
            players.EndUpdate();
            players.Columns[5].Text=MeasureFilter?marketSkill.Text:"Оценка";
            filterSummary.Text="Найдено: "+players.Items.Count+" · "+(MeasureFilter?marketSkill.Text+" · от "+minSkill.Value+" до "+maxSkill.Value:marketSkill.SelectedIndex>0?"Весь интервал оценки внутри заданных границ.":"Совместимость: "+Hockey.Styles[marketStyle.SelectedIndex>0?marketStyle.SelectedIndex-1:game.Style]+".");
        }
        void Defaults()
        {
            var p=Selected; if(p==null)return;
            signing.Value=0;wage.Value=p.Team<0?10:p.Wage; years.Value=2; role.SelectedIndex=1; fee.Value=0;
            var t=game.Talks.FirstOrDefault(a=>a.PlayerId==p.Id);
            var current=game.AgentOffers.FirstOrDefault(a=>a.PlayerId==p.Id&&a.Club==game.Club);
            if(t!=null&&t.PreviousYears>0 && t.Seller==p.Team){
                wage.Value=Math.Min(wage.Maximum,t.PreviousWage);years.Value=t.PreviousYears;role.SelectedIndex=t.PreviousRole;
                fee.Value=Math.Min(fee.Maximum,t.PreviousFee);signing.Value=t.PreviousBonus;
            }else if(current!=null){
                wage.Value=Math.Min(wage.Maximum,current.Wage);years.Value=current.Years;role.SelectedIndex=current.Role;signing.Value=current.Signing;
            }
            reply.Text=t==null?"":t.LastReply;
        }
        string CardText(Player p)
        {
            var names=p.Position=="Вратарь"?Hockey.GoalieSkills:Hockey.Skills;
            string character="Лидерство "+game.VisibleAttribute(p,p.Leadership)+" · Дисциплина "+game.VisibleAttribute(p,p.Discipline)+" · Поддержка "+game.VisibleAttribute(p,p.Teamwork)+"\r\nКонтактность "+game.VisibleAttribute(p,p.Contact)+" · Грубость "+game.VisibleAttribute(p,p.Roughness)+" · Стычки "+game.VisibleAttribute(p,p.FightTendency);
            return p.Name+"   /   "+p.Position+"   /   "+p.Overall+" из 100\r\n"+p.MeasurementsText()+"\r\n"+ForeignNote(p)+"\r\n"+
                game.HealthText(p)+"\r\n"+game.DevelopmentText(p)+"\r\n"+"Потенциал: "+game.Potential(p)+"\r\n"+
                string.Join("   ·   ",names.Take(3).Select((n,i)=>n+" "+game.Skill(p,i)).ToArray())+"\r\n"+
                string.Join("   ·   ",names.Skip(3).Select((n,i)=>n+" "+game.Skill(p,i+3)).ToArray())+"\r\n"+character+"\r\n"+
                (p.InSystem?Affiliate.NameOf(p.AffiliateId)+" · "+(p.WaiverUntil>0?"Список отказов до "+game.DateOf(p.WaiverUntil):p.JuniorRights?"Права клуба":p.Kind)+"\r\n":p.Relief?"Экстренный вызов из резерва\r\n":"")+
                (p.Retired?"Завершил карьеру.":p.Team<0?"Свободный агент. Приоритет — "+Career.PlayerPriority(p)+".":"За сезон: "+p.Wage+" млн ₽. "+(p.Signed?"Игровой контракт, "+p.Years+" г., "+p.Role+".":p.Source));
        }
        void Details()
        {
            var p=Selected;
            interest.Enabled=p!=null;interest.Text=MarkCaption(p);
            if(p==null){card.Text="Нет игроков с такими условиями поиска.";terms.Text="";send.Enabled=false;return;}
            card.Text=CardText(p);
            signing.Enabled=wage.Enabled=years.Enabled=role.Enabled=!p.Retired && p.Team!=game.Club; fee.Enabled=p.Team>=0&&!p.Retired && p.Team!=game.Club;
            var t=game.Talks.Find(a=>a.PlayerId==p.Id);send.Enabled=!p.Retired && p.Team!=game.Club&&(t==null||t.BlockedUntil<=game.Day);
            Preview();
        }
        void Preview()
        {
            if(game==null||refreshing)return;
            var p=Selected;if(p==null||p.Team==game.Club){terms.Text="Игрок вашего клуба.";return;}
            string pending=game.OfferStatus(p);
            terms.Text=(pending.Length==0?"":pending+"\r\n")+"После сделки: "+(game.SalaryCap-game.Payroll(game.Club)-(int)wage.Value-(int)signing.Value)+" млн ₽ под потолком; на счету после всех выплат — "+
                (game.Cash[game.Club]-(int)signing.Value-(p.Team<0?0:(int)fee.Value))+" млн ₽.";
            if(p.Team<0 && pending.Length==0)terms.Text+="\r\nОценка игрового времени: "+game.IceTimeEstimate(p,role.SelectedIndex)+".";
        }
    }
    static class Program
    {
        [STAThread] static void Main()
        {
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            try { ArenaAudio.Start(); Application.Run(new Office()); }
            catch(Exception ex) { MessageBox.Show(ex.Message,"Ошибка клубного офиса"); }
        }
    }
}
