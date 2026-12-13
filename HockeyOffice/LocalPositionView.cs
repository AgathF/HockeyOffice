using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace HockeyOffice
{
    // Single-player adapter. Never instantiate on a network client.
    // The optional file is outside the root CSV glob used by both game compilers.
    internal sealed class LocalPositionView : IPositionView
    {
        internal const string Header = "player_id,season,as_of,LW,C,RW,LD,RD,G,shoots,catches";
        private sealed class Snapshot
        {
            internal DateTime Date;
            internal PositionFit[] Values;
        }

        private readonly Career game;
        private readonly int viewer;
        private readonly Dictionary<Tuple<string,int>,List<Snapshot>> rows =
            new Dictionary<Tuple<string,int>,List<Snapshot>>();

        private LocalPositionView(Career game)
        {
            this.game = game;
            viewer = game.Club;
        }

        internal static IPositionView Open(Career game)
        {
            return Load(game, Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data", "position-fit.csv"));
        }

        internal static IPositionView Load(Career game, string path)
        {
            if (!File.Exists(path)) return null;
            try
            {
                var view = new LocalPositionView(game);
                using (var file = new StreamReader(path, new UTF8Encoding(false, true), false))
                {
                    if ((file.ReadLine() ?? "").TrimStart('\uFEFF') != Header)
                        throw new InvalidDataException("Неверный заголовок.");
                    string line;
                    int number = 1;
                    while ((line = file.ReadLine()) != null)
                    {
                        number++;
                        if (line.Length != 0 && !view.Add(line))
                            throw new InvalidDataException("Неверные данные или повтор ключа в строке " + number + ".");
                    }
                }
                foreach (var list in view.rows.Values)
                    list.Sort((a,b) => b.Date.CompareTo(a.Date));
                return view;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException ||
                                       ex is InvalidDataException || ex is DecoderFallbackException)
            {
                // Refuse the file as a whole. A malformed cell must not turn into zero
                // or make a previous observation appear current.
                System.Diagnostics.Trace.TraceWarning("position-fit.csv: {0}", ex.Message);
                return null;
            }
        }

        // Accept season names from Career.SeasonName and the existing four-digit CSV forms.
        private static bool Season(string text, out int year)
        {
            year = 0;
            var match = Regex.Match(text, @"^([0-9]{4})(?:[-/]([0-9]{2}|[0-9]{4}))?$");
            if (!match.Success) return false;
            year = int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
            string end = match.Groups[2].Value;
            if (year < 1 || year > 9998) return false;
            return end == "" || end == ((year+1)%100).ToString("00", CultureInfo.InvariantCulture)
                             || end == (year+1).ToString("0000", CultureInfo.InvariantCulture);
        }

        private bool Add(string line)
        {
            // Fixed schema: no free text or multiline cells. Allow quoted scalars.
            var cells = line.Split(',');
            if (cells.Length != 11) return false;
            for (int i=0; i<cells.Length; i++)
            {
                string s = cells[i];
                if (s.Length >= 2 && s[0] == '"' && s[s.Length-1] == '"')
                    cells[i] = s.Substring(1,s.Length-2);
                if (cells[i].IndexOf('"') >= 0) return false;
            }
            int season;
            DateTime date;
            if (string.IsNullOrWhiteSpace(cells[0]) || !Season(cells[1],out season) ||
                !DateTime.TryParseExact(cells[2],"yyyy-MM-dd",CultureInfo.InvariantCulture,
                                        DateTimeStyles.None,out date)) return false;
            for (int i=9; i<=10; i++)
                if (cells[i] != "" && cells[i] != "L" && cells[i] != "R") return false;

            var values = new PositionFit[6];
            for (int i=0; i<values.Length; i++)
            {
                string cell = cells[i+3];
                if (cell.Length == 0) values[i] = PositionFit.Unknown;
                else if (cell.Length == 1 && cell[0] >= '0' && cell[0] <= '3')
                    values[i] = (PositionFit)(cell[0]-'0');
                else return false;
            }
            var key = Tuple.Create(cells[0],season); // Ordinal, case-sensitive ID.
            List<Snapshot> history;
            if (!rows.TryGetValue(key,out history)) rows.Add(key,history = new List<Snapshot>());
            if (history.Any(x => x.Date == date)) return false;
            history.Add(new Snapshot { Date=date, Values=values });
            return true;
        }

        public PositionFit[] For(string id)
        {
            // Reports in 0.41.3 describe attribute ranges, not per-position clearance.
            // Neither Known, a completed report, nor assignment to a line grants access.
            if (string.IsNullOrEmpty(id) || viewer < 0 || game.Club != viewer) return null;
            var player = game.Players.FirstOrDefault(p => p.Id == id);
            if (player == null || player.Team != viewer) return null;
            List<Snapshot> history;
            if (!rows.TryGetValue(Tuple.Create(id,game.SeasonYear),out history)) return null;
            DateTime now = game.Date;
            var visible = history.FirstOrDefault(x => x.Date <= now);
            return visible == null ? null : (PositionFit[])visible.Values.Clone();
        }
    }
}
