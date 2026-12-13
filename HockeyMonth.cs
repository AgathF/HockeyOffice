using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    public partial class Career {public bool MonthCalendar;}
    internal sealed class HockeyMonth:Panel
    {
        readonly Career c;
        readonly Label title=new Label{AutoSize=false,Width=198,Height=31,TextAlign=ContentAlignment.MiddleCenter};
        readonly Label details=new Label{Dock=DockStyle.Bottom,Height=43,Padding=new Padding(6),AutoEllipsis=true,BackColor=Color.AliceBlue};
        readonly FlowLayoutPanel strip=new FlowLayoutPanel{Height=40,Dock=DockStyle.Top};
        readonly ToolTip hint=new ToolTip{AutoPopDelay=20000};
        readonly Button prev=new Button{Text="◀",Width=42,Height=30},next=new Button{Text="▶",Width=42,Height=30};
        readonly Dictionary<int,List<string>> dates=new Dictionary<int,List<string>>();
        readonly Dictionary<int,int> rivals=new Dictionary<int,int>();
        readonly Dictionary<int,string> games=new Dictionary<int,string>();
        readonly Dictionary<int,Rectangle> cells=new Dictionary<int,Rectangle>();
        readonly CultureInfo ru=CultureInfo.GetCultureInfo("ru-RU");
        static readonly string[] Codes={"СКА","СЕВ","ЛОК","АКБ","АВГ","АВТ","АДМ","АМР","БАР","ДМН","ДМС","ЛАД","ММГ","НХК","СЮ","СИБ","СОЧ","СПР","ТОР","ТРК","ЦСК","ШХД"};
        static readonly Color Navy=Color.FromArgb(22,62,85),Blue=Color.FromArgb(11,108,143),Red=Color.FromArgb(168,55,47);
        static readonly int[] Colors={0x14479a,0x35312d,0xc93241,0x00715b,0x28272b,0xb61d30,0x143459,0x114579,0x0676b6,0x2989bf,0x124091,0x1d408d,0x1d3655,0x194783,0x128049,0x114883,0x15344a,0xd0222a,0x0c3673,0x23252a,0xbf202b,0x9b232b};
        int season,chosen,hover=-1;
        DateTime first;
        internal Action<int> PickDay,ShowGames;
        internal int Days{get{return cells.Count;}}
        internal HockeyMonth(Career career){
            c=career;DoubleBuffered=ResizeRedraw=true;BackColor=Color.White;
            var reset=new Button{Text="Текущий месяц",AutoSize=true};
            strip.Controls.AddRange(new Control[]{prev,title,next,reset});
            Controls.Add(strip);Controls.Add(details);
            prev.Click+=(s,e)=>MoveMonth(-1);next.Click+=(s,e)=>MoveMonth(1);
            reset.Click+=(s,e)=>{chosen=c.Day;first=new DateTime(c.Date.Year,c.Date.Month,1);RenderMonth();};
        }
        void Add(int day,string note){
            if(!dates.ContainsKey(day))dates[day]=new List<string>();dates[day].Add(note);
        }
        internal void RefreshMonth(int year,int team,List<int[]> fixtures,Dictionary<string,PeriodGame> results){
            dates.Clear();rivals.Clear();games.Clear();
            if(year!=season){
                season=year;first=year==c.SeasonYear?new DateTime(c.Date.Year,c.Date.Month,1):new DateTime(year,8,1);
                chosen=year==c.SeasonYear?c.Day:(first-Fixture.Start).Days;
            }
            foreach(var x in fixtures.Where(v=>team<0||v[1]==team||v[2]==team)){
                int d=x[0];PeriodGame m;results.TryGetValue(d+"|"+x[1]+"|"+x[2],out m);
                string score=m==null?"":m.Score[0]+":"+m.Score[1]+(m.Shootout?" Б":m.OvertimeSeconds>0?" ОТ":"");
                Add(d,Hockey.Clubs[x[1]]+" — "+Hockey.Clubs[x[2]]+" "+score+(x[3]>1?" · "+Career.StageName(x[3]):""));
                if(team>=0){rivals[d]=x[1]==team?x[2]:x[1];games[d]=(x[1]==team?"Д":"В")+(m==null?(x[3]>1?" ПО":""):" "+score);}
                else games[d]=dates[d].Count+" игр";
            }
            int start=Career.August(year);
            Add(start,"Старт сезона");Add(start+7,"Сборы");Add(start+24,"Абонементы");Add(start+25,"Срок аренды");
            if(team==c.Club&&year==c.SeasonYear){
                if(c.DraftYear!=year)Add(start,"Открыт драфт новичков");
                var b=c.Accounts[team];if(b.Work>=0)Add(b.Completion,"Готов объект");
                foreach(var deal in c.StaffDeals.Where(x=>x.Club==team))Add(deal.Until,"Конец контракта • "+deal.Name);
                foreach(var p in c.Players.Where(x=>x.Team==team&&x.ReturnDay>c.Day))Add(p.ReturnDay,"Допуск • "+p.Name);
                foreach(var report in c.Reports.Where(x=>x.ReadyDay>c.Day))Add(report.ReadyDay,"Отчёт скаута");
            }
            RenderMonth();
        }
        internal void MoveMonth(int offset){
            var n=first.AddMonths(offset);if(n<new DateTime(season,8,1)||n>=new DateTime(season+1,8,1))return;
            first=n;chosen=(n-Fixture.Start).Days;RenderMonth();
        }
        void RenderMonth(){
            title.Text=ru.TextInfo.ToTitleCase(first.ToString("MMMM yyyy",ru));
            prev.Enabled=first.Month!=8;next.Enabled=first.Month!=7;strip.Controls[3].Enabled=c.SeasonYear==season;
            details.Text=Info(chosen);hover=-1;hint.SetToolTip(this,"");Invalidate();
        }
        string Info(int day){return c.DateOf(day)+"   •   "+(dates.ContainsKey(day)?string.Join("    /    ",dates[day]):"Нет событий")+"      •   Выберите дату для подробностей";}
        static void Print(Graphics g,string value,Font font,Rectangle r,Color color){
            if(r.Width>1&&r.Height>1)TextRenderer.DrawText(g,value,font,r,color,TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix);
        }
        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e);cells.Clear();if(season==0)return;
            var g=e.Graphics;int y=strip.Bottom+25,w=ClientSize.Width,h=details.Top-y;
            if(h<90)return;
            int shift=((int)first.DayOfWeek+6)%7,total=DateTime.DaysInMonth(first.Year,first.Month),rows=(shift+total+6)/7;
            using(var badge=new Font("Segoe UI",8,FontStyle.Bold))
            using(var ink=new SolidBrush(Navy)){
                g.FillRectangle(ink,0,y-25,w,25);
                for(int j=0;j<7;j++)Print(g,new[]{"ПН","ВТ","СР","ЧТ","ПТ","СБ","ВС"}[j],badge,new Rectangle(w*j/7+6,y-25,w/7-8,25),Color.White);
                for(int n=0;n<total;n++){
                    int d=(first-Fixture.Start).Days+n,k=shift+n,x=k%7,row=k/7;
                    var r=new Rectangle(w*x/7,y+row*h/rows,w*(x+1)/7-w*x/7-1,(row+1)*h/rows-row*h/rows-1);
                    cells[d]=r;bool match=games.ContainsKey(d),rival=rivals.ContainsKey(d);
                    g.FillRectangle(d==c.Day?Brushes.PaleTurquoise:d==chosen?Brushes.LightCyan:match?Brushes.AliceBlue:x>=5?Brushes.WhiteSmoke:Brushes.White,r);
                    g.DrawRectangle(d==chosen?Pens.Teal:Pens.Gainsboro,r);
                    Print(g,(n+1).ToString(),badge,new Rectangle(r.X+4,r.Y+1,22,18),Navy);
                    if(rival){
                        int id=rivals[d],left=r.Right-48,top=r.Top+2;
                        using(var fill=new SolidBrush(Color.FromArgb(Colors[id]|unchecked((int)0xff000000)))){
                            g.FillPolygon(fill,new[]{new Point(left,top),new Point(left+44,top),new Point(left+41,top+17),new Point(left+22,top+23),new Point(left+3,top+17)});
                        }
                        Print(g,Codes[id],badge,new Rectangle(left+9,top,34,17),Color.White);
                        bool home=games[d].StartsWith("Д");
                        string place=(home?"Дома":"Выезд")+games[d].Substring(1);
                        if(r.Height>=59)Print(g,Hockey.Clubs[id],badge,new Rectangle(r.X+5,r.Y+26,r.Width-9,16),Navy);
                        Print(g,place,badge,new Rectangle(r.X+5,r.Height>=59?r.Y+42:r.Y+23,r.Width-9,r.Height>=59?r.Height-43:r.Height-24),home?Blue:Red);
                    }
                    else if(match)Print(g,games[d],badge,new Rectangle(r.X+4,r.Y+18,r.Width-7,r.Height-19),Blue);
                    if(dates.ContainsKey(d)&&(!match||rival&&dates[d].Count>1)){
                        if(match||r.Height<36)g.FillEllipse(Brushes.Goldenrod,r.X+26,r.Y+5,8,8);
                        else Print(g,dates[d][0]+(dates[d].Count>1?" +"+(dates[d].Count-1):""),badge,new Rectangle(r.X+4,r.Y+18,r.Width-6,r.Height-20),Red);
                    }
                }
            }
        }
        int At(Point where){foreach(var entry in cells)if(entry.Value.Contains(where))return entry.Key;return -1;}
        protected override void OnMouseMove(MouseEventArgs e){
            base.OnMouseMove(e);int day=At(e.Location);
            if(day!=hover){hover=day;hint.SetToolTip(this,day<0?"":Info(day));}
        }
        protected override void OnMouseClick(MouseEventArgs e){
            base.OnMouseClick(e);int d=At(e.Location);if(d<0)return;chosen=d;details.Text=Info(d);
            if(PickDay!=null)PickDay(d);Invalidate();
        }
        protected override void OnMouseDoubleClick(MouseEventArgs e){
            base.OnMouseDoubleClick(e);int d=At(e.Location);if(d>=0&&ShowGames!=null)ShowGames(d);
        }
        protected override void Dispose(bool disposing){if(disposing)hint.Dispose();base.Dispose(disposing);}
    }
}
