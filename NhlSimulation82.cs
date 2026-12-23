using System;
using System.Linq;
using System.Threading.Tasks;

namespace HockeyOffice
{
    public partial class Career
    {
        // The schedule, not the current manager, decides which games are due.
        // Keep the host's ordered mutation of injuries, cash and match archives.
        internal async Task PlayNhl82(OfficialViewer viewer = null)
        {
            if (!HasNhl82) return;
            foreach (var f in NhlToday82())
            {
                if (MatchesOn(Day).Any(g => g.Home == f.Home || g.Visitors == f.Home ||
                                           g.Home == f.Away || g.Visitors == f.Away)) continue;
                await OfficialMatch(NhlStage82(f), f.Home, f.Away, viewer);
            }
            foreach(var b in NhlPayroll82)
            {
                ChargeDay88(b);
                // An injury during tonight's game may change tomorrow's forecast.
                if(Managed(b.Team) && Date>=NhlRules82.Filing(b.Year) && b.Emergency88.LastGame==Day)
                    PlanReturns14(b);
            }
        }

        private void ConfigurePuck82(PeriodGame game)
        {
            if (!HasNhl82) return;
            bool nhl = Nhl82.Is(game.Home) && Nhl82.Is(game.Visitors);
            if (nhl)
            {
                // StartUnits418 froze the tactics first. Opt into the NHL rink
                // only for a new spatial match with the complete player model.
                if (game.Spatial && game.Live418 != null) game.IceRules322 = League322.Nhl;
                // 2025/26 conversion on shots on target. Regress the difference
                // toward the common engine prior, preserving both clubs' ratio.
                const double previousSeason = 8086.0 / 73020;
                double factor = Math.Pow(previousSeason / ShotQuality32.Prior, 2.0 / 3);
                for (int side = 0; side < 2; side++) game.ShotConversion[side] *= factor;
            }
            if (Managed(game.Home) || Managed(game.Visitors)) return;
            // In a purely North American career the other senior league also
            // runs in the background. Existing KHL and VHL careers retain
            // their domestic viewing and replay behavior.
            if (!nhl && (!Nhl82.Is(Club) || Room != null && Room.Members.Any(m => !Nhl82.Is(m.Club))))
                return;

            // PeriodGame.Step already has a possession path without spatial
            // tracking. Keep the same shifts, special units, shots, injuries,
            // goaltender changes, coach feedback and end-of-game accounting.
            game.Spatial = game.DetailedActions = game.PressureMovement = game.ReadPressure = false;
            game.Episodes32 = null;
            game.Live418 = null;
            game.IceRules322 = League322.Legacy;
        }
    }

    public partial class PeriodGame
    {
        internal bool EligibleShootout82(MatchPlayer p, int time)
        {
            // A minor outstanding at the horn does not remove a shooter.
            return !p.Dismissed && !Out88(p.Id) && !(rules?.Calls.Any(c=>c.Kind=="serveSO" && c.Actor==p.Id)??false)
                && !BoxVisits.Any(v => v.Player == p.Id &&
                (v.Misconduct >= 20 || v.Misconduct >= 10 && v.Released + 60 * v.Misconduct > time));
        }

        internal MatchPlayer Shooter82(int side, int time)
        {
            var eligible = Squad.Where(p => !p.Goalie && EligibleShootout82(p, time)).ToArray();
            int cycle = Math.Min(eligible.Count(p => p.Side == 0), eligible.Count(p => p.Side == 1));
            // The opponent's missing shooter is not a failure of this side.
            if (cycle == 0) cycle=eligible.Count(p=>p.Side==side);
            if (cycle == 0) return null;
            var used = rules.Attempts.Where(a => a.Series && !a.Voided && a.Side == side)
                .Select(a => a.Shooter).ToArray();
            int start = used.Length - used.Length % cycle;
            var unavailable = used.Skip(start).ToArray();
            return eligible.Where(p => p.Side == side && !unavailable.Contains(p.Id))
                .OrderByDescending(p => p.AttackSkill * .4 + p.Duel321 * .55 + p.PuckControl * .05 - .05 * p.Wear)
                .ThenBy(p => p.Id, StringComparer.Ordinal).FirstOrDefault();
        }
    }
}
