using System;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal partial class Office
    {
        Label wageLabel82,feeLabel82;
        Button draftButton82,tradeButton82,reserveButton82,statsButton82,academyButton82;
        // General editors keep G6 integer units. Exact cash and contract
        // amounts have their own USD format and are not converted twice.
        static void Currency82(Control root)
        {
            foreach(Control item in root.Controls)
            {
                if(item is Label || item is Button || item is CheckBox)
                    item.Text=NhlMoney82.Caption(Nhl82.First,item.Text);
                if(item is ListView view)
                {
                    foreach(ColumnHeader h in view.Columns)h.Text=NhlMoney82.Caption(Nhl82.First,h.Text);
                    foreach(ListViewItem row in view.Items)
                        foreach(ListViewItem.ListViewSubItem cell in row.SubItems)cell.Text=NhlMoney82.Caption(Nhl82.First,cell.Text);
                }
                if(item.HasChildren)Currency82(item);
            }
        }
        void Adapt82()
        {
            bool pro=Nhl82.Is(game.Club);
            draftButton82.Text=pro?"Заявка НХЛ":"Выпускники школы";
            reserveButton82.Text=pro?"Резерв и лимиты":"ВХЛ и резерв";
            tradeButton82.Text=pro?"Обмены НХЛ":"Оценки клубов";
            academyButton82.Text=pro?"Ведомость":"Академия";
            statsButton82.Text=game.HasNhl82?"Статистика лиг":"База КХЛ";
            wageLabel82.Text=pro?"× 100 тыс. $":"Зарплата, млн";
            fee.Visible=feeLabel82.Visible=!pro;
            players.Columns[players.Columns.Count-1].Text=pro?"Оклад, млн $":"Зарплата, млн ₽";
            roster.Columns[8].Text=pro?"Оклад, млн $":"Зарплата, млн";
        }
        void OpenCap82()
        {
            NhlCapDesk82.Show(this,()=>game.CapView82(game.Club),game.LocalCap82);
            Change(()=>null);
        }
        void OpenTrade82(string focus=null)
        {
            NhlTradeDesk82.Show(this,()=>game.ExchangeView82(game.Club),(mine,theirs,action)=>{
                var order=Order.Local(game,"swap82",mine).NhlSwap82(theirs,action);
                var a=Decision231.Local(game,order);
                return a.Ok?null:a.Text;
            },focus);
            Change(()=>null);
        }
    }
}
