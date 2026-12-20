using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    // Only the owner's projection carries this read-only advice. No Player,
    // club ledger, bids or hidden grades are part of the view.
    internal sealed class StaffLead86
    {
        public string Id, Route, Reason, Terms;
        public bool Conditional;
        internal string Conditions64;
        internal string Text => Reason+"\r\n"+Route+" · "+Terms;
    }

    public partial class Career
    {
        internal IEnumerable<Player> StaffPool86()
        {
            return Players.Where(p=>p.Team!=Club && !p.InSystem)
                .Concat(Reserve82)
                .Concat(Farm.Where(p=>p.Team==Club || Rights73(p) || p.AffiliateId>0))
                .Concat(Youth41.Where(p=>p.Team==Club && !Nhl82.Is(Club) && p.AgeIn(SeasonYear)>=18))
                .Where(p=>!p.Relief && !p.Retired && p.Profile31!=null);
        }

        // The fit calculation uses our contracts only. An assigned player's
        // general position counts for depth, but not his parent's private map.
        internal Need62 StaffNeeds86(Player[] eligible=null)
        {
            var s=new Snapshot62 {Team=Club,Year=PayrollYear86(Club),Target=ProfileFor(Club).Target,
                Roster=(eligible?.AsEnumerable()??Players).Where(p=>p.Team==Club && !p.InSystem && !p.Retired && !p.Relief).ToArray(),
                Reserve=Array.Empty<Player>(), Horizon=Array.Empty<Season62>()};
            var n=Needs62(s);
            // A missing shift is more urgent than an aging but full unit.
            for(int i=0;i<7;i++)n.Gap[i]+=10*Math.Max(0,Places86(i)-n.Filled[i]);
            if(Lower7(Club))
            {
                foreach(var p in Farm.Where(p=>Loan24(p,Club) && p.ReturnDay<=Day &&
                    (eligible==null || eligible.Contains(p))))
                {
                    int slot=Enumerable.Range(0,7).Where(i=>Need62.Position(i)==p.Position)
                        .OrderByDescending(i=>n.Gap[i]).FirstOrDefault();
                    n.Gap[slot]=Math.Max(0,n.Gap[slot]-20);
                }
            }
            return n;
        }

        static int Places86(int slot)=>slot<3?4:slot<5?3:1;

        string StaffMoney86(long units)=>ClubMoney86.Amount(Club,units);

        string Resources86()
        {
            int y=PayrollYear86(Club);
            long limit=Cap73(Club,y)*Million41;
            long room=limit-Limits41(Club,registered:true).Cap;
            long next=Cap73(Club,y+1)*Million41-FutureCap41(Club,y+1);
            return "Касса "+StaffMoney86(Money(Club))+". "+BudgetLabel73(Club)+" при заявке — "+
                StaffMoney86(limit)+". Свободно до сделки "+StaffMoney86(room)+
                ", в "+SeasonName(y+1)+" по подписанным договорам "+StaffMoney86(next)+".";
        }

        string StaffReason86(Player p,Need62 needs)
        {
            int slot=Enumerable.Range(0,7).Where(i=>Need62.Position(i)==p.Position)
                .OrderByDescending(i=>needs.Gap[i]).First();
            int slots=Places86(slot);
            string task=needs.Filled[slot]<slots?"Нужна глубина":"Усиление ротации";
            return task+" · "+Need62.Names[slot]+". Своих здоровых на позиции "+needs.Filled[slot]+
                " из "+slots+"."+StaffFit64(p,slot);
        }

        string StaffFit64(Player p,int slot)
        {
            var report=LeadingV2(p,true);
            string source=p.Team==Club?"Наш игрок":report==null?"Публичная оценка":
                "Отчёт от "+DateOf(report.ReadyDay)+(AgePenaltyV2(report)>0?" · устаревает":"");
            string map=p.Team==Club?Map419(p,Club):report?.Scan31?.Map;
            string role=slot>=5?"":map==null || map[slot]=='?'?
                (p.Team==Club?" Проверьте пригодность в звеньях.":" Уточните позицию у скаута."):
                map[slot]>='1' && map[slot]<='3'?" Есть опыт на этой позиции.":" Проверьте совмещение позиций.";
            return role+" "+source+" · рейтинг "+Rating36(p)+", совместимость "+VisibleFit(p)+".";
        }

        // Legal and financial preflight at the editor's opening terms. It must
        // not create a Talk, spend a round, change a contract or infer consent.
        internal StaffLead86 StaffLeadFor86(Player p,Need62 needs=null,string budget=null)
        {
            var lead=new StaffLead86{Id=p.Id,Reason=StaffReason86(p,needs??StaffNeeds86())};
            int t=Club;
            StaffLead86 Result(string route,string price,string issue,string next)
            {
                lead.Route=route;
                lead.Conditional=issue!=null;
                string state=issue!=null?"Есть ограничение. "+issue:
                    p.Team!=t && LeadingV2(p,true)==null?"Сначала изучить.":"Можно обсудить сейчас.";
                lead.Conditions64=((issue??"")+" "+price+" "+next).Trim();
                lead.Terms=state+" "+price+" "+next+"\r\n"+(budget??Resources86());
                return lead;
            }
            if(p.Team==t)
            {
                if(Nhl82.Is(t))
                {
                    var a=Rate82(p,CapYear82);
                    var after=Count82(t,CapYear82,Main82(t).Concat(new[]{p}),Subs82(t).Where(x=>x!=p));
                    string hold=ReserveIssue36(p,true);
                    if(hold==null && after.Used>after.Limit(CapYear82))
                        hold="При регистрации не хватит "+NhlRules82.Usd(after.Used-after.Limit(CapYear82))+".";
                    return Result("Вызов из резерва", "Выплаты за сезон "+NhlRules82.Usd(a.Cost(true))+" → "+
                        NhlRules82.Usd(a.Cost(false))+". Рост нагрузки "+NhlRules82.Usd(a.Net-a.Charge(true))+".",
                        hold,"Проверьте заявку НХЛ.");
                }
                if(Youth41.Contains(p))
                    return Result("Выпуск из МХЛ","Без компенсации.","Сначала оформите выпуск в резерв.",
                        "Для места в основе потребуется отдельный вызов.");
                string issue=p.WaiverUntil>0 || p.LastFarmGame==Day || p.ReturnDay>Day?
                    "Проверьте отказы, дату матча и здоровье.":!CanRegister(t,p)?
                    Registration73(t,p)??ForeignQuota.KeeperWarning:Issue41(t,p,p,p.JuniorRights?p.Wage:0,p.Years);
                return Result("Вызов в основу","Оклад "+Salary85(t,p.Wage)+" за сезон, без компенсации.",
                    issue,"Проверьте вызов в разделе резерва.");
            }
            if(!Domestic82(t,p))
            {
                var row=OnInternationalMarket85(p,t)?InternationalRow85(p,t):null;
                string stop=MarketRow85.Issue36(row);
                if(stop!=null)return Result("Международный рынок","",stop,"Уточните статус в карточке.");
                bool rights=row.CanRights;
                string check=CanClose85(p,t,row.Fee,row.Wage,row.Years,row.Role,rights,Date.AddDays(2));
                string fee=StaffMoney86(Cost85(t,row.Fee));
                if(rights)return Result("Права НХЛ","Владелец — "+row.Rights+". За права "+fee+".",
                    check??"Сначала согласуйте покупку прав.","Договор и регистрация оформляются отдельно.");
                string pay=Salary85(t,row.Wage)+" за сезон × "+row.Years+". За освобождение "+fee+".";
                if(row.Entry && row.Role==0)pay+=" "+EntryTerms84(Draft84.Find(p.Id));
                return Result(p.Team<0?"Свободный агент":"Международный переход",pay,check,
                    "Проверьте условия на международном рынке. Решение остаётся за сторонами.");
            }
            if(Nhl82.Is(p.Team))
            {
                if(Reserve82.Contains(p))return Result("Обмен НХЛ","","Игрок в резерве.",
                    "Дождитесь вызова в заявку его клуба.");
                var mine=Main82(t).Where(x=>x.ReturnDay<=Day && x.Position==p.Position)
                    .OrderBy(x=>x.Overall).ThenBy(x=>x.Id,StringComparer.Ordinal).ToArray();
                var example=mine.FirstOrDefault(x=>CanSwap82(x,p)==null);
                string stop=example!=null?null:mine.Length==0?"Нет здорового игрока того же амплуа.":
                    "Для проверенных замен того же амплуа есть ограничения. "+CanSwap82(mine[0],p);
                return Result("Обмен НХЛ", "Нагрузка по договору "+VisibleWage41(p)+" млн до "+ContractText41(p)+".",
                    stop,example==null?"Измените встречный пакет.":"Например, за "+example.Name+
                    ". Обе заявки проходят проверку. Требуется ответ клуба.");
            }
            if(p.Team>=0 && (Desk73(t,p.Team) || Rights73(p) || Farm.Contains(p)))
            {
                string block=Block73(p,p.Team);
                if(block!=null)return Result("Рынок лиг","",block,"Проверьте условия у владельца прав.");
                var proposal=Draft73(p,t);
                string hold=Check73(proposal).Reason??(proposal.Rights?"Сначала согласуйте переход прав.":null);
                string note=proposal.Rights?"Регистрация и договор не переходят.":
                    "Требуется согласие клуба и игрока. Сравните с обменом.";
                return Result(proposal.Rights?"Покупка прав":"Переход между клубами",
                    "Клубу "+Salary85(t,proposal.Fee)+"."+(proposal.Rights?"":" Оклад "+
                    (!Cross73(p.Team,t)?VisibleWage41(p)+" млн ₽":Salary85(t,proposal.Wage))+
                    " за сезон × "+proposal.Years+"."),hold,note);
            }
            bool free=p.Team<0;
            bool managed=!free && Managed(p.Team);
            int wage=Quote(p,t,false,2,1,0).Ask;
            int payment=free || managed?0:Quote(p,t,true,2,1,0).Ask;
            var pause=Talks.Find(x=>x.PlayerId==p.Id && x.Seller==p.Team && x.BlockedUntil>Day);
            string why=pause!=null?"Переговоры возобновятся "+DateOf(pause.BlockedUntil)+".":
                !CanRegister(t,p)?Registration73(t,p)??ForeignQuota.KeeperWarning:
                wage>250?"Запрос выше допустимого оклада.":BidIssue41(p,t,wage,2,0,payment);
            if(why==null && !free && !managed)why=Protection42(p.Team,new[]{p},Array.Empty<Player>());
            return Result(free?"Свободный агент":"Переговоры с клубом",
                "Запрос "+Salary85(t,wage)+" за сезон × 2. "+
                (managed?"Компенсация по согласованию с менеджером.":"Клубу "+Salary85(t,payment)+"."),
                why,free?"Предложите договор агенту.":"Проверьте цену и возможность обмена.");
        }

        // Shortlist before quoting. Rank on visible bands and our own reports,
        // never the AI's full scouting board or the opponent's depth chart.
        internal StaffLead86[] StaffShortlist86(Need62 needs=null)
        {
            var n=needs??StaffNeeds86();
            int slot=n.Main;
            string position=Need62.Position(slot);
            string source(Player p)=>p.Team==Club?"свои":p.Team<0?"агенты":
                Reserve82.Contains(p)?"резерв НХЛ":Rights73(p)?"права":LeagueName7(p.Team);
            double score(Player p)
            {
                RatingBand36(p,out int lo,out int hi);
                VisibleFitBand36(p,Style,out int low,out int high);
                var report=LeadingV2(p,true);
                string map=p.Team==Club?Map419(p,Club):report?.Scan31?.Map;
                int role=slot>=5 || map==null || map[slot]=='?'?0:map[slot]>='1' && map[slot]<='3'?6:-6;
                return .55*(lo+hi)/2+.45*(low+high)/2+role-.25*(hi-lo);
            }
            string budget=Resources86();
            // A confirmed mismatch can never be the answer to an immediate slot
            // shortage. An unknown position remains a scouting lead.
            bool suitable(Player p)
            {
                if(needs==null || slot>=5)return true;
                string map=p.Team==Club?Map419(p,Club):LeadingV2(p,true)?.Scan31?.Map;
                return map==null || map[slot]!='0';
            }
            var pool=StaffPool86().Where(p=>p.Position==position && p.ReturnDay<=Day && p.WaiverUntil==0 && suitable(p) &&
                (p.Team==Club || p.AffiliateId<=0) && (p.Team!=Club || p.LastFarmGame!=Day));
            var top=new List<StaffLead86>();
            foreach(var group in pool.GroupBy(source))
            {
                var order=group.OrderBy(p=>p.Team==Club && Youth41.Contains(p)).ThenByDescending(score)
                    .ThenBy(p=>p.Id,StringComparer.Ordinal).ToArray();
                // Include one lower-cost alternative even when the strongest
                // candidates will not fit the remaining payroll.
                var economy=order.OrderBy(p=>WageCurve41.Estimate(Mid36(p),p.AgeIn(SeasonYear),
                    Keeper42(p)?0:p.Position=="Защитник"?1:2)).First();
                StaffLead86 choice=null;
                foreach(var p in order.Take(5).Concat(new[]{economy}).Distinct())
                {
                    var row=StaffLeadFor86(p,n,budget);
                    if(choice==null || !row.Conditional)choice=row;
                    if(!row.Conditional)break;
                }
                top.Add(choice);
            }
            // Preserve a local option, a domestic market and the other system.
            int bucket(StaffLead86 row)
            {
                var p=ScoutTarget36(row.Id);
                return p.Team==Club?0:!Domestic82(Club,p)?2:p.Team<0?3:1;
            }
            var sorted=top.OrderBy(x=>x.Conditional).ThenBy(bucket)
                .ThenByDescending(x=>score(ScoutTarget36(x.Id))).ThenBy(x=>x.Id,StringComparer.Ordinal).ToArray();
            var distinct=sorted.GroupBy(bucket).Select(g=>g.First());
            return distinct.Concat(sorted).Distinct().Take(3).ToArray();
        }
    }
}
