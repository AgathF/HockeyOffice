using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
	internal sealed class MatchReportBox : RichTextBox
	{
		private string previous;

		public MatchReportBox()
		{
			Dock = DockStyle.Fill;
			base.ReadOnly = true;
			BackColor = Color.White;
			base.DetectUrls = false;
		}

		internal void Display(string value, bool follow)
		{
			if (previous == value)
			{
				return;
			}
			previous = value;
			string[] source = value.Replace("\r\n", "\n").Split('\n');
			Text = string.Join("\n", source.Select((string line) => (!PeriodGame.GoalEvent(line)) ? line : ("ГОЛ   " + line)));
			SelectAll();
			base.SelectionFont = Font;
			base.SelectionColor = ForeColor;
			base.SelectionBackColor = BackColor;
			int num = 0;
			using (Font selectionFont = new Font(Font, FontStyle.Bold))
			{
				string[] lines = base.Lines;
				foreach (string text in lines)
				{
					bool flag = text.StartsWith("ГОЛ   ") || text.EndsWith(" · гол") || text.StartsWith("Решающий буллит");
					bool flag2 = text.Contains("   Опасный бросок ·");
					if (flag || flag2)
					{
						Select(num, text.Length);
						base.SelectionFont = selectionFont;
						base.SelectionColor = (flag ? Color.DarkGreen : Color.SaddleBrown);
						base.SelectionBackColor = (flag ? Color.Honeydew : Color.Cornsilk);
					}
					num += text.Length + 1;
				}
			}
			Select(follow ? TextLength : 0, 0);
			ScrollToCaret();
		}
	}
}
