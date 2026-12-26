using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using static HockeyOffice.ClubUi;

namespace HockeyOffice
{
    internal sealed partial class CardInfo
    {
        public YouthPage9 Youth9;
    }
    internal sealed class YouthPage9
    {
        public string Terms;
        public string[] Blocks;
    }

    public partial class Career
    {
        internal static readonly string[] YouthCommands9={"youthTrial","youthBid","youthSign","youthAccept","youthDrop","callMhl","returnMhl"};
        internal static readonly string[] YouthLabels9={"Просмотр","Предложить за права","Первый контракт","Принять предложение","Отказаться от прав","Вызвать в КХЛ","Вернуть в МХЛ"};
        internal string YouthBlock9(Player p,int i)=>i<5?YouthIssue9(p,YouthCommands9[i]):Movement9(Club,p,i==5);

        internal YouthPage9 YouthPage9(Player p)
        {
            if(Nhl82.Is(Club) || !(p.Called9 && p.Team==Club || Youth41.Contains(p) ||
                p.JuniorRights && !p.Signed && p.AffiliateId<0 && Farm.Contains(p) && p.AgeIn(SeasonYear)<=23))return null;
            return new YouthPage9{
                Terms=(p.Called9?ContractText41(p):YouthTerms9(p))+"\r\n"+YouthTip9(p),
                Blocks=Enumerable.Range(0,YouthCommands9.Length).Select(i=>YouthBlock9(p,i)).ToArray()
            };
        }
    }

    internal sealed partial class CoopDesk
    {
        void YouthDialog9(PlayerRow p,CardInfo card)
        {
            if(Busy || offline || State==null || p.Id!=card.Id)return;
            var page=card.Youth9;
            if(page?.Blocks?.Length!=Career.YouthCommands9.Length)
            {
                Info("Для игрока нет молодёжных действий. Проверьте раздел обычных переговоров.");
                return;
            }
            var state=State;
            poll.Stop();
            try
            {
                using(var f=new Form{Padding=new Padding(8)})
                {
                    Style(f,"Рынок молодёжи · "+p.Name,790,565);
                    var layout=Look73.Layout(new[]{130,0,50});
                    var terms=TextArea();terms.Text=page.Terms;
                    var list=Look73.Table(new[]{"Действие","Доступность"},new[]{245,430});
                    for(int i=0;i<page.Blocks.Length;i++)
                    {
                        int row=list.Rows.Add(Career.YouthLabels9[i],page.Blocks[i]??"Доступно");
                        list.Rows[row].Tag=i;
                        if(page.Blocks[i]!=null)list.Rows[row].DefaultCellStyle.ForeColor=Color.DimGray;
                    }
                    int Current()=>list.CurrentRow?.Tag is int index?index:-1;
                    Order order=null;
                    var apply=Button("Подтвердить…",()=>{
                        int i=Current();
                        if(i<0 || page.Blocks[i]!=null || State!=state || Busy || offline)return;
                        if(!DeskCommands231.Confirm(f,p.Name,page.Terms+"\r\n\r\n"+Career.YouthLabels9[i]+"?"))return;
                        order=Order.Make(state,Career.YouthCommands9[i],p.Id);
                        f.DialogResult=DialogResult.OK;
                    },true);
                    var cancel=Button("Закрыть",f.Close);f.CancelButton=cancel;
                    void Select()=>apply.Enabled=Current()>=0 && page.Blocks[Current()]==null;
                    list.CurrentCellChanged+=(s,e)=>Select();
                    f.Shown+=(s,e)=>Select();
                    layout.Controls.Add(terms,0,0);layout.Controls.Add(list,0,1);
                    layout.Controls.Add(Row(apply,cancel),0,2);f.Controls.Add(layout);
                    if(f.ShowDialog(this)==DialogResult.OK && order!=null)Send23(order);
                }
            }
            finally{if(!Busy && !offline && !hotseat && !IsDisposed)poll.Start();}
        }
    }
}
