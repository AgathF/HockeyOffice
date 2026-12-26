using System;
using System.Linq;
using System.Collections.Generic;

namespace HockeyOffice
{
    // Choice index, persistent key, office slot and authenticated seat are separate.
    // The fingerprint protects the legacy arrays if a future data pack reorders offices.
    internal static class Directory24
    {
        // A guest resolves the persistent keys advertised by its host. Only
        // the host's create dialog checks for a locally admitted opening pack.
        internal static int[] Opening=>Registry7.Opening.Concat(Registry7.Lower)
            .Concat(NhlData82.Available?Nhl82.Teams:Array.Empty<int>()).ToArray();
        internal static bool Has(int office)=>office>=0 && office<Registry7.Keys.Length;
        internal static int At(int choice)
        {
            var choices=Opening;
            return choice>=0 && choice<choices.Length?choices[choice]:-1;
        }
        internal static string Label(int office)=>(Nhl82.Is(office)?"НХЛ":Registry7.Opening.Contains(office)?"КХЛ":"ВХЛ")+"  ·  "+Hockey.Clubs[office];
        internal static string[] Names=>Opening.Select(Label).ToArray();
        internal static string Stamp=>Wire.Hash("G24|"+string.Join("|",Registry7.Keys));
        internal static string Legacy=>Wire.Hash(string.Join("|",Hockey.OpeningClubs));
        internal static string Fingerprint82(Career c)=>!c.World73?Legacy:c.HasNhl82?Stamp:
            Wire.Hash("G24|"+string.Join("|",Registry7.Keys.Where((key,slot)=>!Nhl82.Is(slot))));
    }
    internal sealed partial class Response { public int[] Available24; }
    internal sealed partial class Session
    {
        int[] Available24()=>game.Playing16.Except(Data.Members.Select(m=>m.Club)).Select(t=>Registry7.Keys[t]).ToArray();
    }
    public partial class Career
    {
        internal void OpenDesk24(Manager member)
        {
            // No AI application made while the lobby was forming belongs to this user.
            int t=member.Club;
            if(Nhl82.Is(t))
            {
                MailTo(t,"Лига","НХЛ · подготовка к сезону",
                    "В разделе «НХЛ» проверьте заявку, резерв, контракты и обязательства. Четыре контрольных матча уже в календаре. Обмены внутри лиги сохраняют договоры.",Day);
                return;
            }
            File7(t).Wants=File7(t).Support21=false;
            if(member.Slot!=0)MailTo(t,"Совет лиги","Сезон "+SeasonName(SeasonYear),
                Status73(t)+". Лицензирование и соглашения открываются на вкладке «Лиги». Заявки до 1 марта.",Day);
        }
        internal bool Played24(int t)=>MatchesOn(Day).Any(g=>g.Home==t || g.Visitors==t) ||
            World73 && VhlGames.Any(g=>g.Day==Day && (Registry7.VSlot(g.Home)==t || Registry7.VSlot(g.Away)==t));
        internal void LeaveAffiliate24(Player player)
        {
            if(!World73 || player.AffiliateId<=0)return;
            int t=Registry7.VSlot(player.AffiliateId);
            if(!Managed(t))return;
            AsManager(t,()=>{
                if(NextStartingGoalie==player.Id)NextStartingGoalie=null;
                Receive("Службы клуба","Командирование завершено",player.Name+" выбыл из заявки. Проверьте звенья и спецбригады.",Day);
            });
        }
        internal bool Loan24(Player p,int t)=>World73 && Lower7(t) && p!=null && p.Team!=t &&
            p.AffiliateId==Registry7.VId(t) && !p.Retired && !p.JuniorRights && p.WaiverUntil==0 && Farm.Contains(p);
        internal IEnumerable<Player> PublicPool24()=>Players.Where(x=>!x.Retired && !x.InSystem && !x.Relief)
            .Concat(Farm.Where(x=>World73 && !x.Retired && !x.Relief && (Rights73(x) ||
                x.AffiliateId>0 && !x.JuniorRights && x.WaiverUntil==0)));
    }
}
