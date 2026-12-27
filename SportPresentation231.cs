using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    [Flags]
    internal enum PlayerOptions231
    {
        None=0, Main=1, Renew=2, Contract=4, Mentor=8, Unmentor=16, Tactics=32,
        ResetRoles=64, Goalie=128, List=256, Sell=512, Promote=1024, Graduate=2048, Farm=4096,
        Scout=8192, Offer=16384, Swap=32768, Withdraw=65536, Watch=131072, InList=262144,
        Free=524288, Train=1048576, Captain64=2097152, Alternate64=4194304, RemoveLetter64=8388608
    }

    internal sealed partial class PlayerRow { public PlayerOptions231 Actions; }

    // Only the requested profile includes these notes. A comparison may contain hundreds of players.
    internal sealed class ProfileNotes231
    {
        public string Body, Checking, Advice, Sources, Review, Observation, Financial, Season, Seasons24;
        public string[] Styles;
    }

    internal sealed partial class CardInfo { public ProfileNotes231 Notes231; public int? RenewalRole64; }

    internal static partial class Projection
    {
        static string RecentSeasons36(Player p)
        {
            var rows=Archive51.For(p.Id,p.Position=="Вратарь").ToArray();
            if(rows.Length==0)return null;
            int last=rows.Max(x=>x.Year);
            return string.Join("\r\n",rows.Where(x=>x.Year==last)
                .OrderBy(x=>x.League).ThenBy(x=>x.Stage=="Регулярка"?0:1).ThenBy(x=>x.Stint)
                .Select(x=>Career.SeasonName(x.Year)+" · "+x.League+
                    (string.IsNullOrEmpty(x.Team)?"":" · "+x.Team)+" · "+x.Stage+" · "+x.Games+" игр"+
                    (p.Position=="Вратарь" ? (x.Percentage.HasValue?" · ОБ "+x.Percentage.Value.ToString("F2")+"%":"")
                        : x.Goals.HasValue && x.Assists.HasValue?" · "+x.Goals+" Г + "+x.Assists+" П":"")+
                    (x.Partial?" · неполные данные":"")));
        }
        internal static ProfileNotes231 ProfileNotes(Career c,Player p,CardInfo card=null)
        {
            bool ours=p.Team==c.Club;
            var notes=new ProfileNotes231 {
                // The complete breakdown is loaded by the seasons51 command only.
                Seasons24=RecentSeasons36(p),
                Advice=c.StyleAdvice(p),
                Checking=p.Position=="Вратарь"?null:(card??c.View31(p)).Skills["stick_check"],
                Sources=ours ? PlayerModel.Report(p):null,
                Review=SeasonReview.For(p.Id)?.Note(),
                Styles=Hockey.Styles.Select((style,i)=>style+"   · "+Hockey.StyleKeys(p.Position,i)+
                    "   · совместимость "+c.VisibleFit(p,i)+"   · освоение "+c.FamiliarityText(p,i)+
                    (i==c.Style?"   · текущая система":"")).ToArray()
            };
            if(ours)
            {
                notes.Body=BodyNote9(p);
                notes.Observation=c.ObservationSummary(p);
                notes.Financial=Nhl82.Is(p.Team)?c.DealText41(p):c.MarketSummary(p);
                // Progress normally captures a missing opening snapshot. A profile read
                // must never start a new observation period in the authoritative world.
                if(!Nhl82.Is(p.Team) && !p.Retired && p.Opening?.Year==c.SeasonYear)notes.Season=c.Progress(p)?.Detail(c);
            }
            else notes.Financial=c.ReportTerms(p);
            return notes;
        }

        // This is a hint for drawing the menu. The executor always checks current rights again.
        internal static PlayerOptions231 Actions231(Career c,Player p)
        {
            if(p==null || p.Retired || p.Relief)return PlayerOptions231.None;
            var options=PlayerOptions231.None;
            bool main=!p.InSystem && c.Players.Contains(p);
            bool window=c.RegistrationWindow42(c.Club,c.Date);
            // Observation is independent from ownership and the right to sign.
            if(c.ScoutTarget36(p.Id)==p && p.Profile31!=null)
            {
                options|=PlayerOptions231.Scout;
                if(c.Watchlist.Contains(p.Id))options|=PlayerOptions231.Watch;
            }
            if(p.Team!=c.Club)
            {
                if(c.ScoutTarget36(p.Id)!=p)return options;
                if(!main)return options;
                if(p.Team<0)options|=PlayerOptions231.Free;
                if(p.JuniorRights)return options;
                if(p.Team>=0 && window && c.ExchangeIssue87(p,c.Club)==null)
                    options|=PlayerOptions231.Swap;
                if(window && c.DirectIssue87(p,c.Club)==null)
                    options|=PlayerOptions231.Offer;
                if(c.AgentOffers.Any(o=>o.Club==c.Club && o.PlayerId==p.Id))options|=PlayerOptions231.Withdraw;
                return options;
            }
            bool farm=c.Farm.Contains(p);
            if(p.Letter64>0)options|=PlayerOptions231.RemoveLetter64;
            if(c.CanWear64(p))
            {
                if(p.Letter64!=2)options|=PlayerOptions231.Captain64;
                if(p.Letter64!=1)options|=PlayerOptions231.Alternate64;
            }
            if(p.Profile31!=null)options|=PlayerOptions231.Train;
            if(p.WaiverUntil==0 && p.NextWage41<=0 && p.Cooldown41<=c.Day && !Career.Refuses42(p) && c.RenewalRoster86(p))
                options|=PlayerOptions231.Renew;
            if(p.ReturnDay<=c.Day && p.LastFarmGame!=c.Day)
            {
                if(c.Youth41.Contains(p) && p.AgeIn(c.SeasonYear)>=18)options|=PlayerOptions231.Graduate;
                if(farm && p.WaiverUntil==0 && c.CanRegister(c.Club,p))options|=PlayerOptions231.Promote;
                if(main && ((p.CanGoDirect || c.OpenWaiverDate) && c.Players.Count(x=>x.Team==c.Club &&
                    x.Position==p.Position && x.ReturnDay<=c.Day)>1 || c.RehabLoan(p)))options|=PlayerOptions231.Farm;
            }
            if(!main)return options;
            options|=PlayerOptions231.Main;
            if(c.CanOrder42(p))
            {
                options|=PlayerOptions231.Tactics;
                if(Enumerable.Range(0,3).Any(i=>p.Order42(i)!=null))options|=PlayerOptions231.ResetRoles;
            }
            if(!p.JuniorRights)options|=PlayerOptions231.Contract;
            if(p.Position=="Вратарь" && p.ReturnDay<=c.Day)options|=PlayerOptions231.Goalie;
            if(c.Mentoring.Any(m=>m.Student==p.Id && m.Club==c.Club))options|=PlayerOptions231.Unmentor;
            else if(p.BirthYear>0 && c.Date.Year-p.BirthYear<=23)options|=PlayerOptions231.Mentor;
            if(c.Listed42(p))options|=PlayerOptions231.InList|PlayerOptions231.List;
            if(window && p.ReturnDay<=c.Day && c.Available42(p,c.Club))options|=PlayerOptions231.List;
            if(window && (options & PlayerOptions231.List)!=0)options|=PlayerOptions231.Sell;
            return options;
        }

        internal static CardInfo PlayerCard231(Career c,Player p)
        {
            var result=c.View31(p);
            result.Forecast=c.Potential(p);
            result.Fit=c.VisibleFit(p);
            if(p.Team!=c.Club && !c.Managed(p.Team) && !p.InSystem && !p.JuniorRights &&
                c.Domestic82(c.Club,p))result.Request=c.AskingTerms(p,2,1);
            result.Contract=p.Team==c.Club ? c.DealText41(p)+"\r\n"+c.RoleCard42(p) : c.ContractText41(p);
            if(c.RenewalRoster86(p))result.RenewalRole64=c.RenewalRole64(p);
            var holder=c.Draft84?.Find(p.Id);
            if(holder?.Held==true)
                result.Contract+="\r\nПрава НХЛ · "+Hockey.Clubs[holder.Owner]+" до 01.06."+holder.End+
                    (holder.Review?" (оценка клуба и срока)":holder.Basis=="qualifying_offer"?" (RFA, срок оценочный)":"")+
                    ". Действующий договор сохраняется.";
            result.Talk=c.Talks.LastOrDefault(t=>t.PlayerId==p.Id && t.Seller==p.Team)?.LastReply;
            var report=c.Reports.LastOrDefault(r=>r.PlayerId==p.Id && PrivateReport9(c,r));
            if(report!=null)result.Scout=ReportNote9(c,report);
            FillSport23(c,p,result);
            result.Notes231=ProfileNotes(c,p,result);
            return result;
        }
    }

    // All controls in this presenter consume projections and callbacks only.
    internal static class SportPresentation231
    {
        internal static void Menu(PlayerOptions231 options,Action<string,Action> add,
            Action<string,Action> growth,Action<string,Action> market,Action<string> open,
            Action<string,Action> conversations=null,bool allowRelease=true)
        {
            conversations=conversations??add;
            bool Has(PlayerOptions231 flag)=>(options & flag)!=0;
            void Entry(PlayerOptions231 flag,string text,string key,Action<string,Action> section)
            {
                if(Has(flag))section(text,()=>open(key));
            }
            Entry(PlayerOptions231.Tactics,"Тактическая роль…","tactic",add);
            Entry(PlayerOptions231.ResetRoles,DeskCommands231.CoachRoles,"coachRoles",add);
            Entry(PlayerOptions231.Main,"Изменить игровой номер","number",add);
            Entry(PlayerOptions231.Captain64,"Назначить капитаном…","captain64",market);
            Entry(PlayerOptions231.Alternate64,"Назначить ассистентом капитана…","alternate64",market);
            Entry(PlayerOptions231.RemoveLetter64,"Снять капитанскую букву…","removeLetter64",market);
            Entry(PlayerOptions231.Renew,"Продлить контракт…","renew",add);
            Entry(PlayerOptions231.Contract,"Обсудить роль по контракту…","role",add);
            Entry(PlayerOptions231.Contract,"Похвалить за игровую форму…","praise",conversations);
            Entry(PlayerOptions231.Contract,"Обсудить выступления…","feedback",conversations);
            Entry(PlayerOptions231.Main,"Обсудить место в составе","discuss",conversations);
            Entry(PlayerOptions231.Goalie,"В старт на следующий матч","goalie",add);
            Entry(PlayerOptions231.Train,"Индивидуальная тренировка","focus",growth);
            Entry(PlayerOptions231.Main,"Встреча с психологом","psychology",growth);
            Entry(PlayerOptions231.Mentor,"Назначить наставника…","mentor",growth);
            Entry(PlayerOptions231.Unmentor,"Снять наставника…","unmentor",growth);
            Entry(PlayerOptions231.List,Has(PlayerOptions231.InList)?"Снять с обмена…":"Выставить на обмен…","list",market);
            Entry(PlayerOptions231.Sell,"Предложения клубов о покупке…","sell",market);
            Entry(PlayerOptions231.Graduate,"Перевести из МХЛ в резерв…","graduate",market);
            Entry(PlayerOptions231.Promote,"Вызвать в основу…","promote",market);
            if(allowRelease)Entry(PlayerOptions231.Contract,"Расторгнуть договор…","release",market);
            Entry(PlayerOptions231.Scout,Has(PlayerOptions231.Watch)?"Убрать из списка наблюдения":"Добавить в список наблюдения","watch",add);
            Entry(PlayerOptions231.Swap,"Предложить обмен…","package",market);
            Entry(PlayerOptions231.Offer,Has(PlayerOptions231.Free)?"Предложить контракт…":"Переговоры о переходе…","offer",market);
            Entry(PlayerOptions231.Withdraw,"Отозвать предложение…","withdraw",market);
        }

        internal static void Compare(SkillWindow31 f,int club,IEnumerable<PlayerRow> players,
            IEnumerable<CardInfo> cards,Action scout,bool canScout,string label)
        {
            var visible=cards.ToDictionary(x=>x.Id);
            f.Home=club;
            f.StateLine=k=>visible[k].Health23; f.Money=k=>visible[k].Salary23;
            f.Stats=k=>visible[k].Stats23; f.Contract=k=>visible[k].Promise23;
            f.Scout.Visible=canScout;f.Scout.Text=label; f.ScoutClick=scout;
            f.Populate(players,visible.Values);
        }

        internal static string Details(CardInfo card,string agreement=null)
        {
            var n=card.Notes231;
            var parts=new List<string> {card.Stats23,card.Form23,card.Relations23,card.Opinion23,card.Scout,card.Talk,card.Request};
            if(n!=null)
            {
                if(!string.IsNullOrEmpty(n.Seasons24))parts.Add("\r\nПоследний сезон в архиве · подробнее в статистике по сезонам\r\n"+n.Seasons24);
                parts.Add(n.Body);
                if(n.Checking!=null)parts.Add("Отбор   "+n.Checking);
                parts.Add(n.Advice);
                if(TesterView21.Enabled)parts.Add(n.Sources);
                parts.Add(TesterView21.Review(n.Review));
                if(n.Styles!=null)parts.AddRange(n.Styles);
                if(n.Observation!=null)parts.Add("\r\n"+n.Observation+
                    "\r\nМатчи, скаутский отдел и отчёты скаутов уточняют прогноз развития.");
                parts.Add("\r\nФинансовые условия");
                parts.Add(agreement);
                parts.Add(n.Financial);
                if(n.Season!=null)parts.Add("\r\nДинамика сезона\r\n"+n.Season);
            }
            return string.Join("\r\n",parts.Where(s=>!string.IsNullOrWhiteSpace(s)));
        }

        internal static void ScrollContract(TextBox body,int target)
        {
            // ScrollToCaret alone leaves the heading at the bottom of a long card.
            if(target>0){body.Select(body.TextLength,0);body.ScrollToCaret();}
            body.Select(target,0);
            body.ScrollToCaret();
        }

        internal static void BindContract(Button button,TextBox body)
        {
            button.Click+=(s,e)=>{
                int index=body.Text.LastIndexOf("Финансовые условия",StringComparison.Ordinal);
                int target=button.Text=="К профилю" || index<0?0:index;
                body.Focus();ScrollContract(body,target);
                button.Text=target>0?"К профилю":"Цена и контракт";
            };
        }

        internal static string Summary(CardInfo card)
        {
            return String.Join("\r\n",new[]{card.Health23,card.Observed,card.Notes231==null?card.Contract:null,
                card.Focus!=null?card.Forecast:"Прогноз развития   "+card.Forecast,"Совместимость   "+card.Fit,
                Details(card,card.Contract)}
                .Where(s=>!String.IsNullOrWhiteSpace(s)));
        }

        internal static void Number(Form owner,PlayerRow player,IEnumerable<int> unavailable,Action<int> submit)
        {
            var taken=new HashSet<int>(unavailable);
            var f=new Editor14{Text="Номер · "+player.Name,Font=owner.Font,StartPosition=FormStartPosition.CenterParent,
                ClientSize=new Size(490,200),MinimumSize=new Size(410,225),MaximizeBox=false,MinimizeBox=true};
            {
                var value=ClubUi.Number(1,99,Math.Max(1,Math.Min(99,player.Jersey)));
                var ok=ClubUi.Button("Назначить",f.Accept14,true);
                var cancel=ClubUi.Button("Отмена",f.Cancel14);
                var text=new Label{Dock=DockStyle.Fill,Padding=new Padding(14,12,12,8),AutoEllipsis=true};
                void Update()
                {
                    bool busy=taken.Contains((int)value.Value);
                    ok.Enabled=!busy;
                    text.ForeColor=busy?Color.Firebrick:SystemColors.ControlText;
                    text.Text=(busy?"Этот номер уже занят.":"Выберите номер от 1 до 99.")+
                        "\r\n\r\nЗаняты · "+String.Join(", ",taken.OrderBy(x=>x));
                }
                f.Controls.Add(text);
                f.Controls.Add(ClubUi.Row(ClubUi.Label("Игровой номер"),value,ok,cancel));
                f.AcceptButton=ok; f.CancelButton=cancel;
                value.ValueChanged+=(s,e)=>Update(); Update();
                var office=owner as Office;
                if(office==null)
                {
                    using(f)if(f.ShowDialog(owner)==DialogResult.OK)submit((int)value.Value);
                    return;
                }
                var current=office.Current14(()=>office.Jersey14(player.Id)==player.Jersey);
                void Review()
                {
                    if(!current()){ok.Enabled=false;text.Text=Office.Stale14;return;}
                    taken=office.Taken14(player.Id);
                    Update();
                }
                f.Accepted14=()=>{
                    Review();
                    if(!ok.Enabled || !office.Writable14())return;
                    int number=(int)value.Value;
                    f.Close();submit(number);
                };
                office.ShowDesk(f,Review);
            }
        }
    }
}
