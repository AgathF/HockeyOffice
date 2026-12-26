using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal partial class Office
    {
        const string YouthCaption9="Рынок молодёжи";
        static readonly string[] YouthKinds9={"youthTrial","youthBid","youthSign","youthAccept","youthDrop","callMhl","returnMhl"};
        static readonly string[] YouthActions9={"Просмотр","Предложить за права","Первый контракт","Принять предложение","Отказаться от прав","Вызвать в КХЛ","Вернуть в МХЛ"};

        sealed class YouthRow9
        {
            internal Player Player;
            internal string League,School,Country,Owner,Rights,Band,Trend;
            internal int Age,Games,Minutes,Goals,Assists,Shots,Against,Estimate;
            internal bool Goalie=>Player.Position=="Вратарь";
            internal double Saves=>Shots==0 ? 0 : 100.0*(Shots-Against)/Shots;
        }

        string YouthBlock9(Player p,int i)=>i<5 ? game.YouthIssue9(p,YouthKinds9[i]) : game.Movement9(game.Club,p,i==5);

        void OpenYouthMarket9(string focus=null)
        {
            if(FocusDesk(YouthCaption9))
            {
                if(focus!=null)(Desks.First(d=>d.Text==YouthCaption9).Tag as Action<string>)?.Invoke(focus);
                return;
            }
            Action update;
            var f=YouthMarketWindow9(focus,out update);
            ShowDesk(f,update);
        }

        Form YouthMarketWindow9(string focus,out Action update)
        {
            var f=new Form{Name="YouthMarket9",Text=YouthCaption9,Font=new Font("Segoe UI",10),
                MinimumSize=new Size(850,590),ClientSize=new Size(1190,710),BackColor=Color.White,
                StartPosition=FormStartPosition.CenterParent};
            var layout=Look73.Layout(new[]{48,78,0,39,94,50});
            f.Controls.Add(layout);
            var title=Look73.Title("",14,true);
            var filters=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=6,RowCount=2,BackColor=Look73.Pale};
            foreach(int width in new[]{21,13,20,16,13,17})filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,width));
            for(int i=0;i<2;i++)filters.RowStyles.Add(new RowStyle(SizeType.Percent,50));
            var search=new TextBox{Name="YouthSearch9",AccessibleName="Поиск по имени, школе или владельцу"};
            var hint=new ToolTip();
            hint.SetToolTip(search,"Поиск по имени, школе или владельцу прав");
            var boxes=new List<ComboBox>();
            ComboBox Filter(string key,params string[] values)
            {
                var cb=Choice(values);
                cb.Name="Youth"+key+"9";cb.DropDownWidth=230;cb.SelectedIndex=0;
                boxes.Add(cb);
                return cb;
            }
            var league=Filter("League","Все лиги");
            var school=Filter("School","Все школы");
            var role=Filter("Role","Все амплуа","Нападающий","Защитник","Вратарь");
            var age=Filter("Age","Возраст");
            var nation=Filter("Country","Гражданство");
            var rights=Filter("Rights","Статус прав","Наш клуб","Другой клуб","Свободен","Независимая школа","Независимый клуб ВХЛ");
            var time=Filter("Minutes","Минуты","Без минут","От 60 мин","От 180 мин","От 360 мин","От 600 мин");
            var metrics=Filter("Metric","Статистика МХЛ","Очки от 10","Голы от 5","Передачи от 5","Минут за матч от 15","Отражено от 90%","КН до 2,50");
            var trend=Filter("Trend","Динамика","Рост","Стабильно","Снижение","Нет игр");
            var level=Filter("Estimate","Оценка","От 60","От 65","От 70","От 75","От 80","Без оценки");
            var action=Filter("Action",new[]{"Доступность"}.Concat(YouthActions9).ToArray());
            filters.Controls.Add(search,0,0);
            for(int i=0;i<boxes.Count;i++)filters.Controls.Add(boxes[i],(i+1)%6,(i+1)/6);
            foreach(Control item in filters.Controls){item.Anchor=AnchorStyles.Left|AnchorStyles.Right;item.Margin=new Padding(5,2,5,2);}

            var grid=Look73.Table(new[]{"Хоккеист","Лига","Амплуа","Лет","Оценка","Школа","И","Мин","О / ОБ%","Динамика","Права","Страна"},
                new[]{176,70,116,54,86,158,50,62,88,103,158,124});
            grid.Name="YouthGrid9";grid.Columns[0].Frozen=true;
            grid.Columns[8].ToolTipText="Полевые — очки. Вратари — процент отражённых бросков при известных бросках.";
            grid.Columns[9].ToolTipText="Изменение доверия штаба по выступлениям в МХЛ";
            grid.Columns[4].ToolTipText="Диапазон по сведениям клуба. Фильтр использует середину диапазона.";
            var name=Look73.Title("",12,true);
            name.ForeColor=Look73.Mint;
            var info=new TextBox{Name="YouthTerms9",ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,
                ForeColor=Look73.Ink,BackColor=Look73.Pale,BorderStyle=BorderStyle.FixedSingle,Dock=DockStyle.Fill};
            var buttons=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoScroll=true,WrapContents=false};
            var selectAction=Look73.Button("Действия  ▾",true);
            var terms=Look73.Button("Условия");
            var scout=Look73.Button("Наблюдать");
            var profile=Look73.Button("Профиль");
            var compare=Look73.Button("Сравнить");
            var history=Look73.Button("Сезоны");
            var clear=Look73.Button("Сброс");
            buttons.Controls.AddRange(new Control[]{selectAction,terms,scout,profile,compare,history,clear});
            int line=0;
            foreach(Control x in new Control[]{title,filters,grid,name,info,buttons})layout.Controls.Add(x,0,line++);

            grid.SortCompare+=(s,e)=>{
                if(e.Column.Index!=4 && e.Column.Index!=8)return;
                var a=(YouthRow9)grid.Rows[e.RowIndex1].Tag;
                var b=(YouthRow9)grid.Rows[e.RowIndex2].Tag;
                double Value(YouthRow9 r)=>e.Column.Index==4?r.Estimate:r.Goalie?r.Saves:r.Goals+r.Assists;
                e.SortResult=Value(a).CompareTo(Value(b));
                e.Handled=true;
            };
            bool busy=false;
            var rows=new List<YouthRow9>();
            var menu=new ContextMenuStrip{ShowImageMargin=false,Font=f.Font};
            YouthRow9 Pick()=>grid.CurrentRow?.Tag as YouthRow9;
            Player Current()=>Pick()?.Player;
            bool Regular(Player p)=>!YouthRoute9(p);
            string Terms(Player p)
            {
                if(!Regular(p))return game.YouthTerms9(p);
                if(game.Independent41.Contains(p))return Affiliate.NameOf(p.AffiliateId)+" · независимый клуб ВХЛ. "+OfferIssue36(p);
                return (p.Team<0?"Свободный агент · условия на общем рынке":game.ContractText41(p))+
                    (p.Team!=game.Club?"\r\n"+(OfferIssue36(p)??"Доступны переговоры на общем рынке."):"");
            }
            string Quote(Player p)=>Terms(p)+"\r\n"+game.YouthTip9(p);
            void Detail()
            {
                if(busy || f.IsDisposed)return;
                var r=Pick(); var p=r?.Player;
                profile.Enabled=terms.Enabled=selectAction.Enabled=history.Enabled=compare.Enabled=p!=null;
                scout.Enabled=p!=null && (Projection.Actions82(game,p)&PlayerOptions231.Scout)!=0;
                name.Text=p==null?"Фильтры не дали результатов":p.Name+"   /   "+r.Rights+" · "+r.Owner+
                    "   /   "+p.MeasurementsText();
                info.Text=p==null?"Снимите часть ограничений или нажмите «Сброс».":Quote(p)+"\r\nМХЛ за сезон · "+
                    (r.Games==0 ? "нет зарегистрированных игр" : r.Games+" игр · "+r.Minutes+" мин · "+
                    (r.Goalie ? r.Shots+" бросков · "+r.Against+" пропущено" : r.Goals+" голов · "+r.Assists+" передач"));
            }
            bool Matches(YouthRow9 r)
            {
                if(league.SelectedIndex>0 && league.Text!=r.League || school.SelectedIndex>0 && school.Text!=r.School ||
                    role.SelectedIndex>0 && role.Text!=r.Player.Position || age.SelectedIndex>0 && age.Text!=r.Age.ToString() ||
                    nation.SelectedIndex>0 && nation.Text!=r.Country || rights.SelectedIndex>0 && rights.Text!=r.Rights ||
                    trend.SelectedIndex>0 && trend.Text!=r.Trend)return false;
                string q=search.Text.Trim();
                if(q.Length>0 && (r.Player.Name+" "+r.Owner+" "+r.School).IndexOf(q,StringComparison.CurrentCultureIgnoreCase)<0)return false;
                if(level.SelectedIndex==6 ? r.Estimate>0 : level.SelectedIndex>0 && r.Estimate<55+level.SelectedIndex*5)return false;
                if(time.SelectedIndex==1 ? r.Minutes>0 : time.SelectedIndex>1 &&
                    r.Minutes<new[]{0,0,60,180,360,600}[time.SelectedIndex])return false;
                switch(metrics.SelectedIndex)
                {
                    case 1:if(r.Goalie || r.Goals+r.Assists<10)return false;break;
                    case 2:if(r.Goalie || r.Goals<5)return false;break;
                    case 3:if(r.Goalie || r.Assists<5)return false;break;
                    case 4:if(r.Games==0 || r.Minutes<15*r.Games)return false;break;
                    case 5:if(!r.Goalie || r.Saves<90)return false;break;
                    case 6:if(!r.Goalie || r.Minutes==0 || r.Against*60>2.5*r.Minutes)return false;break;
                }
                return action.SelectedIndex<=0 || YouthBlock9(r.Player,action.SelectedIndex-1)==null;
            }
            void Render()
            {
                if(busy || f.IsDisposed)return;
                busy=true;
                string keep=focus??Current()?.Id; focus=null;
                grid.SuspendLayout();
                try
                {
                    grid.Rows.Clear(); int slot=0;
                    foreach(var r in rows.Where(Matches))
                    {
                        var p=r.Player;
                        int index=grid.Rows.Add(p.Name,r.League,p.Position,r.Age,r.Band,r.School,r.Games,r.Minutes,
                            r.Games==0 ? "—":r.Goalie ? (r.Shots==0?"—":r.Saves.ToString("F1")+"%"):(r.Goals+r.Assists).ToString(),
                            r.Trend,r.Owner,r.Country);
                        grid.Rows[index].Tag=r;
                        if(keep==p.Id)slot=index;
                    }
                    if(grid.Rows.Count>0)grid.CurrentCell=grid[0,slot];
                    title.Text=YouthCaption9+"    /    "+Hockey.Clubs[game.Club]+"    ·    "+game.Date.ToString("dd.MM.yyyy")+
                        "    ·    "+grid.Rows.Count+" из "+rows.Count;
                }
                finally{grid.ResumeLayout();busy=false;}
                Detail();
            }
            void Options(ComboBox cb,IEnumerable<string> values)
            {
                string keep=cb.Text;object first=cb.Items[0];
                cb.Items.Clear();cb.Items.Add(first);
                cb.Items.AddRange(values.Distinct().OrderBy(x=>x).ToArray());
                cb.SelectedIndex=Math.Max(0,cb.Items.IndexOf(keep));
            }
            void Reload()
            {
                if(f.IsDisposed || busy)return;
                busy=true;
                try
                {
                    rows.Clear();
                    var stats=game.JuniorStats41.Where(x=>x.Year==game.SeasonYear).ToLookup(x=>x.Id);
                    var junior=new HashSet<string>(game.Youth41.Select(p=>p.Id));
                    foreach(var p in game.YouthMarket9().GroupBy(x=>x.Id).Select(x=>x.First()))
                    {
                        var a=stats[p.Id]; bool independent=game.Independent41.Contains(p);
                        string state=p.Owner9>=0 ? (p.Owner9==game.Club?"Наш клуб":"Другой клуб") :
                            junior.Contains(p.Id)?"Независимая школа":independent?"Независимый клуб ВХЛ":"Свободен";
                        string schoolName=p.JuniorClub41>0 ? History5.School(p.JuniorClub41) : "Без школы";
                        game.RatingBand36(p,out int lo,out int hi);
                        double trendValue=game.YouthTrust9(p);
                        rows.Add(new YouthRow9{Player=p,Age=p.DisplayAge344(game.Date),Country=ForeignQuota.DisplayCountry(p),
                            League=junior.Contains(p.Id)?"МХЛ":p.AffiliateId>0?"ВХЛ":p.Team<0?"Вне лиг":game.LeagueName7(p.Team),
                            School=schoolName,Rights=state,Owner=p.Owner9>=0?Hockey.Clubs[p.Owner9]:junior.Contains(p.Id)?schoolName:independent?Affiliate.NameOf(p.AffiliateId):"Свободен",
                            Games=a.Sum(x=>x.Games),Minutes=a.Sum(x=>x.Minutes),Goals=a.Sum(x=>x.Goals),Assists=a.Sum(x=>x.Assists),
                            Shots=a.Sum(x=>x.Shots),Against=a.Sum(x=>x.Against),Band=lo<hi?game.Rating36(p):"—",
                            Estimate=lo<hi?game.Mid36(p):0,Trend=!a.Any(x=>x.Games>0)?"Нет игр":
                                trendValue>.5?"Рост":trendValue<-.5?"Снижение":"Стабильно"});
                    }
                    rows=rows.OrderByDescending(x=>x.Estimate).ThenBy(x=>x.Player.Name).ToList();
                    Options(league,rows.Select(x=>x.League));Options(school,rows.Select(x=>x.School));
                    Options(age,rows.Select(x=>x.Age.ToString()));Options(nation,rows.Select(x=>x.Country));
                }
                finally{busy=false;}
                Render();
            }
            void Reset(string id)
            {
                busy=true;
                search.Clear();
                foreach(var cb in boxes)cb.SelectedIndex=0;
                busy=false;
                focus=id;Reload();
            }
            void Actions(Control target,Point at)
            {
                var p=Current();if(p==null)return;
                while(menu.Items.Count>0)menu.Items[0].Dispose();
                int day=game.Day,club=game.Club;
                string quote=Terms(p);
                for(int i=0;i<YouthKinds9.Length;i++)
                {
                    int actionIndex=i;
                    string issue=YouthBlock9(p,i);
                    var item=new ToolStripMenuItem(YouthActions9[i]){Enabled=issue==null,ToolTipText=issue??quote};
                    item.Click+=delegate
                    {
                        if(game.Day!=day || game.Club!=club || Current()!=p || Terms(p)!=quote ||
                            YouthBlock9(p,actionIndex)!=null)
                        {Reload();info.Text="Условия изменились. Проверьте предложение заново.\r\n"+info.Text;return;}
                        var order=NewOrder231(YouthKinds9[actionIndex],p);
                        if(MessageBox.Show(f,quote+"\r\n\r\n"+YouthActions9[actionIndex]+" · "+p.Name+"?",
                            YouthCaption9,MessageBoxButtons.OKCancel,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.OK)return;
                        var result=Decide231(order);
                        Reload(); info.Text=result+"\r\n"+info.Text;
                    };
                    menu.Items.Add(item);
                }
                if(Regular(p) && p.Team!=game.Club)
                    menu.Items.Add(new ToolStripMenuItem("Переговоры на общем рынке…",null,(s,e)=>OpenNegotiation36(p))
                        {Enabled=OfferIssue36(p)==null,ToolTipText=OfferIssue36(p)??"Открыть условия перехода"});
                menu.Items.Add(new ToolStripSeparator());
                foreach(var b in new[]{terms,profile,scout,compare,history})
                    menu.Items.Add(new ToolStripMenuItem(b.Text,null,(s,e)=>b.PerformClick()){Enabled=b.Enabled});
                menu.Show(target,at);
            }
            grid.SelectionChanged+=(s,e)=>Detail();
            grid.CellDoubleClick+=(s,e)=>{if(e.RowIndex>=0)profile.PerformClick();};
            grid.CellMouseDown+=(s,e)=>{if(e.Button==MouseButtons.Right && e.RowIndex>=0 && e.ColumnIndex>=0)
                grid.CurrentCell=grid[e.ColumnIndex,e.RowIndex];};
            grid.MouseUp+=(s,e)=>{if(e.Button==MouseButtons.Right && grid.HitTest(e.X,e.Y).RowIndex>=0)Actions(grid,e.Location);};
            grid.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;profile.PerformClick();}
                if(e.KeyCode==Keys.Apps || e.KeyData==(Keys.Shift|Keys.F10)){e.SuppressKeyPress=true;selectAction.PerformClick();}};
            foreach(var cb in boxes)cb.SelectedIndexChanged+=(s,e)=>Render();
            search.TextChanged+=(s,e)=>Render();
            clear.Click+=(s,e)=>Reset(null);
            profile.Click+=(s,e)=>OpenProfile(Current(),f);
            scout.Click+=(s,e)=>OpenScoutPickerV2(Current());
            compare.Click+=(s,e)=>OpenCompare36(Current());
            history.Click+=(s,e)=>OpenPlayerHistory(Current());
            terms.Click+=delegate{
                var p=Current();if(p==null)return;
                Desk14.Note(f,Quote(p)+"\r\n\r\n"+string.Join("\r\n",YouthActions9.Select((label,i)=>
                    label+" · "+(YouthBlock9(p,i)??"доступно"))),p.Name+" · условия");
            };
            selectAction.Click+=delegate{Actions(selectAction,new Point(0,selectAction.Height));};
            f.Shown+=(s,e)=>Reload();
            f.FormClosed+=(s,e)=>{menu.Dispose();hint.Dispose();};
            f.Tag=(Action<string>)Reset;
            update=Reload;
            return f;
        }
    }
}
