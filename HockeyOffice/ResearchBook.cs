using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace HockeyOffice
{
	internal class ResearchBook : Form
	{
		public ResearchBook(string path)
		{
			ResearchData data = new JavaScriptSerializer().Deserialize<ResearchData>(File.ReadAllText(path));
			Text = "База КХЛ · реконструкция на 1 августа 2026";
			Font = new Font("Segoe UI", 10f);
			base.ClientSize = new Size(870, 530);
			base.StartPosition = FormStartPosition.CenterParent;
			ComboBox filter = new ComboBox
			{
				DropDownStyle = ComboBoxStyle.DropDownList,
				Width = 195
			};
			filter.Items.Add("Все клубы");
			filter.Items.AddRange((from x in data.roster.Select((ResearchPlayer p) => p.club).Distinct()
				orderby x
				select x).ToArray());
			filter.Items.AddRange(new string[3] { "Свободные агенты", "Расторжения 30–31 июля", "НСА на 1 июня" });
			filter.SelectedIndex = 0;
			TextBox name = new TextBox
			{
				Width = 180
			};
			FlowLayoutPanel flowLayoutPanel = new FlowLayoutPanel
			{
				Dock = DockStyle.Top,
				Height = 48,
				Padding = new Padding(6)
			};
			flowLayoutPanel.Controls.Add(filter);
			flowLayoutPanel.Controls.Add(new Label
			{
				Text = "Поиск по имени",
				AutoSize = true
			});
			flowLayoutPanel.Controls.Add(name);
			Label stats = new Label
			{
				Dock = DockStyle.Bottom,
				Height = 62,
				Padding = new Padding(6)
			};
			SortableTable list = new SortableTable
			{
				View = View.Details,
				Dock = DockStyle.Fill,
				FullRowSelect = true
			};
			list.Columns.Add("Хоккеист", 180);
			list.Columns.Add("Клуб", 145);
			list.Columns.Add("Амплуа", 105);
			list.Columns.Add("млн ₽/сезон", 110);
			list.Columns.Add("Основание", 275);
			Action render = delegate
			{
				bool free = filter.Text == "Свободные агенты";
				bool released = filter.Text == "Расторжения 30–31 июля";
				bool june = filter.Text == "НСА на 1 июня";
				ResearchPlayer[] array = (from p in free ? data.freeAgentReview : (released ? data.recentReleases : (june ? data.juneUfaReference : data.roster))
					where (free || released || june || filter.SelectedIndex == 0 || filter.Text == p.club) && (p.name ?? p.fullName).IndexOf(name.Text.Trim(), StringComparison.CurrentCultureIgnoreCase) >= 0
					orderby p.name ?? p.fullName
					select p).ToArray();
				list.BeginUpdate();
				list.Items.Clear();
				ResearchPlayer[] array2 = array;
				foreach (ResearchPlayer researchPlayer in array2)
				{
					string text = (june ? researchPlayer.noteAugust : (free ? "Обзор от 02.08" : (released ? "Ушёл из клуба, права уточняются" : ((researchPlayer.status == "tryout") ? "Просмотр" : ((researchPlayer.status == "documented_contract") ? "Сообщение о контракте" : ((researchPlayer.status == "check_rights") ? "Права требуют сверки" : "Июльская сводка, требует сверки"))))));
					SalaryReference salaryReference = researchPlayer.salaryReference;
					list.Items.Add(new ListViewItem(new string[5]
					{
						researchPlayer.name ?? researchPlayer.fullName,
						researchPlayer.club ?? researchPlayer.formerClub ?? "—",
						researchPlayer.position ?? "—",
						(salaryReference == null) ? "—" : (salaryReference.millionRubPerSeason + (salaryReference.verifiedForStart ? "" : " *")),
						text
					}));
				}
				list.EndUpdate();
				ResearchPlayer[] array3 = array.Where((ResearchPlayer p) => p.salaryReference != null).ToArray();
				stats.Text = "Записей: " + array.Length + ". Зарплата известна по публикациям для " + array3.Length + ((array3.Length > 0) ? (". Среднее по этой выборке: " + array3.Average((ResearchPlayer p) => p.salaryReference.millionRubPerSeason).ToString("F1") + " млн ₽.") : ".") + "\r\n* Сезонная оценка прессы. Применимость к договору на утро 1 августа требует проверки.";
			};
			filter.SelectedIndexChanged += delegate
			{
				render();
			};
			name.TextChanged += delegate
			{
				render();
			};
			base.Controls.Add(list);
			base.Controls.Add(stats);
			base.Controls.Add(flowLayoutPanel);
			render();
		}
	}
}
