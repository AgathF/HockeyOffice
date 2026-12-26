using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal partial class Office
    {
        void ConfirmHire232(IWin32Window owner,StaffCandidate p,StaffContract source,decimal salary,int fee,Action<string> finish)
        {
            var key=ClubBoard23.StaffKey231(game,p,source);
            if(!StaffPay30.Grid(salary,game.Club)){finish("Проверьте шаг оклада.");return;}
            var order=Order.ClubLocal231(game,key,(int)salary,fee,StaffPay30.Digit(salary));
            var quote=ClubBoard23.Decision232(game.Local232(),key,order.ClubFields231(),false);
            if(!quote.Ok){finish(quote.Text);return;}
            var text=quote.Text+"\r\n\r\nВсего со счёта клуба будет списано "+ClubMoney86.Cash(game.Club,quote.Cost)+". Подписать договор?";
            Desk14.Ask(owner,"Назначение в штаб",text,()=>finish(Decide231(order)),()=>{
                var update=ClubBoard23.Decision232(game.Local232(),key,order.ClubFields231(),false);
                return update.Ok && update.Cost==quote.Cost && update.Text==quote.Text;
            });
        }

        void OpenClub232(string section)
        {
            if(game==null || game.Room!=null)return;
            var window=new ClubWindow232(game,section,action=>Change(action)){Font=Font};
            window.Panel232.EditLocal14=EditClub14;
            ShowDesk(window,window.Reload232);
        }

        readonly System.Collections.Generic.Dictionary<string,int> edits14=new System.Collections.Generic.Dictionary<string,int>();

        void EditClub14(ClubPage23 page,ClubRow23 row,string search)
        {
            string key=row.Key;
            int Version()=>edits14.TryGetValue(key,out var n)?n:0;
            int start=Version();
            var form=new ClubEdit23(row);
            var current=Current14(()=>start==Version());
            ClubRow23 Read()=>ClubBoard23.Read232(game.Local232(),page.Section,page.Year,search,page.Offset)?.Rows.FirstOrDefault(x=>x.Key==key);
            bool same(ClubRow23 next)=>next!=null && next.Submit==row.Submit && next.Cells.SequenceEqual(row.Cells)
                && next.Info==row.Info && next.Fields.Length==row.Fields.Length &&
                next.Fields.Select((x,i)=>{
                    var y=row.Fields[i];
                    return x.Label==y.Label && x.Tenths30==y.Tenths30 && x.Min==y.Min && x.Max==y.Max && x.Value==y.Value &&
                        (x.Options??new string[0]).SequenceEqual(y.Options??new string[0]);
                }).All(x=>x);
            void Review()
            {
                var next=current()?Read():null;
                if(!same(next))form.Stale14(next);
            }
            form.Accepted14=()=>{
                bool preview=key.StartsWith("quote/");
                if(!preview && !Writable14())return;
                var next=current()?Read():null;
                if(!same(next)){form.Stale14(next);return;}
                int[] values=form.Values();
                if(preview)
                {
                    var report=ClubBoard23.Quote232(game.Local232(),key.Substring(6),values);
                    Desk14.Note(this,report.Text,"Пробный расчёт");
                    return;
                }
                var order=Order.ClubLocal231(game,key,values);
                var result=Decision231.Local(game,order);
                if(!result.Ok || result.Repeat){Desk14.Note(this,DeskCommands231.Notice(result));return;}
                edits14[key]=start+1;
                form.Close();
                Change(()=>result.Text);
            };
            ShowDesk(form,Review);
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

        internal void Reload232()
        {
            Panel232.Seasons(game.SeasonYear);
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
