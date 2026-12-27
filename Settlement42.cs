using System;
using System.Collections.Generic;

namespace HockeyOffice
{
    public partial class Career
    {
        // Only the two ledgers, transfer certificates and player registrations can
        // change in this section. Coaching, inbox and presentation follow commit.
        void SettlePackage42(PackageQuote42 q, Decision41 receipt, Player[] group)
        {
            var undo = new Stack<Action>();
            // In a room MovePlayer also touches private commitments and the transfer journal.
            // Session.Handle reloads the durable world if a settlement fails.
            int departures = Departures41.Count;
            int transactions = Transactions41.Count;
            foreach (int team in new[]{Club,q.Partner})
            {
                var a = Accounts[team];
                int cash = Cash[team], last = a.LastCash, rows = a.Journal.Count;
                long remainder = a.Remainder;
                bool bought=Active65 && Finance65[team].Bought;
                undo.Push(() => {
                    Cash[team] = cash;
                    a.LastCash = last;
                    a.Remainder = remainder;
                    if(Active65)Finance65[team].Bought=bought;
                    a.Journal.RemoveRange(rows,a.Journal.Count-rows);
                });
            }
            foreach (var p in group)
            {
                int team=p.Team, entry=p.ClubEntryDay, location=p.LocationClub, jersey=p.Jersey;
                var terms=p.TermsG41;
                var spell=p.Spell64;
                var usage=p.Usage42;
                string role=p.Role,review=p.RoleReview;
                int owner=p.TrustOwner,coach=p.TrustCoach;
                int sponsor=terms?.SponsorAd ?? 0, qualified=terms?.QualifiedAd ?? 0;
                bool injury=terms?.InjuryCertificate ?? false, second=terms?.SecondTeamCertified ?? false;
                var line=Line41(team,p);
                long cap=line?.ReleasedCap ?? 0, ad=line?.ReleasedAd ?? 0;
                undo.Push(() => {
                    p.Team=team;
                    p.Spell64=spell;
                    p.Usage42=usage;p.Role=role;p.RoleReview=review;
                    p.TrustOwner=owner;p.TrustCoach=coach;
                    p.ClubEntryDay=entry;
                    p.LocationClub=location;
                    p.Jersey=jersey;
                    if (terms!=null)
                    {
                        terms.SponsorAd=sponsor;
                        terms.QualifiedAd=qualified;
                        terms.InjuryCertificate=injury;
                        terms.SecondTeamCertified=second;
                    }
                    if (line!=null) { line.ReleasedCap=cap; line.ReleasedAd=ad; }
                });
            }
            try
            {
                foreach (var p in group)
                {
                    MovePlayer(p,p.Team==Club ? q.Partner : Club,receipt.Id);
                    p.ClubEntryDay=Day;
                }
                PayFee41(receipt);
                foreach (var side in new[]{q.Us,q.Them})
                {
                    var actual=Limits41(side.Team,registered:true);
                    if (actual.Payroll!=side.After.Payroll || actual.Cap!=side.After.Cap ||
                        actual.Floor!=side.After.Floor || Money(side.Team)!=side.Money)
                        throw new InvalidOperationException("Состав и расчёт расходятся. Обмен отменён.");
                }
                Finish41(receipt,q.Take[0]);
            }
            catch
            {
                while (undo.Count>0) undo.Pop()();
                Departures41.RemoveRange(departures,Departures41.Count-departures);
                Transactions41.RemoveRange(transactions,Transactions41.Count-transactions);
                throw;
            }
        }
    }
}
