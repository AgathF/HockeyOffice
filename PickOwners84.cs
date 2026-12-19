using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    // One slot per *original* club. Never chase the acquiring team's own slot.
    // These are opening assignments, not a complete ledger of real-life trades.
    // See docs/G84-Picks.md for sources, conditional picks and exclusions.
    internal static class PickOwners84
    {
        static readonly Dictionary<int,int> fixedOwners = Build();

        static int Team(string code)
        {
            int i = Array.IndexOf(NhlData82.Codes, code);
            if (i < 0) throw new InvalidOperationException("Неизвестный клуб драфта " + code);
            return Nhl82.First + i;
        }

        static int Key(int year, int round, int original) => year * 1000 + round * 100 + original;

        static Dictionary<int,int> Build()
        {
            var picks = new Dictionary<int,int>();
            void Set(int year, int round, string code, string owner) =>
                picks.Add(Key(year, round, Team(code)), Team(owner));

            Set(2027, 2, "BOS", "NYR"); // 2026-07-01 Borgen
            Set(2027, 2, "BUF", "WPG"); // 2026-03-06 Stanley
            Set(2027, 2, "DAL", "VAN"); // 2026-03-04 Myers
            Set(2027, 2, "DET", "ANA"); // 2025-06-28 Gibson
            Set(2027, 2, "FLA", "OTT"); // 2026-06-21 Tkachuk
            Set(2027, 2, "NSH", "DAL"); // 2026-07-01 Bourque
            Set(2027, 2, "NYR", "PIT"); // 2024-07-01 Smith
            Set(2027, 2, "SJS", "VAN"); // 2026-01-19 Sherwood
            Set(2027, 2, "STL", "ANA"); // 2024-12-14 Fowler
            Set(2027, 2, "VAN", "CHI"); // 2024-06-26 Mikheyev
            Set(2027, 2, "VGK", "NSH"); // 2025-06-30 Hague+Final
            Set(2027, 3, "ANA", "WSH"); // 2026-03-05 Carlson
            Set(2027, 3, "BOS", "CBJ"); // 2024-03-08 Peeke
            Set(2027, 3, "CBJ", "COL"); // 2026-06-25 Nichushkin
            Set(2027, 3, "DAL", "CAR"); // 2025-03-07 Rantanen
            Set(2027, 3, "EDM", "NSH"); // 2025-12-12 Stastney
            Set(2027, 3, "LAK", "PHI"); // 2025-03-07 Kuzmenko
            Set(2027, 3, "MIN", "CGY"); // 2026-07-02 Coleman
            Set(2027, 3, "MTL", "VGK"); // 2026-06-26 Draft26
            Set(2027, 3, "NJD", "PIT"); // 2025-03-07 Glass
            Set(2027, 3, "PIT", "WSH"); // 2026-06-25 Lapierre
            Set(2027, 3, "SJS", "BUF"); // 2026-06-24 Tuch
            Set(2027, 3, "TBL", "CHI"); // 2026-06-01 Pridham
            Set(2027, 3, "WSH", "CBJ"); // 2025-12-29 Chinakhov
            Set(2027, 4, "ANA", "STL"); // 2024-12-14 Fowler
            Set(2027, 4, "CGY", "COL"); // 2026-03-06 Kadri
            Set(2027, 4, "EDM", "UTA"); // 2024-03-07 Stecher+Utah
            Set(2027, 4, "FLA", "PHI"); // 2026-06-25 Hathaway
            Set(2027, 4, "NJD", "WSH"); // 2026-06-25 Chisholm
            Set(2027, 4, "NYR", "NSH"); // 2024-11-25 Tomasino
            Set(2027, 4, "PIT", "VAN"); // 2025-07-13 Silovs
            Set(2027, 4, "TOR", "TBL"); // 2026-07-01 Paul
            Set(2027, 4, "WPG", "BOS"); // 2026-06-27 Draft111
            Set(2027, 5, "BOS", "EDM"); // 2025-07-01 Arvidsson
            Set(2027, 5, "CHI", "SJS"); // 2026-01-16 Masters
            Set(2027, 5, "COL", "NSH"); // 2026-03-04 Blankenburg
            Set(2027, 5, "OTT", "VAN"); // 2026-06-27 Draft161
            Set(2027, 5, "SJS", "COL"); // 2024-12-09 Blackwood
            Set(2027, 5, "TBL", "UTA"); // 2024-03-08 Dumba+Utah
            Set(2027, 6, "NJD", "NYI"); // 2026-01-27 Palat
            Set(2027, 6, "OTT", "CHI"); // 2026-06-26 Burakovsky
            Set(2027, 6, "PHI", "TOR"); // 2025-03-07 Laughton
            Set(2027, 6, "WSH", "FLA"); // 2025-06-26 Sourdif
            Set(2027, 7, "CGY", "ANA"); // 2026-03-06 Strome
            Set(2027, 7, "DET", "VGK"); // 2026-07-01 Kolesar
            Set(2027, 7, "LAK", "MTL"); // 2026-06-27 Draft223
            Set(2027, 7, "OTT", "WSH"); // 2025-06-28 Draft93
            Set(2027, 7, "SJS", "FLA"); // 2025-03-06 Sturm
            Set(2027, 7, "VGK", "DET"); // 2026-06-27 Draft207
            Set(2028, 2, "CBJ", "VAN"); // 2026-03-05 Garland
            Set(2028, 2, "COL", "PIT"); // 2026-02-24 Girard
            Set(2028, 2, "DAL", "PIT"); // 2025-07-10 Dumba
            Set(2028, 2, "EDM", "CHI"); // 2026-03-02 Murphy
            Set(2028, 2, "MIN", "NSH"); // 2026-03-03 McCarron
            Set(2028, 2, "TBL", "LAK"); // 2026-03-06 Perry
            Set(2028, 2, "VGK", "CGY"); // 2026-01-18 Andersson+Final
            Set(2028, 3, "EDM", "BUF"); // 2026-07-01 Levi
            Set(2028, 3, "FLA", "VGK"); // 2026-06-29 Schmid
            Set(2028, 3, "SJS", "PIT"); // 2025-07-01 Nedeljkovic
            Set(2028, 3, "STL", "EDM"); // 2024-08-20 Fischer
            Set(2028, 3, "TOR", "TBL"); // 2026-07-01 Paul
            Set(2028, 3, "VGK", "DAL"); // 2026-07-01 Bourque
            Set(2028, 4, "MIN", "CGY"); // 2026-07-02 Coleman
            Set(2028, 4, "NYR", "BOS"); // 2026-07-01 Korpisalo
            Set(2028, 4, "PIT", "TOR"); // 2026-07-01 Robertson
            Set(2028, 4, "SJS", "CHI"); // 2026-01-08 Brossoit
            Set(2028, 4, "TOR", "VAN"); // 2025-07-17 Joshua
            Set(2028, 5, "CBJ", "COL"); // 2026-06-25 Nichushkin
            Set(2028, 5, "PIT", "NSH"); // 2026-06-27 Draft160
            Set(2028, 5, "SJS", "CBJ"); // 2026-06-27 Draft101
            Set(2028, 7, "BUF", "EDM"); // 2026-07-01 Levi
            Set(2028, 7, "CGY", "PHI"); // 2025-01-31 Frost
            Set(2028, 7, "CHI", "SJS"); // 2026-01-08 Brossoit
            Set(2029, 2, "EDM", "PIT"); // 2025-12-12 Jarry
            Set(2029, 2, "MIN", "CGY"); // 2026-07-02 Coleman
            Set(2029, 2, "VGK", "WSH"); // 2026-03-05 Dowd
            Set(2029, 3, "COL", "VAN"); // 2026-06-29 Hoglander
            Set(2029, 3, "DET", "VGK"); // 2026-07-01 Kolesar
            Set(2029, 4, "DAL", "VAN"); // 2026-03-04 Myers
            return picks;
        }

        internal static int Owner(int year, int round, int original)
        {
            if (!Nhl82.Is(original) || year < 2027 || year > 2029 || round < 1 || round > 7)
                return original;
            return fixedOwners.TryGetValue(Key(year, round, original), out int owner) ? owner : original;
        }

        // Order contains original clubs after the lottery (round 1) or normal sorting.
        // past(year, round, original) is the owner recorded when that draft took place.
        // Missing history must never turn into a second pick in a later year.
        internal static int[] Resolve(int year, int round, int[] order, Func<int,int,int,int> past)
        {
            if (round < 1 || round > 7 || order == null || order.Length != 32 ||
                !order.All(Nhl82.Is) || order.Distinct().Count() != 32)
                throw new ArgumentException("Для раунда нужны 32 разных исходных клуба НХЛ.");
            var owners = order.Select(t => Owner(year, round, t)).ToArray();
            int Slot(string code) => Array.IndexOf(order, Team(code));
            bool Kept(int season, string code) => past != null && past(season, 1, Team(code)) == Team(code);
            void Send(string from, string to) => owners[Slot(from)] = Team(to);
            void Protected(string from, string to, int top = 10)
            {
                if (Slot(from) >= top) Send(from, to);
            }

            if (year == 2027 && round == 2)
            {
                int a = Slot("WPG"), b = Slot("CBJ");
                owners[Math.Min(a, b)] = Team("FLA");
                owners[Math.Max(a, b)] = Team("TOR");
            }
            if (year == 2028 && round == 3 && Kept(2027, "TBL"))
                Send("TBL", "SEA");
            if (round != 1) return owners;
            switch (year)
            {
                case 2027:
                    Protected("COL", "TOR");
                    Protected("EDM", "CHI", 12);
                    Protected("TBL", "SEA");
                    Protected("VGK", "NJD");
                    break;
                case 2028:
                    if (Kept(2027, "COL")) Send("COL", "TOR");
                    else if (past != null && past(2027, 1, Team("COL")) == Team("TOR"))
                        Protected("COL", "NJD");
                    if (Kept(2027, "EDM")) Send("EDM", "CHI");
                    if (Kept(2027, "TBL")) Send("TBL", "SEA");
                    if (Kept(2027, "VGK")) Send("VGK", "NJD");
                    Protected("DAL", "CAR");
                    Protected("NYR", "VGK");
                    // Boston exercises its option only if the Panthers' pick is top ten.
                    Send("FLA", Slot("FLA") < 10 ? "BOS" : "UTA");
                    break;
                case 2029:
                    if (past != null && past(2028, 1, Team("FLA")) == Team("BOS")) Send("BOS", "UTA");
                    if (Kept(2028, "DAL")) Send("DAL", "CAR");
                    if (past != null && (past(2028, 1, Team("COL")) == Team("TOR") ||
                        (Kept(2028, "COL") && past(2027, 1, Team("COL")) == Team("TOR"))))
                        Send("COL", "NJD");
                    Protected("FLA", "OTT");
                    break;
                case 2030:
                    Protected("NYR", "VAN");
                    break;
                case 2031:
                    if (Kept(2030, "NYR")) Send("NYR", "VAN");
                    break;
            }
            return owners;
        }
    }
}
