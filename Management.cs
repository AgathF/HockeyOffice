using System;
using System.Linq;
using System.Collections.Generic;

namespace HockeyOffice
{
    public class MatchOdds
    {
        public double HomeGoals,AwayGoals,HomeWin,Draw,AwayWin;
        public static MatchOdds Calculate(double difference,double baseline=2.5,double sensitivity=50)
        {
            double d=Math.Max(-30,Math.Min(30,difference));
            if(baseline<1 || baseline>4 || sensitivity<30 || sensitivity>100)throw new ArgumentOutOfRangeException();
            return FromRates(baseline*Math.Exp(d/sensitivity),baseline*Math.Exp(-d/sensitivity));
        }
        internal static MatchOdds FromRates(double homeRate,double awayRate)
        {
            var odds=new MatchOdds{HomeGoals=homeRate,AwayGoals=awayRate};
            double home=Math.Exp(-odds.HomeGoals);
            for(int h=0;h<40;h++){
                double away=Math.Exp(-odds.AwayGoals);
                for(int a=0;a<40;a++){
                    if(h>a)odds.HomeWin+=home*away;
                    else if(h==a)odds.Draw+=home*away;
                    else odds.AwayWin+=home*away;
                    away*=odds.AwayGoals/(a+1);
                }
                home*=odds.HomeGoals/(h+1);
            }
            return odds;
        }
    }
    public partial class Career
    {
        public string CoachPick;
        public int CoachPickUntil=-1, LastLineRequest=-7;
        public List<int> MatchDays=new List<int>();

        public int EstimatedFit(Player player,int observer,int style)
        {
            int span=observer==Club?SkillSpan(player):player.Team==observer?2:Math.Max(2,Math.Min(16,2+2*((100-ScoutConfidence(observer,player))/5)));
            return Hockey.Fit(player,style,v=>(Low(v,span)+High(v,span))/2);
        }
        double CoachScore(Player p,int club,int style)
        {return .55*p.Overall+.35*EstimatedFit(p,club,style)+.10*(p.Team==club?p.Familiarity[style]:EstimatedFit(p,club,style));}
        int ReplacementPremium(Player p)
        {
            int style=ClubStyle(p.Team);
            var peers=Players.Where(x=>x!=p && x.Team==p.Team && x.Position==p.Position).ToList();
            double gap=peers.Count==0?8:Math.Max(0,CoachScore(p,p.Team,style)-peers.Max(x=>CoachScore(x,p.Team,style)));
            return (int)Math.Ceiling(gap*(p.Team==0?4:3));
        }
        int ClubStyle(int team)
        {
            if(team==Club)return Style;
            var h=Head(team);
            if(h==null)return StaffMarketReady?3:Hockey.StartingStyle[team];
            var card=CoachCard.Find(h.Name);
            return card==null?(h.Profile==0?0:1):card.Preferred;
        }
        public IEnumerable<Player> DepthChart(string position)
        {
            return DepthChart(position,ClubSelection());
        }
        internal IEnumerable<Player> DepthChart(string position,MatchSelection selected)
        {
            return selected.All.Where(p=>p.Position==position).Union(Unit(Club,position,Style,int.MaxValue));
        }
        public string DiscussLine(Player p)
        {
            if(p==null || p.Team!=Club)return "Выберите игрока своего клуба.";
            if(p.ReturnDay>Day)return "Игрок восстанавливается до "+DateOf(p.ReturnDay)+".";
            var first=DepthChart(p.Position).First();
            if(first==p)return "Тренер уже ставит этого игрока первым на его позиции.";
            if(Day-LastLineRequest<7)return "Следующий разговор о звеньях возможен "+DateOf(LastLineRequest+7)+".";
            LastLineRequest=Day;
            double gap=CoachScore(first,Club,Style)-CoachScore(p,Club,Style);
            if(gap>3.5+(HeadDialogue(Club)-50)*.11)
                return "Тренер отказал: конкурент сильнее подходит под текущую систему.";
            CoachPick=p.Id;CoachPickUntil=Day+7;
            return "Тренер согласился поднять "+p.Name+" в порядке выбора до "+DateOf(CoachPickUntil)+".";
        }
        static int Trust(int value) {return Math.Min(100,Math.Max(0,value));}
        void ReviewRoles()
        {
            foreach(var p in Players.Where(x=>x.Team==Club && x.Signed && !string.IsNullOrEmpty(x.Role))){
                if(p.ReviewFrom<0)p.ReviewFrom=Math.Max(0,p.ClubEntryDay);
                var days=MatchDays.Where(d=>d>=p.ReviewFrom && d<Day && !MissedWithInjury(p,d) && (!Games.Any(g=>g.Day==d) || Games.Any(g=>g.Day==d && (g.Home==Club||g.Visitors==Club)))).OrderBy(d=>d).Take(3).ToArray();
                if(days.Length<3)continue;
                int target=Array.IndexOf(Hockey.Roles,p.Role)+1;
                int played=days.Count(d=>p.AppearanceDays.Contains(d));
                bool kept=played>=target;
                p.TrustOwner=Trust(p.TrustOwner+(kept?2:-4));
                p.TrustCoach=Trust(p.TrustCoach+(kept?2:-3));
                p.RoleReview=p.Role+" · выходы "+played+" из 3, обещано минимум "+target+".";
                p.ReviewFrom=days.Last()+1;
                if(!kept && !Inbox.Any(m=>m.PlayerId==p.Id && m.Subject=="Обещанная роль" && string.IsNullOrEmpty(m.Resolution))){
                    Receive(p.Name,"Обещанная роль",p.RoleReview+" Хочу обсудить своё место в составе.",Day);
                    Inbox.Last().PlayerId=p.Id;
                }
            }
        }
        public string Respond(ClubMessage m,string choice)
        {
            if(m==null || !Inbox.Contains(m) || !string.IsNullOrEmpty(m.Resolution))return "";
            if(m.Subject=="Взаимопонимание в звене" && choice=="Совместная тренировка" && Players.Any(p=>p.Id==m.PlayerId&&p.Team==Club) && Players.Any(p=>p.Id==m.OfferedId&&p.Team==Club)){
                NoteBond(Bond(m.PlayerId,m.OfferedId,true),3,"Партнёры вместе отработали розыгрыш");Resolve(m,choice);return choice;
            }
            if(m.Subject==Grievance)return ReplyComplaint(m,choice);
            if(m.Subject=="Предложение обмена"){
                if(choice=="Принять обмен")return CompleteSwap(m);
                if(choice!="Отказаться")return "";
            }
            if(m.Subject=="Обещанная роль"){
                var p=Players.Find(x=>x.Id==m.PlayerId && x.Team==Club);
                if(p==null)choice="Игрок покинул клуб";
                else if(choice=="Обсудить с тренером"){
                    string response=DiscussLine(p);
                    p.TrustOwner=Trust(p.TrustOwner+1);
                    choice+=". "+response;
                }else if(choice=="Поддержать выбор тренера"){p.TrustOwner=Trust(p.TrustOwner-2);}
                else return "";
            }
            Resolve(m,choice);return choice;
        }
        double RecruitmentValue(Player p,int buyer)
        {
            int depth=Players.Count(x=>x.Team==buyer && x.Position==p.Position);
            int places=p.Position=="Вратарь"?2:p.Position=="Защитник"?8:12;
            int wage=p.Team<0?RequestedWage(p,2,1):p.Wage;
            double cost=.065+.0018*(FinanceSkill(buyer)-60);
            double pathway=p.AgeIn(SeasonYear)<=24?.09*(CoachDevelopment(buyer,p)-74):0;
            return pathway+ContractValue(p,buyer)+CoachScore(p,buyer,ClubStyle(buyer))+MarketReputation(p)
                +ScoutDeviation(p,buyer)+FutureValue(p,buyer)+6*Math.Max(0,1.0-depth/(double)places)-wage*cost;
        }
        bool BenefitsRoster(Player target,int buyer)
        {
            int slots=target.Position=="Вратарь"?2:target.Position=="Защитник"?6:12;
            var depth=Players.Where(p=>p.Team==buyer && p.Position==target.Position).OrderByDescending(p=>RecruitmentValue(p,buyer)).ToArray();
            return depth.Length<slots || (depth.Length<slots+4 && RecruitmentValue(target,buyer)>RecruitmentValue(depth[slots-1],buyer)+1);
        }
        bool CanSwap(Player incoming,Player outgoing)
        {
            return incoming!=null && outgoing!=null && !incoming.InSystem&&!outgoing.InSystem&&!incoming.Relief&&!outgoing.Relief&& !incoming.Retired && !outgoing.Retired && incoming.Team>=0 && incoming.Team!=Club && outgoing.Team==Club &&
                CanRegister(Club,incoming,outgoing) && CanRegister(incoming.Team,outgoing,incoming) &&
                !(outgoing.Position=="Вратарь" && incoming.Position!=outgoing.Position && Players.Count(p=>p.Team==Club && p.Position==outgoing.Position)==1) &&
                Payroll(Club)+CapCharge(incoming)-CapCharge(outgoing)<=SalaryCap && Payroll(incoming.Team)+CapCharge(outgoing)-CapCharge(incoming)<=SalaryCap;
        }
        double ContractValue(Player p,int buyer){
            double surplus=Math.Max(-20,Math.Min(20,MarketWage(p)-p.Wage));
            int term=Math.Min(4,Math.Max(1,p.Years));
            double skill=(FinanceSkill(buyer)-60)/40.0;
            double contract=p.Team<0?0:(.055+.06*skill)*term*surplus-(.09+.18*skill)*(term-1)*Math.Max(0,p.AgeIn(SeasonYear)-30);
            return contract+Math.Min(4,.18*Commercial(p,buyer))-Math.Min(4,Math.Max(0,p.ReturnDay-Day)/15.0);
        }
        double TradeValue(Player p,int observer)
        {
            return .58*p.Overall+.42*EstimatedFit(p,observer,ClubStyle(observer))
                +MarketReputation(p)-.025*p.Wage+ContractValue(p,observer)+ScoutDeviation(p,observer)+FutureValue(p,observer);
        }
        public List<Talk> SwapTalks=new List<Talk>();
        public string ProposeSwap(Player wanted,Player offered,int compensation)
        {
            int seller=wanted==null?-1:wanted.Team;
            if(seller>=0 && offered!=null && (!CanRegister(Club,wanted,offered)||!CanRegister(seller,offered,wanted)))
                return "Обмен невозможен. Один из клубов превысит лимит вратарей-легионеров.";
            if(!CanSwap(wanted,offered))return "Проверьте клубы игроков и остаток под потолком у обеих сторон.";
            if(compensation<0 || compensation>Cash[Club])return "Компенсация превышает доступные средства.";
            double loss=TradeValue(wanted,seller)-TradeValue(offered,seller);
            if(wanted.Position!=offered.Position && Players.Count(x=>x.Team==seller && x.Position==wanted.Position)<=1)
                return "Отказ: при таком обмене у клуба не останется игрока этой позиции.";
            int required=(int)Math.Ceiling(Math.Max(0,loss)*(seller==0?4:3));
            if(wanted.Position!=offered.Position)required+=ReplacementPremium(wanted);
            string key=wanted.Id+"/"+offered.Id;
            var talk=SwapTalks.FirstOrDefault(x=>x.PlayerId==key);
            if(talk!=null&&talk.Seller==seller&&talk.BlockedUntil>Day)return "Обсуждение этой пары приостановлено до "+DateOf(talk.BlockedUntil)+".";
            if(talk!=null&&talk.BlockedUntil>0){SwapTalks.Remove(talk);talk=null;}
            if(talk!=null && talk.Seller!=seller){SwapTalks.Remove(talk);talk=null;}
            if(talk==null){talk=new Talk{PlayerId=key,Seller=seller};SwapTalks.Add(talk);}
            if(talk.Round>0 && compensation>talk.PreviousFee)talk.FeeSteps++;
            talk.PreviousFee=compensation;talk.Round++;
            var price=SwapQuote(wanted,offered,required,talk.FeeSteps);
            if(compensation<price.Accept){
                talk.LastReply="Клуб предлагает обсудить доплату "+price.Ask+" млн ₽ или другого игрока взамен.";
                if(talk.Round>=3){talk.BlockedUntil=Day+5;talk.LastReply+=" К этому варианту клуб вернётся "+DateOf(talk.BlockedUntil)+".";}
                return talk.LastReply;
            }
            Cash[Club]-=compensation;Cash[seller]+=compensation;
            Exchange(wanted,offered,compensation);
            return "Обмен согласован.";
        }
        void RunMarketDay()
        {
            foreach(var m in Inbox.Where(x=>x.Subject=="Предложение обмена" && string.IsNullOrEmpty(x.Resolution) && Day>x.Day+5))
                m.Resolution="Срок предложения истёк";
            ComputerTransfers();
            if(Day%14!=10)return;
            int invitations=0;
            foreach(int buyer in Hockey.Teams.Where(t=>t!=Club).OrderBy(t=>(t+Hockey.Clubs.Length-1-(Day/14)%Hockey.Clubs.Length)%Hockey.Clubs.Length)){
                var candidates=Players.Where(p=>p.Team==Club || p.Team==buyer).ToArray();
                var own=candidates.ToDictionary(p=>p,p=>TradeValue(p,buyer));
                var other=candidates.ToDictionary(p=>p,p=>TradeValue(p,Club));
                var offers=from wanted in candidates where wanted.Team==Club
                           from give in candidates where give.Team==buyer && give.Position==wanted.Position && RivalPremium(give,Club)==0
                           let gain=own[wanted]-own[give]
                           let partnerGain=other[give]-other[wanted]
                           where gain>0 && partnerGain>=-2 && give.ReturnDay<=Day && wanted.ReturnDay<=Day && CanSwap(give,wanted)
                              && !Inbox.Any(x=>x.Subject=="Предложение обмена" && string.IsNullOrEmpty(x.Resolution) && x.PlayerId==wanted.Id)
                              && !Inbox.Any(x=>x.Subject=="Предложение обмена" && x.PlayerId==wanted.Id && x.OfferedId==give.Id && Day-x.Day<30)
                           orderby gain+Math.Min(0,partnerGain) descending select new{wanted,give};
                var offer=offers.FirstOrDefault();
                if(offer!=null){
                    Receive(Hockey.Clubs[buyer],"Предложение обмена","Предлагаем "+offer.give.Name+" ("+offer.give.Wage+" млн ₽/год) в обмен на "+offer.wanted.Name+
                        " ("+offer.wanted.Wage+" млн ₽/год). Оклады сохраняются. Ответ ждём до "+DateOf(Day+5)+".",Day);
                    Inbox.Last().PlayerId=offer.wanted.Id;Inbox.Last().OfferedId=offer.give.Id;
                    if(++invitations==3)break;
                }
            }

        }
        string CompleteSwap(ClubMessage m)
        {
            var get=Players.Find(p=>p.Id==m.OfferedId);var give=Players.Find(p=>p.Id==m.PlayerId);
            if(Day>m.Day+5 || !CanSwap(get,give) || m.Sender!=Hockey.Clubs[get.Team]){Resolve(m,"Обмен потерял силу");return m.Resolution;}
            Exchange(get,give,0);Resolve(m,"Обмен принят");return m.Resolution;
        }
        void Exchange(Player get,Player give,int compensation)
        {
            SwapTalks.RemoveAll(t=>t.PlayerId.Split('/').Any(id=>id==get.Id||id==give.Id));
            int seller=get.Team;MovePlayer(get,Club);MovePlayer(give,seller);Acquisition(get,34);
            foreach(var p in new[]{get,give}){
                EndPlayerCommitments(p);p.ClubEntryDay=Day;p.AppearanceDays.Clear();p.TrustCoach=p.TrustOwner=50;
                p.ReviewFrom=Day;p.RoleReview=null;
            }
            Talks.RemoveAll(t=>t.PlayerId==get.Id || t.PlayerId==give.Id);
            Log("Обмен: "+get.Name+" переходит в "+Hockey.Clubs[Club]+", "+give.Name+" — в "+Hockey.Clubs[seller]+"."+(compensation==0?" Без доплаты.":" Доплачивает "+Hockey.Clubs[compensation>0?Club:seller]+" · "+Math.Abs(compensation)+" млн ₽."));
        }
        public string SkillOutlook(Player p,int index,bool peak)
        {
            var report=Best(p);
            if(p.Team!=Club && !p.Known && report==null)return "Неизвестно";
            int span=p.Team==Club?StaffPotentialSpan(p):16;
            if(report!=null)span=Math.Min(span,report.Span);
            int next=Date.Year+(Date.Month>=8?1:0);
            int projected=p.Attributes[index];
            var values=p.Attributes;
            for(int i=0;i<(peak?10:2);i++){
                values=NextSkills(p,next+i,values);
                projected=peak?Math.Max(projected,values[index]):values[index];
            }
            return Range(Low(projected,span),High(projected,span));
        }
    }
}
