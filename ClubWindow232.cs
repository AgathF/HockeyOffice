using System;
using System.Drawing;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal partial class Office
    {
        string ConfirmHire232(IWin32Window owner,StaffCandidate p,StaffContract source,int salary,int fee)
        {
            var key=ClubBoard23.StaffKey231(game,p,source);
            var order=Order.ClubLocal231(game,key,salary,fee);
            var quote=ClubBoard23.Decision232(game.Local232(),key,order.ClubFields231(),false);
            if(!quote.Ok)return quote.Text;
            var text=quote.Text+"\r\n\r\nВсего со счёта клуба будет списано "+ClubMoney86.Cash(game.Club,quote.Cost)+". Подписать договор?";
            if(MessageBox.Show(owner,text,"Назначение в штаб",MessageBoxButtons.YesNo,
                MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)
                return "Назначение отменено.";
            return Decide231(order);
        }

        void OpenClub232(string section)
        {
            if(game==null || game.Room!=null)return;
            using(var window=new ClubWindow232(game,section,action=>Change(action)))
            {
                window.Font=Font;
                window.ShowDialog(this);
            }
        }
    }

    // Same panel, editor and page models. Local operation has no Session, Query or serialization.
    internal sealed class ClubWindow232 : Form
    {
        internal readonly ClubPanel23 Panel232=new ClubPanel23();
        readonly Career game;
        readonly Action<Func<string>> save;
        readonly Label notice=new Label {Dock=DockStyle.Bottom,Height=34,AutoEllipsis=true,
            TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(8,0,8,0)};
        internal ClubWindow232(Career career,string section,Action<Func<string>> writer)
        {
            game=career;save=writer;
            Text="Мой клуб · "+Hockey.Clubs[game.Club];
            StartPosition=FormStartPosition.CenterParent;
            MinimumSize=new Size(650,460);
            var area=Screen.PrimaryScreen.WorkingArea;
            Size=new Size(Math.Min(area.Width,1080),Math.Min(area.Height,760));
            Controls.Add(Panel232);
            Controls.Add(notice);
            Panel232.Seasons(game.SeasonYear);
            Panel232.SelectSection(section);
            Panel232.RefreshPage=Reload232;
            Panel232.Send=Submit232;
            Reload232();
        }

        void Reload232()
        {
            var view=ClubBoard23.Read232(game.Local232(),Panel232.Section,Panel232.Year,Panel232.Search,Panel232.Offset);
            if(view==null)Panel232.Block();
            else Panel232.Display(view,false);
        }

        void Submit232(ClubPage23 page,ClubRow23 row,int[] values)
        {
            if(page!=Panel232.Current || page.Team!=game.Club || page.Day!=game.Day)
            {
                notice.Text="Обновите условия решения.";Reload232();return;
            }
            var actor=game.Local232();
            if(row.Key.StartsWith("quote/"))
            {
                var report=ClubBoard23.Quote232(actor,row.Key.Substring(6),values);
                if(report.Ok)Panel232.ShowPreview(report.Text);
                else notice.Text=report.Text;
                return;
            }
            var result=Decision231.Local(game,Order.ClubLocal231(game,row.Key,values));
            if(result.Ok)save(()=>result.Text);
            notice.ForeColor=result.Ok?Color.DarkGreen:Color.Firebrick;
            notice.Text=result.Text;
            Reload232();
        }
    }
}
