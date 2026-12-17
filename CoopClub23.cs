using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    internal sealed partial class Session
    {
        // Called from Handle under gate after authenticating the slot.
        Answer ReadClub23(Manager member, Query q, Response response)
        {
            if(q.Club!=member.Club || q.Command!=null || q.Target==null || q.Target.Length>128 ||
               (q.Name??"").Length>24 || q.Year<2026 || q.Year>game.SeasonYear)
                return Answer.No("Проверьте клуб и сезон.");
            string[] parts=q.Target.Split('/');
            if(parts[0]=="quote")
            {
                if(parts.Length!=8)return Answer.No("Проверьте параметры расчёта.");
                int[] values=new int[6];
                for(int n=0;n<values.Length;n++)
                    if(!int.TryParse(parts[n+2],out values[n]))return Answer.No("Проверьте параметры расчёта.");
                ClubResult232 quote=null;
                game.AsManager(member.Club,()=>quote=ClubBoard23.Quote232(game.Owner232(member),parts[1],values));
                if(!quote.Ok)return Answer.No(quote.Text);
                response.Club23=new ClubPage23{Team=member.Club,Day=game.Day,Year=game.SeasonYear,Caption=quote.Text,Section="quote"};
                return Answer.Yes("Прогноз рассчитан.");
            }
            int offset;
            if(parts.Length!=2 || !int.TryParse(parts[1],out offset) || offset<0 ||
               !ClubBoard23.Sections.Contains(parts[0])) return Answer.No("Раздел недоступен.");
            game.AsManager(member.Club,()=>response.Club23=Projection.Club23(game,member,parts[0],q.Year,q.Name,offset));
            return response.Club23==null?Answer.No("Раздел недоступен."):Answer.Yes("Данные клуба обновлены.");
        }

        // Execute already owns the receipt, day, manager and readiness checks.
        Answer ManageClub23(Manager member, Order o)
        {
            string key=o.Target??"";
            int i=key.IndexOf('/');
            if(!o.Confirm || o.Bonus!=0 || key.Length>128 || i<1 || !ClubBoard23.Writable.Contains(key.Substring(0,i)))
                return Answer.No("Подтвердите доступное решение клуба.");
            var result=ClubBoard23.Decision232(game.Owner232(member),key,
                new[]{o.Option,o.Amount,o.Years,o.Role,o.Fee,o.Seller},true);
            // Private changes already advance the owner's receipt and feed. Broadcast invalidation
            // only for decisions that can affect another club's arena, inbox or staff market.
            if(result.Ok && (key.StartsWith("works/") || key.StartsWith("venue/") ||
                key.StartsWith("staff/") || key.StartsWith("market/") || key.StartsWith("mail/reply-"))) Data.Version++;
            return ClubAnswer232(result);
        }

        static Answer ClubAnswer232(ClubResult232 result) =>
            result.Applied?Answer.Yes(result.Text):Answer.No(result.Text);
    }

    internal static partial class Projection
    {
        internal static ClubPage23 Club23(Career c,Manager m,string section,int year,string search,int start) =>
            ClubBoard23.Read232(c.Owner232(m),section,year,search,start);
    }

    public partial class Career
    {
        // The lobby can be saved before the last guest joins. Do not spend for unclaimed seats.
        public bool Forming23;
        public bool ShouldSerializeForming23()=>Forming23;
        public List<int> ClubDesks23=new List<int>();
        public bool ShouldSerializeClubDesks23()=>Room!=null && ClubDesks23.Count>0;

        internal void PrepareClub23()
        {
            foreach(var m in Room.Members.Where(x=>!ClubDesks23.Contains(x.Club)))
            {
                TakeOffice232(m.Club);
                AsManager(m.Club,TrackOffice);
                ClubDesks23.Add(m.Club);
            }
            if(Forming23 && Room.Members.Count==Room.Capacity)
            {
                Forming23=false;
                PrepareDirectors();
                FundSchools23();
            }
            foreach(int team in Offices7)
            {
                var account=Accounts[team];
                if(account.Accrued73==0)account.Accrued73=account.Accrued+account.Paid73+account.Unpaid73;
            }
        }

    }
}
