using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    // One short-lived projection for a place in a particular unit. Never saved.
    internal sealed class LineFit32
    {
        internal static readonly string[] Places = { "ЛН", "ЦН", "ПН", "ЛЗ", "ПЗ", "ВР" };
        internal readonly string Name, Hand, Positions, Job, Place, Suitability;
        internal readonly int Role, Level;
        internal readonly bool Estimate;
        internal readonly double Fatigue;

        internal LineFit32(Career game, Player player, bool defence, int number, int slot)
        {
            if (player.Team != game.Club || player.InSystem || player.Retired ||
                player.Position != (defence ? "Защитник" : "Нападающий"))
                throw new ArgumentException("Выберите полевого игрока своего клуба нужного амплуа.");
            int index = slot + (defence ? 3 : 0);
            Name = player.Name;
            Place = Places[index];
            Job = Career.Assignment(game.HeadProfile(game.Club), player.Position, (number - 1) * (defence ? 2 : 3) + slot);
            Role = game.VisibleJob32(player, Job);
            Fatigue = player.Fatigue;
            var view = new CardInfo { Id = player.Id };
            string note = game.Fill31(player, view);
            Hand = Visible31.Hand(view, false).Replace("  ", " ") + (note == null ? "" : " (" + note + ")");
            var marks = Skills31.Slots.Select(key => view.Positions[key][0]).ToArray();
            var known = Enumerable.Range(0, marks.Length).Where(i => marks[i] >= '1' && marks[i] <= '3')
                .OrderByDescending(i => marks[i]).ToArray();
            Estimate = known.Length > 0 && !PublicPositions32.Rated(PublicPositions32.Recorded(game, player));
            Level = marks[index] == '?' ? -1 : marks[index] - '0';
            if (known.Length == 0) Positions = "Лучшие и запасные позиции неизвестны";
            else
            {
                var best = known.Where(i => marks[i] == marks[known[0]]).Select(i => Places[i]);
                var spare = known.Where(i => marks[i] < marks[known[0]]).Select(i => Places[i]).ToArray();
                Positions = (Estimate ? "Штаб рекомендует " : "Данные клуба · лучше всего ") +
                    string.Join(" / ", best) + (spare.Length > 0 ? "   ·   также " + string.Join(" / ", spare) : "");
            }
            Suitability = Level < 0 ? "нет данных о позиции" : Level == 0 ? "не играет здесь" :
                Estimate ? "по оценке штаба" : Level == 3 ? "природная позиция" : Level == 2 ? "играет уверенно" : "играет хорошо";
        }

        internal string Compare(LineFit32 previous)
        {
            if (previous == null || previous.Place == Place)
            {
                string focus;
                switch (Job)
                {
                    case "Завершение": focus = "бросок и контроль шайбы"; break;
                    case "Последний пас": focus = "пас и контроль шайбы"; break;
                    case "Первый пас": focus = "пас и катание"; break;
                    case "Скорость": focus = "катание и контроль шайбы"; break;
                    case "Давление": focus = "катание и силовая борьба"; break;
                    case "Отбор": focus = "силовая борьба и оборона"; break;
                    default: focus = "оборона и катание"; break;
                }
                return (previous == null ? "Новый партнёр. " : "") + "Для задачи важны " + focus + ".";
            }
            string change = Role > previous.Role ? "новая задача подходит лучше" :
                Role < previous.Role ? "прежняя задача подходит лучше" : "по задачам равноценно";
            return "Было " + previous.Place + " (" + previous.Suitability + ") · " + change + ".";
        }
    }

    internal sealed class LineAdvice32
    {
        internal readonly LineFit32[] Fits;
        internal readonly string[] Ids;
        internal readonly string Chemistry;
        internal readonly UnitRoles42 Plan;
        internal int Trials { get; private set; }
        private int Avoid { get { return Fits.Count(x => x.Level == 0); } }
        private int Mastery { get { return Fits.Sum(x => Math.Max(0, x.Level)); } }
        private int Jobs { get { return Fits.Sum(x => x.Role); } }

        private LineAdvice32(Career game, Player[] players, LineFit32[] fits,int number)
        {
            Fits = fits;
            Plan = game.EvenPlan42(players,game.Style,number);
            Ids = players.Select(p => p.Id).ToArray();
            var levels = new List<int>();
            for (int i = 0; i < players.Length; i++)
                for (int j = 0; j < i; j++)
                {
                    var link = game.Bond(Ids[i], Ids[j]);
                    if (link != null) levels.Add(50 + game.BondLevel(link));
                }
            int pairs = players.Length == 3 ? 3 : 1;
            Chemistry = levels.Count == 0 ? "Сыгранность · нет совместной истории" :
                "Сыгранность · " + levels.Average().ToString("F0") + "/100" +
                (levels.Count == pairs ? "" : " (связей с историей " + levels.Count + " из " + pairs + ")");
        }

        // First avoid explicit zeroes. A question mark is missing evidence,
        // never a prohibition. Staff recommendations have only the first level.
        private bool BetterThan(LineAdvice32 old)
        {
            if (Avoid != old.Avoid) return Avoid < old.Avoid;
            if (Mastery != old.Mastery) return Mastery > old.Mastery;
            return Jobs/20.0+Plan.Lane+Plan.Balance > old.Jobs/20.0+old.Plan.Lane+old.Plan.Balance;
        }

        internal string Delta(LineAdvice32 old)
        {
            if (old == null) return "Нет полной группы для сравнения.";
            if (Ids.SequenceEqual(old.Ids)) return "Состав и места совпадают с заявкой.";
            bool same = Ids.All(old.Ids.Contains);
            string positions = Avoid != old.Avoid ? (Avoid < old.Avoid ? "меньше неподходящих мест" : "больше неподходящих мест") :
                Mastery > old.Mastery ? "лучше" : Mastery < old.Mastery ? "хуже" : "без разницы";
            double change=(Jobs-old.Jobs)/20.0+Plan.Lane-old.Plan.Lane+Plan.Balance-old.Plan.Balance;
            string roles = change>.01 ? "лучше" : change<-.01 ? "хуже" : "без разницы";
            return "По позициям " + positions + ", по задачам " + roles + "." +
                (same ? "" : " Изменится состав других звеньев или резерва.");
        }

        internal static LineAdvice32 Review(Career game, MatchSelection squad, bool defence,
            int number, string[] ids, bool[] pins = null)
        {
            if (game.CheckDraft32(squad, defence, number, ids) != null) return null;
            int width = ids.Length;
            var players = ids.Select(id => game.Players.First(p => p.Id == id && p.Team == game.Club && !p.InSystem && !p.Retired)).ToArray();
            var matrix = new LineFit32[width, width];
            int[] order = Enumerable.Range(0, width).ToArray();
            LineAdvice32 best = null;
            int trials = 0;
            // Each permutation uses the same players and fits the very same quota.
            // Depth-first traversal visits the input first. Strict comparison preserves ties.
            Action<int> visit = null;
            visit = slot => {
                if (slot == width)
                {
                    var fits = new LineFit32[width];
                    for (int i = 0; i < width; i++)
                    {
                        int k = order[i];
                        if (matrix[k, i] == null) matrix[k, i] = new LineFit32(game, players[k], defence, number, i);
                        fits[i] = matrix[k, i];
                    }
                    var result = new LineAdvice32(game, order.Select(k => players[k]).ToArray(), fits,number);
                    trials++;
                    if (best == null || result.BetterThan(best)) best = result;
                    return;
                }
                for (int j = slot; j < width; j++)
                {
                    if (j != slot && (pins == null || pins[slot] || pins[j])) continue;
                    int tmp = order[j]; order[j] = order[slot]; order[slot] = tmp;
                    visit(slot + 1);
                    order[slot] = order[j]; order[j] = tmp;
                }
            };
            visit(0);
            best.Trials = trials;
            return best;
        }
    }
}
