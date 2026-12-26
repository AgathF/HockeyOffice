using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal sealed class BrigadeEditor418 : Form
    {
        readonly Career game;
        readonly Player[] pool;
        internal Action<Control,Point,string> PlayerMenu42;
        internal Action<Player,int> Tactical42;
        internal void UpdateRoles42() { RefreshDraft(); }
        internal bool SameRoster42(Career active)
        {
            if (active!=game) return false;
            var players=active.ClubSelection().Skaters.ToArray();
            return pool.Length==players.Length && !pool.Except(players).Any();
        }
        readonly Func<Func<string>,string> change;
        Brigade418[] draft;
        readonly ComboBox unit=Choice(), shape=Choice(), split=Choice();
        readonly ComboBox[] picks=new ComboBox[5];
        readonly Label[] roles=new Label[5], hints=new Label[5];
        readonly CheckBox[] pins=new CheckBox[5];
        readonly Panel board=new Panel();
        readonly Label verdict=new Label(), stats=new Label(), response=new Label();
        readonly Color ink=Color.FromArgb(21,48,70), teal=Color.FromArgb(8,105,95);
        readonly Font bold;
        readonly float zoom;
        bool loading;
        int Index => unit.SelectedIndex;
        Brigade418 Group => draft[Index];
        bool Power => Index<2;
        int Px(int n) => (int)Math.Round(n*zoom);
        static ComboBox Choice() => new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,MaxDropDownItems=12};
        void Place(Control parent,Control child,int x,int y,int w,int h)
        {
            child.SetBounds(Px(x),Px(y),Px(w),Px(h));
            parent.Controls.Add(child);
        }
        Label Caption(Control parent,string text,int x,int y,int w,int h,bool strong=false)
        {
            var label=new Label{Text=text,TextAlign=ContentAlignment.MiddleLeft,Font=strong?bold:Font,UseMnemonic=false};
            Place(parent,label,x,y,w,h);
            return label;
        }
        void ButtonAt(Panel parent,string text,int x,int width,Action run,bool primary=false)
        {
            var b=new Button{Text=text,FlatStyle=FlatStyle.Flat,BackColor=primary?teal:Color.White,
                ForeColor=primary?Color.White:ink,Cursor=Cursors.Hand};
            b.Click+=(s,e)=>run();
            Place(parent,b,x,599,width,40);
        }
        internal BrigadeEditor418(Career c,Font font,Func<Func<string>,string> apply)
        {
            game=c; change=apply;
            pool=c.ClubSelection().Skaters.ToArray();
            Font=font; bold=new Font(font,FontStyle.Bold); zoom=Math.Max(.9f,font.Height/19f);
            Text="Спецбригады · "+Hockey.Clubs[c.Club];
            BackColor=Color.White; ForeColor=ink; AutoScaleMode=AutoScaleMode.None;
            StartPosition=FormStartPosition.CenterParent;
            MinimumSize=new Size(500,420);
            ClientSize=new Size(Px(978),Px(696));
            var scroll=new Panel { Dock=DockStyle.Fill, AutoScroll=true };
            Controls.Add(scroll);
            var sheet=new Panel{Size=new Size(Px(952),Px(685))};
            scroll.Controls.Add(sheet);
            var head=Caption(sheet,"   ТАКТИКА    /    Спецбригады     ·     "+Hockey.Clubs[c.Club],0,0,952,46,true);
            head.BackColor=ink; head.ForeColor=Color.White;
            unit.Items.AddRange(new[]{"Большинство  1","Большинство  2","Меньшинство  1","Меньшинство  2"});
            split.Items.AddRange(new[]{"4 нап. + 1 защ.","3 нап. + 2 защ."});
            unit.SelectedIndex=0;
            Place(sheet,unit,16,61,231,32); Place(sheet,shape,260,61,175,32); Place(sheet,split,449,61,199,32);
            Caption(sheet,"Закрепление защищает место при подборе.",667,49,274,53);
            board.BackColor=Color.FromArgb(232,244,249);
            Place(sheet,board,16,109,348,356);
            board.Paint+=(s,e)=>DrawIce(e.Graphics);
            for(int j=0;j<5;j++)
            {
                int k=j, y=105+j*73;
                roles[j]=Caption(sheet,"",378,y,161,34,true);
                picks[j]=Choice();
                picks[j].Name="player"+j;
                picks[j].MouseUp+=(s,e)=>{ if(e.Button==MouseButtons.Right) PlayerMenu42?.Invoke(picks[k],e.Location,(picks[k].SelectedItem as Option)?.Player.Id); };
                Place(sheet,picks[j],543,y+4,265,30);
                pins[j]=new CheckBox{Text="Закрепить",AutoSize=false};
                Place(sheet,pins[j],817,y,132,34);
                hints[j]=Caption(sheet,"",378,y+33,564,35);
                hints[j].ForeColor=teal;
                hints[j].Cursor=Cursors.Hand;
                hints[j].Click+=(s,e)=>{var p=(picks[k].SelectedItem as Option)?.Player; if(p!=null) Tactical42?.Invoke(p,Power?1:2);};
                picks[j].SelectedIndexChanged+=(s,e)=>{
                    if(loading || picks[k].SelectedIndex<0) return;
                    var p=((Option)picks[k].SelectedItem).Player;
                    int other=Array.IndexOf(Group.Ids,p.Id);
                    if(other>=0 && other!=k) Group.Ids[other]=Group.Ids[k];
                    Group.Ids[k]=p.Id;
                    RefreshDraft();
                };
                pins[j].CheckedChanged+=(s,e)=>{
                    if(loading) return;
                    Group.Pins=pins[k].Checked?Group.Pins|(1<<k):Group.Pins&~(1<<k);
                    board.Invalidate();
                };
            }
            Place(sheet,verdict,16,470,918,69);
            stats.BackColor=Color.FromArgb(236,245,241); stats.TextAlign=ContentAlignment.MiddleLeft;
            Place(sheet,stats,16,540,918,50);
            ButtonAt(sheet,"Подбор тренера",16,185,()=>{draft=game.Pick418(pool,game.Style,draft,true); RefreshDraft("Штаб подобрал все четыре состава с учётом закреплений.");});
            ButtonAt(sheet,"Вернуть заявку",211,172,()=>Reload("Восстановлены текущие составы."));
            ButtonAt(sheet,"Отозвать планы",393,191,()=>Reload(change(()=>DeskCommands231.Notice(Decision231.Local(game,Order.Local(game,"autoUnits"))))));
            ButtonAt(sheet,"Предложить все четыре состава",595,339,()=> {
                string message=change(()=>DeskCommands231.Notice(Decision231.Local(game,Order.Local(game,"units").Brigades(draft)))); RefreshDraft(message);
            },true);
            Place(sheet,response,16,642,924,41); response.ForeColor=teal;
            unit.SelectedIndexChanged+=(s,e)=>{if(!loading)RefreshDraft();};
            shape.SelectedIndexChanged+=(s,e)=>{if(!loading)Reconfigure();};
            split.SelectedIndexChanged+=(s,e)=>{if(!loading)Reconfigure();};
            FormClosed+=(s,e)=>bold.Dispose();
            Reload("");
        }

        sealed class Option
        {
            internal Player Player;
            public override string ToString()=>Player.Name;
        }
        void Reload(string message)
        {
            var old=game.Request418(game.Club);
            draft=game.Pick418(pool,game.Style,old);
            int n=old==null?0:Enumerable.Range(0,4).Sum(i=>draft[i].Ids.Where((id,k)=>old[i].Ids[k]!=id).Count());
            RefreshDraft(n>0?"Временных замен в заявке · "+n+". Исходный план сохранён.":message);
        }
        void Reconfigure()
        {
            bool oldAlt=Group.Alternate, oldBack=Group.TwoBack;
            Group.Alternate=shape.SelectedIndex==1;
            Group.TwoBack=!Power || split.SelectedIndex==1;
            for(int j=0;j<Group.Ids.Length;j++)
            {
                var p=pool.FirstOrDefault(x=>x.Id==Group.Ids[j]);
                if((Group.Pins&(1<<j))!=0 && p!=null && (p.Position=="Защитник")!=Group.Back(j))
                {
                    Group.Alternate=oldAlt;Group.TwoBack=oldBack;
                    RefreshDraft("Сначала снимите закрепление с места "+(j+1)+". Изменится амплуа.");
                    return;
                }
            }
            draft=game.Pick418(pool,game.Style,draft);
            RefreshDraft();
        }

        void RefreshDraft(string message="")
        {
            loading=true;
            shape.Items.Clear();
            shape.Items.AddRange(Power?new[]{"1–3–1","Перегруз"}:new[]{"Квадрат","Ромб"});
            shape.SelectedIndex=Group.Alternate?1:0;
            split.Visible=Power; split.SelectedIndex=Group.TwoBack?1:0;
            var plan=game.BrigadePlan42(pool,Group,Power,game.Style);
            for(int j=0;j<5;j++)
            {
                bool on=j<Group.Ids.Length;
                hints[j].Visible=picks[j].Visible=pins[j].Visible=roles[j].Visible=on;
                if(!on)continue;
                bool back=Group.Back(j);
                roles[j].Text=(j+1)+"  "+Group.Role(j);
                var list=pool.Where(p=>(p.Position=="Защитник")==back).OrderBy(p=>p.Name).ToArray();
                var box=picks[j]; box.Items.Clear();
                box.Items.AddRange(list.Select(p=>new Option{Player=p}).ToArray());
                int n=Array.FindIndex(list,p=>p.Id==Group.Ids[j]);
                box.SelectedIndex=n; pins[j].Checked=(Group.Pins&(1<<j))!=0;
                if(n<0) {hints[j].Text="Нет подходящего игрока в заявке.";continue;}
                var who=list[n];
                var card=game.View31(who);
                string grade=Visible31.Display(Visible31.RoleBand(card,Skills31.Roles.Single(r=>r.Key==(Power?"PP":"PK"))));
                string strength=Power?(back?"дальний бросок":"пас"):(back?"блок":"отбор");
                string key=Power?(back?"long_shot":"passing"):(back?"shot_block":"stick_check");
                hints[j].Text="Роль › "+plan.Get(who).Title+(who.Order42(Power?1:2)!=null?" •":"")+" · "+(Power?"ББ ":"БМ ")+grade+" · "+strength+" "+card.Skills[key]+" · форма "+
                    who.Rhythm.ToString("F0")+" · усталость "+who.Fatigue.ToString("F0");
            }
            string text=Power?(Group.Alternate?"Перегруз даёт опору у борта, но открывает дальний край.":"1–3–1 открывает бросок с фланга. При потере у синей линии мало страховки.")+
                (Group.TwoBack?" Два защитника помогают сдержать контратаку.":" Четыре нападающих усиливают пятак.") :
                (Group.Alternate?"Ромб давит на синюю линию, но уязвим по краям.":"Квадрат закрывает пятак, но даёт больше пространства для дальних бросков.")+
                " Втроём команда переходит на треугольник.";
            var ids=Group.Ids.Where(id=>id!=null).ToArray();
            int tired=pool.Count(p=>ids.Contains(p.Id) && game.Advice418(p)<=1);
            var bonds=ids.SelectMany((id,i)=>ids.Take(i).Select(other=>game.Bond(id,other))).Where(b=>b!=null).ToList();
            verdict.Text=text+" Связи · "+(bonds.Count==0?"нет истории":(50+bonds.Average(b=>game.BondLevel(b))).ToString("F0")+"/100")+
                (tired>0?". Нужна разгрузка · "+tired:".")+(ids.Intersect(draft[Index^1].Ids).Any()?" Есть игроки обеих смен.":"");
            var last=game.Games.LastOrDefault(g=>g.Period==3 && (g.Home==game.Club || g.Visitors==game.Club) && g.Results418!=null);
            stats.Text=last==null?"  Статистика бригады появится после матча. Общие показатели доступны в статистике КХЛ.":
                "  Последний матч · "+game.DateOf(last.Day)+" · "+Brigade418.Title(Index)+" · "+
                last.Results418[(game.Club==last.Home?0:4)+Index].Summary;
            response.Text=message!=""?message:(game.Request418(game.Club)==null?"Составы подбирает штаб. ":"Есть договорённость с тренером. ")+"Изменения вступят в силу после отправки.";
            loading=false; board.Invalidate();
        }

        void DrawIce(Graphics g)
        {
            g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using(var blue=new Pen(Color.FromArgb(126,182,202),Px(2)))
            using(var red=new Pen(Color.FromArgb(221,135,130),Px(2)))
            using(var dot=new SolidBrush(ink))
            {
                g.DrawRectangle(blue,Px(5),Px(5),Px(337),Px(345));
                int end=Power?30:326;
                g.DrawLine(red,Px(6),Px(end),Px(341),Px(end));
                g.DrawRectangle(red,Px(146),Px(Power?11:326),Px(56),Px(18));
                foreach(int x in new[]{82,266})g.DrawEllipse(red,Px(x-44),Px(Power?75:193),Px(88),Px(88));
                int[,] loc=Power?(Group.Alternate?new[,]{{62,83},{187,67},{111,165},{66,278},{249,264}}:
                    new[,]{{59,176},{174,152},{289,176},{174,65},{174,275}}):
                    (Group.Alternate?new[,]{{174,62},{83,171},{265,171},{174,258}}:
                    new[,]{{90,83},{258,83},{90,232},{258,232}});
                for(int j=0;j<Group.Ids.Length;j++)
                {
                    int x=loc[j,0],y=loc[j,1];
                    var p=pool.FirstOrDefault(a=>a.Id==Group.Ids[j]);
                    var circle=new Rectangle(Px(x-18),Px(y-18),Px(36),Px(36));
                    dot.Color=(Group.Pins&(1<<j))!=0?Color.FromArgb(172,88,16):Group.Back(j)?teal:ink;
                    g.FillEllipse(dot,circle);
                    var center=TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding;
                    TextRenderer.DrawText(g,(j+1).ToString(),bold,circle,Color.White,center);
                    TextRenderer.DrawText(g,p==null?"—":Mammoth9.Surname(p.Name),Font,
                        new Rectangle(Px(x-56),Px(y+20),Px(112),Px(26)),ink,center|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine);
                }
            }
        }
    }
}
