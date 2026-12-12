using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal static class MedalArt
    {
        internal static Bitmap Icon(int id,string mark,bool earned,Image[] sheets,int size=84){
            if(id!=30&&id<51)return Puck(id,mark,earned);
            int k=id==30?0:id<=65?id-50:id==75?0:id-66;
            int columns=id<=65?4:id==75?1:3;
            int index=id<=65?0:id==75?2:1;
            int photo=Array.IndexOf(new[]{74,59,62,64},id);
            if(photo>=0){index=3;k=photo;columns=2;}
            if(id==30)index=4;
            var sheet=index<sheets.Length?sheets[index]:null;
            if(sheet==null)return Puck(id,mark,earned);
            int x=k%columns,y=k/columns;
            var source=Rectangle.FromLTRB(sheet.Width*x/columns+3,sheet.Height*y/columns+3,
                sheet.Width*(x+1)/columns-3,sheet.Height*(y+1)/columns-3);
            if(id==30)source=new Rectangle(496,0,630,630);
            var result=new Bitmap(size,size);
            using(var g=Graphics.FromImage(result))
            using(var path=new GraphicsPath())
            using(var rim=new LinearGradientBrush(new Rectangle(0,0,size,size),
                earned?Color.LightGoldenrodYellow:Color.LightSteelBlue,earned?Color.DarkGoldenrod:Color.SlateGray,60f)){
                g.SmoothingMode=SmoothingMode.AntiAlias;g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                int margin=Math.Max(4,size/18);
                var face=new Rectangle(margin,margin,size-2*margin,size-2*margin);
                g.FillEllipse(Brushes.Black,1,3,size-2,size-3);
                g.FillEllipse(rim,2,1,size-4,size-5);
                path.AddEllipse(face);g.SetClip(path);
                g.DrawImage(sheet,face,source,GraphicsUnit.Pixel);
                if(!earned)using(var veil=new SolidBrush(Color.FromArgb(52,8,21,33)))g.FillRectangle(veil,face);
                g.ResetClip();g.DrawEllipse(Pens.Black,face);
            }
            return result;
        }
        internal static Image[] Sheets(){
            return new[]{"Hockey","Games","Draft","Bench","Razin"}.Select(name=>{
                string file=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"AwardArt",name+".jpg");
                return File.Exists(file)?Image.FromFile(file):null;
            }).ToArray();
        }
        internal static Bitmap Puck(int id,string mark,bool earned){
            var bitmap=new Bitmap(84,84);
            Color steel=earned?Color.FromArgb(146,219,248):Color.FromArgb(176,189,196);
            Color dark=earned?Color.FromArgb(13,40,65):Color.FromArgb(78,93,105);
            Color ink=!earned?Color.FromArgb(198,208,215):id>=39||id==36?Color.FromArgb(255,199,89):id>=30?Color.FromArgb(114,231,215):id>=18?Color.FromArgb(255,220,133):Color.WhiteSmoke;
            using(var g=Graphics.FromImage(bitmap))
            using(var rim=new LinearGradientBrush(new Rectangle(0,0,84,78),Color.White,steel,65))
            using(var ground=new SolidBrush(dark))
            using(var pen=new Pen(ink,3))
            using(var accent=new SolidBrush(ink))
            using(var edge=new Pen(steel,1.5f)){
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.FillEllipse(ground,3,7,78,76);g.DrawEllipse(edge,4,8,76,72);
                g.FillEllipse(rim,2,1,80,76);g.FillEllipse(ground,6,5,72,68);
                g.DrawArc(edge,9,8,66,62,198,144);g.DrawArc(edge,9,8,66,62,18,144);
                g.FillEllipse(accent,9,37,4,4);g.FillEllipse(accent,71,37,4,4);
                pen.StartCap=pen.EndCap=LineCap.Round;
                if(id==2||id==3||id==48){
                    g.DrawLines(pen,new[]{new Point(26,27),new Point(42,15),new Point(58,27)});
                    g.DrawRectangle(pen,32,27,20,12);g.FillRectangle(accent,39,31,6,9);
                    if(id==3)g.DrawLine(pen,51,17,58,14);
                }else if(id==7||id==23||id==24){
                    g.DrawEllipse(pen,30,17,24,24);g.DrawLine(pen,42,29,42,21);g.DrawLine(pen,42,29,49,32);
                    g.DrawLine(pen,39,13,45,13);
                }else if(id==8||id==9||id==12||id==13){
                    g.DrawEllipse(pen,30,16,24,24);g.DrawEllipse(pen,36,22,12,12);
                    g.FillEllipse(accent,39,25,6,6);
                }else if(id==17||id==22||id==29){
                    g.FillPolygon(accent,new[]{new Point(44,13),new Point(29,30),new Point(40,30),new Point(38,43),new Point(55,23),new Point(44,23)});
                }else if(id==39||id==43){
                    g.DrawRectangle(pen,25,19,34,19);g.DrawLine(pen,49,20,49,37);
                    g.DrawLines(pen,new[]{new Point(30,28),new Point(35,32),new Point(43,25)});
                }else if(id==42||id==18||id==44){
                    for(int i=0;i<4;i++)g.FillRectangle(accent,27+i*8,33-i*6,6,6+i*6);
                }else if(id==45||id==47||id==38){
                    for(int i=0;i<3;i++){int y=i==1?16:21;
                        g.FillEllipse(accent,26+i*12,y,9,9);g.FillRectangle(accent,26+i*12,y+11,9,9);}
                }else if(id==30||id==15||id==16||id==6){
                    g.FillPolygon(accent,new[]{new Point(31,35),new Point(32,23),new Point(38,28),new Point(42,12),new Point(48,26),new Point(53,21),new Point(52,36),new Point(43,41)});
                    if(earned)g.FillPolygon(Brushes.Coral,new[]{new Point(37,36),new Point(43,26),new Point(47,36),new Point(42,41)});
                }else if(id==31||id==37||id>=46){
                    PointF[] star=new PointF[10];
                    for(int i=0;i<10;i++){double a=i*Math.PI/5,r=i%2==0?15:7;star[i]=new PointF(42+(float)(r*Math.Sin(a)),28-(float)(r*Math.Cos(a)));}
                    g.FillPolygon(accent,star);
                }else if(id>=39||id==36){
                    for(int i=0;i<3;i++){g.FillEllipse(ground,28,30-i*6,28,10);g.DrawEllipse(pen,28,30-i*6,28,10);}
                }else if(id>=18&&id<=29){
                    g.DrawEllipse(pen,26,18,32,12);g.FillPie(accent,31,3,22,32,0,180);
                    g.DrawLine(pen,42,30,42,38);g.DrawLine(pen,34,39,50,39);
                }else if(id==4||id==11||id==14){
                    g.DrawPolygon(pen,new[]{new Point(30,18),new Point(54,18),new Point(52,33),new Point(42,41),new Point(32,33)});
                    g.DrawLines(pen,new[]{new Point(36,27),new Point(41,32),new Point(48,23)});
                }else if(id>=32&&id<=38){
                    g.DrawLines(pen,new[]{new Point(27,22),new Point(55,22),new Point(48,16)});
                    g.DrawLines(pen,new[]{new Point(55,34),new Point(27,34),new Point(34,40)});
                }else{
                    g.DrawLines(pen,new[]{new Point(30,16),new Point(49,38),new Point(57,38)});
                    g.DrawLines(pen,new[]{new Point(54,16),new Point(35,38),new Point(27,38)});
                    g.FillEllipse(accent,38,36,8,5);
                }
                using(var font=new Font("Segoe UI",mark.Length>2?16:19,FontStyle.Bold,GraphicsUnit.Pixel))
                using(var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})
                    g.DrawString(mark,font,accent,new RectangleF(8,41,68,24),fmt);
            }
            return bitmap;
        }
    }

    partial class Office
    {
        MedalProfile medals;
        void LinkAwards(){
            if(medals==null)medals=new MedalProfile(Path.Combine(Path.GetDirectoryName(savePath(0)),"profile.medals"));
            var tracked=game;
            if(noticeOwner!=game){
                if(noticeOwner!=null){noticeOwner.NotifyAward=null;noticeOwner.NewAward=null;}
                notifications.Clear();if(notice!=null)notice.Close();
                noticeOwner=game;
                tracked.NewAward=EnqueueAward;
            }
            tracked.NotifyAward=id=>{
                try{
                    if(!medals.Contains(tracked,id)){
                        var missing=Enumerable.Range(46,5).Where(i=>!medals.Has(i)).ToArray();
                        medals.Add(tracked,id);
                        foreach(int i in missing)if(medals.Has(i))EnqueueAward(i);
                    }
                }
                catch(IOException){reply.Text="Не удалось записать награду в профиль.";}
                catch(UnauthorizedAccessException){reply.Text="Нет доступа к профилю наград.";}
            };
        }
        void ShowTrophies(Form owner){
            {var dialog=new Form{Text="Достижения • коллекция клуба",ClientSize=new Size(896,575),MinimumSize=new Size(580,400),
                Font=Font,StartPosition=FormStartPosition.CenterParent};
                var art=new ImageList{ImageSize=new Size(62,62),ColorDepth=ColorDepth.Depth32Bit};
                dialog.Disposed+=(s,e)=>art.Dispose();
                var top=new FlowLayoutPanel{AutoSize=true,Dock=DockStyle.Top,Padding=new Padding(8)};
                var mode=Choice(new[]{"Эта карьера","Общий профиль","Хоккейные мемы","Игры и стримеры"});mode.SelectedIndex=0;
                var reset=new Button{Text="Сбросить выбранное",AutoSize=true};
                var summaryLabel=Line("",160);top.Controls.AddRange(new Control[]{mode,reset,summaryLabel});
                var items=new ListView{Dock=DockStyle.Fill,View=View.Details,FullRowSelect=true,MultiSelect=false,HideSelection=false,SmallImageList=art,ShowItemToolTips=true};
                items.Columns.Add("Награда",345);items.Columns.Add("Условие",520);
                items.SizeChanged+=(s,e)=>{
                    int width=items.ClientSize.Width-SystemInformation.VerticalScrollBarWidth-4;
                    items.Columns[0].Width=Math.Max(225,Math.Min(345,width*2/5));
                    items.Columns[1].Width=Math.Max(180,width-items.Columns[0].Width);
                };
                items.OwnerDraw=true;
                items.DrawColumnHeader+=(s,e)=>e.DrawDefault=true;
                items.DrawSubItem+=(s,e)=>{
                    bool focus=e.Item.Selected;
                    var rect=e.Bounds;
                    using(var fill=new SolidBrush(focus?SystemColors.Highlight:e.Item.BackColor))
                        e.Graphics.FillRectangle(fill,rect);
                    if(e.ColumnIndex==0){
                        art.Draw(e.Graphics,rect.Left+3,rect.Top+(rect.Height-art.ImageSize.Height)/2,e.Item.ImageIndex);
                        rect.X+=art.ImageSize.Width+4;rect.Width-=art.ImageSize.Width+4;
                    }
                    rect.Inflate(-6,-1);
                    TextRenderer.DrawText(e.Graphics,e.SubItem.Text,items.Font,rect,
                        focus?SystemColors.HighlightText:e.Item.ForeColor,
                        TextFormatFlags.WordBreak|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
                };
                var detail=new Label{Dock=DockStyle.Bottom,Padding=new Padding(8),Height=98,BackColor=Color.AliceBlue,Text="Выберите награду, чтобы прочитать условие. Двойной щелчок откроет значок."};
                items.SelectedIndexChanged+=(s,e)=>{
                    if(items.SelectedItems.Count==0)return;
                    var item=items.SelectedItems[0];detail.Text="№"+item.Tag+" · "+item.Text+"\r\n"+item.SubItems[1].Text;
                };
                dialog.Controls.Add(items);dialog.Controls.Add(detail);dialog.Controls.Add(top);
                int countAll=Career.Awards.Length;
                var sheet=MedalArt.Sheets();
                dialog.Disposed+=(s,e)=>{foreach(var img in sheet)if(img!=null)img.Dispose();};
                items.DoubleClick+=(s,e)=>{
                    if(items.SelectedItems.Count==0)return;
                    int id=(int)items.SelectedItems[0].Tag;
                    var entry=Career.Awards[id-1];
                    var picture=MedalArt.Icon(id,entry[3],true,sheet,320);
                    var preview=new Form{Text="№"+id+" · "+entry[1],ClientSize=new Size(400,410),BackColor=ink};
                    preview.Controls.Add(new PictureBox{Dock=DockStyle.Fill,Image=picture,SizeMode=PictureBoxSizeMode.Zoom});
                    preview.Controls.Add(new Label{Dock=DockStyle.Bottom,ForeColor=Color.White,TextAlign=ContentAlignment.MiddleCenter,Height=78,Padding=new Padding(8,0,8,0),Text=entry[2]});
                    preview.Disposed+=(a,b)=>picture.Dispose();ShowDesk(preview);
                };
                    for(int n=0;n<2*countAll;n++){
                        int k=n%countAll;
                        using(var img=MedalArt.Icon(k+1,Career.Awards[k][3],n>=countAll,sheet)){art.Images.Add(img);var unused=art.Handle;}
                    }
                Action update=()=>{
                    bool profile=mode.SelectedIndex==1;int count=0;
                    items.BeginUpdate();items.Items.Clear();
                    reset.Visible=mode.SelectedIndex<2;
                    detail.Text="Выберите награду, чтобы прочитать условие. Двойной щелчок откроет значок.";
                    for(int i=1;i<=countAll;i++){
                        if(!profile&&i>45&&i<=50||mode.SelectedIndex==2&&i!=30&&(i<51||i>65)||mode.SelectedIndex==3&&i<66)continue;
                        var a=Career.Awards[i-1];bool earned=profile?medals.Has(i):game.Badges.Earned.Contains(i);
                        if(earned)count++;
                        var item=new ListViewItem(new[]{a[1],a[2]},i-1+(earned?countAll:0)){Tag=i,ToolTipText=a[2],
                            BackColor=i>45&&i<=50?Color.LemonChiffon:earned?Color.Azure:Color.White,ForeColor=earned?ink:Color.SlateGray};
                        items.Items.Add(item);
                    }
                    summaryLabel.Text=count+" из "+items.Items.Count+(profile?" • 5 общих":"");items.EndUpdate();
                };
                mode.SelectedIndexChanged+=(s,e)=>update();
                reset.Click+=(s,e)=>{
                    if(MessageBox.Show(dialog,"Сбросить достижения • "+mode.Text+"? Второй раздел сохранится.","Сброс",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
                    try{if(mode.SelectedIndex==1)medals.Reset();else{game.ResetAwards();Saves.Write(game,activeSave);}update();}
                    catch(Exception ex){MessageBox.Show(dialog,ex.Message);}
                };
                update();ShowDesk(dialog,update);
            }
        }
    }
}
