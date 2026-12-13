using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using static HockeyOffice.ClubUi;

namespace HockeyOffice
{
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
                int w=Math.Min(248,Math.Max(150,(strip.Height-52)*100/143));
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
            RosterIce31.SetProfile(ManagerPositions31.From(card));
            hand31.Text=Visible31.Hand(card,p.Position=="Вратарь");
        }
        void ClearViews31()
        {
            RosterIce31.ClearProfile();hand31.Text="";
            if(openCard31!=null && !openCard31.IsDisposed)openCard31.Close();
            if(comparison31!=null && !comparison31.IsDisposed)comparison31.Close();
            openCard31=null;comparison31=null;
            State?.Ice.Clear();
        }
        void Compare31(string id,CardInfo[] cards)
        {
            var p=State.League.Players.FirstOrDefault(x=>x.Id==id);
            if(p==null || !cards.Any(x=>x.Id==id))return;
            comparison31?.Close();
            var f=new SkillWindow31(p,k=>Act("focus",id,k));
            f.Populate(State.League.Players,cards);
            comparison31=f; f.FormClosed+=(s,e)=>comparison31=null;
            f.Show(this);
        }
        void Display31(PlayerRow p,CardInfo x)
        {
            openCard31?.Close();
            bool goalie=p.Position=="Вратарь";
            var f=new Form();
            Style(f,"Карточка игрока",800,560);
            f.MinimumSize=new Size(440,330);
            var text=TextArea();
            var view=new ProfilePositions(text);
            view.Map.SetProfile(ManagerPositions31.From(x));
            string heading=p.Name+"    /    "+p.Rating+"\r\n"+Team(p.Team)+"\r\n"+p.Position+"   ·   "+p.Age+
                " лет\r\n"+Visible31.Hand(x,goalie);
            var roles=Skills31.Roles.Where(r=>r.Goalie==goalie && (goalie || new[]{"PP","PK","shutdown","finisher"}.Contains(r.Key)));
            var report=string.Join("\r\n",roles.Select(r=>r.Name+"    "+Visible31.Display(Visible31.RoleBand(x,r))));
            var groups=String.Join("\r\n\r\n",Skills31.For(goalie).GroupBy(k=>k.Group)
                .Select(g=>g.Key+"\r\n"+String.Join("\r\n",g.Select(d=>d.Name+"    "+x.Skills[d.Key]))));
            view.Present(heading,heading+"\r\n"+x.Observed+"\r\n"+x.Contract+
                "\r\nОценка потенциала   "+x.Forecast+"\r\nСовместимость   "+x.Fit+
                "\r\n\r\nРоли  ·  прежняя модель, низкая уверенность\r\n"+report+
                "\r\n\r\n"+groups+"\r\n\r\n"+x.Scout+"\r\n"+x.Request+"\r\n"+x.Talk);
            var more=ClubUi.Button("Характеристики и сравнение",()=>Fetch(new Query { Kind="compare",Target=p.Id }),true);
            more.Dock=DockStyle.Bottom;
            f.Controls.Add(view); f.Controls.Add(more);
            f.Shown+=(s,e)=>{ text.Select(0,0); text.ScrollToCaret(); };
            openCard31=f;
            f.FormClosed+=(s,e)=>{view.Map.ClearProfile();openCard31=null;};
            f.Show(this);
        }
    }
}
