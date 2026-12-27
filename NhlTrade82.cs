using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;
using System.Drawing;
using System.Windows.Forms;

namespace HockeyOffice
{
    public sealed class NhlOffer82
    {
        [XmlAttribute] public string Give,Take;
        [XmlAttribute] public int From,To,Until;
    }
    public sealed class NhlTradePlayer82
    {
        public int Team,Age;
        public string Id,Caption,Name,Position,Pay,Value,Rating,End;
        public override string ToString()=>Caption;
    }
    public sealed class NhlExchange82
    {
        public int Team;
        public NhlTradePlayer82[] Choices;
        public NhlOffer82[] Pending;
    }

    public partial class Career
    {
        public List<NhlOffer82> NhlOffers82=new List<NhlOffer82>();
        public bool ShouldSerializeNhlOffers82()=>NhlOffers82.Count!=0;
        internal NhlExchange82 ExchangeView82(int team)
        {
            if(!HasNhl82 || !Nhl82.Is(team) || Club!=team)return null;
            NhlTradePlayer82 Choice(Player p)
            {
                string pay=VisibleWage41(p);
                // Only use the manager's displayed range for the estimated value.
                MarketBand422.Read(pay,out var low,out var high);
                double cost=(double)(low+high)*500000/MarketBand422.RubPerUsd;
                int age=p.DisplayAge344(Date);
                return new NhlTradePlayer82{
                    Id=p.Id,Team=p.Team,Name=p.Name,Position=p.Position,Age=age,
                    Pay=pay,Rating=Rating36(p),End=TradeEnd424(p),Value=TradeMerit82(p,team,cost).ToString("0.0"),
                    Caption=p.Name+" · "+p.Position+" · "+age+" · "+pay+" млн USD"
                };
            }
            return new NhlExchange82{Team=team,
                Pending=NhlOffers82.Where(x=>x.Until>=Day && (x.From==team || x.To==team)).Select(x=>new NhlOffer82{Give=x.Give,Take=x.Take,Until=x.Until,From=x.From,To=x.To}).ToArray(),
                Choices=Players.Where(p=>Nhl82.Is(p.Team)&&!p.Retired&&!p.Relief)
                    .OrderBy(p=>p.Position).ThenBy(p=>p.Name).Select(Choice).ToArray()};
        }

        // Relative value to the receiving GM. Do not query hidden potential.
        double TradeMerit82(Player p,int team,double costUsd)
        {
            double talent=Estimate9(team,p);
            double familiarity=EstimatedFit(p,team,ClubStyle(team));
            return talent*.78+familiarity*.22-.24*Math.Max(0,p.AgeIn(SeasonYear)-29)
                -.33*costUsd/1e6+.20*Math.Min(4,p.Years);
        }
        double SwapGain82(Player mine,Player other)
        {
            double Merit(Player p)=>TradeMerit82(p,mine.Team,Rate82(p,CapYear82).Net);
            return Merit(other)-Merit(mine);
        }
        internal string Swap82(string myId,string theirId,string action)
        {
            if(!HasNhl82 || !Nhl82.Is(Club))return "Нужен офис НХЛ.";
            var mine=Players.Find(p=>p.Id==myId && p.Team==Club);
            var other=Players.Find(p=>p.Id==theirId && p.Team!=Club && Nhl82.Is(p.Team));
            if(mine==null || other==null)return "Состав изменился. Обновите список игроков.";
            var request=NhlOffers82.Find(x=>x.Until>=Day && x.From==other.Team && x.To==Club && x.Give==theirId && x.Take==myId);
            var sent=NhlOffers82.Find(x=>x.Until>=Day && x.From==Club && x.To==other.Team && x.Give==myId && x.Take==theirId);
            if(action=="withdraw" || action=="reject")
            {
                if(!NhlOffers82.Remove(action=="withdraw"?sent:request))return "Нет действующего предложения.";
                MailTo(other.Team,"Обмены НХЛ",action=="withdraw"?"Заявка отозвана":"Клуб отказался",mine.Name+" / "+other.Name,Day);
                return null;
            }
            if(action!="offer" && (action!="accept" || request==null))return "Заявка больше недоступна.";
            string issue=CanSwap82(mine,other);
            if(issue!=null)return issue;
            if(action=="offer" && Managed(other.Team))
            {
                if(sent!=null || request!=null || NhlOffers82.Count(x=>x.From==Club && x.Until>=Day)>=8)
                    return "Проверьте действующие предложения. Лимит — восемь одновременно.";
                NhlOffers82.Add(new NhlOffer82{Give=myId,Take=theirId,From=Club,To=other.Team,Until=Day+5});
                MailTo(other.Team,"Обмены НХЛ","Предложение от "+Hockey.Clubs[Club],mine.Name+" за "+other.Name+
                    ". До "+DateOf(Day+5)+" откройте «Обмены НХЛ».",Day);
                return null;
            }
            if(!Managed(other.Team) && SwapGain82(other,mine)<.35)
                return "Менеджер отклонил обмен. С учётом возраста, соответствия тактике и нагрузки на бюджет клуб ценит своего игрока выше.";
            ExecuteSwap82(mine,other);
            return null;
        }

        void ExecuteSwap82(Player a,Player b)
        {
            int first=a.Team,second=b.Team;
            int start=Transactions41.Count;
            foreach(var p in new[]{a,b})
            {
                int from=p.Team,to=from==first?second:first;
                if(Room==null || !Managed(from))EndPlayerCommitments(p);
                MovePlayer(p,to);
                p.ClubEntryDay=Day;p.ReviewFrom=Day;p.AppearanceDays.Clear();
                Route5(p,"Обмен НХЛ",from,to,Hockey.Clubs[from],Hockey.Clubs[to],"НХЛ","НХЛ",Managed(from)?"Менеджер":"ИИ");
            }
            MoveContracts82(a,b);
            foreach(var d in Transactions41.Skip(start).Where(x=>x.Kind=="Обмен НХЛ"))
                d.Exchange18=d.Player==a.Id?View18(second,a,b):View18(first,b,a);
            Changed62(first,true);Changed62(second,true);
            foreach(var x in NhlOffers82.Where(x=>x.Give==a.Id || x.Take==a.Id || x.Give==b.Id || x.Take==b.Id).ToArray())
            {
                NhlOffers82.Remove(x);
                if((x.Give==a.Id && x.Take==b.Id) || (x.Give==b.Id && x.Take==a.Id))continue;
                foreach(int t in new[]{x.From,x.To})if(Managed(t))
                    MailTo(t,"Обмены НХЛ","Пересмотрите предложение","Игрок сменил клуб. Заявка снята без расчёта. Выберите другой договор.",Day);
            }
            string notice=a.Name+" → "+Hockey.Clubs[second]+", "+b.Name+" → "+Hockey.Clubs[first];
            Log("Обмен НХЛ · "+notice);
            foreach(int t in new[]{first,second})if(Managed(t))MailTo(t,"Обмены НХЛ","Обмен завершён",notice,Day);
        }

        // Cover a forecast demotion as well as today's floor. Partial progress
        // requires a genuine two-sided exchange and never counts as a filing.
        bool TradeLimit15(int t,int y,long cushion=0,bool urgent=false,long saving=0)
        {
            var v=Count82(t,y);
            long gap=saving>0?saving:NhlRules82.Lower(y)+cushion-v.Floor;
            if(gap<=0 || v.Exception>0 || saving==0 && v.Used>v.Limit(y) || Freeze87 || Date>NhlRules82.Deadline(y))return false;
            bool Busy(int team)=>Managed(team) || AgentOffers.Any(o=>o.Club==team) ||
                InternationalBids85.Any(o=>o.Buyer==team) ||
                Main82(team).Any(p=>p.WaiverUntil>0 || p.ClubEntryDay==Day && (team!=t || !urgent));
            if(Busy(t))return false;
            var active=Main82(t).ToArray();
            // Optimistic bound. Keep IR charges, ignore positional and
            // assignment constraints. Ordinary roster help gets first choice.
            long Gain(Player p)=>Rate82(p,y).Net-Rate82(p,y).Charge(true);
            var movable=active.Where(p=>!OnIr88(p,y,Day)).ToArray();
            long internalGain=movable.Concat(Subs82(t).Where(Ready88)).Select(Gain)
                .OrderByDescending(x=>x).Take(23).Sum()-movable.Sum(Gain);
            if(!urgent && saving==0 && cushion==0 && internalGain>=gap)return false;

            bool Free(Player p)=>Ready88(p) && !OnCall88(p) && p.ListedUntil42<=Day && Day-p.ClubEntryDay>=28;
            var offers=Players.Where(p=>Nhl82.Is(p.Team) && p.Team!=t && !Managed(p.Team) && Free(p))
                .ToLookup(p=>p.Position);
            bool eve=Date<NhlRules82.Filing(y);
            var pairs=from a in active.Where(Free)
                      from b in offers[a.Position]
                      let gain=(saving>0?-1:1)*(Rate82(b,y).Net-Rate82(a,y).Net)
                      where gain>=(saving>0?gap:Math.Min(gap,NhlRules82.Minimum(y))) && SwapGain82(b,a)>=.35
                      let score=SwapGain82(a,b)
                      where score>=.35
                      select new {a,b,score,gain};
            bool Legal(Player give,Player take,bool partial)
            {
                int team=give.Team;
                var after=Count82(team,y,Main82(team).Where(p=>p!=give).Concat(new[]{take}));
                // CanSwap82 already checked positions, clauses, cap and
                // future years. A partial improvement is never a filing.
                if(!partial && (Valid82(after,y)!=null || !SafePartner15(team,give,take)))return false;
                long delta=(after.Cash-Count82(team,y).Cash)*10;
                if(delta<=0)return true;
                var plan=Forecast41(team,delta);
                return Accounts[team].Unpaid73==0 && Available14(team)>=delta/12 && plan.Low>=plan.Bids;
            }
            foreach(var pair in pairs.OrderByDescending(x=>x.gain>=gap).ThenByDescending(x=>x.gain<gap?x.gain:0)
                .ThenByDescending(x=>x.score).ThenBy(x=>x.gain)
                .ThenBy(x=>x.a.Id,StringComparer.Ordinal).ThenBy(x=>x.b.Id,StringComparer.Ordinal))
            {
                int partner=pair.b.Team;
                if(Busy(partner) || ValidateSwap18(pair.a,pair.b,false,true)!=null ||
                    !Legal(pair.a,pair.b,pair.gain<gap || v.Active>MaxActive82(y)) || !Legal(pair.b,pair.a,false))continue;
                ExecuteSwap82(pair.a,pair.b);
                // The other club may already have completed its morning.
                if(!eve)Balance82(partner,true);
                Trace62(t,(saving>0?"НХЛ · обмен до окончания льготы · ":"НХЛ · обмен для достижения пола · ")+NhlRules82.Usd(pair.gain));
                return true;
            }
            return false;
        }

        void NhlMarketDay82()
        {
            NhlOffers82.RemoveAll(o=>o.Until<Day || !Players.Any(p=>p.Id==o.Give && p.Team==o.From) ||
                !Players.Any(p=>p.Id==o.Take && p.Team==o.To));
            if(Date>NhlRules82.Deadline(CapYear82) || Day%10!=7)return;
            var clubs=Nhl82.Teams.Where(t=>!Managed(t)).ToArray();
            var players=Players.Where(p=>!p.Retired && clubs.Contains(p.Team) && p.ReturnDay<=Day && Day-p.ClubEntryDay>=28)
                .ToLookup(p=>p.Team);
            foreach(int team in clubs.OrderBy(t=>Health.Risk(t+"/"+Day)))
            {
                var a=players[team].OrderBy(p=>EstimatedFit(p,team,ClubStyle(team))).FirstOrDefault();
                if(a==null)continue;
                foreach(var b in clubs.Where(t=>t!=team).SelectMany(t=>players[t])
                    .Where(b=>b.Position==a.Position && Math.Abs(Estimate9(team,b)-Estimate9(team,a))<=4 && Math.Abs(b.Wage-a.Wage)<=15))
                    if(SwapGain82(a,b)>.25 && SwapGain82(b,a)>.25 && CanSwap82(a,b)==null &&
                        SafePartner15(a.Team,a,b) && SafePartner15(b.Team,b,a))
                    {ExecuteSwap82(a,b);return;}
            }
        }
    }

    internal static class NhlTradeDesk82
    {
        internal static void Show(IWin32Window owner,Func<NhlExchange82> refresh,Func<string,string,string,string> command,string focus=null)
        {
            var f=new Form{Text="Обмены НХЛ",StartPosition=FormStartPosition.CenterParent,Font=new Font("Segoe UI",10),
                ClientSize=new Size(1480,750),MinimumSize=new Size(780,540),BackColor=Color.White};
            {
                var panel=Look73.Layout(new[]{42,38,0,48,108,50,58});f.Controls.Add(panel);
                var view=refresh();if(view==null){f.Dispose();return;}
                panel.Controls.Add(Look73.Title("Обмен НХЛ   ·   Ценность для нашего клуба в баллах   ·   Нагрузка в млн $   ·   Сортировка по заголовкам",11,true),0,0);
                var sides=new TableLayoutPanel{ColumnCount=2,RowCount=2,Dock=DockStyle.Fill,Margin=Padding.Empty};
                sides.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
                sides.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
                sides.RowStyles.Add(new RowStyle(SizeType.Absolute,38));
                sides.RowStyles.Add(new RowStyle(SizeType.Percent,100));
                panel.Controls.Add(sides,0,1);panel.SetRowSpan(sides,2);
                var club=new ComboBox{Dock=DockStyle.Fill,DropDownStyle=ComboBoxStyle.DropDownList};
                var mine=new TradeTable424(false){Name="Give82"};
                var other=new TradeTable424(false){Name="Take82"};
                sides.Controls.Add(Look73.Title("Отдаём   ·   "+Hockey.Clubs[view.Team],11,true),0,0);
                sides.Controls.Add(club,1,0);
                sides.Controls.Add(mine,0,1);sides.Controls.Add(other,1,1);
                var offer=Look73.Button("Предложить обмен",true);offer.Dock=DockStyle.Left;panel.Controls.Add(offer,0,3);
                var pending=Look73.Table(new[]{"Направление","Клуб","Отдаём","Получаем"},new[]{142,234,216,190});
                panel.Controls.Add(pending,0,4);
                var bar=new FlowLayoutPanel{Dock=DockStyle.Fill};
                var yes=Look73.Button("Принять",true);var no=Look73.Button("Отклонить");var cancel=Look73.Button("Отозвать");
                bar.Controls.AddRange(new[]{yes,no,cancel});panel.Controls.Add(bar,0,5);
                var note=Look73.Title("Выберите своего игрока, клуб и встречный контракт. ИИ отвечает сразу, у другого менеджера есть пять дней.",10);
                note.BackColor=Look73.Pale;panel.Controls.Add(note,0,6);
                int[] teams=Nhl82.Teams.Where(t=>t!=view.Team).OrderBy(t=>Hockey.Clubs[t]).ToArray();
                club.Items.AddRange(teams.Select(t=>"Получаем   ·   "+Hockey.Clubs[t]).ToArray());
                string Pick(TradeTable424 table)=>table.SelectedItems.Count==1?
                    ((NhlTradePlayer82)table.SelectedItems[0].Tag).Id:null;
                void LoadPlayers(TradeTable424 box,int t)
                {
                    string id=Pick(box)??focus;
                    var players=view.Choices.Where(p=>p.Team==t).ToArray();
                    var selected=players.FirstOrDefault(p=>p.Id==id)??players.FirstOrDefault();
                    box.BeginUpdate();
                    try
                    {
                        box.Items.Clear();
                        foreach(var p in players)
                            box.AddPick(p,p.Name,p.Position,p.Value,p.Pay,p.Rating,p.Age,p.End,p==selected);
                    }
                    finally{box.EndUpdate();}
                    if(box.IsHandleCreated && box.SelectedItems.Count==1)box.SelectedItems[0].EnsureVisible();
                }
                var target=view.Choices.FirstOrDefault(x=>x.Id==focus);
                club.SelectedIndex=target==null?0:Math.Max(0,Array.IndexOf(teams,target.Team));
                club.SelectedIndexChanged+=(s,e)=>LoadPlayers(other,teams[club.SelectedIndex]);
                void Redraw()
                {
                    LoadPlayers(mine,view.Team);LoadPlayers(other,teams[club.SelectedIndex]);pending.Rows.Clear();
                    foreach(var x in view.Pending)
                    {
                        bool byUs=x.From==view.Team;
                        var a=view.Choices.FirstOrDefault(p=>p.Id==(byUs?x.Give:x.Take));
                        var b=view.Choices.FirstOrDefault(p=>p.Id==(byUs?x.Take:x.Give));
                        if(a==null || b==null)continue;
                        pending.Rows[pending.Rows.Add(byUs?"Исходящее":"Входящее",Hockey.Clubs[b.Team],a.Caption.Split('·')[0],b.Caption.Split('·')[0])].Tag=x;
                    }
                }
                void Send(string action)
                {
                    string a,b;
                    if(action=="offer"){a=Pick(mine);b=Pick(other);}
                    else
                    {
                        var x=pending.CurrentRow?.Tag as NhlOffer82;if(x==null)return;
                        a=x.From==view.Team?x.Give:x.Take;b=x.From==view.Team?x.Take:x.Give;
                    }
                    if(a==null || b==null)return;
                    var left=view.Choices.FirstOrDefault(x=>x.Id==a);
                    var right=view.Choices.FirstOrDefault(x=>x.Id==b);
                    void Apply()
                    {
                        string result=command(a,b,action);
                        note.Text=result??"Решение принято. Статус предложения обновлён.";
                        if(Desk14.Host(f)==null){view=refresh();Redraw();}
                    }
                    if(action=="offer" || action=="accept")
                        Desk14.Ask(f,"Обмен НХЛ",left?.Caption+"\r\n⇄ "+right?.Caption+
                            "\r\nПодтвердить обмен? При согласии обеих сторон он будет проведён сразу.",Apply,
                            ()=>view.Choices.Any(x=>x.Id==a && x.Caption==left?.Caption) &&
                                view.Choices.Any(x=>x.Id==b && x.Caption==right?.Caption) &&
                                (action!="offer" || (Pick(mine)==a && Pick(other)==b)));
                    else Apply();
                }
                offer.Click+=(s,e)=>Send("offer");yes.Click+=(s,e)=>Send("accept");no.Click+=(s,e)=>Send("reject");cancel.Click+=(s,e)=>Send("withdraw");
                Redraw();
                focus=null;
                f.Shown+=(s,e)=>{
                    foreach(var list in new[]{mine,other})
                        if(list.SelectedItems.Count==1)list.SelectedItems[0].EnsureVisible();
                };
                if(owner is CoopDesk coop)
                    foreach(var list in new[]{mine,other})coop.BindTrade82(list);
                Desk14.Open(owner,f,()=>{view=refresh();if(view==null)f.Close();else Redraw();});
            }
        }
    }
}
