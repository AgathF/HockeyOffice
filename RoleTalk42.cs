using System;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;

namespace HockeyOffice
{
    public partial class Career
    {
        // A season-long promise must still make sense once injured competitors return.
        internal int RenewalRole64(Player p)=>CredibleRole42(p,p.Team,renewal:true);

        internal int CredibleRole42(Player p,int team,double? observedScore=null,bool renewal=false)
        {
            int style=ClubStyle(team);
            Func<Player,double> fit=x=>x.Team==team && (x.Familiarity==null || x.Familiarity.Length<=style)
                ? .55*Estimate9(team,x)+.45*EstimatedFit(x,team,style) : CoachScore(x,team,style);
            double score=observedScore??fit(p);
            int leading=Keeper42(p) ? 1 : p.Position=="Защитник" ? 2 : 3;
            int regular=Keeper42(p) ? 2 : p.Position=="Защитник" ? 5 : 9;
            int ahead=0,leaders=0,core=0;
            foreach (var other in Roster21(team))
            {
                if (other==p || other.Team!=team || other.Position!=p.Position || other.Retired || other.Relief) continue;
                double rival=fit(other);
                if (rival>score || (rival==score && string.CompareOrdinal(other.Id,p.Id)<0)) ahead++;
                int promised=Math.Max(Promised42(other),other.NextTerm41>0 ? other.NextRole41 : -1);
                if (promised>=2) leaders++;
                if (promised>=1) core++;
            }
            foreach (var bid in AgentOffers.Where(o=>o.Club==team && o.Role>0 && o.PlayerId!=p.Id && o.Due>=Day))
            {
                if (Players.Find(x=>x.Id==bid.PlayerId)?.Position!=p.Position) continue;
                if (bid.Role==2) leaders++;
                core++;
            }
            // Continuing a role occupies no extra slot. Still require sporting
            // rank, and do not give this exception to a new promise or a move.
            if(renewal && p.Team==team && !p.InSystem && Players.Contains(p))
            {
                int held=Promised42(p);
                if(held==2 && ahead<leading)return 2;
                if(held>=1 && ahead<regular && core>=regular && !(Keeper42(p) && leaders>0 && ahead>0))return 1;
            }
            if (ahead>=regular || core>=regular) return 0;
            if (ahead<leading && leaders<leading) return 2;
            if (Keeper42(p) && leaders>0 && ahead>0) return 0;
            return 1;
        }

        internal string OfferPreview42(Player p,int wage,int years,int role,int fee,int cut29=0)
        {
            if (p.Team==Club)
            {
                if (p.NextWage41>0) return "Продление уже подписано.";
                if (Refuses42(p)) return Conflict42(p);
                int ask=RenewalAsk41(p,years,role);
                string demand=ask>Pay29.MaxWage?WageLimit(Club,ask)+" Попробуйте изменить срок или роль.":
                    "Запрос агента "+(Nhl82.Is(Club)?NhlRules82.Usd(ask*100000L):Amount41(ExtensionAsk29(p,ask,role))+" млн ₽")+" за сезон.";
                return demand+"\r\n"+
                    Motive64(p,years,role)+RenewPreview41(p,years,wage,cut29)+"\r\n"+RolePitch42(p,role,true);
            }
            if(HasNhl82 && !Domestic82(Club,p))return "Для переговоров и проверки прав откройте международный рынок.";
            if(Nhl82.Is(Club))
            {
                if(p.Team>=0)return "Используйте обмен с сохранением договора в меню НХЛ.";
                return AskingTerms(p,years,role,true)+"\r\n"+RolePitch42(p,role)+"\r\n"+
                    Preview41(p,null,wage,years,0,fee,includeIssue:false);
            }
            long room=Cap73(Club)*Million41-Limits41(Club,p,null,wage,registered:true,cut29:cut29).Cap;
            string request=AskingTerms(p,years,role,true);
            string details=Managed(p.Team) ? "Компенсацию согласует менеджер клуба." : Preview41(p,null,wage,years,0,fee,cut29,includeIssue:false);
            return (Lower7(Club)?"Остаток лимита клуба после заявки ":"После заявки под потолком ")+Amount41(room)+" млн ₽\r\n"+request+"\r\n"+
                RolePitch42(p,role)+"\r\n"+details;
        }

        internal string RolePitch42(Player p,int role,bool renewal=false)
        {
            int likely=renewal?RenewalRole64(p):CredibleRole42(p,Club);
            var scope=p.Team==Club && p.FarmRole427 ?
                (renewal?"С начала нового договора":"После согласования")+" роль будет оцениваться по матчам основной команды.\r\n":"";
            return scope+RoleTerms42(p.Position,role)+"\r\nПриоритет — "+PlayerPriority(p)+". По составу — «"+Hockey.Roles[likely]+"»."+
                (role>likely ? " Выше в ротации уже есть игроки или действующие обещания. Более громкая роль сама по себе не убедит агента." : "");
        }

        internal string RoleCard42(Player p)
        {
            if (p.Team!=Club || p.Retired || p.JuniorRights || p.Relief) return "";
            bool farm=p.FarmRole427;
            int role=Array.IndexOf(Hockey.Roles,p.Role);
            var use=p.Usage42?.Club==Club ? p.Usage42 : null;
            string s=role<0 ? "Роль пока не согласована. Можно обсудить её без нового контракта." :
                (farm?"Роль в ВХЛ · ":"Обещанная роль · "+LeagueName7(p.Team)+" · ")+p.Role+"\r\n"+RoleTerms42(p.Position,role,farm);
            if(farm)
                s+="\r\n"+(p.InSystem ? "Учитываются матчи клуба «"+Affiliate.NameOf(p.AffiliateId)+"». Место в КХЛ не обещано." :
                    "На время вызова оценка в ВХЛ приостановлена. Роль в КХЛ можно согласовать отдельно.");
            else if(p.InSystem && role>=0)s+="\r\nМатчи фарма не засчитываются в обещанную роль основной команды.";
            if(p.Letter64!=0)s=Appointment344(p)+"\r\n"+s;
            s+="\r\nДоверие к владельцу "+p.TrustOwner+" · к тренеру "+p.TrustCoach+" · настроение "+Math.Round(p.Morale)+"/100";
            if (role>=0 && !Keeper42(p)) s+="\r\nДо 22 лет включительно и с 34 лет цель ниже на 30 с."+(farm?"":" При высокой конкуренции ещё на 30 с.");
            if (use?.Previous!=null)
            {
                s+="\r\nПоследние 10 оценённых игр · "+(p.RoleReview ?? "без обещания")+"\r\n"+use.Previous.Summary(Keeper42(p),farm);
                if (use.Misses>0) s+="\r\n"+Conflict42(p);
            }
            else if (role>=0) s+="\r\nИдёт первый период оценки.";
            if (use?.Previous==null && Misses42(p)>0) s+="\r\n"+Conflict42(p);
            if (use?.Current.Games>0)
                s+="\r\nТекущий период · "+use.Current.Games+" из 10\r\n"+use.Current.Summary(Keeper42(p),farm);
            else s+="\r\nВ новом периоде пока нет матчей.";
            if (use?.Ignored>0) s+="\r\nПропущено по уважительной причине · "+use.Ignored;
            if (p.ReturnDay>Day || p.RehabDays>0 || p.ShortUntil>Day) s+="\r\nОценка приостановлена до восстановления.";
            return s;
        }

        internal string RoleAnswer42(Player p,int proposal,bool confirm,out bool allowed)
        {
            allowed=false;
            if (p==null || proposal<0 || proposal>2 || p.Team!=Club || p.Retired || p.Relief || p.JuniorRights ||
                !Players.Contains(p) || p.InSystem) return "Обсуждение доступно с игроком основной команды.";
            int old=Promised42(p);
            if (old==proposal) return "Эта роль уже согласована.";
            var use=p.Usage42?.Club==Club ? p.Usage42 : null;
            if (use?.WaitForReview==true) return "Сначала проверим последнюю договорённость за 10 доступных матчей.";
            int feasible=CredibleRole42(p,Club);
            if (proposal>feasible) return "Агент сомневается в обещании. По конкуренции доступна роль «"+Hockey.Roles[feasible]+"».";
            if (old>proposal)
            {
                if (old-proposal>1) return "Сразу на две ступени ниже игрок не согласен.";
                if (use?.Previous==null || use.Misses==0) return "Игрок хочет сохранить роль. Нужен полный период с меньшей нагрузкой.";
                if (Shortfall42(p,use.Previous,proposal)!="") return "Сначала дайте нагрузку хотя бы для новой роли.";
                if (p.TrustOwner<32 || p.TrustCoach<30 || (Priority(p)==1 && p.AgeIn(SeasonYear)<30) ||
                    (Estimate9(Club,p)>=83 && p.AgeIn(SeasonYear)<33 && proposal==0))
                    return "Игрок не согласен на понижение. Обещание останется прежним.";
            }
            allowed=true;
            if (!confirm) return (p.FarmRole427?"Игрок согласен на роль в "+LeagueName7(Club)+".":"Игрок согласен.")+" Зарплата и срок останутся прежними.";
            // A discussion never pays a trust reward or erases an unresolved breach.
            // Start the revised deal with a new full window, no overlapping games.
            p.Role=Hockey.Roles[proposal];
            p.ReviewFrom=Day+1;
            p.RoleReview=null;
            p.Usage42=new RoleUse42 { Club=Club, LastDay=Day, WaitForReview=true, Misses=use?.Misses ?? 0 };
            string result="Согласована роль «"+p.Role+"». Первая проверка через 10 доступных матчей "+LeagueName7(Club)+".";
            foreach (var msg in Inbox.Where(m=>m.PlayerId==p.Id && m.Subject=="Обещанная роль" && string.IsNullOrEmpty(m.Resolution)).ToList())
                Resolve(msg,result);
            Receive(p.Name,"Роль согласована",result,Day);
            Inbox.Last().PlayerId=p.Id;
            return result;
        }
    }

    internal partial class Office
    {
        internal void OpenRole42(Player p)
        {
            string title="Обсудить роль · "+p.Name;
            if (FocusPlayerDesk42(title,p)) return;
            var form=new Form { Text=title, Tag=p.Id, Font=Font, Size=new Size(650,610), MinimumSize=new Size(490,490),
                StartPosition=FormStartPosition.CenterParent, BackColor=Color.FromArgb(242,247,252) };
            var layout=new TableLayoutPanel { Dock=DockStyle.Fill, ColumnCount=1, RowCount=5, Padding=new Padding(16) };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            foreach (int h in new[]{0,38,100,70,44})
                layout.RowStyles.Add(new RowStyle(h==0 ? SizeType.Percent : SizeType.Absolute,h==0 ? 100 : h));
            Func<TextBox> pane=()=>new TextBox { ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,
                ForeColor=Color.FromArgb(17,54,90),BackColor=form.BackColor,BorderStyle=BorderStyle.None,Dock=DockStyle.Fill };
            var usage=pane();
            var terms=pane();
            var response=pane();
            var choice=new ComboBox { DropDownStyle=ComboBoxStyle.DropDownList,Dock=DockStyle.Fill };
            choice.Items.AddRange(Hockey.Roles);
            choice.SelectedIndex=game.CredibleRole42(p,game.Club);
            var ok=new Button { Text="Согласовать роль",Dock=DockStyle.Fill,BackColor=blue,ForeColor=Color.White,FlatStyle=FlatStyle.Flat };
            int row=0;
            foreach(var item in new Control[]{usage,choice,terms,response,ok}) layout.Controls.Add(item,0,row++);
            form.Controls.Add(layout);
            Action refresh=()=>{
                usage.Text=game.RoleCard42(p);
                terms.Text=game.RolePitch42(p,choice.SelectedIndex);
                var preview=Decision231.Estimate(game,Contract231(p,"role",1,1,choice.SelectedIndex));
                response.Text=preview.Card?.Request??preview.Result.Text;
                ok.Enabled=preview.Result.Ok;
            };
            choice.SelectedIndexChanged+=(s,e)=>refresh();
            ok.Click+=(s,e)=>{
                string result=Decide231(Contract231(p,"role",1,1,choice.SelectedIndex).Confirmed());
                refresh();
                response.Text=result;
            };
            refresh();
            ShowDesk(form,refresh);
        }
    }
}
