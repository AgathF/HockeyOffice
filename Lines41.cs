using System;
using System.Linq;

namespace HockeyOffice
{
    // One independent discussion for each position. Stored IDs keep plans stable on reload.
    public sealed class LineAgreement
    {
        public int Club, Number, Until, Priority;
        public string Coach, Decision;
        public string[] Ids;
        public bool Accepted;
    }

    public partial class Career
    {
        public LineAgreement ForwardLine, DefencePair;

        internal LineAgreement CurrentAgreement(bool defence)
        {
            var a = defence ? DefencePair : ForwardLine;
            return a != null && a.Club == Club && Day < a.Until && a.Coach == HeadName(Club) ? a : null;
        }

        private void ForgetCombination(Player p)
        {
            if (ForwardLine != null && ForwardLine.Ids != null && ForwardLine.Ids.Contains(p.Id)) ForwardLine = null;
            if (DefencePair != null && DefencePair.Ids != null && DefencePair.Ids.Contains(p.Id)) DefencePair = null;
        }

        internal string WithdrawLine(bool defence)
        {
            var a = CurrentAgreement(defence);
            if (a == null || !a.Accepted) return "Действующей договорённости нет.";
            if (defence) DefencePair = null;
            else ForwardLine = null;
            return "Тренер снова подбирает сочетания самостоятельно.";
        }

        internal static string CombinationName(bool defence, int number)
        {
            return (defence ? "Пара " : "Тройка ") + number;
        }

        // Start from a legal match-day roster. Move a group atomically, filling the vacated
        // places with displaced players. Do not silently drop a player to meet a limit.
        private string FitCombination(MatchSelection selected, bool defence, LineAgreement proposal, out Player[] next)
        {
            next = null;
            int width = defence ? 2 : 3;
            int first = (proposal.Number - 1) * width;
            if (proposal.Number < 1 || proposal.Number > (defence ? 3 : 4)) return "Проверьте номер сочетания.";
            if (proposal.Ids == null || proposal.Ids.Length != width || proposal.Ids.Any(string.IsNullOrEmpty))
                return defence ? "Нужны два защитника." : "Нужны три нападающих.";
            if (proposal.Ids.Distinct().Count() != width) return "Каждую роль должен занимать отдельный игрок.";
            var wanted = proposal.Ids.Select(id => Players.Find(p => p.Id == id && p.Team == Club && !p.Retired && !p.InSystem)).ToArray();
            if (wanted.Any(p => p == null)) return "Кто-то из выбранных игроков выбыл из основного состава.";
            if(World73 && !Nhl82.Is(Club) && wanted.Any(p=>!Available15(p) || Lower7(Club) && !Eligible73(Club).Contains(p)))
                return "Проверьте допуск к ближайшей игре и лимиты заявки.";
            if (wanted.Any(p => p.Position != (defence ? "Защитник" : "Нападающий")))
                return defence ? "В пару входят только защитники." : "В тройку входят только нападающие.";
            var injured = wanted.FirstOrDefault(p => p.ReturnDay > Day);
            if (injured != null) return injured.Name + " · ожидаемый допуск " + Return63(injured) + ".";
            var original = defence ? selected.Defenders : selected.Forwards;
            if (first + width > original.Length) return "Для этого номера не хватает доступных хоккеистов.";
            bool quota = QuotaApplies64(Club);
            var remaining = original.Skip(first).Take(width).Except(wanted).OrderBy(p => quota && CountsAt64(Club,p)).ToArray();
            next = (Player[])original.Clone();
            int spare = 0;
            for (int i = 0; i < original.Length; i++)
            {
                if (i >= first && i < first + width) next[i] = wanted[i - first];
                else if (wanted.Contains(original[i])) next[i] = remaining[spare++];
            }
            var roster = selected.Keepers.Concat(defence ? selected.Forwards : selected.Defenders).Concat(next).ToArray();
            if (roster.Select(ForeignQuota.Key).Distinct().Count() != roster.Length) return "Хоккеист уже есть в заявке.";
            if (World73 && Khl7().Contains(Club)) return KhlSheet9(Club,roster);
            if (quota && roster.Count(p=>CountsAt64(Club,p)) > ForeignQuota.Limit) return "В заявке окажется больше пяти легионеров. Замените одного из них.";
            return null;
        }

        private void ApplyCombination(MatchSelection selected, bool defence, LineAgreement a)
        {
            Player[] next;
            if (a == null || !a.Accepted || FitCombination(selected, defence, a, out next) != null) return;
            if (defence) selected.Defenders = next;
            else selected.Forwards = next;
        }

        private MatchSelection PlannedSquad41(int team, MatchSelection selected,int style)
        {
            if (!CompareOnly418)
            {
                ArrangeGroups418(team,selected.Forwards,3,style);
                ArrangeGroups418(team,selected.Defenders,2,style);
            }
            if (team != Club || (ForwardLine == null && DefencePair == null)) return selected;
            var attack = CurrentAgreement(false);
            var defence = CurrentAgreement(true);
            // Earlier acceptances are protected if a later roster change consumes an import slot.
            bool defenceFirst = defence != null && attack != null && defence.Priority < attack.Priority;
            ApplyCombination(selected, defenceFirst, defenceFirst ? defence : attack);
            ApplyCombination(selected, !defenceFirst, defenceFirst ? attack : defence);
            return selected;
        }

        // Choose lanes inside each legal line. No additional invitations, no quota changes.
        private void ArrangeGroups418(int team,Player[] players,int width,int style)
        {
            for(int start=0;start+width<=players.Length;start+=width)
            {
                var original=players.Skip(start).Take(width).ToArray();
                var marks=new double[width,width];
                var plan=EvenPlan42(original,style,start/width+1);
                for(int i=0;i<width;i++)
                {
                    var p=original[i];
                    var fit=new EpisodeSkills32(p.Profile31,PublicPositions32.Hand(this,p),PublicPositions32.Recorded(this,p));
                    for(int j=0;j<width;j++)
                    {
                        int slot=width==3?j:j+3;
                        string job=Assignment(HeadProfile(team),p.Position,start+j);
                        double wall=fit.Wall(0,slot==0 || slot==3?4:slot==1?14:24);
                        marks[i,j]=JobSkill(p,job)+5*fit.Familiarity(slot)+
                            (slot==1?.12*(fit.Value("faceoff")-78):wall*(.22*plan.Get(p).Battle+.14*plan.Get(p).Make-.26*plan.Get(p).Shoot));
                    }
                }
                int[][] orders=width==2?new[]{new[]{0,1},new[]{1,0}}:
                    new[]{new[]{0,1,2},new[]{0,2,1},new[]{1,0,2},new[]{1,2,0},new[]{2,0,1},new[]{2,1,0}};
                var best=orders.OrderByDescending(order=>order.Select((i,j)=>marks[i,j]).Sum()).First();
                for(int i=0;i<width;i++) players[start+i]=original[best[i]];
            }
        }

        private double GroupMark(Player[] unit, int index, int size)
        {
            double performance = 0, chemistry = 0;
            bool tactical=!CompareOnly418;
            var coach = HeadCard(Club);
            int pairs = 0;
            for (int i = index; i < index + size; i++)
            {
                Player p = unit[i];
                string job = Assignment(HeadProfile(Club), p.Position, i);
                performance += SelectionBase(p, Club, Style, coach) + (tactical?.32:.5) * JobSkill(p, job);
                if(tactical)
                {
                    var profile=new EpisodeSkills32(p.Profile31,PublicPositions32.Hand(this,p),PublicPositions32.Recorded(this,p));
                    performance+=1.2*profile.Familiarity(i-index+(size==2?3:0));
                }
                for (int j = index; j < i; j++)
                {
                    chemistry += BondLevel(Bond(p.Id, unit[j].Id));
                    pairs++;
                }
            }
            if(!tactical) return performance/size+.085*chemistry/pairs;
            var plan=EvenPlan42(unit.Skip(index).Take(size).ToArray(),Style,index/size+1);
            return performance/size+.085*chemistry/pairs+.18*plan.Grade+.65*plan.Balance+.3*plan.Lane;
        }

        internal string ProposeLine(bool defence, int number, string[] ids)
        {
            var pending = CurrentAgreement(defence);
            if (pending != null) return "Следующий разговор об этом амплуа возможен " + DateOf(pending.Until) + ".";
            var other = CurrentAgreement(!defence);
            var a = new LineAgreement { Club = Club, Coach = HeadName(Club), Number = number,
                Ids = ids == null ? null : ids.ToArray(), Until = Day + 7, Priority = other == null ? 0 : other.Priority + 1 };
            MatchSelection selected = ClubSelection();
            Player[] next;
            string error = FitCombination(selected, defence, a, out next);
            if (error != null) return error;
            var original = defence ? selected.Defenders : selected.Forwards;
            int width = defence ? 2 : 3, start = (number - 1) * width;
            double deficit = GroupMark(original, start, width) - GroupMark(next, start, width);
            // Do not reward moving the entire first line to the fourth just to beat a weak benchmark.
            double lostElsewhere = 0;
            for (int i = 0; i + width <= original.Length; i += width)
            {
                if (i == start) continue;
                lostElsewhere += Math.Max(0, GroupMark(original, i, width) - GroupMark(next, i, width)) *
                    (i < start ? .85 : .30);
            }
            double tolerance = 3.2 + (HeadDialogue(Club) - 50) * .085 + .6 * (number - 1);
            a.Accepted = Math.Max(0, deficit) + lostElsewhere <= tolerance;
            string group = CombinationName(defence, number);
            if (a.Accepted)
            {
                a.Decision = group + " · " + string.Join(", ", next.Skip(start).Take(width).Select(p => p.Name)) +
                    ". Тренер согласен до " + DateOf(a.Until) + ".";
            }
            else
            {
                a.Decision = a.Coach + " отклонил предложение. " +
                    (lostElsewhere > deficit ? "Слишком ослабнут другие сочетания." :
                        "Нынешний состав лучше подходит по ролям, форме и сыгранности.") +
                    " Новый разговор " + DateOf(a.Until) + ".";
            }
            if (defence) DefencePair = a;
            else ForwardLine = a;
            Log(group + " · обсуждение с тренером. " + a.Decision);
            return a.Decision;
        }

        internal string LineStatus(bool defence, MatchSelection selected)
        {
            var a = CurrentAgreement(defence);
            if (a == null) return "";
            if (!a.Accepted) return a.Decision;
            int width = defence ? 2 : 3;
            var list = defence ? selected.Defenders : selected.Forwards;
            if (a.Ids != null && list.Skip((a.Number - 1) * width).Take(width).Select(p => p.Id).SequenceEqual(a.Ids))
                return a.Decision;
            Player[] next;
            string why = FitCombination(selected, defence, a, out next);
            return CombinationName(defence, a.Number) + " временно изменена. " + (why ?? "Проверьте доступность игроков.");
        }

        // A plan stores club-relative lanes, never pixels. Arrange numbers the
        // small-Y lane first for BOTH teams. Only visitors attack towards -X.
        // Leave the order used to build the roster, special units and stats intact.
        private void OrientAgreements32(PeriodGame match)
        {
            if (CompareOnly418) return;
            foreach(bool defence in new[]{false,true})
            {
                int width=defence?2:3;
                var group=match.Squad.Where(p=>p.Side==1 && !p.Goalie && p.Defender==defence).ToArray();
                for(int i=0;i+width<=group.Length;i+=width)
                {
                    group[i].Order=i+width-1;
                    group[i+width-1].Order=i;
                }
            }
        }

        internal string CheckDraft32(MatchSelection selected, bool defence, int number, string[] ids)
        {
            Player[] unused;
            return FitCombination(selected, defence, new LineAgreement { Number = number, Ids = ids }, out unused);
        }

        // Reuse the coach's role weights on visible bands only. Twice the midpoint
        // keeps the half-points. Quantize the weighted sum to avoid floating ties.
        internal int VisibleJob32(Player p, string job)
        {
            if (p.Team != Club) throw new ArgumentException("Нужен игрок своего клуба.");
            int span = SkillSpan(p);
            int[] visible = p.Attributes.Select(v => Low(v, span) + High(v, span)).ToArray();
            return (int)Math.Round(10 * JobSkill(visible, job));
        }
    }

    internal partial class Office
    {
        private void OpenCombination(bool defence)
        {
            string title = defence ? "Предложить пару" : "Предложить тройку";
            if (FocusDesk(title)) return;
            var editor = new LineEditor32(game, defence, title, normalFont ?? Font,
                SelectedFrom(lines), action => Change(action), (p, owner) => OpenProfile(p, owner));
            editor.PlayerMenu42=(view,point,id)=>ShowActions42(view,point,id);
            editor.Tactical42=p=>OpenTactics42(p);
            ShowDesk(editor, () => {
                if (editor.Career == game && editor.Club == game.Club) editor.Reload();
                else editor.Close();
            });
        }
    }
}
