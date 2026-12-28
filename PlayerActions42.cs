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

        void SelectTrend428(Player p)
        {
            var window=Desks.FirstOrDefault(x=>x.Name=="PlayerProfile36" && x.Tag as string==p.Id);
            var tabs=window?.Controls.OfType<TabControl>().FirstOrDefault(t=>t.Name=="ProfileTabs428");
            if(tabs!=null)tabs.SelectedIndex=2;
        }

        private static string RowId42(object tag)
        {
            if (tag is SearchHit428 hit) return hit.Id;
            if (tag is YouthRow9 youth) return youth.Player?.Id;
            if (tag is Player p) return p.Id;
            if (tag is PlayerRow choice) return choice.Id;
            if (tag is NhlTradePlayer82 trade) return trade.Id;
            if (tag is MarketRow85 international) return international.Id;
            if (tag is DraftRow84 draft) return draft.Id;
            if (tag is NhlCapRow82 cap && (cap.Active || cap.Reserve)) return cap.Id;
            if (tag is StatRow stat) return stat.Id;
            if (tag is VhlStat lower) return lower.Id;
            if (tag is Report report) return report.PlayerId;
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
            return game.ScoutTarget36(id);
        }

        // A desk can be attached before or after being added to its owner.
        // Selection changes by keyboard, sorting and refresh never open a profile.
        private void BindPlayerActions42(Control root)
        {
            if (root is ListView || root is DataGridView || root is PlayerPortrait)
            {
                root.MouseUp-=PlayerMouse42;
                root.MouseDown-=PlayerDoubleClick424;
                root.KeyDown-=PlayerKeys42;
                root.MouseUp+=PlayerMouse42;
                root.MouseDown+=PlayerDoubleClick424;
                root.KeyDown+=PlayerKeys42;
                return;
            }
            foreach (Control child in root.Controls) BindPlayerActions42(child);
        }

        private string HitPlayer42(Control source,Point at)
        {
            if(source is PlayerPortrait portrait)return portrait.Tag as string;
            if (source is ListView list)
            {
                var item=list.HitTest(at).Item;
                if (item==null) return null;
                if (list.Name=="ComparePlayersV2") return item.Tag as string;
                if (list.Name=="PlayersByUnit36" && item.Tag is string[] ids && ids.Length==1) return ids[0];
                return RowId42(item.Tag);
            }
            if (source is DataGridView table)
            {
                var hit=table.HitTest(at.X,at.Y);
                if (hit.RowIndex<0 || hit.ColumnIndex<0 || table.Columns[hit.ColumnIndex] is DataGridViewButtonColumn ||
                    table.Columns[hit.ColumnIndex] is DataGridViewCheckBoxColumn)return null;
                return RowId42(table.Rows[hit.RowIndex].Tag);
            }
            return null;
        }

        private void PlayerMouse42(object sender,MouseEventArgs e)
        {
            if (e.Button!=MouseButtons.Right || game==null || closingDesks || refreshing) return;
            var source=(Control)sender;
            if (source.IsDisposed || !source.ClientRectangle.Contains(e.Location)) return;
            if(source.Name!="YouthGrid9")ShowActions42(source,e.Location,HitPlayer42(source,e.Location));
        }

        private void PlayerDoubleClick424(object sender,MouseEventArgs e)
        {
            // MouseUp always reports one click on native lists. The second press
            // supplies the double-click count and the actual client coordinates.
            if (e.Clicks!=2 || e.Button!=MouseButtons.Left || game==null || closingDesks || refreshing) return;
            var source=(Control)sender;
            if (source==roster || source.IsDisposed || !source.ClientRectangle.Contains(e.Location)) return;
            // A tick in a trade package selects the asset. A name opens the profile.
            if (source is ListView list)
            {
                if (list.Name=="ComparePlayersV2" || list.Name=="PlayersByUnit36") return;
                var hit=list.HitTest(e.Location);
                if (list.CheckBoxes && (hit.Location & ListViewHitTestLocations.StateImage)!=0) return;
                if (list==shortlist && hit.Item!=null && hit.SubItem==hit.Item.SubItems[3]) return;
            }
            var p=Resolve42(HitPlayer42(source,e.Location));
            if(p==null)return;
            if(p.Retired)OpenPlayerHistory(p);
            else
            {
                OpenProfile(p,source.FindForm());
                if(source.Name=="TeamProgress428")SelectTrend428(p);
            }
        }

        // A paragraph may contain several names. LinkClicked identifies the link
        // on the first release. WinForms suppresses it on the second release.
        private void BindEntityLinks424(LinkLabel label,Player single=null)
        {
            LinkLabel.Link previous=null;
            label.MouseDown+=(s,e)=>{if(e.Clicks==1)previous=null;};
            label.LinkClicked+=(s,e)=>{
                if(single!=null)return;
                if(!(e.Link.LinkData is Player))OpenEntity(label.FindForm(),e.Link.LinkData);
                else if(e.Button==MouseButtons.Left)previous=e.Link;
            };
            label.MouseDoubleClick+=(s,e)=>{
                if(e.Button!=MouseButtons.Left)return;
                var target=single??(previous!=null && label.Links.Contains(previous)?previous.LinkData as Player:null);
                previous=null;
                if(target!=null)OpenProfile(target,label.FindForm());
            };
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
            string id=source is ListView view
                ? (view.Name=="ComparePlayersV2" ? view.SelectedItems[0].Tag as string :
                   view.Name=="PlayersByUnit36" && view.SelectedItems[0].Tag is string[] ids && ids.Length==1 ? ids[0] :
                   RowId42(view.SelectedItems[0].Tag))
                : RowId42(((DataGridView)source).CurrentRow?.Tag);
            if (id==null) return;
            if (!source.ClientRectangle.Contains(point)) point=new Point(8,Math.Min(40,source.Height/2));
            e.SuppressKeyPress=true;
            ShowActions42(source,point,id);
        }

        private void ShowActions42(Control source,Point at,string id,bool marketButton=false)
        {
            if (game==null || closingDesks || refreshing) return;
            Player p=Resolve42(id);
            if (p==null) return;

            var career=game;
            int day=game.Day,clubId=game.Club,team=p.Team,location=p.AffiliateId;
            bool main=game.Players.Contains(p),own=team==clubId,free=team<0 && main;
            if (currentActions42!=null) currentActions42.Close();
            var menu=new ContextMenuStrip { Name="PlayerActions42",Tag=id,ShowImageMargin=false,
                Font=source.Font,AutoClose=true,Padding=new Padding(3),Renderer=new ToolStripProfessionalRenderer() };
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
                var entry=new ToolStripMenuItem(text) { Padding=new Padding(9,2,9,2),Tag=id };
                entry.Click+=(s,e)=>{
                    if (IsDisposed || closingDesks || game!=career || game.Club!=clubId ||
                        game.Day!=day || Resolve42(id)!=p || p.Team!=team || p.AffiliateId!=location ||
                        main!=game.Players.Contains(p))
                    {
                        if (!IsDisposed) Desk14.Note(this,"Состав или дата изменились. Откройте меню заново.","Действие отменено");
                        return;
                    }
                    action(p);
                };
                group.Add(entry);
            }
            ToolStripItemCollection Group(string text)
            {
                var parent=new ToolStripMenuItem(text) { Padding=new Padding(9,2,9,2) };
                parent.DropDown.Font=menu.Font;
                parent.DropDown.Renderer=menu.Renderer;
                ((ToolStripDropDownMenu)parent.DropDown).ShowImageMargin=false;
                items.Add(parent);
                return parent.DropDownItems;
            }

            if (!p.Retired)
            {
                Add(items,"Открыть профиль",x=>OpenProfile(x,source.FindForm()));
                Add(items,"Характеристики",OpenAttributes);
                Add(items,"Сравнить с игроком…",OpenCompare36);
                if(game.YouthMarket9().Contains(p))Add(items,"Рынок молодёжи…",x=>OpenYouthMarket9(x.Id));
            }
            Add(items,"Статистика по сезонам",OpenPlayerHistory);
            Add(items,"Карьера, награды и переходы",x=>HistoryWindow5(2,id:x.Id));
            var available=Projection.Actions82(game,p);
            if(available.HasFlag(PlayerOptions231.Scout))
                Add(items,ManagerUi26.StarText(game.Star26(p.Id)!=null),Star26);
            if(!p.Retired && !p.Relief)
                items.Add(new ToolStripSeparator());
            ToolStripItemCollection growth=null,management=null,talk=null;
            void Main(string name,Action action)=>Add(items,name,x=>action());
            void Growth(string name,Action action)=>Add(growth??(growth=Group("Развитие")),name,x=>action());
            void Talk(string name,Action action)=>Add(talk??(talk=Group("Разговор")),name,x=>action());
            void Market(string name,Action action)
            {
                if(!own){Main(name,action);return;}
                Add(management??(management=Group("Состав и переходы")),name,x=>action());
            }
            void Open(string key)
            {
                switch(key)
                {
                    case "tactic": OpenTactics42(p);break;
                    case "number": EditNumber(p);break;
                    case "renew": OpenRenewal41(p);break;
                    case "role": OpenRole42(p);break;
                    case "praise": TalkWindow42(p,Feedback42.Praise);break;
                    case "feedback": TalkWindow42(p,Feedback42.Review);break;
                    case "focus":
                        OpenAttributes(p);
                        var skills=Desks.LastOrDefault() as SkillWindow31;
                        if(skills!=null && skills.FocusChoice.Enabled)skills.FocusChoice.Focus();
                        break;
                    case "mentor": MentorWindow42(p);break;
                    case "unmentor": RemoveMentor42(p);break;
                    case "sell": OpenClubBids(p);break;
                    case "release": OpenRelease42(p);break;
                    case "package": OpenSwap(p);break;
                    case "offer": OpenNegotiation36(p);break;
                    case "promote":
                        Confirm231(p,p.JuniorRights?"Вызов оформит первый договор на "+p.Years+" сезона, "+p.Wage+
                            " млн ₽ в год. Продолжить?":"Вернуть в основную команду на действующем контракте?",NewOrder231(key,p));break;
                    default:
                        DeskCommands231.PlayerAction(this,key,p.Name,available,
                            (kind,flag)=>Decide231(NewOrder231(kind,p,confirm:flag)));break;
                }
            }
            // The common projection already excludes league-incompatible commands.
            // Cross-league and NHL deals have their own editor and must not also
            // offer a second path via the domestic transfer form.
            var visible=available & ~(PlayerOptions231.List|PlayerOptions231.Sell);
            if(own && main && !p.Retired && !p.Relief)
            {
                Main("Предложить продажу…",()=>Listing87(p,true));
                Main("Выставить на обмен…",()=>Listing87(p,false));
                if(!Nhl82.Is(clubId) && game.Ad87(p)==null)
                    Market("Оценки клубов…",()=>OpenClubBids(p));
            }
            if(!p.Retired && !p.Relief)WaiverMenu87(p,Main);
            string issue=own?null:OfferIssue36(p);
            if(!own && (!game.Domestic82(clubId,p) || game.Desk73(team,clubId)))
                visible&=~(PlayerOptions231.Offer|PlayerOptions231.Swap);
            SportPresentation231.Menu(visible,Main,Growth,Market,Open,Talk,!Nhl82.Is(clubId));
            if((available & PlayerOptions231.Scout)!=0)
            {
                string caption=game.PendingV2(p)!=null?game.ScoutCaptionV2(p):
                    game.Best(p)!=null?"Повторный анализ":"Назначить скаута";
                Add(items,caption+"…",x=>(ScoutPicker42??OpenScoutPickerV2)(x));
                if(game.Best(p)!=null)Add(items,"Отчёт скаута",OpenScoutReportV2);
            }
            if(own && !p.Retired && !p.Relief)
            {
                if(main)Talk("Отношения в команде",()=>OpenRoom(id));
                if(main || game.Farm.Contains(p) || game.Youth41.Contains(p))
                    Market("Управление составом",()=>FocusRoster42(p));
                if(Nhl82.Is(clubId) && (main || game.Reserve82.Contains(p)))
                {
                    var reason=game.ReserveIssue36(p,!main);
                    if(reason!=null)Market("Почему недоступен перевод?",()=>Desk14.Note(this,reason,p.Name));
                    else Market(main?"В резерв НХЛ…":"В заявку НХЛ…",()=>
                        Confirm231(p,main?game.WaiverText87(p):"Вызвать из резерва в заявку НХЛ?",
                            NewOrder231("cap82",p,arg:main?"send":"recall")));
                    Market("Показать в ведомости НХЛ",()=>CapForPlayer36(p));
                    if(main)Market("Обмены НХЛ…",()=>OpenTrade82(id));
                }
                if((available & PlayerOptions231.Farm)!=0 && (p.CanGoDirect || game.OpenWaiverDate))
                    foreach(var a in game.Farms7().Where(a=>game.FarmSlot(clubId,a.Id)))
                    {
                        Market((p.CanGoDirect?"В фарм · ":"Через отказы · ")+a.Name+"…",()=>
                            Confirm231(p,"Перевести в «"+a.Name+"»? Зарплата остаётся в бюджете."+
                                (p.CanGoDirect?"":"\r\n"+game.WaiverText87(p)),
                                NewOrder231("down",p,a.Id)));
                        if(game.RehabLoan(p) && game.OpenWaiverDate && game.Date.AddDays(21)<=new DateTime(game.SeasonYear+1,1,23))
                            Market("На восстановление · "+a.Name+"…",()=>Confirm231(p,
                                "Перевести после травмы на срок до 21 дня? Для возврата без отказов вызовите хоккеиста до конца срока.",
                                NewOrder231("rehab",p,a.Id)));
                    }
            }
            else if (!own && !p.Retired && !p.Relief)
            {
                if(main)Add(items,"Совет тренера",x=>Desk14.Note(this,game.CoachOpinion(x),x.Name));
                if(issue==null && (visible & (PlayerOptions231.Offer|PlayerOptions231.Swap))==0)
                    Add(items,DealCaption36(p)+"…",OpenNegotiation36);
                if(issue==null && main && game.Domestic82(clubId,p))
                    Add(items,"Запросить условия перехода",QuotePlayer36);
                if(issue!=null)Add(items,"Почему недоступны переговоры?",x=>Desk14.Note(this,issue,x.Name));
                else if(game.Domestic82(clubId,p) && p.Team>=0 && (Nhl82.Is(team) || ExchangeOnly87(p)))
                    Add(items,"Почему только обмен?",x=>Desk14.Note(this,game.DirectIssue87(x,clubId)+" Отметьте встречный договор.",x.Name));
            }
            if (marketButton && !Nhl82.Is(clubId)) Add(items,"Список отказов",x=>OpenFarm(2));
            title.AutoSize=false;
            title.Size=new Size(menu.GetPreferredSize(Size.Empty).Width-12,Math.Max(34,menu.Font.Height+15));
            menu.Show(source,at);
        }



        private void FocusRoster42(Player p)
        {
            if (game.Youth41.Contains(p)) { OpenAcademy41(p.Id); return; }
            if (game.Farm.Contains(p)) { OpenFarm(1,p.Id); return; }
            pages.SelectedTab=squad28;
            team28.FocusPlayer(p);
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
