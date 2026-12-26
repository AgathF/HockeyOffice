using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal partial class Office
    {
        // The schedule and navigation remain reachable when the page itself needs scrolling.
        readonly Panel pinned21=new Panel { Dock=DockStyle.Top,AutoScroll=true,Height=126 };
        readonly Panel menu21=new Panel { Size=new Size(1040,126) };
        readonly Dictionary<Control,Rectangle> menuBounds21=new Dictionary<Control,Rectangle>();
        Font menuFont21,dateFont21;
        readonly CheckBox healthy21=new CheckBox { Text="Без травм",AccessibleName="Показать игроков без травм" };
        int pending21;

        void BindMenu21()
        {
            foreach(var c in Descendants14(menu21))menuBounds21.Add(c,c.Bounds);
            TermHelp21.Mark(finances,"Лимит ограничивает зарплаты. Бюджет показывает остаток на счёте клуба. Доступную сумму смотрите в «Экономика» → «Бюджет».",true);
            zoom.AccessibleName="Масштаб страниц офиса";
            club.AccessibleName="Выбрать клуб";
            nextFixture.ForeColor=ClubUi.Ink;
            nextFixture.UseMnemonic=false;
            advanceDay.BackColor=ClubUi.Mint;
        }

        void SizeMenu21(float dpi,float scale)
        {
            // Reserve enough room for dates and both lines of the budget on a laptop.
            int width=Math.Max(900,ClientSize.Width);
            float factor=Math.Min(scale,width/1010f);
            menu21.SuspendLayout();
            try
            {
                menu21.Size=new Size(width,(int)Math.Ceiling(126*factor));
                pinned21.Height=menu21.Height+(width>ClientSize.Width?SystemInformation.HorizontalScrollBarHeight:0);
                float points=10f*factor/dpi;
                if(menuFont21==null || Math.Abs(points-menuFont21.Size)>.01f)
                {
                    var previous=menuFont21;
                    var date=dateFont21;
                    menu21.Font=menuFont21=new Font("Segoe UI",points);
                    header.Font=dateFont21=new Font("Segoe UI",points*1.35f,FontStyle.Bold);
                    // Keep the tab strip legible and within reach when just the page is magnified.
                    pages.Font=menuFont21;
                    previous?.Dispose();
                    date?.Dispose();
                }
                foreach(var pair in menuBounds21)
                {
                    var r=pair.Value;
                    pair.Key.SetBounds((int)Math.Round(r.X*width/1040.0),(int)Math.Round(r.Y*factor),
                        (int)Math.Round(r.Width*width/1040.0),(int)Math.Round(r.Height*factor));
                }
            }
            finally {menu21.ResumeLayout();}
        }

        void InboxButton21(int unread)
        {
            RefreshHomeMail28(unread);
            decisions.Text=pending21>0?"Решений ждут · "+pending21:
                unread>0?"Новые письма · "+unread:"Входящие · всё прочитано";
            decisions.BackColor=pending21>0?Color.FromArgb(153,68,17):blue;
        }

        void BudgetOverview21(FlowLayoutPanel panel,int team,int width)
        {
            var account=game.Accounts[team];
            long available=game.Available14(team);
            long reserve=(long)game.Reserve(team)*1000000L;
            long margin=available-reserve;
            void Row(string text,string hint)
            {
                var label=Line(text,width);
                TermHelp21.Mark(label,hint);
                panel.Controls.Add(label);
            }
            Row("Бюджет   "+Rubles(game.Money(team))+"     ·     Кредит к возврату   "+Rubles(account.Debt),
                "Бюджет — текущий остаток на счёте клуба. Кредит возвращается по графику, а не весь сразу.");
            if(game.Active65)
                panel.Controls.Add(Line("Уже обещано фарм-клубу   "+Rubles(game.Reserved14(team))+
                    "     ·     Долг игрокам   "+Rubles(account.Unpaid73),width));
            Row("Доступно до резерва   "+Rubles(available)+"     ·     Резерв   "+Rubles(reserve),
                "Резерв — запас на обязательные расходы. У отдельных сделок есть дополнительные ограничения.");
            if(game.Active65 && account.Unpaid73>0)
                panel.Controls.Add(Line("Пока есть долг по зарплате, свободные средства для новых расходов недоступны.",width));
            var amount=Line((margin>=0?"Сверх резерва   ":"До резерва не хватает   ")+Rubles(Math.Abs(margin)),width);
            amount.ForeColor=margin<0?Color.Firebrick:ClubUi.Ink;
            panel.Controls.Add(amount);
        }
    }
}
