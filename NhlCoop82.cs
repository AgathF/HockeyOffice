using System;
using System.Linq;
using System.Windows.Forms;
using static HockeyOffice.ClubUi;

namespace HockeyOffice
{
    // Keep integer accounting units in editors as well as payloads.
    // The payroll ledger itself always shows amounts in whole USD.
    internal static class NhlMoney82
    {
        internal static string Caption(int team,string text)
        {
            if(!Nhl82.Is(team) || string.IsNullOrEmpty(text))return text;
            return text.Replace("млн ₽","× 100 тыс. USD").Replace("₽","× 0,1 USD");
        }

        internal static void Format(ClubPage23 page)
        {
            int t=page.Team;
            if(!Nhl82.Is(t))return;
            string Convert(string s)=>Caption(t,s);
            page.Caption=Convert(page.Caption);
            page.Columns=page.Columns.Select(Convert).ToArray();
            foreach(var r in page.Rows)
            {
                r.Info=Convert(r.Info);
                r.Submit=Convert(r.Submit);
                r.Cells=r.Cells.Select(Convert).ToArray();
                if(r.Fields==null)continue;
                foreach(var field in r.Fields)
                {
                    field.Label=Convert(field.Label);
                    if(field.Options!=null)field.Options=field.Options.Select(Convert).ToArray();
                }
            }
        }
    }

    // Private financial projection and negotiations are scoped by Session.Handle.
    // These are intentionally not fields of LeagueView / SeasonData.
    internal sealed partial class Overview
    {
        public NhlCapView82 Cap82;
        public NhlExchange82 Trades82;
    }

    internal sealed partial class Order
    {
        internal Order NhlSwap82(string theirId,string action)
        {
            Arg=action;
            Ref23=theirId;
            return this;
        }
    }

    internal static partial class Rules23
    {
        static void RegisterNhl82()
        {
            Add("vhlwaiver87",o=>!Nhl82.Is(o.Club) && Only(o,"t"),d=>d.VhlWaiver87(),Impact231.Roster);
            Add("cap82",o=>Nhl82.Is(o.Club) &&
                ((o.Arg=="auto" || o.Arg=="register")?Only(o,"a"):
                (o.Arg=="send" || o.Arg=="recall" || o.Arg=="ltir" || o.Arg=="claim87" || o.Arg=="unclaim87") && Only(o,"ta")),
                d=>d.Cap82(),Impact231.Roster);
            Add("swap82",o=>Nhl82.Is(o.Club) && Only(o,"tab") && Token(o.Ref23) && o.Target!=o.Ref23 &&
                (o.Arg=="offer" || o.Arg=="accept" || o.Arg=="reject" || o.Arg=="withdraw"),
                d=>d.Swap82(),Impact231.Roster);
        }

        // Shared by local and hosted commands. Never route a domestic USD
        // contract through the RUB purchase, loan or compensation editor.
        static bool LeagueRoute82(Order o)
        {
            switch(o.Kind)
            {
                case "offer": return o.Seller<0 || !Nhl82.Is(o.Club) && !Nhl82.Is(o.Seller);
                case "package":case "sell":case "leagueTrade":
                    return !Nhl82.Is(o.Club) && !Nhl82.Is(o.Seller);
                case "exhibition24":case "affiliation":
                    return !Nhl82.Is(o.Club) && !Nhl82.Is(Registry7.Slot(o.Option));
                case "license24":case "linkReply24":case "friendly":case "claim":case "draft":
                case "graduate":case "promote":case "down":case "rehab":case "release":
                case "exchange":case "expiredSwap":
                    return !Nhl82.Is(o.Club);
                default: return true;
            }
        }
    }

    internal sealed partial class Decision231
    {
        internal Answer Cap82()
        {
            if(!game.HasNhl82 || !Nhl82.Is(club))return invalid;
            string issue=game.CapOrder82(o.Arg,o.Target);
            if(issue!=null)return Answer.No(issue);
            if(o.Arg=="claim87")return Answer.Yes("НХЛ · заявка с отказов подана до следующего утра.");
            if(o.Arg=="unclaim87")return Answer.Yes("НХЛ · заявка отозвана.");
            if(o.Arg=="send" && p!=null && p.WaiverUntil>game.Day)return Answer.Yes(game.WaiverText87(p));
            return Answer.Yes("НХЛ · заявка и ведомость обновлены.");
        }

        internal Answer Swap82()
        {
            if(!game.HasNhl82 || !Nhl82.Is(club))return invalid;
            string issue=game.Swap82(o.Target,o.Ref23,o.Arg);
            return issue==null?Answer.Yes("НХЛ · решение по обмену принято."):Answer.No(issue);
        }
    }

    internal sealed partial class Session
    {
        // Check the final ready command and each day of host skip. A
        // non-owner sees only the club that needs to review its registration.
        string RegistrationBlock82(Manager requester,bool all)
        {
            if(!game.HasNhl82)return null;
            foreach(var owner in Data.Members.Where(x=>(all || x==requester) && Nhl82.Is(x.Club)))
            {
                string issue=game.RegistrationForAdvance15(owner.Club);
                if(issue==null)continue;
                return owner==requester?issue:"Проверьте заявку НХЛ в клубе «"+Hockey.Clubs[owner.Club]+"».";
            }
            return null;
        }
    }

    internal static partial class Projection
    {
        internal static PlayerOptions231 Actions82(Career c,Player p)
        {
            var a=Actions231(c,p);
            if(!c.HasNhl82)return a;
            if(Nhl82.Is(c.Club) || Nhl82.Is(p.Team))
                a&=~(PlayerOptions231.Sell|PlayerOptions231.Farm|PlayerOptions231.Swap);
            if(!c.Domestic82(c.Club,p) || Nhl82.Is(p.Team))
                a&=~PlayerOptions231.Offer;
            return a;
        }

        internal static Board24 NhlBoard82(Career c,int team)
        {
            var schedule=c.NhlPreseason82(c.SeasonYear).Where(f=>f.Home==team || f.Away==team);
            var info=string.Join("\r\n",schedule.Select(f=>c.DateOf(f.Day)+"   "+Hockey.Clubs[f.Home]+" — "+Hockey.Clubs[f.Away]));
            return new Board24{
                League="НХЛ",Upper=c.Khl7(),Lower=c.Vhl7(),Partners=Array.Empty<int>(),
                Requests=Array.Empty<string>(),Labels=Array.Empty<string>(),Dynamic=c.Dynamic7,
                Review=Hockey.Clubs[team]+"   ·   "+Nhl82.Division(team)+"   ·   "+c.ArenaName63(team)+
                    "   ·   "+c.Capacity(team)+" мест\r\nГлавный тренер — "+c.HeadName(team)+
                    ". Цель правления — топ-"+Career.ProfileFor(team).Target+".\r\n"+
                    "Принципиальный соперник — "+NhlData82.Rivals[team-Nhl82.First]+
                    ". Кубков Стэнли у организации — "+NhlData82.Cups[team-Nhl82.First]+".\r\n\r\n"+
                    (c.Draft84==null?"":"27 июня пройдёт драфт НХЛ. Изучите кандидатов заранее или поручите выбор штабу.\r\n")+
                    "Четыре предсезонных матча назначены автоматически.\r\n"+info,
                Partnership="Ведомость отражает текущие обязательства клуба в USD. Переводы между резервом и заявкой доступны в ней же."+
                    "\r\nОбмены между клубами НХЛ сохраняют договоры. Для предложений другого менеджера откройте «Обмены НХЛ»."+
                    "\r\nВступление в КХЛ и договоры с фарм-клубами ВХЛ к НХЛ не применяются."
            };
        }
    }

    internal sealed partial class CoopDesk
    {
        readonly Label terms82=Label("млн ₽"),offers82=Label("");
        readonly Button ledger82,exchange82,draft84,worldMarket85;
        DraftWindow84 draftDesk84;
        InternationalWindow85 worldDesk85;

        static string Rating82(PlayerRow p)=>p.RatingText36??"—";
        static string Salary82(PlayerRow p)=>p.Pay422??(p.Team<0 || p.Wage==0?"—":
            Nhl82.Is(p.Team)?(p.Wage/10m).ToString("0.0")+" млн USD":Pay29.Text(p.Wage,p.Cut29)+" млн ₽");

        void Money82(Overview v)
        {
            var cap=v.Cap82;
            ledger82.Visible=cap!=null;
            exchange82.Visible=v.Trades82!=null;
            draft84.Visible=Nhl82.Is(v.Club) && v.Draft84!=null;
            worldMarket85.Visible=v.International85!=null;
            int waiting=v.International85?.Inbox.Count(r=>r.CanAccept)??0;
            worldMarket85.Text="Международный рынок"+(waiting==0?"":" ("+waiting+")");
            draft84.Text=v.Draft84?.CanPick==true?"Ваш выбор на драфте":"Драфт и права НХЛ";
            fee.Enabled=cap==null;
            terms82.Text=cap==null?"млн ₽":"× 100 тыс. USD";
            offers82.Text=cap==null?"Мои переговоры и входящие предложения. Суммы в млн ₽.":
                "Оклады в сотнях тысяч USD. Входящие и исходящие обмены — в разделе «НХЛ».";
            if(cap!=null)
                money.Text="Бюджет "+(v.Cash/10m).ToString("0.0")+" млн USD   ·   Заявка "+
                    (cap.Used/1000000m).ToString("0.000")+" / "+(cap.Limit/1000000m).ToString("0.0")+
                    " млн USD   ·   Далее   "+v.NextGame;
        }

        // Re-read the current manager's projection before opening the order editor.
        MarketRow85 InternationalRow36(PlayerRow p) =>
            State?.International85?.Players.FirstOrDefault(r=>r.Id==p?.Id);

        internal string InternationalIssue36(PlayerRow p) => MarketRow85.Issue36(InternationalRow36(p));
        void InternationalEditor36(PlayerRow p) => OpenInternational85(p.Id);

        bool Market82(PlayerRow p)
        {
            if(p==null || p.Team==State.Club)return false;
            if(p.International36)
            {
                var issue=InternationalIssue36(p);
                if(issue==null)InternationalEditor36(p);
                else Info(issue,true);
                return true;
            }
            if(p.Block87!=null)
            {
                if((p.Actions & PlayerOptions231.Swap)!=0)PackageDialog23(p.Team,p.Id);
                else Info(p.Block87,true);
                return true;
            }
            if(p.Team<0 || !Nhl82.Is(p.Team) && !Nhl82.Is(State.Club))return false;
            if(Nhl82.Is(p.Team) && Nhl82.Is(State.Club) && !p.Extra36)OpenNhl82(true,p.Id);
            else Info("Игрок недоступен для этого обмена. Проверьте лигу и заявку.",true);
            return true;
        }

        internal void OpenInternational85(string focusId=null)
        {
            if(offline || State?.International85==null || worldDesk85!=null)return;
            Answer Submit(Order order)
            {
                if(Busy)return Answer.No("Идёт обновление. Повторите решение после синхронизации.");
                Answer reply=null;
                string issue=Submit82(order,a=>reply=a);
                return reply??Answer.No(issue);
            }
            using(var window=new InternationalWindow85(State.Club,State.International85,
                (kind,id)=>Order.Make(State,kind,id),Submit,()=>offline?null:State.International85,focusId))
            {
                worldDesk85=window;
                try{window.ShowDialog(this);}
                finally{worldDesk85=null;}
            }
        }

        // Pin the reviewed state like Edit23. A command receives its result
        // synchronously here because the shared ledger editor immediately
        // re-reads the accepted state. Network failures use the normal retry
        // and receipt path (the original order id is retained).
        internal void BindTrade82(ListView list)
        {
            list.MouseDown+=(s,e)=>{
                if(e.Clicks==2 && e.Button==MouseButtons.Left && list.HitTest(e.Location).Item?.Tag is NhlTradePlayer82 choice &&
                    Person23(choice.Id) is PlayerRow p)Inspect23(p);
            };
        }
        void OpenNhl82(bool trades,string focus36=null)
        {
            if(Busy || offline || State?.Cap82==null)return;
            poll.Stop();
            try
            {
                if(trades)
                    NhlTradeDesk82.Show(this,()=>State.Trades82,
                        (mine,theirs,action)=>Submit82(Order.Make(State,"swap82",mine).NhlSwap82(theirs,action)),focus36);
                else
                    NhlCapDesk82.Show(this,()=>State.Cap82,
                        (action,id)=>Submit82(Order.Make(State,"cap82",string.IsNullOrEmpty(id)?null:id).With(arg:action)),
                        list=>{
                            PlayerRow At(System.Drawing.Point pt)=>list.HitTest(pt).Item?.Tag is NhlCapRow82 row && row.Id!=null ? Person23(row.Id):null;
                            list.MouseDown+=(sender,e)=>{
                                if(e.Clicks!=2 || e.Button!=MouseButtons.Left || !(At(e.Location) is PlayerRow person))return;
                                list.FindForm().Close();
                                BeginInvoke(new Action(()=>Inspect23(person)));
                            };
                            list.MouseUp+=(sender,e)=>{
                                if(e.Button==MouseButtons.Right && At(e.Location) is PlayerRow person)
                                    ShowMenu23(list,e.Location,person,list.FindForm().Close);
                            };
                        },focus36);
            }
            finally
            {
                if(!IsDisposed && !offline && !hotseat && !Busy)poll.Start();
            }
        }

        // Keep the normal sync timer running while waiting for other managers.
        // The modal window binds an order before confirmation, including its revision.
        void OpenDraft84()
        {
            if(offline || State?.Draft84==null || draftDesk84!=null)return;
            Answer Submit(Order order)
            {
                if(Busy)return Answer.No("Идёт обновление. Повторите выбор после синхронизации.");
                Answer reply=null;
                string issue=Submit82(order,a=>reply=a);
                return reply??Answer.No(issue);
            }
            using(var f=new DraftWindow84(State.Club,State.Draft84,(kind,id)=>Order.Make(State,kind,id),
                Submit,()=>offline?null:State.Draft84))
            {
                draftDesk84=f;
                try{f.ShowDialog(this);}
                finally{draftDesk84=null;}
            }
        }

        string Submit82(Order order,Action<Answer> answered=null)
        {
            if(offline || Busy)return "Сначала восстановите связь с хостом.";
            Busy=true;
            var query=DeskCommands231.Request(order);
            query.After=feed.Count;
            query.Version=State.League.Version;
            pending=query;
            try
            {
                UseWaitCursor=true;
                var r=call(query);
                if(r?.Protocol!=Wire.Protocol || r.Result==null || !Wire.Compatible344(r.View?.League))
                    throw new InvalidOperationException("Обновите кабинет менеджера.");
                Render(r.View);
                pending=null;
                roomUi.Connected(r.Online);
                Info(DeskCommands231.Notice(r.Result),!r.Result.Ok);
                answered?.Invoke(r.Result);
                return r.Result.Ok?null:r.Result.Text;
            }
            catch(Exception e)
            {
                ClearViews31();
                offline=true;
                body.Enabled=false;
                string message=roomUi.Paused(e);
                Info(message,true);
                return message;
            }
            finally
            {
                Busy=false;
                UseWaitCursor=false;
                roomUi.AllowRetry(true);
            }
        }
    }
}
