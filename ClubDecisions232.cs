using System;
using System.Linq;

namespace HockeyOffice
{
    // An in-process capability scoped to a career, a seat and a day. Never a client DTO.
    internal sealed class ClubActor232
    {
        internal readonly Career World;
        internal readonly Manager Member;
        internal readonly int Team, Day;
        internal readonly bool Automatic;
        internal ClubActor232(Career world,int team,Manager member,bool automatic)
        {
            World=world; Team=team; Day=world.Day; Member=member; Automatic=automatic;
        }
    }

    internal enum Delegation232 { None, Prices, Stock, Sponsors, FarmAid }

    internal sealed class ClubResult232
    {
        internal bool Ok, Applied, Pending;
        internal string Text;
        // Ledger units. Delta is immediate. A pending appointment has zero delta and a conditional cost.
        internal long Delta, Cost;
        internal int Until=-1;
        internal static ClubResult232 Refuse(string reason) => new ClubResult232 { Text=reason };
    }

    public partial class Career
    {
        internal ClubActor232 Local232() => new ClubActor232(this,Club,null,false);
        internal ClubActor232 Owner232(Manager member) => new ClubActor232(this,member?.Club??-1,member,false);
        internal ClubActor232 Computer232(int team) => new ClubActor232(this,team,null,true);

        // Legacy local entry points cannot claim a room seat, even in an AsManager scope.
        ClubActor232 Legacy232(int team) => team==Club ? Local232() : Managed(team) ? null : Computer232(team);

        internal bool CanRead232(ClubActor232 actor)
        {
            if(actor==null || actor.World!=this || actor.Automatic || actor.Day!=Day ||
               actor.Team!=Club || !HasAccount232(Club)) return false;
            var member=actor.Member;
            return Room==null ? member==null :
                member!=null && member.Club==Club && Room.Members.Contains(member);
        }

        bool HasAccount232(int team) => team>=0 && team<Accounts.Length && Accounts[team]!=null &&
            Offices7.Contains(team);

        bool CanAct232(ClubActor232 actor,Delegation232 area,bool settlement)
        {
            if(actor==null || actor.World!=this || actor.Day!=Day || !HasAccount232(actor.Team))return false;
            if(!actor.Automatic) return CanRead232(actor) && (settlement || actor.Member?.Ready!=true);
            if(actor.Member!=null || Forming23)return false;
            if(!Managed(actor.Team))return true;
            if(area==Delegation232.FarmAid)return Active65 && Finance65[actor.Team].DelegateFarm14;
            var shop=Accounts[actor.Team].Retail6;
            return shop!=null && (area==Delegation232.Prices && shop.DelegatePrices ||
                area==Delegation232.Stock && shop.AutoStock || area==Delegation232.Sponsors && shop.DelegateDeals);
        }

        // Rebuild the plan under the same lock as other monetary decisions. Never retain an
        // executable closure in a result. Validation and preview must not post or consume RNG.
        sealed class ClubPlan232
        {
            internal ClubResult232 Result;
            internal Action Commit;
        }
        static ClubPlan232 Denied232(string reason) =>
            new ClubPlan232 { Result=ClubResult232.Refuse(reason) };
        static ClubPlan232 Plan232(string text,Action commit,long delta=0,int until=-1,long? cost=null,bool pending=false) =>
            new ClubPlan232 { Commit=commit,Result=new ClubResult232 { Ok=true,Text=text,Delta=delta,
                Until=until,Cost=cost??Math.Max(0,-delta),Pending=pending } };

        ClubResult232 Decide232(ClubActor232 actor,bool apply,Func<int,ClubPlan232> quote,
            Delegation232 area=Delegation232.None,bool settlement=false,bool mandatory=false)
        {
            lock(Transactions41)
            {
                if(!CanAct232(actor,area,settlement))
                    return ClubResult232.Refuse("Нет полномочий, день изменился или клуб уже готов.");
                var plan=quote(actor.Team);
                if(!mandatory && plan.Result.Ok && plan.Result.Delta<0 && Limited20(actor.Team) && area!=Delegation232.FarmAid &&
                    Room20(actor.Team,AnnualWages(actor.Team),plan.Result.Cost,plan.Result.Cost) is string limit)
                    return ClubResult232.Refuse(limit);
                plan.Result.Text=NhlMoney82.Caption(actor.Team,plan.Result.Text);
                if(apply && plan.Result.Ok)
                {
                    plan.Commit();
                    Changed62(actor.Team);
                    plan.Result.Applied=true;
                }
                return plan.Result;
            }
        }

        internal void TakeOffice232(int team)
        {
            OfficeIntel9(team).Mode=0;
            var shop=Shop6(team);
            shop.AutoStock=shop.DelegateDeals=shop.DelegatePrices=false;
            if(Active65)Finance65[team].DelegateFarm14=false;
            Office62(team);
            if(Active65 && Day==0 && (!Forming23 || Room!=null))MailTo(team,"Коммерческий отдел","До первого хода · партнёры и склад",
                "Нет партнёров. Склад пуст. Откройте «Бюджет» → «Мой клуб». Поручите договоры, склад и цены по отдельности или ведите их вручную. Состав не меняет эти поручения.",Day);
        }

        internal ClubResult232 Delegate232(ClubActor232 actor,Delegation232 area,bool enabled,bool apply)
        {
            return Decide232(actor,apply,t=>{
                var shop=Accounts[t].Retail6;
                if(actor.Automatic || shop==null)return Denied232("Решение доступно только менеджеру.");
                string mode=enabled?"включено":"выключено";
                switch(area)
                {
                    case Delegation232.FarmAid:
                        if(!Active65 || !Khl7().Contains(t))return Denied232("Только для головного клуба.");
                        return Plan232("Решения по помощи фарму · "+mode,()=>{
                            Finance65[t].DelegateFarm14=enabled;
                            Finance65[t].Version=2;
                        });
                    case Delegation232.Prices: return Plan232("Управление ценами · "+mode,()=>shop.DelegatePrices=enabled);
                    case Delegation232.Stock: return Plan232("Автопополнение · "+mode,()=>shop.AutoStock=enabled);
                    case Delegation232.Sponsors: return Plan232("Управление договорами · "+mode,()=>{if(enabled && !shop.DelegateDeals)shop.LastReview=-1;shop.DelegateDeals=enabled;});
                    default: return Denied232("Неизвестный вид поручения.");
                }
            });
        }
    }
}
