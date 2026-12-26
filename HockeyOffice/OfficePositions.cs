using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    // One instance per viewing manager. Implementations return ONLY authorised values,
    // in LW,C,RW,LD,RD,G order. null and all-Unknown look identical on every surface.
    internal interface IPositionView
    {
        PositionFit[] For(string playerId);
    }

    internal partial class Office
    {
        private readonly PositionMap rosterMap = new PositionMap();
        private Func<Career,IPositionView> positionsFor=c=>new ManagerPositions31(c);
        private IPositionView currentPositions;

        // A client can supply a view over the active manager's filtered data instead
        // of opening any files. The host keeps the original records outside the forms.
        internal void UsePositionSource(Func<Career,IPositionView> factory)
        {
            foreach(var desk in Desks.OfType<SkillWindow31>().ToArray()) desk.Close();
            positionsFor = factory;
            BindPositionViewer();
            ShowRosterCard();
            // The common RefreshDesks skips invisible windows. Revoke their old
            // values as well, even when a profile is hidden during a viewer switch.
            foreach (var pair in sync.ToArray())
                if (!pair.Key.IsDisposed && pair.Key.Controls.OfType<ProfilePositions>().Any())
                    pair.Value();
        }

        private void BindPositionViewer()
        {
            currentPositions = null;
            rosterMap.ClearProfile();
            if (game != null && positionsFor != null) currentPositions = positionsFor(game);
        }

        // ListView.Items.Clear() does not always raise SelectedIndexChanged.
        private void ClearRosterRows()
        {
            roster.Items.Clear();
            // RefreshAll repopulates every field at the end of its batch.
            if (refreshing) rosterMap.ClearProfile();
            else ShowRosterCard();
        }

        private void UpdatePositions(PositionMap map, Player player)
        {
            if (player == null) { map.ClearProfile(); return; }
            var fits = currentPositions?.For(player.Id);
            if (fits == null || fits.Length != 6 ||
                Array.Exists(fits, v => v < PositionFit.Unknown || v > PositionFit.Natural))
            {
                fits = new[] {PositionFit.Unknown,PositionFit.Unknown,PositionFit.Unknown,
                              PositionFit.Unknown,PositionFit.Unknown,PositionFit.Unknown};
            }
            if(currentPositions is ManagerPositions31 && fits.All(v=>v==PositionFit.Unknown))
                map.SetLine(player.Position);
            else map.SetProfile(fits);
        }

        // ScaleWorkspace restores the design bounds before each pass. On smaller
        // screens keep the first roster column and the entire ice visible together.
        private void FitRosterPositions()
        {
            if (pages==null || roster.Parent==null) return;
            int right = viewport.ClientSize.Width - pages.Left - roster.Parent.Left - 9;
            if (right >= rosterMap.Right) return;
            int gap = Math.Max(10,roster.Font.Height/2);
            int minList = Math.Min(260, Math.Max(190, roster.Columns[0].Width+20));
            // Preserve the first five columns wherever the position map can still fit.
            int core=roster.Columns.Cast<ColumnHeader>().Where(c=>c.DisplayIndex<5).Sum(c=>c.Width)
                +SystemInformation.VerticalScrollBarWidth+5;
            int width = Math.Max(290,Math.Min(rosterMap.Width,right-roster.Left-gap-Math.Max(core,minList)));
            int left = Math.Max(roster.Left+minList+gap, right-width);
            int height = Math.Min(rosterMap.Height, (int)Math.Ceiling(width*0.46));
            int bottom = rosterCard.Parent.Bottom;
            roster.Width = left-gap-roster.Left;
            rosterMap.SetBounds(left,rosterMap.Top,width,height);
            portrait.Left=Math.Min(portrait.Left,rosterMap.Right+gap);
            int top = rosterMap.Bottom+gap/2;
            rosterCard.Parent.SetBounds(left,top,width,bottom-top);
        }

        private void SetupProfileWindow(Form dialog, ProfilePositions content, TableLayoutPanel top, params Button[] actions)
        {
            // Keep the action bar visible. In a narrow window switch to two rows
            // instead of clipping the longest Russian button label.
            var footer = new TableLayoutPanel { Dock=DockStyle.Bottom, RowCount=1, ColumnCount=actions.Length,
                                               BackColor=Color.White, Margin=Padding.Empty };
            for (int i=0; i<actions.Length; i++)
            {
                footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100f/actions.Length));
                actions[i].Dock=DockStyle.Fill;
                footer.Controls.Add(actions[i],i,0);
            }
            foreach (Control row in new Control[] {top,footer})
                foreach (Button b in row.Controls)
                {
                    bool primary = b.ForeColor == Color.White;
                    b.FlatStyle=FlatStyle.Flat;
                    b.FlatAppearance.BorderSize=0;
                    b.BackColor=primary ? blue : Color.FromArgb(229,240,248);
                    b.ForeColor=primary ? Color.White : ink;
                }
            dialog.AutoScaleMode = AutoScaleMode.None;
            dialog.BackColor = Color.White;
            dialog.Size = new Size((int)(790*lastScale), (int)(550*lastScale));
            dialog.Controls.Add(content);
            dialog.Controls.Add(footer);
            dialog.Controls.Add(top);
            EventHandler resize = delegate
            {
                // Inherit the current office zoom, including an already open player.
                // Keep the command rows usable in a manually narrowed window.
                dialog.SuspendLayout();
                try
                {
                    bool tight = dialog.ClientSize.Width < 565*canvas.Font.Height/19f ||
                                 dialog.ClientSize.Height < 320*canvas.Font.Height/19f;
                    dialog.Font = tight ? Font : canvas.Font;
                    int h = dialog.Font.Height;
                    int captionHeight=0;
                    foreach(Button b in top.Controls)
                    {
                        int width=(int)(dialog.ClientSize.Width*top.ColumnStyles[top.GetColumn(b)].Width/100f)-22;
                        captionHeight=Math.Max(captionHeight,TextRenderer.MeasureText(b.Text,dialog.Font,
                            new Size(Math.Max(60,width),1000),TextFormatFlags.WordBreak).Height);
                    }
                    top.Height = Math.Max(Math.Max(38, h*2+4),captionHeight+13);
                    int widest=actions.SelectMany(b=>b.Text.Split(' ')).Max(word=>
                        TextRenderer.MeasureText(word,dialog.Font).Width)+18;
                    int cols=dialog.ClientSize.Width>=widest*actions.Length?actions.Length:(actions.Length+1)/2;
                    int lines=(actions.Length+cols-1)/cols;
                    if(cols!=footer.ColumnCount)
                    {
                        footer.SuspendLayout();
                        try
                        {
                            footer.Controls.Clear();
                            footer.ColumnStyles.Clear();footer.RowStyles.Clear();
                            footer.ColumnCount=cols;footer.RowCount=lines;
                            for(int i=0;i<cols;i++)footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100f/cols));
                            for(int i=0;i<lines;i++)footer.RowStyles.Add(new RowStyle(SizeType.Percent,100f/lines));
                            for(int i=0;i<actions.Length;i++)
                            {
                                footer.Controls.Add(actions[i],i%cols,i/cols);
                                footer.SetColumnSpan(actions[i],i==actions.Length-1?cols-i%cols:1);
                            }
                        }
                        finally{footer.ResumeLayout(true);}
                    }
                    int cellWidth=Math.Max(55,dialog.ClientSize.Width/cols-18);
                    int labelHeight=actions.Max(b=>TextRenderer.MeasureText(b.Text,dialog.Font,
                        new Size(cellWidth,1000),TextFormatFlags.WordBreak).Height);
                    footer.Height=lines*Math.Max(h+14,labelHeight+14);
                }
                finally { dialog.ResumeLayout(true); }
            };
            foreach(var button in actions)button.TextChanged+=resize;
            canvas.FontChanged += resize;
            dialog.ClientSizeChanged += resize;
            dialog.Disposed += delegate { canvas.FontChanged -= resize; };
            resize(null,EventArgs.Empty);
        }
    }

    // Shared scrollable text retains all original details and the contract shortcut.
    // Wide windows have an identity header. In a narrow window the same lines are
    // folded back into the text and a vertical key sits under the ice at the right.
    internal sealed class ProfilePositions : Panel
    {
        internal readonly PositionMap Map = new PositionMap();
        private readonly TextBox body;
        private readonly Label title = new Label { ForeColor=Color.FromArgb(26,43,61), AutoEllipsis=true };
        private readonly Label bio = new Label { ForeColor=Color.FromArgb(46,76,98), AutoEllipsis=true };
        private string heading, card;
        private Font titleFont;
        private bool side;

        private readonly PictureBox photo;

        internal ProfilePositions(TextBox text,string playerId=null)
        {
            Dock=DockStyle.Fill;
            BackColor=Color.White;
            body=text;
            body.Dock=DockStyle.None;
            body.BorderStyle=BorderStyle.None;
            body.ForeColor=Color.FromArgb(26,43,61);
            body.AccessibleName="Сведения об игроке";
            Controls.AddRange(new Control[]{body,title,bio,Map});
            if(playerId==Mammoth9.Id)
            {
                var image=Mammoth9.Headshot();
                if(image!=null)
                {
                    photo=new PictureBox{Image=image,SizeMode=PictureBoxSizeMode.Zoom,
                        AccessibleName="Портрет игрока"};
                    Controls.Add(photo);
                }
            }
            SetStyle(ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
        }

        internal void Present(string headingText, string fullText)
        {
            heading=headingText;
            card=fullText;
            int first=heading.IndexOf("\r\n",StringComparison.Ordinal);
            title.Text=first<0?heading:heading.Substring(0,first);
            bio.Text=first<0?"":heading.Substring(first+2);
            ShowBody();
        }

        private void ShowBody()
        {
            if (card==null) return;
            var prefix=heading+"\r\n";
            string text=!side && card.StartsWith(prefix,StringComparison.Ordinal)
                ? card.Substring(prefix.Length) : card;
            if (body.Text==text) return;
            bool price=body.SelectionStart>0 &&
                       body.SelectionStart==body.Text.LastIndexOf("Финансовые условия",StringComparison.Ordinal);
            body.Text=text;
            if (price)
            {
                body.Select(Math.Max(0,text.LastIndexOf("Финансовые условия",StringComparison.Ordinal)),0);
                body.ScrollToCaret();
            }
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            if (body==null || ClientSize.Width<80 || ClientSize.Height<70) return;
            int w=ClientSize.Width, h=ClientSize.Height, line=Font.Height, pad=Math.Max(6,line/2);
            bool compact=w<32*line || h<14*line;
            int mapWidth, mapHeight;
            if (compact)
            {
                mapWidth=Math.Min(w*43/100,11*line);
                mapHeight=Math.Min(h-4,(int)Math.Ceiling(mapWidth*1.43));
                Map.SetBounds(w-pad-mapWidth,2,mapWidth,mapHeight);
                int imageSize=photo==null?0:Math.Min(5*line,Math.Min(h/4,w-mapWidth-3*pad));
                photo?.SetBounds(pad,pad,imageSize,imageSize);
                body.SetBounds(pad,pad+imageSize,w-mapWidth-3*pad,h-2*pad-imageSize);
            }
            else
            {
                mapWidth=Math.Min(w*(photo==null?55:48)/100,22*line);
                mapHeight=(int)Math.Ceiling(mapWidth*194/454.0);
                Map.SetBounds(w-pad-mapWidth,pad,mapWidth,mapHeight);
                int left=2*pad;
                if(photo!=null)
                {
                    int imageSize=Math.Min(6*line,(Map.Left-left)/4);
                    photo.SetBounds(left,pad+(mapHeight-imageSize)/2,imageSize,imageSize);
                    left+=imageSize+pad;
                }
                int leftWidth=Map.Left-left-pad;
                if (titleFont==null || titleFont.SizeInPoints!=Font.SizeInPoints+2)
                {
                    var previous=titleFont;
                    title.Font=titleFont=new Font(Font.FontFamily,Font.SizeInPoints+2,FontStyle.Bold);
                    previous?.Dispose();
                }
                int y=Math.Max(pad,(Map.Bottom-titleFont.Height*2-4*line)/2);
                title.SetBounds(left,y,leftWidth,2*titleFont.Height);
                int titleHeight=Math.Min(title.Height,title.GetPreferredSize(new Size(leftWidth,0)).Height);
                bio.SetBounds(left,title.Top+titleHeight+pad,leftWidth,Math.Max(1,Map.Bottom-title.Top-titleHeight-pad));
                title.Height=titleHeight;
                body.SetBounds(2*pad,Map.Bottom+2*pad,w-3*pad,Math.Max(1,h-Map.Bottom-3*pad));
            }
            title.Visible=bio.Visible=!compact;
            Map.Stacked=compact;
            if (side!=compact) { side=compact; ShowBody(); Map.Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (!side) using (var line=new Pen(Color.FromArgb(210,223,232)))
                e.Graphics.DrawLine(line,body.Left,(body.Top+Map.Bottom)/2,Map.Right,(body.Top+Map.Bottom)/2);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { titleFont?.Dispose(); photo?.Image?.Dispose(); }
            base.Dispose(disposing);
        }
    }
}
