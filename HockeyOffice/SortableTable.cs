using System;
using System.Collections;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace HockeyOffice
{
	internal class SortableTable : ListView, IComparer
	{
		private static readonly CultureInfo Russian = CultureInfo.GetCultureInfo("ru-RU");

		private static readonly Regex Parts = new Regex("[+-]?\\d+(?:[,.]\\d+)?|[^\\d]+", RegexOptions.Compiled);

		private static readonly string[] Positions = new string[3] { "Вратарь", "Защитник", "Нападающий" };

		private int column = -1;

		private int direction = 1;

		private string caption;
        internal int Sorted14=>column;
        internal bool Descending14=>direction<0;

		protected override void OnColumnClick(ColumnClickEventArgs e)
		{
			SortColumn(e.Column);
			base.OnColumnClick(e);
		}

		internal void SortColumn(int index)
		{
			if (column >= 0)
			{
				base.Columns[column].Text = caption;
			}
			direction = ((column != index) ? 1 : (-direction));
			column = index;
			caption = base.Columns[index].Text;
			base.Columns[index].Text = caption + ((direction > 0) ? " ▲" : " ▼");
			base.ListViewItemSorter = this;
			Sort();
		}

		internal void ClearSort()
		{
			if (column >= 0)
			{
				base.Columns[column].Text = caption;
			}
			column = -1;
			base.ListViewItemSorter = null;
		}

        internal const string Pay14 = "Оклад / потолок НХЛ";
        internal void Caption14(int index,string label)
        {
            if(column==index)caption=label;
            Columns[index].Text=label+(column!=index?"":direction>0?" ▲":" ▼");
        }

        internal static int ComparePay14(string a,string b)
        {
            // Both bounds in millions of RUB at the game's fixed 100 RUB/USD.
            decimal Bound(string text,bool high)
            {
                if(string.IsNullOrEmpty(text) || text=="—")return -1;
                string[] parts=text.Split(' ')[0].Split('–');
                decimal n;
                return decimal.TryParse(parts[high?parts.Length-1:0].Replace(',','.'),NumberStyles.Number,
                    CultureInfo.InvariantCulture,out n)?n*(text.EndsWith("USD",StringComparison.Ordinal)?100:1):-1;
            }
            int result=Bound(a,false).CompareTo(Bound(b,false));
            return result!=0?result:Bound(a,true).CompareTo(Bound(b,true));
        }

		private static string SurnameFirst(string name)
		{
			int num = name.LastIndexOf(' ');
			if (num >= 0)
			{
				return name.Substring(num + 1) + " " + name.Substring(0, num);
			}
			return name;
		}

		private static int Natural(string a, string b)
		{
			MatchCollection matchCollection = Parts.Matches(a);
			MatchCollection matchCollection2 = Parts.Matches(b);
			for (int i = 0; i < Math.Min(matchCollection.Count, matchCollection2.Count); i++)
			{
				string value = matchCollection[i].Value;
				string value2 = matchCollection2[i].Value;
				double result;
				double result2;
				int num = ((double.TryParse(value.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out result) && double.TryParse(value2.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out result2)) ? result.CompareTo(result2) : Russian.CompareInfo.Compare(value, value2, CompareOptions.IgnoreCase));
				if (num != 0)
				{
					return num;
				}
			}
			return matchCollection.Count.CompareTo(matchCollection2.Count);
		}

		public int Compare(object a, object b)
		{
			ListViewItem listViewItem = (ListViewItem)a;
			ListViewItem listViewItem2 = (ListViewItem)b;
			string text = listViewItem.SubItems[column].Text;
			string text2 = listViewItem2.SubItems[column].Text;
			if (caption == Pay14)return direction * ComparePay14(text,text2);
			if (caption == "Контракт до")
			{
				text = text.TrimStart('≈', ' ');
				text2 = text2.TrimStart('≈', ' ');
			}
			if (caption == "Амплуа" || caption == "Позиция")
			{
				if (text.StartsWith("Л · ")) text = text.Substring(4);
				if (text2.StartsWith("Л · ")) text2 = text2.Substring(4);
				return direction * Array.IndexOf(Positions, text).CompareTo(Array.IndexOf(Positions, text2));
			}
			if (caption == "Хоккеист")
			{
				text = SurnameFirst(text);
				text2 = SurnameFirst(text2);
			}
			if (caption == "Дата" && listViewItem.Tag is ClubMessage && listViewItem2.Tag is ClubMessage)
			{
				return direction * ((ClubMessage)listViewItem.Tag).Day.CompareTo(((ClubMessage)listViewItem2.Tag).Day);
			}
			DateTime result;
			DateTime result2;
			if (DateTime.TryParseExact(text, new string[3] { "dd.MM.yyyy", "dd.MM", "dd.MM.yyyy HH:mm" }, Russian, DateTimeStyles.None, out result) && DateTime.TryParseExact(text2, new string[3] { "dd.MM.yyyy", "dd.MM", "dd.MM.yyyy HH:mm" }, Russian, DateTimeStyles.None, out result2))
			{
				return direction * result.CompareTo(result2);
			}
			int num = Natural(text, text2);
			return direction * ((num == 0) ? Russian.CompareInfo.Compare(listViewItem.Text, listViewItem2.Text, CompareOptions.IgnoreCase) : num);
		}
	}
}
