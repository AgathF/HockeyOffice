using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
	internal sealed class ScoringTable : UserControl
	{
		private readonly DataGridView table = new DataGridView
		{
			Dock = DockStyle.Fill,
			ReadOnly = true,
			AllowUserToAddRows = false,
			AllowUserToDeleteRows = false,
			AllowUserToResizeRows = false,
			RowHeadersVisible = false,
			MultiSelect = false,
			SelectionMode = DataGridViewSelectionMode.FullRowSelect,
			BackgroundColor = Color.White,
			BorderStyle = BorderStyle.None,
			CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal
		};

		private readonly ComboBox position = Filter("Все полевые", "Нападающие", "Защитники", "Вратари");

		private readonly ComboBox phase = Filter("Регулярный чемпионат", "Плей-офф");

		private readonly ComboBox club = Filter(new string[1] { "Все клубы" }.Concat(Hockey.OpeningClubs).ToArray());

		private IEnumerable<PeriodGame> season;

		private static ComboBox Filter(params string[] values)
		{
			ComboBox comboBox = new ComboBox();
			comboBox.DropDownStyle = ComboBoxStyle.DropDownList;
			comboBox.Width = 194;
			ComboBox comboBox2 = comboBox;
			comboBox2.Items.AddRange(values);
			comboBox2.SelectedIndex = 0;
			return comboBox2;
		}

		internal ScoringTable()
		{
			Dock = DockStyle.Fill;
			FlowLayoutPanel flowLayoutPanel = new FlowLayoutPanel
			{
				Dock = DockStyle.Top,
				AutoSize = true
			};
			ComboBox[] array = new ComboBox[3] { phase, position, club };
			foreach (ComboBox comboBox in array)
			{
				flowLayoutPanel.Controls.Add(comboBox);
				comboBox.SelectedIndexChanged += delegate
				{
					DrawRows();
				};
			}
			base.Controls.Add(table);
			base.Controls.Add(flowLayoutPanel);
		}

		internal void ShowSeason(IEnumerable<PeriodGame> matches,int[] teams=null)
		{
			if(teams!=null && !club.Items.Cast<string>().Skip(1).SequenceEqual(teams.Select(t=>Hockey.Clubs[t])))
            {
                string chosen=club.Text;
                season=null;
                club.Items.Clear();club.Items.Add("Все клубы");
                club.Items.AddRange(teams.Select(t=>Hockey.Clubs[t]).ToArray());
                club.SelectedIndex=System.Math.Max(0,club.Items.IndexOf(chosen));
            }
            season = matches;
			DrawRows();
		}

		private void DrawRows()
		{
			if (season == null)
			{
				return;
			}
			bool goalie = position.SelectedIndex == 3;
			var enumerable = from x in season.Where((PeriodGame m) => m.Period == 3 && !m.Forfeit && ((phase.SelectedIndex != 0) ? (m.Stage >= 2) : (m.Stage == 1))).SelectMany((PeriodGame m) => from p in m.Squad
					where p.Played && p.Goalie == goalie && (club.SelectedIndex == 0 || Hockey.Clubs[m.TeamAt(p.Side)] == club.Text) && (position.SelectedIndex != 1 || !p.Defender) && (position.SelectedIndex != 2 || p.Defender)
					select new
					{
						Player = p,
						Team = m.TeamAt(p.Side)
					})
				group x by x.Player.Id;
			table.SuspendLayout();
			try
			{
				table.Rows.Clear();
				table.Columns.Clear();
				string[] array = (goalie ? new string[9] { "Вратарь", "Клуб", "И", "Броски", "Сейвы", "Проп.", "%ОБ", "КН", "Мин" } : new string[9] { "Игрок", "Клуб", "И", "Г", "П", "О", "Броски", "Штр", "Мин" });
				for (int num = 0; num < array.Length; num++)
				{
					DataGridViewTextBoxColumn dataGridViewTextBoxColumn = new DataGridViewTextBoxColumn();
					dataGridViewTextBoxColumn.HeaderText = array[num];
					int width;
					switch (num)
					{
					default:
						width = 65;
						break;
					case 1:
						width = 160;
						break;
					case 0:
						width = 185;
						break;
					}
					dataGridViewTextBoxColumn.Width = width;
					dataGridViewTextBoxColumn.SortMode = DataGridViewColumnSortMode.Automatic;
					DataGridViewTextBoxColumn dataGridViewTextBoxColumn2 = dataGridViewTextBoxColumn;
					if (num >= 2)
					{
						dataGridViewTextBoxColumn2.ValueType = typeof(double);
						dataGridViewTextBoxColumn2.DefaultCellStyle.Format = ((goalie && (num == 6 || num == 7)) ? "F2" : "F0");
					}
					dataGridViewTextBoxColumn2.DefaultCellStyle.NullValue = "—";
					table.Columns.Add(dataGridViewTextBoxColumn2);
				}
				foreach (var item in enumerable)
				{
					MatchPlayer[] array2 = item.Select(x => x.Player).ToArray();
					string text = string.Join(", ", item.Select(x => Hockey.Clubs[x.Team]).Distinct());
					double num2 = array2.Sum((MatchPlayer x) => x.IceSeconds);
					if (goalie)
					{
						double num3 = array2.Sum((MatchPlayer x) => x.Saves);
						double num4 = array2.Sum((MatchPlayer x) => x.Against);
						double num5 = num3 + num4;
						table.Rows[table.Rows.Add(array2[0].Name, text, (double)array2.Length, num5, num3, num4, (num5 > 0.0) ? ((object)(100.0 * num3 / num5)) : null, (num2 > 0.0) ? ((object)(3600.0 * num4 / num2)) : null, num2 / 60.0)].Tag=array2[0];
						continue;
					}
					double num6 = array2.Sum((MatchPlayer x) => x.Goals);
					double num7 = array2.Sum((MatchPlayer x) => x.Assists);
					table.Rows[table.Rows.Add(array2[0].Name, text, (double)array2.Length, num6, num7, num6 + num7, (double)array2.Sum((MatchPlayer x) => x.Shots), (double)array2.Sum((MatchPlayer x) => x.Minutes), num2 / 60.0)].Tag=array2[0];
				}
				table.Sort(table.Columns[goalie ? 6 : 5], ListSortDirection.Descending);
				table.ClearSelection();
			}
			finally
			{
				table.ResumeLayout(true);
			}
		}
	}
}
