using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    public partial class Career
    {
        [XmlAttribute] public bool FarmRoles427;
        internal string OldFarmSlot427;
        internal const string Chance427="Шанс в КХЛ";
        internal const string Cancelled427="Обещанная роль · оценка отменена";

        static void SetFarmRole427(Player p)
        {
            p.Usage42=new RoleUse42 { Club=p.Team,Farm427=true };
            p.RoleReview=null;
            p.ReviewFrom=-1;
        }

        // Only the opening assignments carry VHL objectives. A signed offer, an
        // activated extension or a role discussion creates a new senior agreement.
        void StartFarmRoles427()
        {
            FarmRoles427=true;
            foreach(var p in Farm)
                if(p.Team>=0 && p.AffiliateId>0 && !p.Retired && !p.JuniorRights && !p.Relief &&
                    !Lower7(p.Team) && Promised42(p)>=0)SetFarmRole427(p);
        }

        // Both detailed and simulated VHL games end here with the same signed
        // box. VHL stage zero is the regular season. Line orders and PP/PK splits
        // are not part of that box and must not be reconstructed from ratings.
        void RecordFarmRoles427(VhlGame g,IEnumerable<Player> candidates,bool restoring)
        {
            if(g.Forfeit24 || g.Day>Day || g.Year!=SeasonYear)return;
            PublicSkater[] sheet=null;
            foreach(var p in candidates)
            {
                if(!p.FarmRole427 || p.Retired || p.Relief || p.JuniorRights || p.AssignedDay>=g.Day ||
                    p.ClubEntryDay>g.Day || p.ReviewFrom>g.Day || p.Usage42.LastDay>=g.Day)continue;
                int side=p.AffiliateId==g.Home?0:p.AffiliateId==g.Away?1:-1;
                if(side<0)continue;
                if(sheet==null)sheet=g.Box.Read();
                if(!sheet.Any(x=>x.Side==side && x.Ice>0))continue;
                var use=p.Usage42;
                use.LastDay=g.Day;
                bool medical=restoring ? Injuries.Any(i=>i.PlayerId==p.Id && i.Day<=g.Day &&
                    g.Day<=i.ReturnDay+i.Reconditioning) :
                    p.ReturnDay>=g.Day || p.RehabDays>0 || p.ShortUntil>g.Day;
                if(medical || p.WaiverUntil>g.Day)
                {
                    use.Ignored++;
                    continue;
                }
                var w=use.Current;
                var row=sheet.FirstOrDefault(x=>x.Side==side && x.Id==p.Id && x.Ice>0);
                if(Keeper42(p))
                {
                    var keepers=sheet.Where(x=>x.Side==side && x.Goalie);
                    int total=keepers.Sum(x=>x.Ice);
                    if(total<=0){use.Ignored++;continue;}
                    w.GoalieSeconds+=total;
                    if(row!=null)
                    {
                        if(row==keepers.First())w.Starts++;
                        else w.Relief++;
                    }
                }
                w.Games++;
                if(row!=null){w.Played++;w.Seconds+=row.Ice;}
                if(w.Games==Window42)ReviewFarm427(p,use,restoring);
            }
        }

        void ReviewFarm427(Player p,RoleUse42 use,bool restoring)
        {
            var w=use.Complete();
            int role=Array.IndexOf(Hockey.Roles,p.Role);
            if(role<0)return;
            string why=Shortfall42(p,w,role);
            // The parent doesn't choose the affiliate's lines. Keep this review
            // visible without creating a breach, refusal or trade request.
            p.RoleReview=why==""?"Цель по практике выполнена.":"Мало практики в ВХЛ · "+why+".";
            if(restoring || why!="" || !Managed(p.Team) || use.ChanceYear427==SeasonYear ||
                p.AgeIn(SeasonYear)>23 || !Khl7().Contains(p.Team) ||
                p.AppearanceDays.Any(d=>d>=August(SeasonYear)))return;
            bool ready=Keeper42(p) ? w.Starts>=Starts42[2] && w.Share>=Share42[2] :
                w.Played>=Appear42[1] && w.Average>=Target42(p,1);
            if(!ready)return;
            use.ChanceYear427=SeasonYear;
            MailTo(p.Team,p.Name,Chance427,Affiliate.NameOf(p.AffiliateId)+" · ВХЛ\r\n"+
                w.Summary(Keeper42(p),true)+"\r\nХочу попробовать свои силы в КХЛ. Буду рад шансу, когда появится место.\r\n"+
                "Это просьба о вызове. Роль в основной команде пока не согласована.",Day,p.Id);
        }

        // Match the source contract, not today's roster. In particular a player
        // sent down by the manager keeps his actual KHL promise and its history.
        bool OriginalLoan427(Player p)
        {
            if(!p.Signed || p.Retired || p.Relief || p.JuniorRights || !p.TwoWay ||
                p.ContractStartSeason!=2026 || p.ClubEntryDay!=0 || p.Team<0 || p.Usage42?.WaitForReview==true ||
                !Opening11.Rows.TryGetValue(p.Id,out var row))return false;
            bool after=OpeningHash11==Snapshots11.Delta;
            int end=after && row.End!=0 ? row.End : row.Term;
            if((after?row.Assignment:row.Loan)==0 || p.Team!=(after?row.Payer:row.Owner) ||
                p.ContractEnd41!=end || !OpeningSkills341.OriginalVhlRole427(p))return false;
            if(!Managed(p.Team))return true;
            var box=p.Team==Club?Inbox:Desk(p.Team).Mail;
            return !box.Any(m=>m.PlayerId==p.Id && m.Subject=="Роль согласована");
        }

        internal void RestoreFarmRoles427(string path)
        {
            if(!World73 || FarmRoles427)return;
            FarmRoles427=true;
            if(OpeningHash11!=Snapshots11.Delta && OpeningHash11!=Snapshots11.Rc8)return;
            var loans=Farm.Concat(Players).Where(OriginalLoan427).ToArray();
            if(loans.Length==0)return;
            OldFarmSlot427=Path.GetFullPath(path);
            foreach(var p in loans)
            {
                // Undo only the outstanding streak, including its escalating
                // sanctions. Other sources of trust and morale stay in place.
                int n=Misses42(p);
                int loss=n==0?0:n==1?1:3*(n-1);
                if(loss>0)
                {
                    p.TrustOwner=Trust(p.TrustOwner+2*loss);
                    p.TrustCoach=Trust(p.TrustCoach+loss);
                    p.Morale=Measurements.Bound(p.Morale+2*loss,0,100);
                }
                SetFarmRole427(p);
                if(!Managed(p.Team))continue;
                var box=p.Team==Club?Inbox:Desk(p.Team).Mail;
                foreach(var m in box.Where(m=>m.PlayerId==p.Id && m.Subject=="Обещанная роль"))
                {
                    const string note="Прежняя оценка отменена. Стартовая роль относится к ВХЛ.";
                    m.Subject=Cancelled427;
                    m.Seen=true;
                    if(string.IsNullOrEmpty(m.Resolution) || m.Resolution=="Игрок покинул клуб")
                        m.Resolution="Обращение закрыто автоматически.";
                    m.Body=note+"\r\n\r\nПрежнее письмо\r\n"+m.Body;
                }
            }
            // Only uninterrupted assignments have a known history of available
            // games. Recalled players resume from a clean window on their return.
            var continuous=loans.Where(p=>p.InSystem && p.AssignedDay==0).ToArray();
            foreach(var g in VhlGames.Where(g=>g.Year==SeasonYear).OrderBy(g=>g.Day))
                RecordFarmRoles427(g,continuous,true);
        }
    }
}
