using System;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        sealed class Terms {public int Ask,Accept;}
        internal int RivalPremium(Player p,int buyer){
            if(p.Team<0||p.Team==buyer||p.Overall<82)return 0;
            int seller=p.Team;
            bool derby=Derby(seller,buyer);
            bool nearby=Math.Abs(ProfileFor(seller).Target-ProfileFor(buyer).Target)<=5;
            bool conference=Fixture.West.Contains(seller)==Fixture.West.Contains(buyer);
            if(!derby&&!nearby&&!conference)return 0;
            int higher=Players.Count(q=>q.Team==seller&&q.Overall>p.Overall);
            if(higher>=3&&p.Overall<86)return 0;
            double premium=(derby?.66:0)+(nearby?.42:0)+(conference?.32:0)+(p.Overall>=86?.44:.15);
            return (int)Math.Ceiling(Math.Max(18,MarketWage(p))*premium);
        }
        Terms Quote(Player p,int buyer,bool club,int years,int role,int steps)
        {
            int basis=club?ClubFee(p):RequestedWage(p,years,role);
            var result=PriceBand(basis,p.Id,buyer,club,steps);
            if(club){int extra=RivalPremium(p,buyer);result.Ask+=extra;result.Accept+=extra;}
            return result;
        }
        Terms PriceBand(int basis,string identity,int buyer,bool club,int steps){
            if(basis==0)return new Terms();
            int key=BargainingSeed;
            unchecked{foreach(char c in identity)key=key*31+c;key=key*31+buyer*7+(club?1:0);}
            var random=new Random(key);
            double flexibility=.74+random.NextDouble()*.18;
            int floor=Math.Max(1,(int)Math.Ceiling(basis*flexibility));
            int opening=basis+Math.Max(2,(int)Math.Ceiling(basis*(.12+.20*random.NextDouble())));
            double progress=Math.Min(2,steps)/2.0;
            int ask=Math.Max(floor+1,opening-(int)Math.Round((opening-floor)*.66*progress));
            int accept=Math.Max(floor,(int)Math.Ceiling(floor+(basis-floor)*(.65-.52*progress)));
            return new Terms{Ask=ask,Accept=accept};
        }
        public string AskingTerms(Player p,int years,int role)
        {
            if(p==null||p.Team==Club)return "Выберите игрока другого клуба или свободного агента.";
            var t=Talks.FirstOrDefault(x=>x.PlayerId==p.Id && x.Seller==p.Team && x.BlockedUntil==0);
            var agent=Quote(p,Club,false,years,role,t!=null&&t.PreviousYears==years&&t.PreviousRole==role?t.WageSteps:0);
            var seller=Quote(p,Club,true,years,role,t==null?0:t.FeeSteps);
            return "Агент запрашивает "+agent.Ask+" млн ₽/сезон · "+years+" г. · "+Hockey.Roles[role]+
                (p.Team<0?". Свободный агент.":". Клуб запрашивает "+seller.Ask+" млн ₽ за переход.")+(RivalPremium(p,Club)>0?" В том числе "+RivalPremium(p,Club)+" млн ₽ за усиление конкурента.":"")+" Можно предложить свои условия.";
        }
        public string CoachOpinion(Player p)
        {
            if(p==null || p.Team==Club)return "Выберите кандидата на усиление.";
            if(!CanRegister(Club,p))return ForeignQuota.KeeperWarning;
            var others=DepthChart(p.Position).Where(x=>x.ReturnDay<=Day).ToArray();
            int slots=p.Position=="Нападающий"?12:p.Position=="Защитник"?6:2;
            var projected=ProjectUnit(Club,p.Position,Style,int.MaxValue,others.Concat(new[]{p}));
            int rank=Array.IndexOf(projected,p)+1;
            string verdict=rank<=Math.Max(1,slots/2)?"Хочу видеть его в составе":rank<=slots?"Поддерживаю переход для ротации":"Сейчас предпочту своих игроков";
            return "Дополнительная касса и мерч за год при полном сезоне • около "+Commercial(p,Club).ToString("F1")+" млн ₽. "+HeadName(Club)+". "+verdict+". "+p.Name+" — "+rank+"-й кандидат на позиции «"+p.Position+
                "» при "+slots+" местах в заявке. Система «"+Hockey.Styles[Style]+"» ("+Hockey.StyleKeys(p.Position,Style)+"), оценка совместимости "+VisibleFit(p,Style)+". Предполагаемая задача: "+Assignment(HeadProfile(Club),p.Position,rank-1)+
                (others.Length==0?". Позиция свободна.":". Конкурент за место — "+others[Math.Min(others.Length-1,Math.Max(0,rank-1))].Name+".");
        }
    }
}
