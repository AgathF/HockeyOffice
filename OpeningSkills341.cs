using System;
using System.Globalization;

namespace HockeyOffice
{
    // Host, new-world construction only. No UI, wire DTO or save migration hook.
    internal static partial class OpeningSkills341
    {
        internal const string AsOf = "2026-08-01";
        internal const string LegacySchema = "PlayerSkills-v3/34-24/1";
        internal const string Previous342 = "PlayerSkills-v4/28-20/2";
        internal const string Schema = "PlayerSkills-v5/28-20/2";
        internal static bool Modern(string version) => version==Schema || version==Previous342;

        internal static string RatingId(string league, string sourceId)
        {
            string result = null;
            if (!string.IsNullOrEmpty(sourceId)) Resolve(league, sourceId, ref result);
            return result;
        }

        internal static bool TryApply(Player player, string league, string sourceId)
        {
            if (player == null || string.IsNullOrEmpty(player.Id) || player.Profile31 != null ||
                string.IsNullOrEmpty(sourceId)) return false;
            bool applied = false;
            ApplyNew(player, league, sourceId, ref applied);
            return applied;
        }

        static partial void Resolve(string league, string sourceId, ref string ratingId);
        static partial void ApplyNew(Player player, string league, string sourceId, ref bool applied);
    }

    internal static class NhlSkills341
    {
        static string Key(int nhlId)
        {
            return nhlId > 0 ? "nhl" + nhlId.ToString(CultureInfo.InvariantCulture) : null;
        }
        internal static string RatingId(int nhlId)
        {
            return OpeningSkills341.RatingId("NHL", Key(nhlId));
        }
        internal static bool TryApply(Player player, int nhlId)
        {
            return OpeningSkills341.TryApply(player, "NHL", Key(nhlId));
        }
    }
}
