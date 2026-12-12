using System;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        internal string StyleAdvice(Player p){
            var best=Enumerable.Range(0,Hockey.Styles.Length).OrderByDescending(i=>EstimatedFit(p,Club,i)).ThenByDescending(i=>i==Style).First();
            string traits=p.Position=="Вратарь"?"":new[]{" и поддержка партнёров",", дисциплина и поддержка партнёров",", контактность и дисциплина",", дисциплина и поддержка партнёров"}[best];
            return "По оценке штаба лучше всего подходит «"+Hockey.Styles[best]+"» · "+VisibleFit(p,best)+". Важны "+Hockey.StyleKeys(p.Position,best)+traits+".";
        }
        internal int Judgement(int team,int style){
            var card=HeadCard(team);
            int level=card==null?HeadCommunication(team):card.Overall+ChangeOf(card.Name);
            return Math.Max(40,Math.Min(99,(level+HeadStyle(team,style))/2));
        }
        // Uncertainty is stable for a given coach, player and system. A report narrows it.
        double CandidateGrade(Player p,int style){
            double quality=Judgement(Club,style)/100.0;
            int span=SkillSpan(p);
            double noise=(Health.Risk(HeadName(Club)+style+p.Id)-50)/35.0;
            double fit=EstimatedFit(p,Club,style);
            double staffing=(FinanceSkill(Club)-60)/40.0;
            return ScoutDeviation(p,Club)+(.70-.35*quality)*p.Overall+(.30+.35*quality)*fit+noise*(1-quality)*span
                -quality*(.075+.05*staffing)*MarketWage(p)-Math.Max(0,p.ReturnDay-Day)*.20;
        }
        internal void RequestReinforcement(){
            string pos=Style==3?"Защитник":Style==1?"Нападающий":
                (Players.Count(x=>x.Team==Club&&x.Position=="Защитник"&&x.ReturnDay<=Day)<6?"Защитник":"Нападающий");
            int cap=SalaryCap-Payroll(Club);
            var prior=Inbox.Where(m=>m.Subject=="Запрос на усиление"&&Day-m.Day<=30).Select(m=>m.PlayerId).ToArray();
            var candidate=Players.Where(p=>!p.Retired && p.Team!=Club && p.Position==pos && p.ReturnDay<=Day &&
                CanRegister(Club,p) && !prior.Contains(p.Id) && (p.Team<0||Players.Count(x=>x.Team==p.Team&&x.Position==pos)>1))
                .Select(p=>new{Player=p,Grade=CandidateGrade(p,Style),Budget=RequestedWage(p,2,1)<=cap&&ClubFee(p)<=Cash[Club]})
                .OrderByDescending(x=>x.Budget).ThenByDescending(x=>x.Grade).ThenBy(x=>x.Player.Id,StringComparer.Ordinal).FirstOrDefault();
            string request="Система «"+Hockey.Styles[Style]+"». Нужен "+pos.ToLowerInvariant()+". Приоритет — "+Hockey.StyleKeys(pos,Style)+".";
            if(candidate==null)request+=" Подходящей кандидатуры пока нет. Продолжим поиск.";
            else{
                var p=candidate.Player;
                request+=" Предлагаю рассмотреть "+p.Name+" ("+p.Position+"). Совместимость "+VisibleFit(p)+".";
                if(!candidate.Budget)request+=" Без освобождения бюджета стоит обсудить обмен.";
                if(Judgement(Club,Style)>=78)request+="\r\n"+CoachOpinion(p);
                if(Best(p)==null)request+=" Стоит направить скаута.";
            }
            Receive(HeadName(Club),"Запрос на усиление",request,Day);
            if(candidate!=null)Inbox.Last().PlayerId=candidate.Player.Id;
        }
        internal StaffCandidate ActiveFinancier(){
            var d=StaffDeals.FirstOrDefault(x=>x.Club==Club&&x.Role==5&&x.Until>Day);
            return d==null?null:Candidates.FirstOrDefault(x=>x.Name==d.Name);
        }
        internal string BudgetOpinion(Player p,int years,int role,int bonus){
            var adviser=ActiveFinancier();
            if(adviser==null)return "Нужен финансовый советник. Его можно нанять на рынке штаба.";
            if(p==null||p.Team==Club||p.Retired)return "Выберите доступного игрока другого клуба или свободного агента.";
            var t=Talks.FirstOrDefault(x=>x.PlayerId==p.Id&&x.Seller==p.Team&&x.BlockedUntil==0);
            // Only published asks, visible scout ranges and current finances. Never read a reservation price.
            int salary=Quote(p,Club,false,years,role,t!=null&&t.PreviousYears==years&&t.PreviousRole==role?t.WageSteps:0).Ask;
            int fee=Quote(p,Club,true,years,role,t==null?0:t.FeeSteps).Ask;
            double uncertainty=.035+(100-adviser.Skill)*.002+SkillSpan(p)*.003+(100-ScoutConfidence(Club,p))*.0008;
            double adjustment=Math.Max(-.06,Math.Min(.04,(EstimatedFit(p,Club,Style)-80)*.004));
            int room=SalaryCap-Payroll(Club)-bonus,available=Cash[Club]-bonus;
            if(years>=3&&p.AgeIn(SeasonYear)>=31)adjustment-=.045*(adviser.Skill-60)/40.0;
            adjustment-=.025*FinancialPressure(Club)*(adviser.Skill-60)/40.0;
            int low=Math.Max(1,(int)Math.Round(salary*(.77+adjustment-uncertainty*.5))-bonus/years);
            int high=Math.Max(low,(int)Math.Round(salary*(.77+adjustment+uncertainty*.5))-bonus/years);
            int offer=fee==0?0:Math.Max(1,(int)Math.Round(fee*(.74-uncertainty*.5)));
            int limit=Math.Max(offer,(int)Math.Round(fee*(.74+uncertainty*.5)));
            string terms=adviser.Name+" · "+adviser.Skill+"/100 • "+p.Name+"\r\n"+
                "Оклад за сезон · "+low+"–"+high+" млн ₽. "+(fee==0?"Клубу 0 ₽, свободный агент.":"Клубу разово · "+offer+"–"+limit+" млн ₽.")+
                "\r\nСрок "+years+" г. · "+Hockey.Roles[role]+" · бонус "+bonus+" млн ₽. После бонуса под потолком "+room+" млн ₽, в кассе "+available+" млн ₽."+
                "\r\n"+AskingTerms(p,years,role)+"\r\nСовместимость "+VisibleFit(p)+". "+
                (Best(p)!=null?"Учтён отчёт скаута.":"Без отчёта скаута диапазон шире.");
            if(!CanRegister(Club,p))return terms+"\r\n"+ForeignQuota.KeeperWarning;
            if(p.Position=="Вратарь"&&p.Team>=0&&Players.Count(x=>x.Team==p.Team&&x.Position==p.Position)==1)return terms+"\r\nПонадобится вратарь взамен.";
            if(room<low||available<offer)return terms+"\r\nСначала освободите место под потолком или обсудите обмен. Не отправляйте предложение.";
            int reserve=Reserve(Club);
            if(available-offer<reserve)return terms+"\r\nСделка затронет резерв "+reserve+" млн ₽. Рассмотрите обмен или меньшую доплату.";
            return terms+"\r\nНачните с нижней границы. С учётом бюджета я бы остановился на "+Math.Min(room,high)+" игроку и "+Math.Min(available-reserve,limit)+" клубу (млн ₽).";
        }
        Terms SwapQuote(Player wanted,Player offered,int required,int steps){
            var direct=Talks.Find(t=>t.PlayerId==wanted.Id && t.Seller==wanted.Team && t.BlockedUntil==0);
            var cash=Quote(wanted,Club,true,2,1,direct==null?0:direct.FeeSteps);
            int premium=RivalPremium(wanted,Club);
            var quote=PriceBand(required,wanted.Id+"/"+offered.Id,Club,true,steps);
            int credit=Math.Max(1,(int)Math.Round(.35*MarketWage(offered)*(offered.Position==wanted.Position?1:.6)));
            credit=Math.Min(credit,Math.Max(0,cash.Accept-premium-1));
            quote.Ask+=premium;quote.Accept+=premium;
            quote.Ask=Math.Min(quote.Ask,Math.Max(0,cash.Ask-credit));
            quote.Accept=Math.Min(quote.Ask,Math.Min(quote.Accept,Math.Max(0,cash.Accept-credit)));
            return quote;
        }
        internal string CounterTrade(ClubMessage m,Player get,Player give,int payment){
            if(m==null||!Inbox.Contains(m)||m.Subject!="Предложение обмена"||!string.IsNullOrEmpty(m.Resolution))return "Предложение уже закрыто.";
            int seller=Array.IndexOf(Hockey.Clubs,m.Sender);
            if(seller<0 || Day>m.Day+5 || !Players.Any(p=>p.Id==m.PlayerId&&p.Team==Club)||!Players.Any(p=>p.Id==m.OfferedId&&p.Team==seller)){
                Resolve(m,"Обмен потерял силу");return m.Resolution;
            }
            if(get==null||give==null||!Players.Contains(get)||!Players.Contains(give)||get.Team!=seller||!CanSwap(get,give)||
                get.Position!=give.Position && Players.Count(x=>x.Team==seller&&x.Position==get.Position)<=1)
                return "Проверьте составы, лимит легионеров и потолок зарплат обоих клубов.";
            if(payment>0&&payment>Cash[Club] || payment<0&&-(long)payment>Cash[seller])return "Недостаточно денег у плательщика.";
            if(get.Id==m.OfferedId && give.Id==m.PlayerId && payment==0)return CompleteSwap(m);
            if(payment<0){
                if(RivalPremium(get,Club)>0)return "Клуб не готов доплачивать за усиление конкурента.";
                int max=(int)Math.Floor(Math.Max(0,TradeValue(give,seller)-TradeValue(get,seller))*2);
                if(get.Position!=give.Position)max=Math.Max(0,max-ReplacementPremium(get));
                if(-payment>max)return "Клуб согласен доплатить не больше "+max+" млн ₽. Исходное предложение остаётся в силе.";
                Cash[seller]+=payment;Cash[Club]-=payment;Exchange(get,give,payment);
            }else{
                string result=ProposeSwap(get,give,payment);
                if(get.Team!=Club)return result;
            }
            Resolve(m,"Контрпредложение принято · "+get.Name+" за "+give.Name);return m.Resolution;
        }
        // At most one interclub deal per window. Seek a genuine upgrade from another team's depth.
        internal void ComputerTransfers(){
            if(Day%10!=7 || Date.Month<8)return;
            var teams=Hockey.Teams.Where(t=>t!=Club).ToArray();
            var roster=Players.Where(p=>p.Team>=0&&p.Team!=Club&&!p.Retired).ToLookup(p=>p.Team);
            var positions=new[]{"Вратарь","Защитник","Нападающий"};
            var surplus=teams.SelectMany(team=>positions.SelectMany((pos,i)=>{
                var all=roster[team].Where(x=>x.Position==pos&&x.ReturnDay<=Day).OrderByDescending(x=>TradeValue(x,team)).ToArray();
                return all.Skip(new[]{2,6,12}[i]).Where(p=>!p.Relief&&Day-p.ClubEntryDay>=28 && !AgentOffers.Any(o=>o.PlayerId==p.Id));
            })).ToArray();
            if(Day%20==7 && ExchangeDepth(surplus))return;
            foreach(int team in teams.OrderBy(t=>(t+Hockey.Clubs.Length-(Day/10)%Hockey.Clubs.Length)%Hockey.Clubs.Length)){
                var target=surplus.Where(p=>p.Team!=team && CanReducePayroll(p.Team,-CapCharge(p)) && CanRegister(team,p) && !Inbox.Any(m=>m.OfferedId==p.Id && string.IsNullOrEmpty(m.Resolution)))
                    .Select(p=>new{P=p,Bid=BuyingPrice(p,team),Depth=roster[team].Count(x=>x.Position==p.Position)})
                    .Where(x=>x.Bid.Available && x.Depth<(x.P.Position=="Вратарь"?3:x.P.Position=="Защитник"?9:15)
                        && x.Bid.Value>=Quote(x.P,team,true,2,1,1).Accept && Cash[team]-x.Bid.Value>=ProtectedFunds(team))
                    .OrderByDescending(x=>RecruitmentValue(x.P,team)-(.055+.0015*(FinanceSkill(team)-60))*x.Bid.Value-1.6*x.Depth+(x.P.Position=="Вратарь"?0:x.P.Position=="Защитник"?6:16))
                    .FirstOrDefault();
                if(target==null)continue;
                var player=target.P;int seller=player.Team,fee=target.Bid.Value;
                Cash[team]-=fee;Cash[seller]+=fee;
                EndPlayerCommitments(player);MovePlayer(player,team);player.ClubEntryDay=Day;
                player.AppearanceDays.Clear();player.TrustOwner=player.TrustCoach=50;player.ReviewFrom=Day;player.RoleReview=null;
                Talks.RemoveAll(t=>t.PlayerId==player.Id);SwapTalks.RemoveAll(t=>t.PlayerId.Split('/').Contains(player.Id));
                Log("Переход · "+player.Name+" из «"+Hockey.Clubs[seller]+"» в «"+Hockey.Clubs[team]+"» за "+fee+" млн ₽. Оклад сохранён.");
                break;
            }
        }
    }
}
