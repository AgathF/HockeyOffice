// Standalone visual samples. Compiled with PositionMap.cs only.
// This file has no access to a game, a save or a real player's ID.
using System;
using System.Drawing;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal static class PositionExamples
    {
        internal static readonly string[] Names = {
            "Нападающий", "Защитник", "Универсал", "Вратарь", "Неполный отчёт", "Без выбранного игрока"
        };

        // Six positions, no interpolation. '-' is unknown, 0 is known unavailable.
        internal static readonly string[] Cases = { "312000", "000230", "213120", "000003", "-2-0--", null };

        internal static PositionFit[] Profile(string text)
        {
            if (text==null) return null;
            return Array.ConvertAll(text.ToCharArray(),
                c => c=='-' ? PositionFit.Unknown : (PositionFit)(c-'0'));
        }

        internal static Form Create()
        {
            var form=new Form { Text="HockeyOffice  ·  Примеры позиций", StartPosition=FormStartPosition.CenterScreen,
                AutoScaleMode=AutoScaleMode.None, BackColor=Color.FromArgb(235,241,245) };
            float scale;
            using (var g=form.CreateGraphics()) scale=g.DpiX/96f;
            var grid=new TableLayoutPanel { Dock=DockStyle.Fill, RowCount=3, ColumnCount=2, Padding=new Padding(8) };
            for (int i=0;i<2;i++) grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
            for (int i=0;i<3;i++) grid.RowStyles.Add(new RowStyle(SizeType.Percent,100f/3));
            for(int i=0;i<Cases.Length;i++)
            {
                var cell=new Panel { Dock=DockStyle.Fill, BackColor=Color.White,
                    Margin=new Padding(5), Padding=new Padding(10,4,10,9) };
                var title=new Label { Text=Names[i], Font=new Font("Segoe UI",11f,FontStyle.Bold),
                    ForeColor=Color.FromArgb(26,43,61), Dock=DockStyle.Top, Height=(int)(30*scale),
                    TextAlign=ContentAlignment.MiddleLeft, Padding=new Padding(3,0,0,0) };
                var map=new PositionMap { Dock=DockStyle.Fill };
                if (Cases[i]!=null) map.SetProfile(Profile(Cases[i]));
                cell.Controls.Add(map);
                cell.Controls.Add(title);
                grid.Controls.Add(cell,i%2,i/2);
            }
            var head=new Label { Text="Позиции на льду    /    Вымышленные профили", BackColor=Color.FromArgb(26,43,61),
                ForeColor=Color.White, Dock=DockStyle.Top, Height=(int)(48*scale),
                TextAlign=ContentAlignment.MiddleLeft, Font=new Font("Segoe UI",13f,FontStyle.Bold), Padding=new Padding(18,0,0,0) };
            form.Controls.Add(grid);
            form.Controls.Add(head);
            form.ClientSize=new Size((int)(920*scale),(int)(770*scale));
            form.MinimumSize=new Size(740,650);
            return form;
        }

        [STAThread] public static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using (var f=Create()) Application.Run(f);
        }
    }
}
