using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using static HockeyOffice.Squad28;

namespace HockeyOffice
{
    public partial class Career
    {
        // Informational links only. They never enter the queue of pending decisions.
        internal AgendaItem26[] Brief28(MatchSelection s)
        {
            var plan=Active65 && !Nhl82.Is(Club)?Calendar18(Club):null;
            long free=plan?.Free??Forecast41(Club).Free;
            long reserve=plan?.Reserve??Reserve(Club)*1000000L;
            int tracking=Reports.Count(r=>r.ReadyDay>Day && Projection.PrivateReport9(this,r));
            AgendaItem26 Link(string route,string area,string button,string text)=>
                new AgendaItem26{Route=route,Notice=true,When=area,Button=button,Title=text,Detail=text};
            return new[]{
                Link("lines","Заявка на матч","Открыть звенья","Нападающие  "+s.Forwards.Length+
                    "     ·     Защитники  "+s.Defenders.Length+"     ·     Вратари  "+s.Keepers.Length),
                Link("budget","Бюджет клуба","К финансам","Доступно  "+ClubMoney86.Amount(Club,free)+
                     "     ·     Нужный резерв  "+ClubMoney86.Amount(Club,reserve)),
                Link("scouts","Скаутинг","К наблюдениям","В работе  "+tracking+
                    "     ·     В избранном  "+Favorites26.Count)
            };
        }
    }

    internal sealed class ClubHome28 : Panel
    {
        internal AgendaItem26[] Brief=Array.Empty<AgendaItem26>();
        internal readonly Button[] Tasks=new Button[3],Mail=new Button[3];
        internal readonly Button All,Inbox,Squad,Lines,Match;
        readonly Label taskTitle=Label28("Дела клуба"),mailTitle=Label28("Входящие");
        readonly Label noTasks=Label28("Все решения приняты"),noMail=Label28("Новых писем нет");
        readonly Label summary=Label28("");
        readonly ToolTip tips=new ToolTip{InitialDelay=850,ReshowDelay=500};
        string fixture="",when="";
        Font heading;
        bool laying;

        internal ClubHome28(Action calendar,Action squad,Action lines,Action all,Action inbox,
            Action<AgendaItem26> jump,Action<int> letter)
        {
            Dock=DockStyle.Fill;
            BackColor=Color.White;
            Match=Button28("",calendar);
            Match.BackColor=ClubUi.Ink;
            Match.Paint+=(s,e)=>{
                var area=Match.ClientRectangle;
                int gap=Math.Max(10,Font.Height);
                var flags=TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter;
                int y=(area.Height-(heading??Font).Height-Font.Height-5)/2;
                TextRenderer.DrawText(e.Graphics,when,Font,new Rectangle(gap,y,area.Width-2*gap,Font.Height+2),
                    Color.FromArgb(147,232,218),flags);
                TextRenderer.DrawText(e.Graphics,fixture,heading??Font,new Rectangle(gap,y+Font.Height+4,
                    area.Width-2*gap,(heading??Font).Height+2),Color.White,flags);
            };
            Squad=Button28("Мой состав",squad,true);
            Lines=Button28("Звенья",lines);
            All=Button28("Все задачи",all);
            Inbox=Button28("Все письма",inbox);
            for(int i=0;i<3;i++)
            {
                int index=i;
                Tasks[i]=Entry(()=>{if(Tasks[index].Tag is AgendaItem26 item)jump(item);});
                Mail[i]=Entry(()=>{if(Mail[index].Tag is int id)letter(id);});
            }
            Controls.AddRange(new Control[]{Match,Squad,Lines,taskTitle,mailTitle,All,Inbox,noTasks,noMail,summary});
            Controls.AddRange(Tasks);Controls.AddRange(Mail);
            summary.BackColor=ClubUi.Paper;
            summary.Padding=new Padding(12,0,8,0);
            noTasks.ForeColor=noMail.ForeColor=Color.FromArgb(74,105,124);
            SizeChanged+=(s,e)=>Fit();
            FontChanged+=(s,e)=>Fit();
        }

        Button Entry(Action action)
        {
            var b=Button28("",action);
            b.Paint+=(s,e)=>{
                if(b.AccessibleName==null)return;
                int pad=Math.Max(8,b.Font.Height/2);
                var text=b.AccessibleName.Split(new[]{'\n'},2);
                var flags=TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.VerticalCenter;
                int y=Math.Max(1,(b.Height-2*b.Font.Height-2)/2);
                TextRenderer.DrawText(e.Graphics,text[0],b.Font,new Rectangle(pad,y,b.Width-2*pad,b.Font.Height),
                    b.ForeColor,flags);
                if(text.Length==2)TextRenderer.DrawText(e.Graphics,text[1],b.Font,
                    new Rectangle(pad,y+b.Font.Height+1,b.Width-2*pad,b.Font.Height),ClubUi.Ink,flags);
            };
            return b;
        }

        internal void Schedule(string title,string date,string status)
        {
            fixture=title;when=date;summary.Text=status;
            Match.AccessibleName=date+" · "+title;
            tips.SetToolTip(Match,Match.AccessibleName+" · Открыть календарь");
            Match.Invalidate();
        }

        void Set(Button b,object tag,string label,string title,string hint,bool alert,bool calm)
        {
            b.Tag=tag;
            b.Visible=tag!=null;
            b.AccessibleName=label+"\n"+title;
            b.AccessibleDescription=hint;
            tips.SetToolTip(b,hint);
            b.ForeColor=alert?Color.FromArgb(156,66,8):calm?Color.FromArgb(75,101,123):ClubUi.Mint;
            b.BackColor=alert?Color.FromArgb(255,239,219):calm?ClubUi.Paper:Color.FromArgb(225,245,241);
            b.Invalidate();
        }

        internal void Agenda(AgendaItem26[] entries)
        {
            int due=entries.Count(t=>!t.Notice);
            taskTitle.Text=due>0?"К решению · "+due:entries.Length>0?"Дела клуба":"Обзор клуба";
            if(entries.Length==0)entries=Brief;
            noTasks.Visible=entries.Length==0;
            for(int i=0;i<Tasks.Length;i++)
            {
                var t=entries.ElementAtOrDefault(i);
                Set(Tasks[i],t,t==null?"":t.When+"    ·    "+t.Button,t?.Title,t?.Detail,t!=null && t.Today && !t.Notice,t?.Notice==true);
            }
        }

        internal void Messages(int unread,Letter[] recent)
        {
            mailTitle.Text=unread==0?"Входящие":"Входящие · "+unread;
            noMail.Visible=recent.Length==0;
            for(int i=0;i<Mail.Length;i++)
            {
                var m=recent.ElementAtOrDefault(i);
                Set(Mail[i],m?.Index,m==null?"":(m.Read?"":"●  ")+ClubUi.Date(m.Day).Substring(0,5)+"    ·    "+m.From,
                    m?.Subject,m?.Subject,false,m==null || m.Read);
            }
        }

        internal void Fit()
        {
            if(laying || Match==null || Width<350 || Height<160)return;
            laying=true;
            try
            {
                int w=ClientSize.Width,h=ClientSize.Height;
                double u=Math.Min(w/966.0,Font.Height/18.0);
                int pad=Math.Max(8,(int)(16*u)),gap=Math.Max(4,pad/2);
                int bar=Math.Max(Font.Height+9,(int)(34*u));
                int hero=Math.Max(2*bar+gap,Math.Min(6*Font.Height,h/4));
                int left=(w-3*pad)/2,right=2*pad+left;
                if(heading==null || Math.Abs(heading.Size-Font.Size*1.35f)>.02)
                {
                    var previous=heading;
                    taskTitle.Font=mailTitle.Font=heading=new Font(Font.FontFamily,Font.Size*1.35f,FontStyle.Bold);
                    previous?.Dispose();
                }
                int tools=Math.Min(w/3,(int)(174*u));
                Match.SetBounds(pad,pad,w-2*pad-tools-gap,hero);
                Squad.SetBounds(w-pad-tools,pad,tools,(hero-gap)/2);
                Lines.SetBounds(Squad.Left,Squad.Bottom+gap,tools,Match.Bottom-Squad.Bottom-gap);
                int y=Match.Bottom+pad;
                void Head(Label l,Button b,int x)
                {
                    int width=Math.Max(106,(int)(132*u));
                    l.SetBounds(x,y,left-width-gap,bar);
                    b.SetBounds(x+left-width,y,width,bar);
                }
                Head(taskTitle,All,pad);Head(mailTitle,Inbox,right);
                y+=bar+gap;
                int available=h-y-pad;
                bool footer=available>=3*(2*Font.Height+gap+6)+bar;
                summary.Visible=footer;
                int height=Math.Max(2*Font.Height+4,(available-(footer?bar+gap:0)-2*gap)/3);
                summary.SetBounds(pad,h-pad-bar,w-2*pad,bar);
                noTasks.SetBounds(pad,y,left,height);
                noMail.SetBounds(right,y,left,height);
                for(int i=0;i<3;i++)
                {
                    Tasks[i].SetBounds(pad,y,left,height);
                    Mail[i].SetBounds(right,y,left,height);
                    y+=height+gap;
                }
            }
            finally{laying=false;}
        }

        protected override void Dispose(bool disposing)
        {
            if(disposing){tips.Dispose();heading?.Dispose();}
            base.Dispose(disposing);
        }
    }
}
