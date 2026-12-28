using System;
using System.Drawing;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using static HockeyOffice.ClubUi;

namespace HockeyOffice
{
    internal sealed partial class PlayerRow
    {
        public string Country64;
        internal string DisplayName9 => Id==Mammoth9.Id ? Mammoth9.Name(false) : Name;
    }

    internal sealed partial class CoopDesk
    {
        internal readonly PositionMap RosterIce31=new PositionMap { Stacked=true };
        readonly Label hand31=ClubUi.Label("",10,true);
        Form openCard31;
        SkillWindow31 comparison31;

        void AttachIce31(TabPage page)
        {
            var strip=new Panel { Dock=DockStyle.Right, BackColor=Color.White, Width=225 };
            strip.Controls.Add(RosterIce31);strip.Controls.Add(hand31);
            page.Controls.Add(strip);
            strip.Resize+=(s,e)=>{
                int w=Math.Min(248,Math.Max(150,(strip.Height-160)*100/143));
                hand31.MaximumSize=new Size(w-4,0);
                strip.Width=w+12;
                RosterIce31.SetBounds(6,5,w,(int)(w*1.43));
                hand31.Location=new Point(8,RosterIce31.Bottom+3);
                strip.AutoScroll=true;
            };
            roster.SelectedIndexChanged+=(s,e)=>Selected31();
            roster.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter) { e.Handled=true; Card(); }};
        }
        void Selected31()
        {
            var p=Selected(roster) as PlayerRow;
            if(p==null || State==null || offline)
            {
                RosterIce31.ClearProfile();hand31.Text="";return;
            }
            string row;
            if(!State.Ice.TryGetValue(p.Id,out row) || row==null || row.Length!=7) row="???????";
            var card=new CardInfo { Hand=row[6].ToString() };
            for(int i=0;i<6;i++)card.Positions.Add(Skills31.Slots[i],row[i].ToString());
            RosterIce31.SetVisible(card,p.Position);
            hand31.Text=Visible31.Hand(card,p.Position=="Вратарь")+
                (string.IsNullOrEmpty(p.Country64)?"":"\r\nДля вашего клуба\r\n"+p.Country64);
        }
        void ClearViews31()
        {
            RosterIce31.ClearProfile();hand31.Text="";
            if(openCard31!=null && !openCard31.IsDisposed)openCard31.Close();
            if(comparison31!=null && !comparison31.IsDisposed)comparison31.Close();
            openCard31=null;comparison31=null;
            State?.Ice.Clear();
        }
        void Compare31(string id,CardInfo[] cards,WatchColumn36[] watch)
        {
            var p=Person23(id);
            if(p==null || !cards.Any(x=>x.Id==id))return;
            var second=cards.FirstOrDefault(x=>x.Id!=id);
            bool reuse=comparison31!=null && !comparison31.IsDisposed && comparison31.Tag as string==id &&
                comparison31.Home==State.Club;
            if(!reuse)comparison31?.Close();
            var reviewed=State;
            var f=reuse?comparison31:new SkillWindow31(p,key=>{
                    if(!offline && !Busy && State?.Club==reviewed.Club)
                        Send23(Order.Make(reviewed,"focus",id).Focus344(key));
                },
                seasons:()=>Fetch(new Query { Kind="seasons51",Target=id })){Tag=id};
            f.Candidates36=People23;
            f.Shortlist36=watch;
            f.Preview36=key=>watch?.FirstOrDefault(w=>w.Card.Id==key)?.Card;
            f.Watched36=new HashSet<string>(State.Sport.Watched,StringComparer.Ordinal);
            f.Select36=key=>{
                if(!offline && !Busy && State?.Club==f.Home)
                    Fetch(new Query{Kind="compareList36",Target=id,Candidate36=key});
            };
            var people=second==null?new[]{p}:new[]{p,Person23(second.Id)}.Where(x=>x!=null).ToArray();
            SportPresentation231.Compare(f,State.Club,people,cards,()=>Scout23(p),p.Actions.HasFlag(PlayerOptions231.Scout),
                State.Sport.Reports.Any(r=>r.Player==p.Id)?"Скаутинг":"Назначить скаута");
            if(second!=null && people.Length==2)f.Compare(second.Id);
            if(reuse){f.Activate();return;}
            comparison31=f; f.FormClosed+=(s,e)=>comparison31=null;
            f.Show(this);
        }
        void Display31(PlayerRow p,CardInfo x)
        {
            openCard31?.Close();
            bool goalie=p.Position=="Вратарь";
            var f=new Form();
            Style(f,"Карточка игрока",1020,682);
            f.MinimumSize=new Size(440,330);
            var text=TextArea();
            var view=new ProfilePositions(text,p.Id);
            view.Map.SetVisible(x,p.Position);
            string heading=p.DisplayName9+"    /    "+Rating82(p)+"\r\n"+(p.Group36??Team(p.Team))+"\r\n"+p.Position+"   ·   "+
                (x.AgeText344??SkillGuideV2.AgeText(p.Age))+"\r\n"+SkillGuideV2.Positions(x)+"   ·   "+Visible31.Hand(x,goalie);
            view.Present(heading,heading+"\r\n"+(string.IsNullOrEmpty(x.CountryNote)?"":TesterView21.Country(x.CountryNote)+"\r\n")+
                SkillGuideV2.Digest(x,goalie)+"\r\n"+SportPresentation231.Summary(x));
            var more=ClubUi.Button("Характеристики и сравнение",()=>Fetch(new Query { Kind="compare",Target=p.Id }),true);
            var price=new Button{Text="Цена и контракт",AutoSize=true,FlatStyle=FlatStyle.Flat};
            SportPresentation231.BindContract(price,text);
            var tools=Row(more,ClubUi.Button("Архив в отдельном окне",()=>Fetch(new Query { Kind="seasons51",Target=p.Id })),price);
            if(p.Actions.HasFlag(PlayerOptions231.Scout))
            {
                tools.Controls.Add(ClubUi.Button("Назначить скаута",()=>Scout23(p)));
                tools.Controls.Add(ClubUi.Button(ManagerUi26.StarText(Star26(p)!=null),()=>{
                    var current=Person23(p.Id);
                    if(current!=null){f.Close();ToggleStar26(current);}
                }));
                if(p.International36)
                {
                    var r=InternationalRow36(p);
                    tools.Controls.Add(ClubUi.Button(InternationalIssue36(p)==null?r.Caption36:"Почему недоступен переход?",
                        ()=>{
                            var current=Person23(p.Id);
                            var issue=InternationalIssue36(current);
                            if(issue!=null)MessageBox.Show(f,issue,p.Name);
                            else { f.Close(); Market82(current); }
                        }));
                }
                tools.Controls.Add(ClubUi.Button(State.Sport.Watched.Contains(p.Id)?"Убрать из наблюдения":"В наблюдение",()=>Watch23(p)));
                if(State.Sport.Reports.Any(r=>r.Player==p.Id && r.Due<=State.League.Day))
                    tools.Controls.Add(ClubUi.Button("Отчёт",()=>Report23(p)));
            }
            if(State.Sport.Own.ContainsKey(p.Id))
            {
                tools.Controls.Add(ClubUi.Button("Тактическая задача",()=>TacticDialog23(p)));
                tools.Controls.Add(ClubUi.Button("Обсудить форму",()=>Feedback23(p)));
            }
            tools.WrapContents=true;
            tools.Dock=DockStyle.Bottom;
            f.Controls.Add(view); f.Controls.Add(tools);
            if(x.History428!=null && x.Trend!=null)
                ProfileTabs428.Attach(f,p.DisplayName9,p.Position,()=>x.History428,()=>x.Trend);
            f.Shown+=(s,e)=>{ text.Select(0,0); text.ScrollToCaret(); };
            openCard31=f;
            f.FormClosed+=(s,e)=>{view.Map.ClearProfile();openCard31=null;};
            f.Show(this);
        }
    }
}
