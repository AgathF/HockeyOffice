using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace HockeyOffice
{
    public partial class PeriodGame
    {
        internal bool SummaryOnly { get; set; }
        internal string[][] SavedCoachRows;
        internal CoachImpact.Accumulator LiveImpact;

        // Only the statistical columns are available in past result rows. Keep
        // their original indices for pair/trio statistics, not full player objects.
        internal List<MatchPlayer> SummaryRoster()
        {
            var rows = new List<MatchPlayer>(History.Players.Length);
            foreach (var entry in History.Players) rows.Add(entry.HistoryRow());
            return rows;
        }
    }

    public partial class Career
    {
        internal const int ReplayDepth = 5;
        internal List<CompactYear> ClosedYears = new List<CompactYear>();
        internal string BackupBeforeCompact;

        private static bool[] LastGames(IList<PeriodGame> games)
        {
            var left = Enumerable.Repeat(ReplayDepth, Hockey.Clubs.Length).ToArray();
            var keep = new bool[games.Count];
            for (int i = games.Count - 1; i >= 0; --i)
            {
                var m = games[i];
                if (m.Home < 0 || m.Home >= left.Length || m.Visitors < 0 || m.Visitors >= left.Length)
                    throw new InvalidDataException("Неизвестный клуб в календаре.");
                keep[i] = left[m.Home] > 0 || left[m.Visitors] > 0;
                left[m.Home]--;
                left[m.Visitors]--;
            }
            return keep;
        }

    }

    // One table per closed year or per block of active results. No event text,
    // positional frames, shot locations, snapshots of skills or partner matrices.
    internal sealed class CompactYear
    {
        internal int Year;
        internal PeriodGame[] Matches;
        internal byte[] Payload;
        private const int MaxGames = 32768;

        internal static CompactYear Create(int year, PeriodGame[] games)
        {
            return Decode(year, Encode(year, games, false));
        }

        internal static byte[] Encode(int year, PeriodGame[] games, bool active)
        {
            if (games.Length == 0 || games.Length > MaxGames || games.Any(g => g.Period < 3 && !g.Forfeit))
                throw new InvalidDataException("Есть незавершённый матч в итогах сезона.");
            var coaches = active ? new string[0][] : CoachImpact.Rows(games, true).ToArray();
            using (var buffer = new MemoryStream())
            {
                using (var deflate = new DeflateStream(buffer, active?CompressionLevel.Fastest:CompressionLevel.Optimal, true))
                using (var stream = new BufferedStream(deflate, 65536))
                using (var w = new BinaryWriter(stream, Encoding.UTF8, true))
                {
                    w.Write(year);
                    w.Write(games.Length);
                    w.Write(coaches.Length);
                    foreach (var row in coaches) foreach (var field in row) w.Write(field);
                    var names = new Dictionary<string, int>(StringComparer.Ordinal);
                    foreach (var game in games) WriteGame(w, game, names, active);
                }
                return buffer.ToArray();
            }
        }

        // Existing closed years have already passed Decode. Repack their exact
        // bytes once, without rebuilding historical results from today's model.
        internal void Repack21()
        {
            using(var src=new MemoryStream(Payload,false))
            using(var read=new DeflateStream(src,CompressionMode.Decompress))
            using(var output=new MemoryStream())
            {
                using(var write=new DeflateStream(output,CompressionLevel.Optimal,true))
                    read.CopyTo(write,32768);
                if(output.Length<Payload.Length)Payload=output.ToArray();
            }
        }

        // Most counters fit into a single byte. 255 escapes to a signed integer
        // so unavailable stats (-1), very long overtime and other outliers survive.
        private static void Put(BinaryWriter w, int x)
        {
            if ((uint)x < 255) w.Write((byte)x);
            else { w.Write((byte)255); w.Write(x); }
        }
        private static int Get(BinaryReader r)
        {
            int value = r.ReadByte();
            return value == 255 ? r.ReadInt32() : value;
        }
        private static void Pair(BinaryWriter w, int[] values)
        {
            if (values == null || values.Length != 2) throw new InvalidDataException("Нет статистики сторон.");
            Put(w, values[0]); Put(w, values[1]);
        }
        private static int[] Pair(BinaryReader r) { return new[] { Get(r), Get(r) }; }

        private static void Text(BinaryWriter w, Dictionary<string, int> pool, string text)
        {
            if (text == null) { Put(w, -1); return; }
            int code;
            if (pool.TryGetValue(text, out code)) { Put(w, code); return; }
            pool.Add(text, pool.Count);
            Put(w, -2);
            w.Write(text);
        }
        private static string Text(BinaryReader r, List<string> pool)
        {
            int code = Get(r);
            if (code == -1) return null;
            if (code == -2)
            {
                string text = r.ReadString();
                if (text.Length > 4096 || pool.Count >= 100000) throw Broken();
                pool.Add(text);
                return text;
            }
            if ((uint)code >= pool.Count) throw Broken();
            return pool[code];
        }

        private static void WriteGame(BinaryWriter w, PeriodGame m, Dictionary<string, int> pool, bool active)
        {
            w.Write(m.Day); w.Write(m.Seed);
            Put(w, m.Home); Put(w, m.Away); Put(w, m.Stage); Put(w, m.Period);
            w.Write((byte)((m.Forfeit ? 1 : 0) | (m.Shootout ? 2 : 0) |
                (m.Regulation != null ? 4 : 0) | (m.MatchPoints != null ? 8 : 0)));
            Pair(w, m.Score);
            if (m.Regulation != null) Pair(w, m.Regulation);
            if (m.MatchPoints != null) Pair(w, m.MatchPoints);
            Put(w, m.OvertimeSeconds); Put(w, m.Fights);
            Put(w, m.MatchCoaches == null ? -1 : m.MatchCoaches.Length);
            if (m.MatchCoaches != null) foreach (string coach in m.MatchCoaches) Text(w, pool, coach);
            Pair(w, m.PowerGoals); Pair(w, m.ShortGoals); Pair(w, m.PowerSeconds);
            Pair(w, m.Penalties); Pair(w, m.FightSpirit);
            Put(w, m.PowerHome41); Put(w, m.PowerAway41);
            Put(w, m.TeamShotsG1(0)); Put(w, m.TeamShotsG1(1));
            Put(w, m.Units41.Count);
            foreach (var u in m.Units41)
            {
                Put(w, u.A); Put(w, u.B); Put(w, u.C + 1); Put(w, u.Seconds);
                Put(w, u.Shots); Put(w, u.Faced); Put(w, u.Scored); Put(w, u.Against);
            }
            bool parked = m.DetailsParkedG1;
            var roster = m.Squad;
            Put(w, roster.Count);
            foreach (var p in roster)
            {
                Text(w, pool, p.Id); Text(w, pool, p.Name);
                w.Write((byte)(p.Side | (p.Goalie ? 2 : 0) | (p.Defender ? 4 : 0) |
                    (p.Played ? 8 : 0) | (p.WinningShootout ? 16 : 0)));
                Put(w, p.Goals); Put(w, p.Assists); Put(w, p.Shots); Put(w, p.Minutes);
                Put(w, p.Against); Put(w, p.Saves); Put(w, p.IceSeconds);
                Put(w, p.PowerSeconds); Put(w, p.KillSeconds); Put(w, p.BodyChecks);
                Put(w, p.PPG41); Put(w, p.SHG41);
                if (active)
                {
                    // ReadNewMarketResults rebuilds Production41 on reload.
                    Put(w, p.Takeaways); Put(w, p.Recoveries);
                    Put(w, p.EvenSeconds); Put(w, p.EvenGoalsAgainst);
                }
            }
            if (parked) m.ParkDetailsG1();
        }

        private static InvalidDataException Broken()
        {
            return new InvalidDataException("Повреждены итоги матчей сезона.");
        }

        private static PeriodGame ReadGame(BinaryReader r, List<string> pool, bool active)
        {
            var g = new PeriodGame {
                SummaryOnly = true, Day = r.ReadInt32(), Seed = r.ReadInt32(),
                Home = Get(r), Away = Get(r), Stage = Get(r), Period = Get(r)
            };
            int flags = r.ReadByte();
            g.Forfeit = (flags & 1) != 0;
            g.Shootout = (flags & 2) != 0;
            g.Score = Pair(r);
            if ((flags & 4) != 0) g.Regulation = Pair(r);
            if ((flags & 8) != 0) g.MatchPoints = Pair(r);
            g.OvertimeSeconds = Get(r); g.Fights = Get(r);
            int coaches = Get(r);
            if (coaches < -1 || coaches > 2) throw Broken();
            if (coaches >= 0)
            {
                g.MatchCoaches = new string[coaches];
                for (int i = 0; i < coaches; ++i) g.MatchCoaches[i] = Text(r, pool);
            }
            g.PowerGoals = Pair(r); g.ShortGoals = Pair(r); g.PowerSeconds = Pair(r);
            g.Penalties = Pair(r); g.FightSpirit = Pair(r);
            g.PowerHome41 = Get(r); g.PowerAway41 = Get(r);
            g.History = new PeriodGame.HistoryG1();
            g.History.Shots[0] = Get(r); g.History.Shots[1] = Get(r);
            int units = Get(r);
            if ((uint)units > 8192) throw Broken();
            for (int i = 0; i < units; ++i)
                g.Units41.Add(new ShiftStats41 {
                    A = Get(r), B = Get(r), C = Get(r) - 1, Seconds = Get(r),
                    Shots = Get(r), Faced = Get(r), Scored = Get(r), Against = Get(r)
                });
            int count = Get(r);
            if ((uint)count > PeriodGame.EmptySlot) throw Broken();
            g.History.Players = new PeriodGame.AppearanceG1[count];
            for (int i = 0; i < count; ++i)
            {
                string id = Text(r, pool), name = Text(r, pool);
                int role = r.ReadByte();
                g.History.Players[i] = new PeriodGame.AppearanceG1 {
                    Id = id, Name = name, Side = role & 1, Goalie = (role & 2) != 0,
                    Defender = (role & 4) != 0, Spare = (role & 8) == 0, WinningShootout = (role & 16) != 0,
                    Goals = Get(r), Assists = Get(r), Shots = Get(r), Minutes = Get(r),
                    Against = Get(r), Saves = Get(r), Ice = Get(r), Power = Get(r),
                    Kill = Get(r), Checks = Get(r), Pp = Get(r), Sh = Get(r),
                    Takeaways = active ? Get(r) : 0, Recoveries = active ? Get(r) : 0,
                    EvenSeconds = active ? Get(r) : 0, EvenGoalsAgainst = active ? Get(r) : 0
                };
            }
            return g;
        }

        internal static PeriodGame Summarize(PeriodGame game)
        {
            // One projection for memory and disk. Keep the roster order used by Units41.
            using (var buffer = new MemoryStream(8192))
            using (var w = new BinaryWriter(buffer, Encoding.UTF8, true))
            {
                WriteGame(w, game, new Dictionary<string, int>(StringComparer.Ordinal), true);
                w.Flush();
                buffer.Position = 0;
                using (var r = new BinaryReader(buffer))
                {
                    var summary = ReadGame(r, new List<string>(), true);
                    summary.SavedCoachRows = game.SavedCoachRows;
                    summary.LiveImpact = game.LiveImpact;
                    return summary;
                }
            }
        }

        internal static CompactYear Decode(int year, byte[] payload, bool active = false)
        {
            using (var buffer = new MemoryStream(payload, false))
            using (var deflate = new DeflateStream(buffer, CompressionMode.Decompress))
            using (var stream = new BufferedStream(deflate, 65536))
            using (var r = new BinaryReader(stream))
            {
                if (r.ReadInt32() != year) throw Broken();
                int count = r.ReadInt32(), n = r.ReadInt32();
                if (count < 1 || count > MaxGames || n < 0 || n > 1024) throw Broken();
                var coaches = new string[n][];
                for (int i = 0; i < n; ++i) coaches[i] = new[] { r.ReadString(), r.ReadString(), r.ReadString() };
                var names = new List<string>();
                var games = new PeriodGame[count];
                int day = Career.August(year), end = Career.August(year + 1);
                for (int i = 0; i < count; ++i)
                {
                    var game = ReadGame(r, names, active);
                    if (game.Day < day || game.Day >= end || (game.Period < 3 && !game.Forfeit)) throw Broken();
                    day = game.Day;
                    if (!active) game.SavedCoachRows = coaches;
                    games[i] = game;
                }
                if (r.BaseStream.ReadByte() != -1) throw Broken();
                return new CompactYear { Year = year, Matches = games, Payload = payload };
            }
        }
    }
}
