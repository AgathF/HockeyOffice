using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
	internal sealed class LeagueStandings : UserControl
	{
		private readonly DataGridView grid = new DataGridView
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
			AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
			CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal
		};

		private readonly RadioButton[] choices;

		private TableRow[] standings;

		internal LeagueStandings()
		{
			Dock = DockStyle.Fill;
			FlowLayoutPanel flowLayoutPanel = new FlowLayoutPanel
			{
				Dock = DockStyle.Top,
				AutoSize = true,
				Padding = new Padding(5)
			};
			choices = new string[3] { "Общая таблица", "Запад", "Восток" }.Select((string t) => new RadioButton
			{
				Text = t,
				AutoSize = true,
				Appearance = Appearance.Button,
				Margin = new Padding(3),
				TextAlign = ContentAlignment.MiddleCenter
			}).ToArray();
			RadioButton[] array = choices;
			foreach (RadioButton button in array)
			{
				flowLayoutPanel.Controls.Add(button);
				RadioButton radioButton = button;
				EventHandler value = delegate
				{
					if (button.Checked)
					{
						Render();
					}
				};
				radioButton.CheckedChanged += value;
			}
			choices[0].Checked = true;
			string[] array2 = new string[10] { "Место", "Клуб", "Конференция", "И", "В", "ВО", "ВБ", "Шайбы", "Очки", "Плей-офф" };
			int[] array3 = new int[10] { 53, 143, 107, 36, 36, 36, 36, 66, 50, 83 };
			for (int num2 = 0; num2 < array2.Length; num2++)
			{
				DataGridViewTextBoxColumn dataGridViewColumn = new DataGridViewTextBoxColumn
				{
					HeaderText = array2[num2],
					FillWeight = array3[num2],
					MinimumWidth = ((num2 == 1) ? 105 : 32),
					SortMode = DataGridViewColumnSortMode.NotSortable
				};
				grid.Columns.Add(dataGridViewColumn);
			}
			grid.GridColor = Color.FromArgb(195, 204, 212);
			grid.RowTemplate.Height = 26;
			Label value2 = new Label
			{
				Dock = DockStyle.Bottom,
				Height = 37,
				Padding = new Padding(5),
				Text = "В плей-офф выходят первые восемь клубов Запада и первые восемь клубов Востока."
			};
			base.Controls.Add(grid);
			base.Controls.Add(flowLayoutPanel);
			base.Controls.Add(value2);
		}

		internal void ShowRows(TableRow[] rows)
		{
			standings = rows;
			Render();
		}

		private void Render()
		{
			if (standings == null)
			{
				return;
			}
			int num = Array.FindIndex(choices, (RadioButton b) => b.Checked);
			bool flag = standings.Any((TableRow r) => r.Played > 0);
			int num2 = 0;
			int num3 = 0;
			grid.Rows.Clear();
			for (int num4 = 0; num4 < standings.Length; num4++)
			{
				TableRow tableRow = standings[num4];
				bool flag2 = Fixture.West.Contains(tableRow.Club);
				int num5 = ((!flag2) ? (++num3) : (++num2));
				if (num != 0 && flag2 != (num == 1))
				{
					continue;
				}
				bool flag3 = num5 <= 8;
				int num6 = grid.Rows.Add(flag ? ((num == 0) ? (num4 + 1) : num5).ToString() : "—", Hockey.Clubs[tableRow.Club], (flag2 ? "Запад" : "Восток") + (flag ? (" · " + num5) : ""), tableRow.Played, tableRow.Wins, tableRow.Overtime, tableRow.Shootouts, tableRow.For + ":" + tableRow.Against, tableRow.Points, (!flag) ? "—" : (flag3 ? "В зоне" : "За чертой"));
				DataGridViewRow dataGridViewRow = grid.Rows[num6];
				if (num != 0 && num6 == 7)
				{
					dataGridViewRow.DividerHeight = 3;
				}
				if (flag)
				{
					dataGridViewRow.DefaultCellStyle.BackColor = (flag3 ? Color.White : Color.FromArgb(250, 234, 228));
					if (num6 > 0 && !object.Equals(grid.Rows[num6 - 1].Cells[9].Value, dataGridViewRow.Cells[9].Value))
					{
						grid.Rows[num6 - 1].DividerHeight = 3;
					}
				}
			}
			grid.ClearSelection();
		}
	}
}
