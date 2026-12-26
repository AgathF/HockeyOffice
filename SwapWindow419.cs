using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal partial class Office
    {
        private void OpenSingleSwap419(Player target)
        {
            if(target==null || target.Team<0 || target.Team==game.Club)
            {
                reply.Text="Для обмена выберите хоккеиста другого клуба.";
                return;
            }
            int owner=target.Team;
            var own=game.Players.Where(p=>p.Team==game.Club && !p.Relief && !p.Retired && !p.InSystem)
                .OrderBy(p=>p.Position!=target.Position).ThenBy(p=>p.Name).ToArray();
            if(own.Length==0)return;
            var title="Обмен · "+target.Name;
            if(FocusPlayerDesk42(title,target))return;
            var navy=Color.FromArgb(21,51,81);
            var paper=Color.FromArgb(241,246,250);
            var dialog=new Form { Text=title, Tag=target.Id, Font=Font, BackColor=paper, ForeColor=navy,
                MinimumSize=new Size(525,485), ClientSize=new Size(660,500) };
            var grid=new TableLayoutPanel { Dock=DockStyle.Fill, Padding=new Padding(17),
                ColumnCount=2, RowCount=7, BackColor=paper };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,162));
            foreach(int height in new[]{47,27,42,35,0,85,46})
                grid.RowStyles.Add(new RowStyle(height==0?SizeType.Percent:SizeType.Absolute,height==0?100:height));
            dialog.Controls.Add(grid);
            Label TextLine(string text) =>new Label { Text=text, Dock=DockStyle.Fill, TextAlign=ContentAlignment.MiddleLeft };
            void Row(Control control,int row) {grid.Controls.Add(control,0,row);grid.SetColumnSpan(control,2);}
            var headline=TextLine("");
            headline.Font=new Font(Font,FontStyle.Bold);
            Row(headline,0);
            grid.Controls.Add(TextLine("Предложить взамен"),0,1);
            grid.Controls.Add(TextLine("Доплата, млн ₽"),1,1);
            var pick=Choice(own.Select(p=>p.Name+"  ·  "+p.Position+"  /  "+game.Rating36(p)).ToArray());
            pick.Dock=DockStyle.Fill;pick.SelectedIndex=0;
            var cash=Number(0,Math.Max(0,game.Cash[game.Club]));cash.Dock=DockStyle.Fill;
            grid.Controls.Add(pick,0,2);grid.Controls.Add(cash,1,2);
            var contract=TextLine("");Row(contract,3);
            var preview=new TextBox { Dock=DockStyle.Fill, ReadOnly=true, Multiline=true, ScrollBars=ScrollBars.Vertical,
                BackColor=Color.White, ForeColor=navy, BorderStyle=BorderStyle.FixedSingle };
            Row(preview,4);
            var status=new TextBox { Dock=DockStyle.Fill, ReadOnly=true, Multiline=true, ScrollBars=ScrollBars.Vertical,
                BackColor=paper, ForeColor=Color.FromArgb(125,59,12), BorderStyle=BorderStyle.None };
            Row(status,5);
            var submit=new Button { Text="Отправить предложение", Dock=DockStyle.Fill, BackColor=Color.FromArgb(13,86,127),
                ForeColor=Color.White, FlatStyle=FlatStyle.Flat };
            var close=new Button {Text="Закрыть",Dock=DockStyle.Fill,FlatStyle=FlatStyle.Flat};
            grid.Controls.Add(submit,0,6);grid.Controls.Add(close,1,6);
            dialog.AcceptButton=submit;dialog.CancelButton=close;
            close.Click+=(s,e)=>dialog.Close();
            Action refresh=()=>{
                if(dialog.IsDisposed || pick.SelectedIndex<0)return;
                var give=own[pick.SelectedIndex];
                submit.Enabled=game.Players.Contains(target) && game.Players.Contains(give) && target.Team==owner && give.Team==game.Club;
                if(!submit.Enabled){preview.Text="Состав изменился. Откройте обмен заново.";return;}
                int pay=(int)cash.Value;
                headline.Text=target.Name+"   /   "+Hockey.Clubs[owner]+"   ·   "+target.Position+"   /   "+game.Rating36(target);
                contract.Text="Зарплата "+game.VisibleWage41(target)+" млн ₽ до "+game.ContractText41(target)+"   ·   договоры сохраняются";
                preview.Text=game.Preview41(target,give,0,0,0,pay)+"\r\n\r\n"+game.SwapAdvice419(target,give,pay);
            };
            pick.SelectedIndexChanged+=(s,e)=>{status.Clear();refresh();};
            cash.ValueChanged+=(s,e)=>refresh();
            submit.Click+=(s,e)=>{
                if(!submit.Enabled)return;
                status.Text=target.Team!=owner ? "Игрок сменил клуб." : Decide231(Package231(owner,new[]{target},new[]{own[pick.SelectedIndex]},(int)cash.Value).Confirmed());
                if(target.Team==game.Club)dialog.Close();else refresh();
            };
            refresh();ShowDesk(dialog,refresh);
        }
    }
}
