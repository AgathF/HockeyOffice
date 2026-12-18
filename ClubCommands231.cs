using System;

namespace HockeyOffice
{
    internal sealed partial class Order
    {
        internal Order ClubValues231(params int[] values)
        {
            if(values==null || values.Length>6)throw new ArgumentException(nameof(values));
            int[] fields=new int[6];
            values.CopyTo(fields,0);
            Option=fields[0];Amount=fields[1];Years=fields[2];
            Role=fields[3];Fee=fields[4];Seller=fields[5];
            return this;
        }

        internal int[] ClubFields231()=>new[]{Option,Amount,Years,Role,Fee,Seller};
        internal static Order ClubLocal231(Career c,string key,params int[] values) =>
            Local(c,"club23",key).ClubValues231(values).Confirmed();
        internal static int[] RateFields231(Rates232 r)=>new[]{r.Ticket,r.Food,r.Drink,r.Parking,r.Strategy,r.Discount};
        internal static Order Pricing231(Career c,Rates232 rates,string option)=>
            Local(c,"rates").With(confirm:true,arg:option).ClubValues231(RateFields231(rates));
    }

    internal sealed partial class Decision231
    {
        ClubActor232 Actor=>people==null?game.Local232():game.Owner232(people.Member);
        internal static string ClubLocal(Career c,string key,params int[] values)=>
            Local(c,Order.ClubLocal231(c,key,values)).Text;

        Answer ClubAnswer231(ClubResult232 result,bool visible=false)
        {
            if(!result.Applied)return Answer.No(result.Text);
            if(visible && people!=null)game.Room.Version++;
            return Answer.Yes(result.Text);
        }

        ClubResult232 ClubPlan(bool apply)=>ClubBoard23.Decision232(Actor,o.Target,o.ClubFields231(),apply);
        internal Answer PreviewClub(Response r)
        {
            var plan=ClubPlan(false);
            r.Preview=plan.Text;
            return plan.Ok?Answer.Yes(plan.Text):Answer.No(plan.Text);
        }

        internal Answer Club()
        {
            string key=o.Target;
            bool shared=key.StartsWith("works/") || key.StartsWith("venue/") ||
                key.StartsWith("staff/") || key.StartsWith("market/") || key.StartsWith("mail/reply-");
            return ClubAnswer231(ClubPlan(true),shared);
        }

        // The detailed editor can commit a shirt price or delegation alongside six rates.
        internal Answer Rates()
        {
            var rates=new Rates232(o.Option,o.Amount,o.Years,o.Role,o.Fee,o.Seller);
            return ClubAnswer231(int.TryParse(o.Arg,out int shirt)
                ?game.Prices232(Actor,rates,true,shirt:shirt)
                :game.Prices232(Actor,rates,true,auto:o.Arg=="auto"));
        }

        internal Answer Affiliation()
        {
            if(!game.World73 || !game.Lower7(club))return invalid;
            int? before=game.LinkFor73(club)?.Through;
            string message=game.Agreement73(k,o.Amount,o.Years,o.Confirm);
            return game.LinkFor73(club)?.Through!=before?Answer.Yes(message):Answer.No(message);
        }
    }
}
