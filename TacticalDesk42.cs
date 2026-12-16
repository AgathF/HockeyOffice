using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using static HockeyOffice.ClubUi;

namespace HockeyOffice
{
    // One control for the profile, the lines editor and the special-teams editor.
    // The candidate view uses only bands that have already passed through View31.
    internal sealed class TacticalDesk42 : UserControl
    {
        internal readonly ComboBox Phase=Choice(new[]{"Равные составы","Большинство","Меньшинство"},172);
        internal readonly ListView Choices=new ListView { Name="TacticList42", View=View.Details,
            FullRowSelect=true, MultiSelect=false, HideSelection=false, Dock=DockStyle.Fill,
            BorderStyle=BorderStyle.None, HeaderStyle=ColumnHeaderStyle.Nonclickable, ShowItemToolTips=true };
        internal readonly Button Pin, Auto;
        readonly Label status=Label("",10,true), reason=Label(""), title=Label("",12,true),
            play=Label(""), caution=Label(""), key=Label(""), second=Label(""), partner=Label("");
        readonly TableLayoutPanel table=new TableLayoutPanel { Dock=DockStyle.Fill, ColumnCount=2,RowCount=1,Padding=new Padding(5) };
        readonly Panel reading=new Panel { Dock=DockStyle.Fill, AutoScroll=true,BackColor=Color.White };
        readonly FlowLayoutPanel controls;
        readonly Label[] notes;
        CardInfo card;
        Career career;
        Player player;
        int club;
        bool updating;
        internal Action<int,string> Apply;
        Tactic42 Selected => Choices.SelectedItems.Count==1 ? Choices.SelectedItems[0].Tag as Tactic42 : null;

        internal TacticalDesk42()
        {
            Name="Tactics42";
            Dock=DockStyle.Fill;
            BackColor=Paper; ForeColor=Ink;
            Phase.Name="Phase42";
            Pin=Button("Закрепить роль",()=>{ if(Selected!=null) Apply?.Invoke(Phase.SelectedIndex,Selected.Key); },true);
            Auto=Button("Вернуть тренеру",()=>{ Apply?.Invoke(Phase.SelectedIndex,null); if(!IsDisposed && career!=null) Reload(null); });
            controls=Row(Phase,Pin,Auto);
            controls.BackColor=Color.White;
            controls.Controls.Add(Label("Действует со следующего матча",9));
            status.Dock=reason.Dock=DockStyle.Top;
            status.Padding=new Padding(13,7,10,3);reason.Padding=new Padding(13,3,10,7);
            status.ForeColor=Mint;
            Choices.Columns.Add("Роль",210);Choices.Columns.Add("Оценка",80);
            Choices.Columns.Add("Нагрузка",110);
            Choices.SmallImageList=new ImageList { ImageSize=new Size(1,30) };
            Disposed+=(s,e)=>Choices.SmallImageList?.Dispose();
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,42));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,58));
            table.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            notes=new[]{title,play,key,second,partner,caution};
            title.ForeColor=Blue;key.ForeColor=Mint;caution.ForeColor=Color.FromArgb(148,68,19);
            for(int i=notes.Length-1;i>=0;i--)
            {
                var label=notes[i]; label.Dock=DockStyle.Top;
                label.Padding=new Padding(13,i==0?11:5,12,6);
                reading.Controls.Add(label);
            }
            table.Controls.Add(Choices,0,0);table.Controls.Add(reading,1,0);
            Controls.Add(table);Controls.Add(reason);Controls.Add(status);Controls.Add(controls);
            SizeChanged+=(s,e)=>Wrap();
            reading.ClientSizeChanged+=(s,e)=>Wrap();
            Choices.ClientSizeChanged+=(s,e)=>Wrap();
            Choices.SelectedIndexChanged+=(s,e)=>{if(!updating) Describe();};
            Phase.SelectedIndexChanged+=(s,e)=>{if(!updating && career!=null) Reload(null);};
        }

        void Wrap()
        {
            int w=Math.Max(220,ClientSize.Width-10);
            status.MaximumSize=reason.MaximumSize=new Size(w,0);
            foreach(var l in notes)l.MaximumSize=new Size(Math.Max(160,reading.ClientSize.Width-8),0);
            if(Choices.Columns.Count<3) return;
            int width=Choices.ClientSize.Width-SystemInformation.VerticalScrollBarWidth-4;
            int h=Math.Max(16,Font.Height);
            Choices.Columns[2].Width=width>=19*h?6*h:0;
            Choices.Columns[1].Width=4*h;
            Choices.Columns[0].Width=Math.Max(9*h,width-Choices.Columns[1].Width-Choices.Columns[2].Width);
        }

        internal void Refresh42(Career game,Player p,CardInfo view)
        {
            string before=player==p && club==game.Club ? Selected?.Key:null;
            career=game;player=p;card=view;club=game.Club;
            Reload(before);
        }

        void Reload(string keep)
        {
            bool own=player.Team==club && !player.Retired;
            bool can=own && career.CanOrder42(player);
            controls.Visible=can;
            var phase=Phase.SelectedIndex;
            var plan=can ? career.Decision42(player,phase) : null;
            var options=Tactic42.For(player.Position).Select(r=>new { Role=r,Band=Visible31.RoleBand(card,r.Grade) })
                .OrderByDescending(x=>x.Band==null?-1:(x.Band[0]+50)/100+(x.Band[1]+50)/100).ToArray();
            if(plan!=null)
            {
                status.Text=plan.Unit+"    /    "+plan.Current.Name+"    ·    "+(plan.Pinned?"закреплено менеджером":"выбор тренера");
                reason.Text="Штаб рекомендует «"+plan.Advice.Name+"» ("+Visible31.Display(Visible31.RoleBand(card,plan.Advice.Grade))+"). "+plan.Reason;
            }
            else
            {
                status.Text=own ? "Пригодность по оценке штаба" : "Пригодность по открытым данным    /    "+card.Observed;
                reason.Text=own ? "Назначение доступно в основном составе одиночной карьеры." :
                    (options.Any(x=>x.Band!=null)?"Учтены только доступные интервалы навыков. Задания чужого штаба закрыты.":
                    "Для оценки нужен отчёт скаута. Ниже описаны возможные задания для этого амплуа.");
            }
            updating=true;Choices.BeginUpdate();
            try
            {
                Choices.Items.Clear();
                foreach(var option in options)
                {
                    var r=option.Role;
                    var item=new ListViewItem(new[]{r.Title,Visible31.Display(option.Band),r.LoadText}) {
                        Tag=r,ToolTipText=r.Name+" · "+r.Task,BackColor=Choices.Items.Count%2==0?Color.White:Paper };
                    if(plan?.Current==r) {item.ForeColor=Mint;item.BackColor=Color.FromArgb(224,244,238);}
                    Choices.Items.Add(item);
                }
                var pick=Choices.Items.Cast<ListViewItem>().FirstOrDefault(i=>((Tactic42)i.Tag).Key==(keep??plan?.Current.Key))??Choices.Items[0];
                pick.Selected=true;pick.Focused=true;
            }
            finally { Choices.EndUpdate();updating=false; }
            Auto.Enabled=plan?.Pinned==true;
            Describe();Wrap();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if(Visible && card!=null) { Describe();Wrap(); }
        }

        void Describe()
        {
            var r=Selected;
            Pin.Enabled=r!=null && player!=null && r.Key!=player.Order42(Phase.SelectedIndex);
            if(r==null || card==null)return;
            reading.AutoScrollPosition=Point.Empty;
            title.Text=r.Name+"    ·    "+Visible31.Display(Visible31.RoleBand(card,r.Grade));
            play.Text=r.Task;
            var defs=Skills31.For(r.Grade.Goalie);
            var factors=r.Grade.FactorsV2.Select(pair=>{
                var d=defs[pair.Key];
                return d.Name+" "+card.Skills[d.Key]+" ("+pair.Value+"%)";
            }).ToArray();
            key.Text="Ключевые навыки\r\n"+string.Join("   ·   ",factors.Take(3));
            second.Text="Дополнительно\r\n"+string.Join("   ·   ",factors.Skip(3));
            partner.Text="Партнёры    /    "+r.Link;
            caution.Text="Нагрузка "+r.LoadText+". "+r.Cost;
        }
    }

    internal sealed partial class SkillWindow31
    {
        internal TacticalDesk42 Tactical;
        internal void InstallTactics42(Action<int,string> apply)
        {
            Tactical=new TacticalDesk42 { Apply=apply };
            var tab=new TabPage("Тактические роли") { BackColor=Paper, Name="TacticalTab42" };
            tab.Controls.Add(Tactical);
            pages.TabPages.Add(tab);
        }
        internal void ShowTactics42(int phase)
        {
            Tactical.Phase.SelectedIndex=phase;
            pages.SelectedTab=(TabPage)Tactical.Parent;
        }
    }

    internal partial class Office
    {
        void OpenTactics42(Player p,int phase=0)
        {
            if(p==null) {lineReply.Text="Сначала выберите хоккеиста в заявке.";return;}
            var opened=Desks.OfType<SkillWindow31>().FirstOrDefault(f=>f.Tag as string==p.Id);
            if(opened==null)
            {
                OpenAttributes(p);
                opened=Desks.OfType<SkillWindow31>().LastOrDefault(f=>f.Tag as string==p.Id);
            }
            if(opened==null)return;
            if(opened.WindowState==FormWindowState.Minimized) opened.WindowState=FormWindowState.Normal;
            opened.ShowTactics42(phase);opened.Activate();
        }
    }
}
