using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        private sealed class FreeAgentDecision
        {
            public Player Player;
            public double Value;
            public int Wage, Role;
        }

        private sealed class PositionDepth
        {
            public int Count, Healthy;
            public double Threshold, Cover;
            public bool Full;
        }

        // A club makes no roster or budget changes during one enumeration. Never
        // share this snapshot across buyers: the previous one may have made a bid.
        private IEnumerable<FreeAgentDecision> EvaluateFreeAgents(int buyer, Player[] candidates)
        {
            if (candidates.Length == 0 || Cash[buyer] < ProtectedFunds(buyer)) yield break;
            int payroll = Payroll(buyer);
            int room = AiLimit41(buyer) - payroll;
            if (room < 1) yield break;
            var depth = new Dictionary<string, PositionDepth>();
            foreach (var p in candidates)
            {
                if (!CanRegister(buyer, p) || AgentOffers.Any(o => o.Club == buyer && o.PlayerId == p.Id))
                    continue;
                PositionDepth position;
                if (!depth.TryGetValue(p.Position, out position))
                {
                    // The original depth threshold includes injured players. Only
                    // the wage premium uses the number healthy on the current day.
                    var roster = Players.Where(x => x.Team == buyer && x.Position == p.Position).ToArray();
                    int slots = RoleSlots(p.Position);
                    position = new PositionDepth {
                        Count = roster.Length,
                        Healthy = roster.Count(x => x.ReturnDay <= Day),
                        Cover = roster.Where(x=>x.ReturnDay<=Day).Select(x=>CallPriority419(x,buyer)).DefaultIfEmpty().Average(),
                        Full = roster.Length >= slots + 4,
                        Threshold = double.NegativeInfinity
                    };
                    if (!position.Full && roster.Length >= slots)
                        position.Threshold = roster.Select(x => RecruitmentValue(x, buyer, roster.Length))
                            .OrderByDescending(v => v).ElementAt(slots - 1) + 1.0;
                    depth.Add(p.Position, position);
                }
                if (position.Full) continue;
                int role=CredibleRole42(p,buyer);
                int requested = Demand41(p,buyer,2,role,false);
                if (requested > room) continue; // ComputerWage adds a nonnegative premium.
                double value = RecruitmentValue(p, buyer, position.Count, requested);
                var plan=Plan419(buyer);
                double minutes=-Depth419(buyer,null,p).Cost;
                value+=Math.Min(4,minutes*.19)+Math.Min(1.5,position.Cover);
                // Compare a spare prospect with an immediate opening, including recovery time.
                if(position.Healthy>=RoleSlots(p.Position) && minutes<.25 &&
                    (p.AgeIn(FinanceYear41)>23 || plan.Youth<.4))continue;
                if (value <= position.Threshold) continue;
                int wage = ComputerWage(p, buyer, position.Healthy, payroll, requested);
                if (wage <= room && Issue41(buyer,p,null,wage,2,automated:true)==null)
                    yield return new FreeAgentDecision { Player = p, Value = value, Wage = wage, Role = role };
            }
        }
    }
}
