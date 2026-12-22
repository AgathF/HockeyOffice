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
            draftButton82.Text=pro?(game.Draft84!=null?"Драфт и права НХЛ":"Заявка НХЛ"):"Выпускники школы";
            reserveButton82.Text=pro?"Резерв и лимиты":"ВХЛ и резерв";
            academyButton82.Text=pro?"Заявка НХЛ":"Академия";
            statsButton82.Text=game.HasNhl82?"Статистика лиг":"База КХЛ";
            wageLabel82.Text=pro?"× 100 тыс. $":"Зарплата, млн";
            fee.Visible=feeLabel82.Visible=!pro;
            ((SortableTable)roster).Caption14(8,pro?"Под потолком, млн USD":"Зарплата, млн ₽");
        }
        void OpenCap82()=>CapForPlayer36(null);
        void CapForPlayer36(Player p)
        {
            NhlCapDesk82.Show(this,()=>game.CapView82(game.Club),(kind,id)=>{
                if(!Writable14())return Busy14;
                string error=game.LocalCap82(kind,id);
                if(error==null)Change(()=>null);
                return error;
            },BindPlayerActions42,p?.Id);
        }
        void OpenDraft84()
        {
            var initial=Projection.Draft84(game,game.Club);
            if(initial==null){OpenCap82();return;}
            if(FocusDesk14(Desks.OfType<DraftWindow84>().FirstOrDefault()))return;
            var window=new DraftWindow84(game.Club,initial,(kind,id)=>Order.Local(game,kind,id),
                Submit14,()=>Projection.Draft84(game,game.Club));
            ShowDesk(window,()=>window.Present(Projection.Draft84(game,game.Club)));
        }

        Answer Submit14(Order order)
        {
            if(!Writable14())return Answer.No(Busy14);
            var result=Decision231.Local(game,order);
            if(result.Ok && !result.Repeat)Change(()=>DeskCommands231.Notice(result));
            return result;
        }
        void OpenTrade82(string focus=null)
        {
            NhlTradeDesk82.Show(this,()=>game.ExchangeView82(game.Club),(mine,theirs,action)=>{
                var order=Order.Local(game,"swap82",mine).NhlSwap82(theirs,action);
                var a=Submit14(order);
                return a.Ok?null:a.Text;
            },focus);
        }
    }
}
