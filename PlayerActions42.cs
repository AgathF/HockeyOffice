using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal partial class Office
    {
        // Scouting v2 can supply its picker without changing any list or menu.
        internal Action<Player> ScoutPicker42;
        private ContextMenuStrip currentActions42;

        private sealed class PlayerHeader42 : ToolStripLabel
        {
            internal PlayerHeader42(string text) : base(text) { }
            protected override void OnPaint(PaintEventArgs e)
            {
                using (var brush=new SolidBrush(BackColor)) e.Graphics.FillRectangle(brush,new Rectangle(Point.Empty,Size));
                using (var brush=new SolidBrush(ForeColor))
                using (var format=new StringFormat { LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap,
                    Trimming=StringTrimming.EllipsisCharacter })
                    e.Graphics.DrawString(Text,Font,brush,new RectangleF(9,0,Width-14,Height),format);
            }
        }

        private bool FocusPlayerDesk42(string title,Player p)
        {
            var window=Desks.FirstOrDefault(x=>x.Text==title && x.Tag as string==p.Id);
            if (window==null) return false;
            if (window.WindowState==FormWindowState.Minimized) window.WindowState=FormWindowState.Normal;
            window.Activate();
            return true;
        }

        private static string RowId42(object tag)
        {
            if (tag is Player p) return p.Id;
            if (tag is MatchPlayer skater) return skater.Id;
            if (tag is ProgressRow progress) return progress.P?.Id;
            if (tag is JuniorStat41 junior) return junior.Id;
            if (tag is VhlMove41 move) return move.Id;
            if (tag is Prize5 award && award.Player) return award.Id;
            if (tag is Line5 line) return line.Id;
            if (tag is Record5 record) return record.Player;
            if (tag is Move5 deal && deal.Assets?.Length==1) return deal.Assets[0].Player;
            return null;
        }

        private Player Resolve42(string id)
        {
            if (String.IsNullOrEmpty(id)) return null;
            return game.FindPro(id) ?? game.Youth41.Find(p=>p.Id==id);
        }

        // Wire once per window. Tags belong to the hit row, including after a sort.
        // Leave the native selection events and all left-click behavior intact.
        private void BindPlayerActions42(Control root)
        {
            if (root is ListView list)
            {
                list.MouseUp+=PlayerMouse42;
                list.KeyDown+=PlayerKeys42;
                return;
            }
            if (root is DataGridView table)
            {
                table.MouseUp+=PlayerMouse42;
                table.KeyDown+=PlayerKeys42;
                return;
            }
            foreach (Control child in root.Controls) BindPlayerActions42(child);
        }

        private string HitPlayer42(Control source,Point at)
        {
            if (source is ListView list)
            {
                var item=list.HitTest(at).Item;
                if (item==null) return null;
                if (list.Name=="ComparePlayersV2") return item.Tag as string;
                return RowId42(item.Tag);
            }
            if (source is DataGridView table)
            {
                var hit=table.HitTest(at.X,at.Y);
                if (hit.RowIndex<0 || hit.ColumnIndex<0) return null;
                return RowId42(table.Rows[hit.RowIndex].Tag);
            }
            return null;
        }

        private void PlayerMouse42(object sender,MouseEventArgs e)
        {
            if (e.Button!=MouseButtons.Right) return;
            var source=(Control)sender;
            ShowActions42(source,e.Location,HitPlayer42(source,e.Location));
        }

        private void PlayerKeys42(object sender,KeyEventArgs e)
        {
            if (e.KeyCode!=Keys.Apps && e.KeyData!=(Keys.Shift|Keys.F10)) return;
            var source=(Control)sender;
            Rectangle area;
            if (source is ListView list && list.SelectedItems.Count==1)
                area=list.SelectedItems[0].Bounds;
            else if (source is DataGridView grid && grid.CurrentCell!=null)
                area=grid.GetCellDisplayRectangle(grid.CurrentCell.ColumnIndex,grid.CurrentCell.RowIndex,true);
            else return;
            var point=new Point(Math.Max(6,area.Left+6),area.Top+area.Height/2);
            if (!source.ClientRectangle.Contains(point)) return;
            string id=HitPlayer42(source,point);
            if (id==null) return;
            e.SuppressKeyPress=true;
            ShowActions42(source,point,id);
        }

        private void ShowActions42(Control source,Point at,string id,bool marketButton=false)
        {
            if (game==null || busyDesk!=null || closingDesks || refreshing) return;
            Player p=Resolve42(id);
            if (p==null) return;

            var career=game;
            int day=game.Day,clubId=game.Club,team=p.Team,location=p.AffiliateId;
            bool main=game.Players.Contains(p),own=team==clubId,free=team<0 && main;
            if (currentActions42!=null) currentActions42.Close();
            var menu=new ContextMenuStrip { Name="PlayerActions42",Tag=id,ShowImageMargin=false,
                Font=Font,AutoClose=true,Padding=new Padding(3),Renderer=new ToolStripProfessionalRenderer() };
            currentActions42=menu;
            menu.Closed+=(s,e)=>{
                if (currentActions42==menu) currentActions42=null;
                // WinForms closes the popup before dispatching ItemClicked.
                if (IsHandleCreated && !IsDisposed) BeginInvoke(new Action(menu.Dispose));
                else menu.Dispose();
            };
            var items=menu.Items;
            var title=new PlayerHeader42(p.Name+"   ·   "+(free?"Свободный агент":p.Position))
            {
                ForeColor=Color.White,BackColor=Color.FromArgb(19,63,94),Padding=new Padding(9,8,12,8),
                TextAlign=ContentAlignment.MiddleLeft,AutoSize=true
            };
            items.Add(title);
            void Add(ToolStripItemCollection group,string text,Action<Player> action)
            {
                var entry=new ToolStripMenuItem(text) { Padding=new Padding(9,4,9,4),Tag=id };
                entry.Click+=(s,e)=>{
                    if (IsDisposed || closingDesks || busyDesk!=null || game!=career || game.Club!=clubId ||
                        game.Day!=day || Resolve42(id)!=p || p.Team!=team || p.AffiliateId!=location ||
                        main!=game.Players.Contains(p))
                    {
                        if (!IsDisposed) MessageBox.Show(this,"Состав или дата изменились. Откройте меню заново.","Действие отменено");
                        return;
                    }
                    action(p);
                };
                group.Add(entry);
            }
            ToolStripItemCollection Group(string text)
            {
                var parent=new ToolStripMenuItem(text) { Padding=new Padding(9,4,9,4) };
                parent.DropDown.Font=Font;
                parent.DropDown.Renderer=menu.Renderer;
                ((ToolStripDropDownMenu)parent.DropDown).ShowImageMargin=false;
                items.Add(parent);
                return parent.DropDownItems;
            }

            if (!p.Retired)
            {
                Add(items,"Открыть профиль",x=>OpenProfile(x,source.FindForm()));
                Add(items,"Характеристики",OpenAttributes);
            }
            if(game.World73 && !own && team>=0 && game.Block73(p,team)==null)
                Add(items,game.Rights73(p)?"Приобрести права…":"Покупка или обмен…",OfferDesk73);
            Add(items,"История и статистика",x=>HistoryWindow5(2,id:x.Id));
            bool window=Career.WindowG41(game.Date);
            if (own && !p.Retired)
            {
                items.Add(new ToolStripSeparator());
                if (game.CanOrder42(p)) Add(items,"Тактическая роль…",x=>OpenTactics42(x));
                if (main) Add(items,"Изменить игровой номер",EditNumber);
                if (!p.Relief && !p.JuniorRights && p.NextWage41<=0 && p.Cooldown41<=day &&
                    !Career.Refuses42(p) && (main || game.Farm.Contains(p)))
                    Add(items,"Продлить контракт…",OpenRenewal41);
                if (main && !p.Relief && !p.JuniorRights)
                {
                    Add(items,"Обсудить роль по контракту…",OpenRole42);
                    if (game.Room==null)
                    {
                        Add(items,"Похвалить за игровую форму…",x=>TalkWindow42(x,Feedback42.Praise));
                        Add(items,"Обсудить выступления…",x=>TalkWindow42(x,Feedback42.Review));
                    }
                }
                var growth=Group("Развитие");
                Add(growth,"Индивидуальная тренировка",x=>{
                    OpenAttributes(x);
                    var skills=Desks.LastOrDefault() as SkillWindow31;
                    if (skills!=null && skills.FocusChoice.Enabled) skills.FocusChoice.Focus();
                });
                if (main)
                {
                    var pair=game.Mentoring.FirstOrDefault(m=>m.Student==id && m.Club==clubId);
                    if (pair!=null) Add(growth,"Снять наставника…",RemoveMentor42);
                    else if (p.BirthYear>0 && game.Date.Year-p.BirthYear<=23 && !p.Relief)
                        Add(growth,"Назначить наставника…",MentorWindow42);
                    Add(growth,"Отношения в команде",x=>OpenRoom(x.Id));
                }
                if (main || game.Farm.Contains(p) || game.Youth41.Contains(p))
                {
                    var management=Group("Состав и переходы");
                    Add(management,"Управление составом",FocusRoster42);
                    if (main && game.Room==null && (game.Listed42(p) ||
                        (window && p.ReturnDay<=day && game.Available42(p,clubId))))
                    {
                        bool listed=game.Listed42(p);
                        Add(management,listed?"Снять с обмена…":"Выставить на обмен…",x=>
                            ConfirmAction42(x,listed?"Снять с обмена?":"Предложить игрока другим клубам на 28 дней? Вы сами решите, принимать ли предложения.",
                                ()=>game.ListForTrade42(x,!listed)));
                        if (window) Add(management,"Предложения клубов о покупке…",OpenClubBids);
                    }
                    if (p.ReturnDay<=day && p.LastFarmGame!=day)
                    {
                        if (game.Youth41.Contains(p) && p.AgeIn(game.SeasonYear)>=18)
                            Add(management,"Перевести из МХЛ в резерв…",x=>ConfirmAction42(x,
                                "Перевести воспитанника в резерв клуба?",()=>game.Graduate41(x)));
                        if (game.Farm.Contains(p) && p.WaiverUntil==0 && game.CanRegister(clubId,p))
                            Add(management,"Вызвать в основу…",x=>ConfirmAction42(x,
                                x.JuniorRights?"Вызов оформит первый договор на "+x.Years+" сезона, "+x.Wage+" млн ₽ в год. Продолжить?":
                                "Вернуть в основную команду на действующем контракте?",()=>game.Recall(x)));
                        if (main && !p.Relief && (p.CanGoDirect || game.OpenWaiverDate) &&
                            game.Players.Count(x=>x.Team==clubId && x.Position==p.Position && x.ReturnDay<=day)>1)
                            foreach (var a in game.Farms7().Where(a=>game.FarmSlot(clubId,a.Id)))
                                Add(management,(p.CanGoDirect?"В фарм · ":"Через отказы · ")+a.Name+"…",x=>
                                    ConfirmAction42(x,"Перевести в «"+a.Name+"»? Зарплата остаётся в бюджете."+
                                    (x.CanGoDirect?"":"\r\nВ течение 48 часов другой клуб может забрать игрока без компенсации."),
                                    ()=>game.SendDown(x,a.Id)));
                    }
                }
            }
            else if (main && !p.Retired && !p.Relief)
            {
                items.Add(new ToolStripSeparator());
                Add(items,game.ScoutCaptionV2(p)+"…",x=>{
                    if (ScoutPicker42!=null) ScoutPicker42(x);
                    else { OpenScouts(pages,x); Activate(); }
                });
                bool watched=game.Watchlist.Contains(id);
                Add(items,watched?"Убрать из списка наблюдения":"Добавить в список наблюдения",x=>{
                    if (game.Watchlist.Contains(id)==watched) Mark(x);
                });
                Add(items,"Совет тренера",x=>MessageBox.Show(this,game.CoachOpinion(x),x.Name));
                if (!p.InSystem && !p.JuniorRights)
                {
                    items.Add(new ToolStripSeparator());
                    Add(items,"Запросить условия перехода",x=>{
                        ApproachPlayer(x);
                        Activate();
                        reply.Text=game.AskingTerms(x,(int)years.Value,role.SelectedIndex);
                        MessageBox.Show(this,reply.Text,x.Name+" · условия");
                    });
                    if (!free && window && game.Available42(p,team)) Add(items,"Предложить обмен…",OpenSwap);
                    int due=game.AgentOffers.Where(o=>o.PlayerId==id).Select(o=>o.Due).DefaultIfEmpty(day+2).First();
                    if (window && (free ? Career.WindowG41(Fixture.Start.AddDays(due)) : !game.Cooling41(p)) &&
                        game.CanRegister(clubId,p) && !game.Talks.Any(t=>t.PlayerId==id && t.BlockedUntil>day))
                        Add(items,free?"Предложить контракт…":"Переговоры о переходе…",x=>{ApproachPlayer(x);Activate();});
                    if (game.AgentOffers.Any(o=>o.Club==clubId && o.PlayerId==id))
                        Add(items,"Отозвать предложение…",x=>ConfirmAction42(x,"Отозвать предложение?",()=>game.Withdraw(x)));
                }
            }
            if (marketButton) Add(items,"Список отказов",x=>OpenFarm(2));
            title.AutoSize=false;
            title.Size=new Size(menu.GetPreferredSize(Size.Empty).Width-12,Math.Max(34,Font.Height+15));
            menu.Show(source,at);
        }

        private void ConfirmAction42(Player p,string question,Func<string> execute)
        {
            if (MessageBox.Show(this,p.Name+"\r\n\r\n"+question,"Подтверждение",MessageBoxButtons.YesNo,
                MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes) return;
            string result=Change(execute);
            if (!String.IsNullOrEmpty(result)) MessageBox.Show(this,result,p.Name);
        }

        private void FocusRoster42(Player p)
        {
            if (game.Youth41.Contains(p)) { OpenAcademy41(p.Id); return; }
            if (game.Farm.Contains(p)) { OpenFarm(1,p.Id); return; }
            positionFilter.SelectedIndex=0;
            pages.SelectedIndex=0;
            FocusRow42(roster,p.Id);
            Activate();
        }

        private static void FocusRow42(ListView list,string id)
        {
            var row=list.Items.Cast<ListViewItem>().FirstOrDefault(i=>RowId42(i.Tag)==id);
            if (row==null) return;
            list.SelectedItems.Clear();
            row.Focused=row.Selected=true;
            row.EnsureVisible();
            list.Focus();
        }
    }
}
