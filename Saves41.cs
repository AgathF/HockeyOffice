using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Xml;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // Keep the existing slot paths. The file signature, not the extension,
    // distinguishes classic XML from the 0.41 ZIP container.
    public static partial class Saves
    {
        private const int MatchesTag = 0x31344D48; // HM41
        // New marker prevents old readers silently discarding historical results.
        private const int CompactTag = 0x32344D48; // HM42
        private const int ProfileTag = 0x34344D48; // HM44 rejects lossy reads by 0.41.4
        private const int RollingTag = 0x33344D48; // HM43
        private const string ResultsName = "results.bin";
        private const int SheetTag = 0x31345348;   // HS41
        private const int SheetHeader = 12;
        private const int FrameSize = PeriodGame.FrameSize;
        private const int MaxFrameCount = 1000000;
        private const int MaxSheetSize = 64000000;
        private const string Broken = "Повреждён архив матчей в сохранении.";
        private const string PreviewName = "preview.xml";
        private const string GameName = "career.xml";
        private const string MatchesName = "sheets.bin";

        // Overrides are cached because the runtime generates a serializer assembly
        // per instance. The regular XML serializers remain available for old files.
        private static class Codec
        {
            internal static readonly XmlSerializer Main = Without(typeof(Career), "OfficialSheets");
            internal static readonly XmlSerializer Match = Without(typeof(PeriodGame), "PositionFrames");
            private static XmlSerializer Without(Type type, string name)
            {
                var overrides = new XmlAttributeOverrides();
                overrides.Add(type, name, new XmlAttributes { XmlIgnore = true });
                return new XmlSerializer(type, overrides);
            }
        }

        private static XmlWriter Writer(Stream stream)
        {
            return XmlWriter.Create(stream, new XmlWriterSettings {
                Encoding = new UTF8Encoding(false), Indent = false, NewLineHandling = NewLineHandling.Entitize
            });
        }

        private static XmlReader Reader(Stream stream)
        {
            return XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
        }

        private static bool Packed(Stream stream)
        {
            bool yes = stream.ReadByte() == 'P' && stream.ReadByte() == 'K' &&
                stream.ReadByte() == 3 && stream.ReadByte() == 4;
            stream.Position = 0;
            return yes;
        }

        private static string Backup41(string path, Career career)
        {
            string backup = path + ".pre-041.bak";
            using (var stream = File.OpenRead(path))
            {
                if (stream.Length == 0) return null;
                if (Packed(stream))
                {
                    if (!String.Equals(path, career.BackupBeforeCompact, StringComparison.OrdinalIgnoreCase)) return null;
                    backup = path + ".pre-0413.bak";
                }
            }
            if (!File.Exists(backup)) return backup;
            return backup + "." + Guid.NewGuid().ToString("N");
        }

        private static ZipArchiveEntry Part(ZipArchive zip, string name)
        {
            var entry = zip.GetEntry(name);
            if (entry == null) throw new InvalidDataException("В сохранении отсутствует " + name);
            return entry;
        }

        // Reading a slot never expands players, finances, relationships or replays.
        // On legacy saves the names, if present, precede the Players collection.
        internal static string Preview41(string path, bool snapshot, out int club, out int day)
        {
            using (var stream = File.OpenRead(path))
            {
                if (!Packed(stream)) return PreviewFields(stream, snapshot, out club, out day);
                using (var zip = new ZipArchive(stream, ZipArchiveMode.Read))
                using (var data = Part(zip, PreviewName).Open())
                    return PreviewFields(data, snapshot, out club, out day);
            }
        }

        private static string PreviewFields(Stream stream, bool snapshot, out int club, out int day)
        {
            club = day = -1;
            string name = snapshot ? "SaveLabel" : "CareerName", label = null;
            using (var xml = Reader(stream))
            {
                xml.MoveToContent();
                xml.ReadStartElement("Career");
                while (xml.MoveToContent() == XmlNodeType.Element)
                {
                    if (xml.LocalName == "Club") club = xml.ReadElementContentAsInt();
                    else if (xml.LocalName == "Day") day = xml.ReadElementContentAsInt();
                    else if (xml.LocalName == name) label = xml.ReadElementContentAsString();
                    else if (xml.LocalName == "Players" && club >= 0 && day >= 0) break;
                    else xml.Skip();
                    if (club >= 0 && day >= 0 && label != null) break;
                }
            }
            if (club < 0 || day < 0) throw new InvalidDataException("Не найдены клуб или дата карьеры.");
            return label;
        }

        // Some framework builds run even CompressionLevel.NoCompression through
        // DEFLATE. Store already packed match data with the standard ZIP method 0.
        // Classic ZIP reserves 32-bit sizes; use the framework's ZIP64 support for
        // very large saves, leaving ample headroom for the career XML.
        private sealed class SlotWriter : IDisposable
        {
            private readonly Stream file;
            private readonly BinaryWriter output;
            private readonly ZipArchive large;
            private readonly System.Collections.Generic.List<PartStream> parts = new System.Collections.Generic.List<PartStream>();
            internal SlotWriter(Stream destination, Career c)
            {
                file = destination;
                output = new BinaryWriter(file, Encoding.UTF8, true);
                long bytes = 0;
                foreach (var sheet in c.OfficialSheets) if (sheet != null) bytes += 4L + sheet.Length;
                if (bytes >= int.MaxValue) large = new ZipArchive(file, ZipArchiveMode.Create, true);
            }

            internal Stream Add(string name, bool deflate)
            {
                if (large != null)
                    return large.CreateEntry(name, deflate ? CompressionLevel.Fastest : CompressionLevel.NoCompression).Open();
                var part = new PartStream(this, name, deflate);
                parts.Add(part);
                return part;
            }

            public void Dispose()
            {
                if (large != null) { large.Dispose(); return; }
                uint start = checked((uint)file.Position);
                foreach (var entry in parts) entry.Header(true);
                uint length = checked((uint)(file.Position - start));
                output.Write(0x06054b50u);
                output.Write(0u);
                output.Write((ushort)parts.Count);
                output.Write((ushort)parts.Count);
                output.Write(length);
                output.Write(start);
                output.Write((ushort)0);
                output.Dispose();
            }

            internal sealed class PartStream : Stream
            {
                private readonly SlotWriter owner;
                private readonly byte[] name;
                private readonly uint offset;
                private readonly ushort method;
                private readonly Stream payload;
                private uint checksum = 0xffffffffu, length, packed;
                private bool done;
                internal PartStream(SlotWriter writer, string entry, bool deflate)
                {
                    owner = writer;
                    offset = checked((uint)owner.file.Position);
                    name = Encoding.ASCII.GetBytes(entry);
                    method = (ushort)(deflate ? 8 : 0);
                    Header(false);
                    payload = deflate ? new DeflateStream(owner.file, CompressionLevel.Fastest, true) : owner.file;
                }

                internal void Header(bool central)
                {
                    var w = owner.output;
                    w.Write(central ? 0x02014b50u : 0x04034b50u);
                    if (central) w.Write((ushort)20);
                    w.Write((ushort)20);
                    w.Write((ushort)0);
                    w.Write(method);
                    w.Write(0x00210000u); // DOS epoch. The save menu uses the file timestamp.
                    w.Write(~checksum);
                    w.Write(packed);
                    w.Write(length);
                    w.Write((ushort)name.Length);
                    w.Write((ushort)0);
                    if (central)
                    {
                        w.Write(0u); // comment length, disk
                        w.Write((ushort)0);
                        w.Write(0u); // external attributes
                        w.Write(offset);
                    }
                    w.Write(name);
                }

                private static readonly uint[] crc = NewTable();
                private static uint[] NewTable()
                {
                    var t = new uint[4 * 256];
                    for (uint b = 0; b < 256; b++)
                    {
                        uint value = b;
                        for (int i = 0; i < 32; i++)
                        {
                            value = (value >> 1) ^ ((value & 1) == 1 ? 0xedb88320u : 0u);
                            if ((i & 7) == 7) t[(i / 8) * 256 + b] = value;
                        }
                    }
                    return t;
                }

                public override void Write(byte[] data, int index, int count)
                {
                    payload.Write(data, index, count);
                    length = checked(length + (uint)count);
                    checksum = Update(checksum, data, index, count);
                }

                internal uint Checksum { get { return ~checksum; } }

                internal static uint Update(uint c, byte[] data, int index, int count)
                {
                    int end = index + count;
                    var t = crc;
                    while (index <= end - 4)
                    {
                        c ^= unchecked((uint)(data[index] | data[index + 1] << 8 | data[index + 2] << 16 | data[index + 3] << 24));
                        c = t[768 + (c & 255)] ^ t[512 + ((c >> 8) & 255)] ^ t[256 + ((c >> 16) & 255)] ^ t[c >> 24];
                        index += 4;
                    }
                    while (index < end) c = (c >> 8) ^ t[(data[index++] ^ c) & 255];
                    return c;
                }

                protected override void Dispose(bool disposing)
                {
                    if (disposing && !done)
                    {
                        done = true;
                        if (method == 8) payload.Dispose();
                        var file = owner.file;
                        long end = file.Position;
                        packed = checked((uint)(end - offset - 30 - name.Length));
                        file.Position = offset;
                        Header(false);
                        file.Position = end;
                    }
                    base.Dispose(disposing);
                }

                public override bool CanRead { get { return false; } }
                public override bool CanWrite { get { return !done; } }
                public override bool CanSeek { get { return false; } }
                public override long Length { get { return length; } }
                public override long Position { get { return length; } set { throw new NotSupportedException(); } }
                public override void Flush() { payload.Flush(); }
                public override void SetLength(long value) { throw new NotSupportedException(); }
                public override int Read(byte[] data, int offset, int count) { throw new NotSupportedException(); }
                public override long Seek(long offset, SeekOrigin origin) { throw new NotSupportedException(); }
            }
        }

        private static void WriteResults(Career c, SlotWriter zip, uint crc)
        {
            using (var data = zip.Add(ResultsName, false))
            using (var w = new BinaryWriter(data))
            {
                w.Write(ProfileTag); w.Write(crc); w.Write(c.ClosedYears.Count);
                foreach (var y in c.ClosedYears)
                {
                    w.Write(y.Year); w.Write(y.Payload.Length);
                    w.Write(IndexCrcG1(crc, y.Payload)); w.Write(y.Payload);
                }
                w.Write(c.SeasonYear);
                w.Write(c.CurrentBlocks.Count);
                foreach (var block in c.CurrentBlocks) WriteBlock(w, block, ref crc);
                WriteBlock(w, c.CurrentImpact.Pack(), ref crc);
            }
        }

        // Chain checksums so transposing or dropping a block is detected.
        private static void WriteBlock(BinaryWriter w, byte[] block, ref uint crc)
        {
            crc = IndexCrcG1(crc, block);
            w.Write(block.Length); w.Write(crc); w.Write(block);
        }

        private static byte[] ReadBlock(BinaryReader input, ref uint crc)
        {
            int length = input.ReadInt32();
            uint check = input.ReadUInt32();
            if (length < 1 || length > MaxSheetSize) throw new InvalidDataException(Broken);
            var data = input.ReadBytes(length);
            if (data.Length != length || (crc = IndexCrcG1(crc, data)) != check) throw new InvalidDataException(Broken);
            return data;
        }

        private static void ReadResults(Career c, ZipArchive zip, int marker)
        {
            var entry = Part(zip, ResultsName);
            uint crc = SheetsCrcG1(c, marker);
            using (var input = new BinaryReader(entry.Open()))
            {
                if (input.ReadInt32() != marker || input.ReadUInt32() != crc)
                    throw new InvalidDataException(Broken);
                int n = input.ReadInt32(), last = 2025;
                if (n < ((marker == RollingTag || marker == ProfileTag) ? 0 : 1) || n > c.SeasonYear - 2026 || n > 4096) throw new InvalidDataException(Broken);
                for (int i = 0; i < n; ++i)
                {
                    int year = input.ReadInt32(), size = input.ReadInt32();
                    uint checksum = input.ReadUInt32();
                    if (year <= last || year >= c.SeasonYear || size <= 0 || size > MaxSheetSize || size > entry.Length)
                        throw new InvalidDataException(Broken);
                    var bytes = input.ReadBytes(size);
                    if (bytes.Length != size || IndexCrcG1(crc, bytes) != checksum) throw new InvalidDataException(Broken);
                    c.ClosedYears.Add(CompactYear.Decode(year, bytes));
                    last = year;
                }
                if ((marker == RollingTag || marker == ProfileTag))
                {
                    if (input.ReadInt32() != c.SeasonYear) throw new InvalidDataException(Broken);
                    int blocks = input.ReadInt32(), regular = 0;
                    if ((uint)blocks > 32768 / Career.BlockLength) throw new InvalidDataException(Broken);
                    c.ImportedCurrent = new System.Collections.Generic.List<PeriodGame>();
                    for (int i = 0; i < blocks; ++i)
                    {
                        var bytes = ReadBlock(input, ref crc);
                        var games = CompactYear.Decode(c.SeasonYear, bytes, true).Matches;
                        if (games.Length > Career.BlockLength || (i+1 < blocks && games.Length != Career.BlockLength))
                            throw new InvalidDataException(Broken);
                        foreach (var m in games)
                        {
                            if (m.Day > c.Day) throw new InvalidDataException(Broken);
                            if (m.Stage == 1) regular++;
                        }
                        c.CurrentBlocks.Add(bytes);
                        c.ImportedCurrent.AddRange(games);
                    }
                    c.CurrentImpact = CoachImpact.Accumulator.Unpack(ReadBlock(input, ref crc), regular);
                }
                if (input.BaseStream.ReadByte() != -1) throw new InvalidDataException(Broken);
            }
        }

        private static void Write41(Career c, Stream file)
        {
            c.ValidateProfiles31();
            c.PrepareResults();
            using (var zip = new SlotWriter(file, c))
            {
                using (var data = zip.Add(PreviewName, false))
                using (var xml = Writer(data))
                {
                    xml.WriteStartElement("Career");
                    xml.WriteElementString("Club", XmlConvert.ToString(c.Club));
                    xml.WriteElementString("Day", XmlConvert.ToString(c.Day));
                    if (c.CareerName != null) xml.WriteElementString("CareerName", c.CareerName);
                    if (c.SaveLabel != null) xml.WriteElementString("SaveLabel", c.SaveLabel);
                    xml.WriteEndElement();
                }
                using (var data = zip.Add(GameName, true))
                using (var xml = Writer(data)) Codec.Main.Serialize(xml, c);
                // Each signed game is already compressed. Copying it as bytes avoids
                // expanding it to base64 and compressing it again on every autosave.
                uint sheetsCrc;
                int marker = ProfileTag;
                using (var data = zip.Add(MatchesName, false))
                using (var output = new BinaryWriter(data))
                {
                    output.Write(marker);
                    output.Write(c.OfficialSheets.Count);
                    foreach (var sheet in c.OfficialSheets)
                    {
                        if (sheet == null || sheet.Length == 0 || sheet.Length > MaxSheetSize)
                            throw new InvalidDataException(Broken);
                        output.Write(sheet.Length);
                        output.Write(sheet);
                    }
                    var part = data as SlotWriter.PartStream;
                    sheetsCrc = part == null ? SheetsCrcG1(c, marker) : part.Checksum;
                }
                WriteResults(c, zip, sheetsCrc);
            }
        }

        private static void CheckLegacy31(Career c)
        {
            if(c.ProfileSchema31!=0 || System.Linq.Enumerable.Any(c.Everyone31(),p=>p.Profile31!=null))
                throw new InvalidDataException("Профиль не соответствует версии старого слота.");
        }

        private static void BeforeMigration84(Career c, Stream file)
        {
            if(c.Format84==Career.CurrentFormat84) return;
            if(c.Format84<0 || c.Format84>Career.CurrentFormat84)
                throw new InvalidDataException("Сохранение создано другой версией HockeyOffice.");
            var disk=file as FileStream;
            if(disk!=null)
            {
                // Keep the original bytes before touching profiles, rosters or the registry.
                string backup=disk.Name+".pre-g84-"+Career.CurrentFormat84+".bak";
                if(File.Exists(backup))
                {
                    if(File.GetLastWriteTimeUtc(backup)==File.GetLastWriteTimeUtc(disk.Name) &&
                       new FileInfo(backup).Length==disk.Length && SameSlot84(disk.Name,backup)) return;
                    backup+="."+Guid.NewGuid().ToString("N");
                }
                File.Copy(disk.Name,backup,false);
            }
        }

        static bool SameSlot84(string a,string b)
        {
            using(var h=System.Security.Cryptography.SHA256.Create())
            using(var left=File.OpenRead(a))
            using(var right=File.OpenRead(b))
                return System.Linq.Enumerable.SequenceEqual(h.ComputeHash(left),h.ComputeHash(right));
        }

        private static Career Read41(Stream file)
        {
            if (!Packed(file))
            {
                using (var xml = Reader(file))
                {
                    var legacy=(Career)new XmlSerializer(typeof(Career)).Deserialize(xml);
                    CheckLegacy31(legacy);
                    BeforeMigration84(legacy,file);
                    return legacy;
                }
            }
            using (var zip = new ZipArchive(file, ZipArchiveMode.Read, true))
            {
                Career c;
                using (var data = Part(zip, GameName).Open())
                using (var xml = Reader(data)) c = (Career)Codec.Main.Deserialize(xml);
                BeforeMigration84(c,file);
                var matches = Part(zip, MatchesName);
                int marker;
                using (var data = matches.Open())
                using (var input = new BinaryReader(data))
                {
                    marker = input.ReadInt32();
                    if (marker != MatchesTag && marker != CompactTag && marker != RollingTag && marker != ProfileTag)
                        throw new InvalidDataException("Версия контейнера сохранения не поддерживается. Откройте его в исходной сборке.");
                    if (marker == ProfileTag)
                    {
                        c.MigrateProfiles342();
                        c.ValidateProfiles31();
                    }
                    else CheckLegacy31(c);
                    if (marker == MatchesTag && zip.GetEntry(ResultsName) != null)
                        throw new InvalidDataException(Broken);
                    int count = input.ReadInt32();
                    long left = matches.Length - 8;
                    if (count < 0 || count > left / 5) throw new InvalidDataException(Broken);
                    for (int i = 0; i < count; i++)
                    {
                        int size = input.ReadInt32();
                        left -= 4L + size;
                        if (size <= 0 || size > MaxSheetSize || left < 0) throw new InvalidDataException(Broken);
                        var sheet = input.ReadBytes(size);
                        if (sheet.Length != size) throw new InvalidDataException(Broken);
                        c.OfficialSheets.Add(sheet);
                    }
                    if (left != 0 || data.ReadByte() != -1) throw new InvalidDataException(Broken);
                }
                if (marker == CompactTag || (marker == RollingTag || marker == ProfileTag)) ReadResults(c, zip, marker);
                else ReadIndexG1(c, zip);
                return c;
            }
        }

        internal static bool IsSheet41(byte[] sheet)
        {
            return sheet != null && sheet.Length >= SheetHeader && BitConverter.ToInt32(sheet, 0) == SheetTag;
        }

        // Separate members let standings load without inflating the movement tracks.
        // HS41 | number of frames | offset of tracks | gzipped XML | gzipped tracks.
        internal static byte[] PackOfficial41(PeriodGame game)
        {
            int count = game.FrameCount;
            if (count < 0 || count > MaxFrameCount) throw new InvalidDataException(Broken);
            using (var buffer = new MemoryStream(49152))
            using (var output = new BinaryWriter(buffer))
            {
                output.Write(SheetTag);
                output.Write(count);
                output.Write(0);
                using (var body = new GZipStream(buffer, CompressionLevel.Optimal, true))
                using (var xml = Writer(body)) Codec.Match.Serialize(xml, game);
                int offset = (int)buffer.Position;
                if (count > 0)
                {
                    byte[] channels = TransformFrames(game.PositionFrames, false);
                    using (var tracks = new GZipStream(buffer, CompressionLevel.Optimal, true))
                        tracks.Write(channels, 0, channels.Length);
                }
                buffer.Position = 8;
                output.Write(offset);
                return buffer.ToArray();
            }
        }

        internal static PeriodGame ReadOfficial41(byte[] sheet)
        {
            int count = BitConverter.ToInt32(sheet, 4), offset = BitConverter.ToInt32(sheet, 8);
            if (count < 0 || count > MaxFrameCount || offset <= SheetHeader || offset > sheet.Length ||
                (count == 0) != (offset == sheet.Length)) throw new InvalidDataException(Broken);
            using (var buffer = new MemoryStream(sheet, SheetHeader, offset - SheetHeader, false))
            using (var body = new GZipStream(buffer, CompressionMode.Decompress))
            using (var xml = Reader(body))
            {
                var game = (PeriodGame)Codec.Match.Deserialize(xml);
                game.DeferFrames41(sheet, count);
                return game;
            }
        }

        internal static byte[] ReadFrames41(byte[] sheet, int count)
        {
            int offset = BitConverter.ToInt32(sheet, 8);
            using (var buffer = new MemoryStream(sheet, offset, sheet.Length - offset, false))
            using (var tracks = new GZipStream(buffer, CompressionMode.Decompress))
            using (var input = new BinaryReader(tracks))
            {
                int size = checked(count * FrameSize);
                byte[] channels = input.ReadBytes(size);
                if (channels.Length != size || tracks.ReadByte() != -1) throw new InvalidDataException(Broken);
                return TransformFrames(channels, true);
            }
        }

        // Transpose the 48-byte frames. Difference only coordinates: puck X/Y,
        // then each skater's X/Y after a slot index. Modulo 256 is reversible,
        // including line changes, empty slots, long passes and sudden resets.
        private static byte[] TransformFrames(byte[] source, bool decode)
        {
            byte[] target = new byte[source.Length];
            int column = 0;
            for (int channel = 0; channel < FrameSize; channel++)
            {
                bool delta = channel < 2 || (channel >= 12 && channel % 3 != 0);
                byte previous = 0;
                for (int row = channel; row < source.Length; row += FrameSize)
                {
                    if (decode)
                    {
                        byte value = unchecked((byte)(source[column++] + previous));
                        target[row] = value;
                        if (delta) previous = value;
                    }
                    else
                    {
                        byte value = source[row];
                        target[column++] = unchecked((byte)(value - previous));
                        if (delta) previous = value;
                    }
                }
            }
            return target;
        }
    }

    public partial class PeriodGame
    {
        internal void DeferFrames41(byte[] sheet, int count)
        {
            ArchivedSheet = sheet;
            parkedFrameCount = count;
        }
    }
}
