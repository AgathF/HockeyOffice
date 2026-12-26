using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using static HockeyOffice.ClubUi;

namespace HockeyOffice
{
    internal sealed partial class CoopDesk
    {
        internal readonly ClubPanel23 ClubPanel=new ClubPanel23();
        TabPage clubTab23;
        bool needClub23;
        void AttachClub23()
        {
            clubTab23=Page("Мой клуб");
            clubTab23.Controls.Add(ClubPanel);
            ClubPanel.RefreshPage=QueueClub23;
            ClubPanel.Send=SendClub23;
            Tabs.SelectedIndexChanged+=(s,e)=>{if(Tabs.SelectedTab==clubTab23)QueueClub23();};
        }
        void ClubMail23()
        {
            ClubPanel.SelectSection("mail");
            Tabs.SelectedTab=clubTab23;
        }
        void QueueClub23()
        {
            needClub23=true;
            ClubPanel.Block();
            PumpClub23();
        }
        void PumpClub23()
        {
            if(IsDisposed || Disposing || offline || Busy || State==null || !needClub23 || Tabs.SelectedTab!=clubTab23)return;
            needClub23=false;
            Fetch(new Query{Kind="club23",Club=State.Club,Target=ClubPanel.Section+"/"+ClubPanel.Offset,
                Year=ClubPanel.Year,Name=ClubPanel.Search});
        }
        void SendClub23(ClubPage23 page,ClubRow23 row,int[] args)
        {
            if(offline || State==null || page.Team!=State.Club || page.Day!=State.League.Day || page.Next!=State.Next || page.Revision!=State.League.Version)
            {
                Info("Состояние клуба изменилось. Проверьте условия.",true); QueueClub23();return;
            }
            if(Busy){Info("Идёт синхронизация. Повторите подтверждение.",true);return;}
            if(row.Key.StartsWith("quote/"))
            {
                Fetch(new Query{Kind="club23",Club=page.Team,Year=page.Year,Target=row.Key+"/"+string.Join("/",args)});
                return;
            }
            var o=Order.Make(State,"club23",row.Key).ClubValues231(args).Confirmed();
            ClubPanel.Block();
            Fetch(DeskCommands231.Request(o));
        }
        void SyncClub23(Overview v)
        {
            ClubPanel.Seasons(v.League.Year);
            if(Tabs.SelectedTab==clubTab23)QueueClub23();
        }
        void ResultClub23(Query q,Response r)
        {
            if(q.Kind=="club23")
            {
                if(q.Target.StartsWith("quote/"))
                {
                    if(r.Result.Ok && r.Club23!=null && r.Club23.Team==State.Club)
                        ClubPanel.ShowPreview(r.Club23.Caption);
                    return;
                }
                if(r.Result.Ok && r.Club23!=null && r.Club23.Team==State.Club && r.Club23.Day==State.League.Day &&
                    r.Club23.Next==State.Next && r.Club23.Revision==State.League.Version && !needClub23)
                    ClubPanel.Display(r.Club23,State.League.Seats.First(m=>m.Club==State.Club).Ready);
                else ClubPanel.Block();
            }
            else if(q.Command?.Kind=="club23")QueueClub23();
        }
    }

    internal sealed class ClubPanel23 : UserControl
    {
        static readonly string[] ids={"budget","monthly","fund","wages","flow","forecast","impact","sales","gate","store","partners",
            "venue","works","health","staff","market","mail","news","moves","clubs","awards","players","records","allrecords","career"};
        static readonly string[] captions={"Бюджет и кредиты","План и факт · 12 месяцев","Стабилизационный фонд КХЛ","Зарплатная ведомость","Движение денег","Финансовый прогноз",
            "Окупаемость игрока","Коммерческий отчёт","Билеты и питание","Мерч и склад","Реклама и спонсоры","Арена и платежи",
            "Инвестиции","Медицина и академия","Штаб","Рынок штаба","Письма и ответы","Мои новости","История переходов",
            "История клубов","Итоги и награды","Статистика игроков","Рекорды сезона","Все рекорды","Моя карьера"};
        readonly ComboBox section=Choice(captions,250),years=Choice(new string[0],110);
        readonly TextBox search23=Field(151),detail=TextArea();
        readonly PictureBox careerMedal=new PictureBox{Dock=DockStyle.Left,Width=100,Visible=false,
            SizeMode=PictureBoxSizeMode.Zoom,BackColor=Color.White};
        readonly Label summary=ClubUi.Label("",10,true),counter=ClubUi.Label("");
        internal readonly ListView Grid=new SortableTable{Dock=DockStyle.Fill,View=View.Details,FullRowSelect=true,
            MultiSelect=false,HideSelection=false,ForeColor=Ink,BorderStyle=BorderStyle.FixedSingle};
        readonly Button back,forward,submit;
        internal Action RefreshPage;
        internal Action<ClubPage23,ClubRow23,string> EditLocal14;
        internal Action<ClubPage23,ClubRow23,int[]> Send;
        internal ClubPage23 Current;
        int offset;
        bool ready,changing;
        internal string Section=>ids[section.SelectedIndex];
        bool Archive=>new[]{"flow","sales","moves","clubs","awards","players","records"}.Contains(Section);

        internal ClubPanel23()
        {
            Dock=DockStyle.Fill; BackColor=Color.White;
            var split=new SplitContainer{Dock=DockStyle.Fill,Orientation=Orientation.Horizontal,Height=380,
                SplitterDistance=208,Panel1MinSize=42,Panel2MinSize=42,SplitterWidth=6,BackColor=Paper};
            submit=ClubUi.Button("Применить",Edit,true);
            back=ClubUi.Button("‹",()=>ChangeOffset23(-ClubBoard23.Size));
            forward=ClubUi.Button("›",()=>ChangeOffset23(ClubBoard23.Size));
            split.Panel1.Controls.Add(Grid);
            split.Panel2.Controls.Add(detail);
            split.Panel2.Controls.Add(careerMedal);
            careerMedal.Disposed+=(s,e)=>careerMedal.Image?.Dispose();
            Controls.Add(split);
            var actions=Row(submit,back,counter,forward);
            detail.AccessibleDescription="Дважды нажмите, чтобы открыть подробности в отдельном окне.";
            detail.DoubleClick+=(s,e)=>{if(!string.IsNullOrEmpty(detail.Text))ShowPreview(detail.Text,"Подробности");};
            actions.Dock=DockStyle.Bottom; Controls.Add(actions);
            summary.AutoSize=false;summary.Dock=DockStyle.Top;summary.Height=39;summary.ForeColor=Blue;
            Controls.Add(summary);
            search23.MaxLength=24;
            Controls.Add(Row(section,years,ClubUi.Label("Поиск"),search23,ClubUi.Button("Обновить",FirstPage)));
            section.SelectedIndexChanged+=(s,e)=>{search23.Clear();years.Enabled=Archive;FirstPage();};
            years.SelectedIndexChanged+=(s,e)=>{if(!changing)FirstPage();};
            years.Enabled=false;
            search23.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;FirstPage();}};
            Grid.SelectedIndexChanged+=(s,e)=>ShowChoice();
            Grid.DoubleClick+=(s,e)=>Edit();
            Block();
        }
        internal void ShowPreview(string text,string title="Пробный расчёт · без изменений в бюджете")
        {
            detail.Text=text;
            var form=new Form{StartPosition=FormStartPosition.CenterParent,Size=new Size(650,385),
                Font=Font,Text=title};
            {
                var report=TextArea();report.Text=text;
                form.Controls.Add(report);
                var done=ClubUi.Button("Закрыть",()=>form.Close());done.Dock=DockStyle.Bottom;
                form.Controls.Add(done);form.CancelButton=done;
                Desk14.Open(this,form);
            }
        }
        internal void SelectSection(string id){section.SelectedIndex=Array.IndexOf(ids,id);}
        internal void Seasons(int year)
        {
            if(years.Items.Count==year-2025)return;
            changing=true;
            years.Items.Clear();
            for(int y=2026;y<=year;y++)years.Items.Add(Career.SeasonName(y));
            years.SelectedIndex=years.Items.Count-1;
            changing=false;
        }
        void ChangeOffset23(int delta){offset=Math.Max(0,offset+delta);RefreshPage?.Invoke();}
        void FirstPage(){offset=0;RefreshPage?.Invoke();}
        internal int Offset=>offset;
        internal int Year=>2026+(Archive?years.SelectedIndex:years.Items.Count-1);
        internal string Search=>string.IsNullOrWhiteSpace(search23.Text)?null:search23.Text.Trim();
        internal void Block()
        {
            submit.Enabled=back.Enabled=forward.Enabled=false;
            Current=null;
        }
        internal void Display(ClubPage23 page,bool isReady)
        {
            if(page.Section!=Section)return;
            string previous=(Grid.SelectedItems.Count==0?null:(Grid.SelectedItems[0].Tag as ClubRow23)?.Key);
            Current=page;ready=isReady;offset=page.Offset;
            summary.Text=page.Caption;
            counter.Text=page.Total==0?"Нет записей":(offset+1)+"–"+(offset+page.Rows.Count)+" из "+page.Total;
            back.Enabled=offset>0;forward.Enabled=offset+page.Rows.Count<page.Total;
            Grid.BeginUpdate();
            try
            {
                ((SortableTable)Grid).ClearSort();
                Grid.Clear();
                foreach(string header in page.Columns) Grid.Columns.Add(header,110);
                ListViewItem selected=null;
                foreach(var r in page.Rows)
                {
                    var item=new ListViewItem(r.Cells.Concat(Enumerable.Repeat("",Math.Max(0,page.Columns.Length-r.Cells.Length))).ToArray()){Tag=r,BackColor=Grid.Items.Count%2==0?Color.White:Paper};
                    Grid.Items.Add(item);
                    if(selected==null || previous!=null && previous==r.Key)selected=item;
                }
                for(int i=0;i<page.Columns.Length;i++)
                {
                    int col=i;
                    var cells=page.Rows.Where(x=>x.Cells.Length>col).Select(x=>x.Cells[col]).Take(80).Concat(new[]{page.Columns[i]});
                    int width=cells.Max(x=>TextRenderer.MeasureText(x,Grid.Font).Width)+32;
                    Grid.Columns[i].Width=Math.Max(65,Math.Min(i==0?265:340,width));
                }
                if(selected!=null){selected.Selected=true;selected.Focused=true;selected.EnsureVisible();}
            }
            finally{Grid.EndUpdate();}
            ShowChoice();
        }
        void ShowChoice()
        {
            var r=Grid.SelectedItems.Count==0?null:(ClubRow23)Grid.SelectedItems[0].Tag;
            // Only use the label already visible in this manager's private history.
            string title=Current?.Section=="career" ? r?.Cells.ElementAtOrDefault(1) : null;
            bool earned=title==Career.AwardText9(Mammoth9.Award,true)[1];
            bool show=earned || title==Career.AwardText9(Mammoth9.Award,false)[1];
            if(show && careerMedal.AccessibleName!=title)
            {
                var previous=careerMedal.Image;
                careerMedal.Image=MedalArt.Special9(earned,160);
                careerMedal.AccessibleName=title;
                previous?.Dispose();
            }
            careerMedal.Visible=show;
            detail.Text=r==null?"Здесь пока нет записей. Уточните поиск или выберите другой раздел.":
                string.Join("   ·   ",r.Cells.Where(x=>!string.IsNullOrEmpty(x)))+"\r\n"+r.Info;
            bool quote=r?.Key?.StartsWith("quote/")==true;
            submit.Enabled=Current!=null && (!ready || quote) && r?.Key!=null;
            submit.Text=ready && !quote?"Сначала отмените готовность":r?.Submit??"Просмотр";
        }
        void Edit()
        {
            if(!submit.Enabled || Current==null || Grid.SelectedItems.Count==0)return;
            var row=(ClubRow23)Grid.SelectedItems[0].Tag;
            var page=Current;
            if(row.Key==null)return;
            if(EditLocal14!=null){EditLocal14(page,row,Search);return;}
            int[] values;
            using(var form=new ClubEdit23(row))
            {
                if(form.ShowDialog(this)!=DialogResult.OK)return;
                values=form.Values();
            }
            Send?.Invoke(page,row,values);
        }
    }

    internal sealed class ClubEdit23 : Editor14
    {
        readonly List<Func<int>> fields=new List<Func<int>>();
        internal ClubEdit23(ClubRow23 row)
        {
            Style(this,row.Cells[0],600,Math.Min(620,270+row.Fields.Length*48));
            StartPosition=FormStartPosition.CenterParent;
            Size=new Size(Math.Min(Width,Screen.PrimaryScreen.WorkingArea.Width),Math.Min(Height,Screen.PrimaryScreen.WorkingArea.Height));
            MinimumSize=new Size(400,275);
            var edits=new Panel{AutoScroll=true,Dock=DockStyle.Fill};
            Controls.Add(edits);
            context=TextArea();
            context.Dock=DockStyle.Top;context.Height=130;
            context.Text=string.Join("   ·   ",row.Cells.Where(x=>!string.IsNullOrEmpty(x)))+"\r\n"+row.Info;
            Controls.Add(context);
            var total=ClubUi.Label("",10,true);
            ComboBox renewal=null;
            bool fine=row.Fields.Any(f=>f.Tenths30);
            foreach(var field in row.Fields.Take(fine?2:row.Fields.Length))
            {
                Control input;
                if(field.Tenths30)
                {
                    var num=Number(0,field.Max,field.Value);
                    num.DecimalPlaces=1;num.Increment=.1m;
                    num.Minimum=field.Value+row.Fields[2].Value/10m;
                    num.Value=num.Minimum;
                    if(renewal!=null)
                        renewal.SelectedIndexChanged+=(s,e)=>num.Enabled=renewal.SelectedIndex==1;
                    input=num;num.Width=125;
                    fields.Add(()=>(int)Pay29.Input(num));
                    digit30=()=>StaffPay30.Digit(Pay29.Input(num));
                }
                else if(field.Options==null)
                {
                    var num=Number(field.Min,field.Max,field.Value);
                    input=num;num.Width=125;fields.Add(()=>Decimal.ToInt32(num.Value));
                    num.ValueChanged+=(s,e)=>Estimate(row,total);
                }
                else
                {
                    var choice=Choice(field.Options,315);
                    choice.DropDownWidth=450;choice.SelectedIndex=field.Value;
                    input=choice;fields.Add(()=>choice.SelectedIndex);
                    if(fine)renewal=choice;
                }
                input.AccessibleName=field.Label;input.Enabled=field.Max>field.Min;
                var label=ClubUi.Label(field.Label);label.AutoSize=false;label.Width=160;label.Height=38;
                var line=Row(label,input);edits.Controls.Add(line);line.BringToFront();
            }
            Estimate(row,total);
            var ok=ClubUi.Button(row.Submit,Accept14,true);
            AcceptButton=ok;
            var cancel=ClubUi.Button("Отмена",Cancel14);
            var buttons=Row(ok,cancel,total);buttons.Dock=DockStyle.Bottom;Controls.Add(buttons);
            CancelButton=cancel;
        }
        readonly TextBox context;
        internal void Stale14(ClubRow23 fresh)
        {
            ((Button)AcceptButton).Enabled=false;
            context.ForeColor=Color.Maroon;
            context.Text=Office.Stale14+"\r\n"+(fresh==null?"Заново откройте решение в разделе «Мой клуб».":
                string.Join(" · ",fresh.Cells)+"\r\n"+fresh.Info);
        }
        void Estimate(ClubRow23 row,Label hint)
        {
            if(row.Key.StartsWith("store/item-") && fields.Count==4)
            {
                var v=Values();
                int cost=int.Parse(row.Cells[2]);
                string unit=row.Fields[0].Label.Contains("USD")?" × 0,1 USD":" ₽";
                hint.Text="Заказ "+((long)v[2]*cost).ToString("N0")+unit+" · маржа "+(v[0]*(100-v[1])/100-cost)+unit+"/шт.";
            }
        }
        readonly Func<int> digit30;
        internal int[] Values()
        {
            int[] result=new int[6];
            for(int i=0;i<fields.Count;i++)result[i]=fields[i]();
            if(digit30!=null)result[2]=digit30();
            return result;
        }
    }
}
