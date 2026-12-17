using System;
using System.Linq;

namespace HockeyOffice
{
    // These callbacks exist only when multiple people share the world. The caller
    // binds them to the authenticated seat while holding Session's world lock.
    internal sealed class Participants231
    {
        internal Func<Player,Answer> Propose;
        internal Func<PackageQuote42,Answer> ProposePackage;
        internal Func<Answer> Respond, Counter, Club;
    }

    // Optional source documents of a local dialog. Never part of Order or Response.
    // Career checks the amounts the manager actually reviewed against the current ledger.
    internal sealed class Reviewed231
    {
        internal Proposal73 League;
        internal ReleaseQuote42 Release;
        internal PackageQuote42 Package;
    }

    internal sealed partial class Decision231
    {
        readonly Career game;
        readonly Order o;
        readonly Participants231 people;
        readonly Reviewed231 reviewed;
        readonly int club;
        int k=>o.Option;
        readonly Player p;
        bool own=>p!=null && p.Team==club;
        static Answer invalid=>Answer.No("Решение недоступно. Проверьте игрока, клуб и дату.");

        Decision231(Career world,int actor,Order decision,Participants231 participants,Reviewed231 review)
        {
            game=world;
            club=actor;
            o=decision;
            people=participants;
            reviewed=review;
            if(o.Target!=null)p=game.Players.Find(x=>x.Id==o.Target && !x.Retired && !x.InSystem && !x.Relief);
        }

        static Answer Run(Career c,int actor,Order order,Participants231 participants,Response preview,Reviewed231 review)
        {
            var rule=Rules23.Find(order);
            bool shared=participants!=null;
            if(rule==null || rule.Apply==null || shared!=(c.Room!=null) || actor!=c.Club ||
                !c.Offices7.Contains(actor) || order.Club!=actor || order.Day!=c.Day ||
                (preview!=null && rule.Preview==null) ||
                !Rules23.Allowed(order,shared,preview==null?"act":rule.Route))return invalid;
            var decision=new Decision231(c,actor,order,participants,review);
            return preview==null ? rule.Apply(decision) : rule.Preview(decision,preview);
        }

        internal static Answer Hosted(Career c,Manager actor,Order order,Participants231 participants,Response preview)
        {
            if(c.Room==null || participants==null || !c.Room.Members.Contains(actor) || actor.Ready)return invalid;
            return Run(c,actor.Club,order,participants,preview,null);
        }

        // Local orders are synchronous, single-use objects. No join, network
        // identifiers, JSON, room, journal or synthetic participant is required.
        internal static Answer Local(Career c,Order order,Reviewed231 review=null)
        {
            if(c.Room!=null || order==null || order.Room!=null || order.Id!=null || order.Number!=0 || order.Revision!=-1)
                return invalid;
            if(!order.ConsumeLocal())return new Answer{Repeat=true,Text="Решение уже обработано."};
            return Run(c,c.Club,order,null,null,review);
        }

        internal static Response Estimate(Career c,Order order)
        {
            var r=new Response();
            if(c.Room!=null || order==null || order.Room!=null || order.Club!=c.Club || order.Day!=c.Day)
            { r.Result=invalid;return r; }
            if(Rules23.Find(order)?.Route=="card")r.Card=new CardInfo{Id=order.Target};
            r.Result=Run(c,c.Club,order,null,r,null);
            return r;
        }

        internal static Answer SaveTraining(Career c,Player player,Order order,Action save)
        {
            if(player?.Id!=order?.Target || player==null || (order.Kind!="focus" && order.Kind!="tactic" &&
                order.Kind!="intensity") || Projection.Visible23(c,c.Club,order.Target)!=player)return invalid;
            var before=player.Instructions42;
            int load=player.Intensity418,channel=player.TrainingFocus;
            string focus=player.Profile31?.Focus;
            var result=Local(c,order);
            if(result.Ok)
            {
                try { save(); }
                catch(Exception e)
                {
                    player.Instructions42=before;
                    player.Intensity418=load;
                    player.TrainingFocus=channel;
                    if(player.Profile31!=null)player.Profile31.Focus=focus;
                    return Answer.No("Не удалось сохранить задание. "+e.Message);
                }
            }
            return result;
        }

        internal Answer LeagueTrade()
        {
            var interleague=reviewed?.League;
            if(interleague==null || interleague.Buyer!=club)return invalid;
            var check=game.Check73(interleague);
            if(!check.Accepted)return Answer.No(check.Reason);
            string result=game.CloseDeal73(interleague);
            return interleague.Take.Team==club ? Answer.Yes(result) : Answer.No(result);
        }

        internal Answer Club()=>people.Club();
        internal Answer Respond()=>people.Respond();
        internal Answer Counter()=>people.Counter();
    }

    internal sealed partial class Order
    {
        int consumed;
        internal bool ConsumeLocal()=>System.Threading.Interlocked.Exchange(ref consumed,1)==0;
        internal static Order Local(Career c,string kind,string target=null) =>
            new Order{Kind=kind,Target=target,Club=c.Club,Day=c.Day};

        internal Order With(int option=0,bool confirm=false,string arg=null)
        {
            Option=option; Confirm=confirm; Arg=arg;
            return this;
        }

        internal Order Terms(int seller,int wage,int years,int role,int fee=0)
        {
            Seller=seller; Amount=wage; Years=years; Option=Role=role;
            Fee=Kind=="offer" && seller>=0?fee:0;
            return this;
        }

        internal Order Pair(bool defence,int number,string[] ids)
        {
            Role=defence?1:0;Option=number;Take=ids.ToArray();
            return this;
        }

        internal static string Pins231(Brigade418[] groups)=>
            String.Concat(groups.SelectMany(u=>u.Ids.Select((id,i)=>(u.Pins&(1<<i))!=0?'1':'0')));

        internal Order Brigades(Brigade418[] groups)
        {
            Arg=String.Concat(groups.Select(u=>(char)('0'+(u.Alternate?1:0)+(u.TwoBack?2:0))));
            Take=groups.SelectMany(u=>u.Ids).ToArray();
            Ref23=Pins231(groups);
            return this;
        }

        internal Order Trade(int partner,string[] take,string[] give,int fee,string reference=null)
        {
            Seller=partner;Take=take;Give=give;Fee=fee;Ref23=reference;
            return this;
        }
    }

    internal sealed partial class Session
    {
        Answer Decide231(Manager m,Order o,Response preview=null)
        {
            var parties=new Participants231 {
                Propose=p=>Propose(m,o,p), ProposePackage=q=>ProposePackage231(m,o,q),
                Respond=()=>Respond(m,o), Counter=()=>Counter23(m,o), Club=()=>ManageClub23(m,o)
            };
            Answer result=null;
            game.AsManager(m.Club,()=>result=Decision231.Hosted(game,m,o,parties,preview));
            return result;
        }
    }
}
