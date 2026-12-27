using System;
using System.Drawing;
using System.Windows.Forms;

namespace HockeyOffice
{
    // Each view owns its copy. Closing a profile must not invalidate the market or roster.
    internal sealed class PlayerPortrait : PictureBox
    {
        internal PlayerPortrait()
        {
            SizeMode=PictureBoxSizeMode.Zoom;
            BackColor=Color.White;
            AccessibleRole=AccessibleRole.Graphic;
            TabStop=false;
        }

        internal void Present(string id,string name=null)
        {
            if((string)Tag==id)return;
            var old=Image;
            Tag=id;
            Image=Mammoth9.LoadHeadshot(id);
            old?.Dispose();
            AccessibleName=id==null?null:(Image==null?"Нет фото":"Портрет игрока")+
                (string.IsNullOrEmpty(name)?"":" · "+name);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if(Image!=null || Tag==null)return;
            int size=Math.Min(ClientSize.Width,ClientSize.Height);
            if(size<12)return;
            var g=e.Graphics;
            g.Clear(ClubUi.Paper);
            g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using(var silhouette=new SolidBrush(Color.FromArgb(191,208,221)))
            {
                g.FillEllipse(silhouette,size*.34f,size*.12f,size*.32f,size*.32f);
                g.FillPie(silhouette,size*.18f,size*.47f,size*.64f,size*.42f,180,180);
            }
            if(Font.Height<size*.29)
                TextRenderer.DrawText(g,"Нет фото",Font,new Rectangle(0,size*7/10,size,size*3/10),
                    Color.FromArgb(68,91,110),TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|
                    TextFormatFlags.SingleLine|TextFormatFlags.NoPadding);
        }

        protected override void Dispose(bool disposing)
        {
            if(disposing && Image!=null)
            {
                var old=Image;
                Image=null;
                old.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    // Scroll the scouting notes independently, keeping the selected player in view.
    internal sealed class MarketPlayerCard : UserControl
    {
        readonly Panel notes=new Panel{AutoScroll=true};
        readonly PlayerPortrait portrait=new PlayerPortrait{Name="MarketPortrait"};
        readonly Label card;

        internal MarketPlayerCard(Label label)
        {
            AutoScaleMode=AutoScaleMode.None;
            BackColor=Color.White;
            card=label;
            card.AutoSize=true;
            notes.Controls.Add(card);
            Controls.AddRange(new Control[]{notes,portrait});
        }

        internal void Present(Player player)
        {
            if((string)portrait.Tag==player?.Id)return;
            notes.AutoScrollPosition=Point.Empty;
            portrait.Present(player?.Id,player?.Name);
            portrait.Visible=player!=null;
            PerformLayout();
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            if(card==null)return;
            int w=ClientSize.Width,h=ClientSize.Height;
            int side=portrait.Tag==null?0:Math.Min(160,Math.Min(w/4,h));
            int width=Math.Max(1,w-side-(side==0?0:10));
            portrait.SetBounds(w-side,0,side,side);
            notes.SetBounds(0,0,width,h);
            card.MaximumSize=new Size(Math.Max(1,width-SystemInformation.VerticalScrollBarWidth-3),0);
        }
    }
}
