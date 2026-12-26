using System;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        // Only the active manager's view. Never replace the public snapshot,
        // AI observations or dated scout reports with the current profile.
        internal bool OwnNow27(Player p) => Club>=0 && p!=null && p.Team==Club && !p.Retired;

        internal void VisibleMark27(Player p,string key,out int low,out int high)
        {
            if(OwnNow27(p) && p.Profile31!=null)
            {
                low=high=p.Profile31.Points[p.Profile31.Find(key).Index];
                return;
            }
            MarkBand9(Club,p,key,out low,out high);
        }

        // Compare the current club record with the season sample (including
        // farm, junior and pre-transfer games). The samples overlap.
        internal int Sample27(Player p)
        {
            int games=p.AppearanceDays.Count(x=>x>=p.ClubEntryDay && x<=Day);
            var log=p.Progress33;
            if(log!=null && log.Year==SeasonYear && log.LastGame>=0 && log.LastGame<=Day)
                games=Math.Max(games,log.Appearances);
            return games;
        }

        internal int Radius27(Player p) => Radius27(p,Sample27(p));

        int Radius27(Player p,int games)
        {
            int practice=games>=50?5:games>=30?4:games>=15?3:games>=5?2:games>0?1:0;
            int department=Math.Max(0,Math.Min(3,Department9(Club)));
            int study=0;
            foreach(var r in Reports)
            {
                if(!LocalReportV2(r,p) || !Projection.PrivateReport9(this,r) ||
                    r.Scan31?.Intel9!=true || r.Scan31.Migrated || r.Scan31.FutureLow<=0)continue;
                int bonus=r.Deep36 || r.FutureWidth36==9 ? 3 : r.FutureWidth36==13 ? 2 : 1;
                study=Math.Max(study,bonus-AgePenaltyV2(r)/2);
            }
            return 13-practice-department-study;
        }

        internal string PeakBand28(Player p)
        {
            // Group remaining growth in five-point bins before narrowing.
            // Even the best dossier can't disclose the exact development limit.
            int games=Sample27(p);
            int rating=p.Overall;
            int group=(int)Math.Floor(Math.Max(0,p.GrowthRoom341)/5)*5;
            int radius=Radius27(p,games);
            // Keep the band nested even near the edge of the rating scale.
            int width=Math.Min(99-rating,4+(radius-2)*Math.Min(11,Math.Max(0,95-rating))/11);
            int low=Math.Max(rating,Math.Min(99-width,rating+group+2-width/2));
            int high=low+width;
            return rating>=99?"99":Range(low,high);
        }

        string Potential27(Player p)
        {
            var active=PendingV2(p);
            return (p.Overall>=99?"Максимальный рейтинг":"Потенциал "+PeakBand28(p))+" · учтено игр "+Sample27(p)+
                (active==null?"":" · отчёт к "+DateOf(active.ReadyDay));
        }
    }
}
