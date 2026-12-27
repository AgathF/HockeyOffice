using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal partial class Office
    {
        void CheckAwards423(Action<Form,string> shot,Action<bool,string> check)
        {
            void AtCorner(Form source,string label)
            {
                Application.DoEvents();
                var area=Screen.FromControl(source).WorkingArea;
                var popup=OwnedForms.OfType<AwardNotice>().Single(f=>f.Visible);
                check(popup==notice && area.Contains(popup.Bounds) && area.Right-popup.Right==16 &&
                    area.Bottom-popup.Bottom==18 && ActiveForm!=popup && source.Enabled,label);
            }
            check(AwardNotice.Corner(new Rectangle(-1920,-80,1920,1040),new Size(408,113))==
                new Point(-424,829),"offset display and reserved taskbar");
            check(AwardNotice.Corner(new Rectangle(1920,40,2560,1390),new Size(510,142))==
                new Point(3954,1270),"positive monitor offset and scaled popup");

            var junior=game.Youth41.Single(p=>p.Id==Mammoth9.Id);
            check(game.Day==0 && !game.Badges.Earned.Contains(Mammoth9.Award) && game.YouthAllowed9(junior),
                "day one player without premature achievement");
            OpenYouthMarket9();
            Application.DoEvents();
            var market=Desks.Single(f=>f.Name=="YouthMarket9");
            var search=(TextBox)market.Controls.Find("YouthSearch9",true).Single();
            search.Text=Mammoth9.Surname(Mammoth9.PublicName);
            var grid=(DataGridView)market.Controls.Find("YouthGrid9",true).Single();
            var match=grid.Rows.Cast<DataGridViewRow>().Single(r=>((YouthRow9)r.Tag).Player.Id==junior.Id);
            grid.CurrentCell=match.Cells[0];
            check((string)match.Cells[0].Value==junior.Name && (string)match.Cells[1].Value=="МХЛ","opening player in youth search");
            shot(market,"youth");
            Descendants14(market).OfType<Button>().Single(b=>b.Text=="Профиль").PerformClick();
            Application.DoEvents();
            var card=Desks.Single(f=>f.Name=="PlayerProfile36");
            var portrait=Descendants14(card).OfType<PlayerPortrait>().Single();
            check((string)portrait.Tag==junior.Id && portrait.Visible &&
                (portrait.Image!=null)==(Mammoth9.LocalFolder!=null),"opening profile and portrait policy");
            var screen=Screen.FromControl(this).WorkingArea;
            card.Bounds=new Rectangle(screen.Left+8,screen.Top+8,690,490);
            card.Activate();
            Application.DoEvents();
            check(card.Right<screen.Right && card.Bottom<screen.Bottom,"small profile away from corner");
            game.Unlock(59);
            game.Unlock(59);
            AtCorner(card,"achievement from player profile");
            shot(notice,"achievement");
            card.Size=new Size(780,545);
            AtCorner(card,"achievement after profile resize");
            card.Close();market.Close();
            AtCorner(this,"achievement survives closing the originating window");
            notice.Close();Application.DoEvents();
            check(notice==null && notifications.Count==0,"no duplicate notification");

            WindowState=FormWindowState.Normal;
            ClientSize=new Size(1040,690);
            Location=screen.Location;
            zoom.SelectedIndex=0;
            Application.DoEvents();
            game.Unlock(60);game.Unlock(61);
            AtCorner(this,"normal office at 85%");
            var first=notice;
            WindowState=FormWindowState.Maximized;
            zoom.SelectedIndex=3;
            AtCorner(this,"maximized office at 150%");
            first.Close();Application.DoEvents();
            AtCorner(this,"next notification recomputes position");
            check(notice!=first && notifications.Count==0,"queue moved forward once");
            notice.Close();Application.DoEvents();
        }
    }
}
