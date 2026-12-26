using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal partial class Office
    {
        readonly TabPage home28=new TabPage("Офис"),squad28=new TabPage("Мой состав"),market28=new TabPage("Рынок");
        ClubHome28 desk28;
        Squad28 team28;
        Font compact28;
        bool Adaptive28=>pages.SelectedTab==home28 || pages.SelectedTab==squad28;

        void BuildOffice28()
        {
            desk28=new ClubHome28(ClubCalendar21,()=>pages.SelectedTab=squad28,()=>pages.SelectedTab=tactics,
                ()=>{
                    if(!Running14 && !FocusDesk("Задачи менеджера  ·  HockeyOffice"))
                        ManagerUi26.All(this,game.Agenda26,Jump26);
                },()=>decisions.PerformClick(),Jump26,i=>Jump26(new AgendaItem26{Route="mail",Mail=i}));
            home28.Controls.Add(desk28);

            void Profile(){var p=SelectedFrom(roster);if(p!=null)OpenProfile(p);}
            void Actions()
            {
                var p=SelectedFrom(roster);
                if(p!=null)ShowActions42(tradeButton82,new Point(0,tradeButton82.Height),p.Id);
            }
            team28=new Squad28((SortableTable)roster,positionFilter,healthy21,rosterNote,Profile,Actions,
                ClubSections28,()=>OpenAttributes(SelectedFrom(roster)));
            tradeButton82=team28.Actions;
            squad28.Controls.Add(team28);
            var facts=new Panel{AutoScroll=true,BackColor=ClubUi.Paper};
            rosterCard.AutoSize=true;
            rosterCard.Location=new Point(4,4);
            facts.Controls.Add(rosterCard);
            team28.Controls.AddRange(new Control[]{facts,portrait,rosterMap});
            portrait.Paint+=(s,e)=>{
                if(portrait.Image==null && portrait.Tag!=null)
                    TextRenderer.DrawText(e.Graphics,"Нет фото",portrait.Font,portrait.ClientRectangle,Color.SlateGray,
                        TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
            };
            team28.SideLayout=r=>{
                bool open=r.Width>0;
                facts.Visible=portrait.Visible=rosterMap.Visible=open;
                if(!open)return;
                int photo=Math.Min(96,Math.Max(70,r.Width-314));
                int map=Math.Max(285,r.Width-photo-5);
                bool showPhoto=map+photo+5<=r.Width;
                if(!showPhoto)map=r.Width;
                portrait.Visible=showPhoto;
                int h=Math.Min(Math.Max(128,(int)(map*.45)),Math.Max(125,r.Height-95));
                rosterMap.SetBounds(r.X,r.Y,map,h);
                portrait.SetBounds(r.Right-photo,r.Y,photo,photo);
                facts.SetBounds(r.X,r.Y+h+4,r.Width,Math.Max(60,r.Height-h-4));
                rosterCard.MaximumSize=new Size(Math.Max(60,r.Width-SystemInformation.VerticalScrollBarWidth-10),0);
            };
            team28.ColumnsChanged=i=>TrackTable41(roster,"squad28-"+i,true);
            team28.FitColumns=scale=>{
                if(tables41.TryGetValue(roster,out var g))ApplyWidths41(g,scale);
            };
            team28.SelectionChanged=()=>{if(!refreshing)ShowRosterCard();};
            team28.Fit();
            Disposed+=(s,e)=>compact28?.Dispose();
        }

        void FillSquad28(MatchSelection squad)
        {
            desk28.Brief=game.Brief28(squad);
            team28.Populate(game.Players.Where(x=>game.OwnNow27(x))
                .Select(p=>((object)p,SquadLine28.From(game,p,squad))),Nhl82.Is(game.Club),lastClub!=game.Club);
        }

        void RefreshHome28(Fixture f)
        {
            string match=f==null?"Матч пока не назначен":Hockey.Clubs[f.Home]+"   —   "+Hockey.Clubs[f.Away];
            string date=f==null?"Календарь клуба":
                "Ближайший матч    ·    "+(f.Day==game.Day?"Сегодня":game.DateOf(f.Day))+
                (f.Home==game.Club?"    ·    Дома":"    ·    В гостях");
            var roster28=game.Players.Where(x=>game.OwnNow27(x)).ToArray();
            int fit=roster28.Count(x=>x.ReturnDay<=game.Day);
            desk28.Schedule(match,date,"К игре готовы "+fit+" из "+roster28.Length+
                "     ·     Вратари "+roster28.Count(x=>x.Position=="Вратарь" && x.ReturnDay<=game.Day)+
                "     ·     Главный тренер   "+game.HeadName(game.Club));
        }

        void RefreshHomeMail28(int unread)
        {
            desk28.Messages(unread,game.Inbox.Select((m,i)=>new{m,i}).OrderBy(x=>x.m.Seen)
                .ThenByDescending(x=>x.m.Day).ThenByDescending(x=>x.i).Take(3)
                .Select(x=>new Letter{Index=x.i,Day=x.m.Day,Subject=x.m.Subject,From=x.m.Sender,Read=x.m.Seen}).ToArray());
        }

        void ClubSections28()
        {
            if(game==null || Running14)return;
            var menu=new ContextMenuStrip{Font=team28.Font,ShowImageMargin=false,Name="ClubSections28"};
            var career=game;
            void Add(string caption,Action open)
            {
                menu.Items.Add(caption,null,(s,e)=>{if(game==career && !Running14)open();});
            }
            bool nhl=Nhl82.Is(game.Club);
            if(nhl)
            {
                Add("Заявка НХЛ",OpenCap82);
                if(game.Draft84!=null)Add("Драфт и права НХЛ",OpenDraft);
                Add("Обмены НХЛ",()=>OpenTrade82());
            }
            else
            {
                Add("Академия",()=>OpenAcademy41());
                Add("Выпускники школы",OpenDraft);
            }
            Add(nhl?"Резерв и лимиты":"ВХЛ и резерв",()=>OpenFarm());
            Add("Центр скаутинга",OpenScoutHubV2);
            menu.Items.Add(new ToolStripSeparator());
            Add("Динамика сезона",()=>OpenProgress());
            Add("Физическая форма",()=>OpenProgress(true));
            Add(game.HasNhl82?"Статистика лиг":"База КХЛ",()=>{
                if(game.HasNhl82){Overview24();return;}
                string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"KHL_2026-08-01_research.json");
                if(!File.Exists(path))Desk14.Note(this,"Распакуйте файл базы рядом с приложением.","База КХЛ");
                else ShowDesk(new ResearchBook(path));
            });
            menu.Closed+=(s,e)=>{if(IsHandleCreated && !IsDisposed)BeginInvoke(new Action(menu.Dispose));else menu.Dispose();};
            menu.Show(team28.Club,0,team28.Club.Height);
        }

        // These two pages flow within the available client area. Keep old saved
        // layouts, button identifiers and scaling of other pages independent.
        void FitOffice28(float dpi,float scale)
        {
            if(Adaptive28)
            {
                int w=Math.Max(740,viewport.ClientSize.Width),h=Math.Max(342,viewport.ClientSize.Height);
                pages.SetBounds(8,0,w-16,h-4);
                float point=10f*Math.Min(scale,Math.Max(.9f,(w-32)/960f))/dpi;
                if(compact28==null || Math.Abs(compact28.Size-point)>.02)
                {
                    var previous=compact28;
                    compact28=new Font("Segoe UI",point);
                    team28.Font=desk28.Font=compact28;
                    previous?.Dispose();
                }
            }
            desk28.Fit();
            team28.Fit();
        }
    }
}
