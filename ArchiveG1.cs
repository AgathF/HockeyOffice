using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.Serialization;

namespace HockeyOffice
{
    public partial class Career
    {
        internal PeriodGame[] ClosedCalendarG1;

        internal PeriodGame ReadCalendarGameG1(int index, byte[] sheet)
        {
            if (ClosedCalendarG1 == null || index >= ClosedCalendarG1.Length)
            {
                var old = ReadOfficial(sheet);
                if (old.Day < August(SeasonYear)) old.ParkDetailsG1();
                return old;
            }

            var game = ClosedCalendarG1[index];
            if (index + 1 == ClosedCalendarG1.Length) ClosedCalendarG1 = null;
            game.DeferFrames41(sheet, BitConverter.ToInt32(sheet, 4));
            game.ParkDetailsG1();
            return game;
        }
    }

    public partial class PeriodGame
    {
        private bool detailsParkedG1;
        internal bool DetailsParkedG1 { get { return detailsParkedG1; } }

        // Only sealed HS41 games can evict their lists. Live and friendly games
        // have no such backing store. The replay has its own independent lifetime.
        internal void ParkDetailsG1()
        {
            if (Period != 3 || Stage <= 0 || !Saves.IsSheet41(ArchivedSheet)) return;
            CaptureStatsG1();
            squad = null;
            events = null;
            boxVisits = null;
            shotLog = null;
            detailsParkedG1 = true;
        }

        private void RestoreDetailsG1()
        {
            var game = Saves.ReadOfficial41(ArchivedSheet);
            if (game.Day != Day || game.Home != Home || game.Away != Away ||
                game.Stage != Stage || game.Seed != Seed)
                throw new InvalidDataException("Сводка и протокол матча не совпадают.");
            squad = game.squad;
            events = game.events;
            boxVisits = game.boxVisits;
            shotLog = game.shotLog;
            detailsParkedG1 = false;
        }

        // This is the player-history projection, never used to simulate a shift
        // or display a full match. Maintain the same order as the signed roster.
        internal struct AppearanceG1
        {
            internal string Id;
            internal int Side, Goals, Assists, Shots, Minutes, Against, Saves, Ice, Power, Kill, Checks;
            internal bool WinningShootout;

            internal MatchPlayer HistoryRow()
            {
                return new MatchPlayer {
                    Id = Id, Side = Side, Played = true, Goals = Goals, Assists = Assists,
                    Shots = Shots, Minutes = Minutes, Against = Against, Saves = Saves,
                    IceSeconds = Ice, PowerSeconds = Power, KillSeconds = Kill,
                    WinningShootout = WinningShootout, BodyChecks = Checks
                };
            }

            internal void Write(BinaryWriter output)
            {
                output.Write(Id ?? "");
                output.Write(Side); output.Write(Goals); output.Write(Assists);
                output.Write(Shots); output.Write(Minutes); output.Write(Against);
                output.Write(Saves); output.Write(Ice); output.Write(Power);
                output.Write(Kill); output.Write(Checks); output.Write(WinningShootout);
            }

            internal static AppearanceG1 Read(BinaryReader input, Dictionary<string, string> players)
            {
                string text = input.ReadString(), id;
                if (!players.TryGetValue(text, out id)) players.Add(text, id = text);
                return new AppearanceG1 {
                    Id = id, Side = input.ReadInt32(), Goals = input.ReadInt32(),
                    Assists = input.ReadInt32(), Shots = input.ReadInt32(), Minutes = input.ReadInt32(),
                    Against = input.ReadInt32(), Saves = input.ReadInt32(), Ice = input.ReadInt32(),
                    Power = input.ReadInt32(), Kill = input.ReadInt32(), Checks = input.ReadInt32(),
                    WinningShootout = input.ReadBoolean()
                };
            }
        }

        internal sealed class HistoryG1
        {
            internal readonly int[] Shots = new int[2];
            internal AppearanceG1[] Players;
        }
        internal HistoryG1 History;

        internal void CaptureStatsG1()
        {
            if (History != null) return;
            var history = new HistoryG1();
            var appearances = new List<AppearanceG1>(squad.Count);
            foreach (var sk in squad)
            {
                if (!sk.Goalie && (uint)sk.Side < 2) history.Shots[sk.Side] += sk.Shots;
                if (!sk.Played) continue;
                appearances.Add(new AppearanceG1 {
                    Id = sk.Id, Side = sk.Side, Goals = sk.Goals, Assists = sk.Assists,
                    Shots = sk.Shots, Minutes = sk.Minutes, Against = sk.Against, Saves = sk.Saves,
                    Ice = sk.IceSeconds, Power = sk.PowerSeconds, Kill = sk.KillSeconds,
                    WinningShootout = sk.WinningShootout, Checks = sk.BodyChecks
                });
            }
            history.Players = appearances.ToArray();
            History = history;
        }

        internal int TeamShotsG1(int side)
        {
            if (History != null && (uint)side < 2) return History.Shots[side];
            return Squad.Where(p => p.Side == side && !p.Goalie).Sum(p => p.Shots);
        }

        internal IEnumerable<MatchPlayer> AppearancesG1(string id)
        {
            if (History == null)
            {
                foreach (var sk in Squad)
                    if (sk.Played && sk.Id == id) yield return sk;
                yield break;
            }
            foreach (var sk in History.Players)
                if (sk.Id == id) yield return sk.HistoryRow();
        }
    }
}

namespace HockeyOffice
{
    public partial class Career
    {
        // This cache is not part of the career XML. A new August or a different
        // backing sheet invalidates it. The game never edits a sealed HS41 array.
        internal byte[][] IndexSheetsG1;
        internal byte[] IndexDataG1;
    }

    public static partial class Saves
    {
        private const string IndexNameG1 = "calendar-g1.bin";
        private const int IndexTagG1 = 0x32494348; // HCI2
        private const int IndexHeaderG1 = 12;

        private static class SummaryCodecG1
        {
            internal static readonly XmlSerializer Calendar = Create();

            // Include every other public field and property, including shift
            // totals, match points, PP/PK, coaches and overtime data.
            private static XmlSerializer Create()
            {
                var omit = new XmlAttributeOverrides();
                foreach (string name in new[] {
                    nameof(PeriodGame.PositionFrames), nameof(PeriodGame.Squad),
                    nameof(PeriodGame.ShotLog), nameof(PeriodGame.BoxVisits), nameof(PeriodGame.Events)
                })
                    omit.Add(typeof(PeriodGame), name, new XmlAttributes { XmlIgnore = true });
                return new XmlSerializer(typeof(PeriodGame[]), omit);
            }
        }

        // Match the CRC of the uncompressed HM41 ZIP member, including lengths.
        // On normal saves this is already computed by the ZIP writer.
        private static uint SheetsCrcG1(Career c)
        {
            uint crc = SlotWriter.PartStream.Update(uint.MaxValue, BitConverter.GetBytes(MatchesTag), 0, 4);
            crc = SlotWriter.PartStream.Update(crc, BitConverter.GetBytes(c.OfficialSheets.Count), 0, 4);
            foreach (var sheet in c.OfficialSheets)
            {
                crc = SlotWriter.PartStream.Update(crc, BitConverter.GetBytes(sheet.Length), 0, 4);
                crc = SlotWriter.PartStream.Update(crc, sheet, 0, sheet.Length);
            }
            return ~crc;
        }

        private static void WriteIndexG1(Career c, SlotWriter zip, uint sheetsCrc)
        {
            // Match by backing array, not by day. Friendlies are stored in the
            // career XML and several official matches can share one date.
            int first = Career.August(c.SeasonYear);
            var closed = new List<PeriodGame>();
            bool same = c.IndexDataG1 != null;
            foreach (var m in c.Games)
            {
                if (m.Stage == 0) continue;
                if (m.Day >= first) break;
                int i = closed.Count;
                if (i >= c.OfficialSheets.Count || m.Period != 3 || !IsSheet41(m.ArchivedSheet)
                    || m.ArchivedSheet != c.OfficialSheets[i]) return;
                same = same && i < c.IndexSheetsG1.Length && c.IndexSheetsG1[i] == m.ArchivedSheet;
                closed.Add(m);
            }

            if (closed.Count == 0) return;
            if (!same || c.IndexSheetsG1.Length != closed.Count)
            {
                using (var buffer = new MemoryStream())
                {
                    using (var deflate = new DeflateStream(buffer, CompressionLevel.Fastest, true))
                    using (var body = new BufferedStream(deflate, 65536))
                    {
                        using (var rows = new BinaryWriter(body, Encoding.UTF8, true))
                        {
                            rows.Write(closed.Count);
                            foreach (var game in closed)
                            {
                                game.CaptureStatsG1();
                                var history = game.History;
                                rows.Write(history.Shots[0]); rows.Write(history.Shots[1]);
                                rows.Write(history.Players.Length);
                                foreach (var player in history.Players) player.Write(rows);
                            }
                        }
                        using (var xml = Writer(body)) SummaryCodecG1.Calendar.Serialize(xml, closed.ToArray());
                    }
                    c.IndexDataG1 = buffer.ToArray();
                }
                c.IndexSheetsG1 = c.OfficialSheets.GetRange(0, closed.Count).ToArray();
            }

            using (var data = zip.Add(IndexNameG1, false))
            using (var output = new BinaryWriter(data))
            {
                output.Write(IndexTagG1);
                output.Write(sheetsCrc);
                output.Write(IndexCrcG1(sheetsCrc, c.IndexDataG1));
                output.Write(c.IndexDataG1);
            }
        }

        private static uint IndexCrcG1(uint archive, byte[] bytes)
        {
            uint c = SlotWriter.PartStream.Update(uint.MaxValue, BitConverter.GetBytes(archive), 0, 4);
            return ~SlotWriter.PartStream.Update(c, bytes, 0, bytes.Length);
        }

        // A missing, unsupported or damaged optional index takes the original
        // 0.41 path. A valid index with a corrupted backing archive is fatal:
        // continuing could overwrite the only intact copy of a replay.
        private static void ReadIndexG1(Career c, ZipArchive zip)
        {
            var entry = zip.GetEntry(IndexNameG1);
            int total = c.OfficialSheets.Count;
            if (entry == null || total == 0 || entry.Length <= IndexHeaderG1 ||
                entry.Length > Math.Min(int.MaxValue, 65536L * total)) return;

            uint expected;
            byte[] content;
            try
            {
                using (var stream = entry.Open())
                using (var input = new BinaryReader(stream))
                {
                    if (input.ReadInt32() != IndexTagG1) return;
                    expected = input.ReadUInt32();
                    uint checksum = input.ReadUInt32();
                    int n = (int)entry.Length - IndexHeaderG1;
                    content = input.ReadBytes(n);
                    if (content.Length != n || IndexCrcG1(expected, content) != checksum) return;
                }
            }
            catch (InvalidDataException) { return; }
            catch (EndOfStreamException) { return; }

            if (SheetsCrcG1(c) != expected) throw new InvalidDataException(Broken);
            PeriodGame[] closed;
            try
            {
                using (var data = new MemoryStream(content, false))
                using (var deflate = new DeflateStream(data, CompressionMode.Decompress))
                using (var body = new BufferedStream(deflate, 65536))
                using (var rows = new BinaryReader(body, Encoding.UTF8, true))
                {
                    int count = rows.ReadInt32();
                    if (count < 1 || count > total) return;
                    var histories = new PeriodGame.HistoryG1[count];
                    var players = new Dictionary<string, string>(StringComparer.Ordinal);
                    for (int i = 0; i < count; ++i)
                    {
                        var h = histories[i] = new PeriodGame.HistoryG1();
                        h.Shots[0] = rows.ReadInt32(); h.Shots[1] = rows.ReadInt32();
                        int size = rows.ReadInt32();
                        if (size < 0 || size > PeriodGame.EmptySlot) return;
                        h.Players = new PeriodGame.AppearanceG1[size];
                        for (int j = 0; j < size; ++j)
                            h.Players[j] = PeriodGame.AppearanceG1.Read(rows, players);
                    }
                    using (var xml = XmlReader.Create(body, new XmlReaderSettings {
                        DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null,
                        MaxCharactersInDocument = 65536L * count
                    }))
                        closed = (PeriodGame[])SummaryCodecG1.Calendar.Deserialize(xml);
                    if (closed == null || closed.Length != count) return;
                    for (int i = 0; i < count; ++i)
                    {
                        if (closed[i] == null) return;
                        closed[i].History = histories[i];
                    }
                }
            }
            catch (InvalidOperationException) { return; }
            catch (InvalidDataException) { return; }
            catch (IOException) { return; }
            catch (FormatException) { return; }

            if (closed == null || closed.Length == 0 || closed.Length > total) return;
            int first = Career.August(c.SeasonYear);
            for (int i = 0; i < closed.Length; i++)
            {
                var m = closed[i];
                if (m == null || m.Period != 3 || m.Stage <= 0 || m.Day >= first ||
                    !IsSheet41(c.OfficialSheets[i])) return;
            }
            c.ClosedCalendarG1 = closed;
            c.IndexSheetsG1 = c.OfficialSheets.GetRange(0, closed.Length).ToArray();
            c.IndexDataG1 = content;
        }
    }
}
