using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal sealed partial class PlayerRow { public bool ForSale87; }
    internal sealed partial class CardInfo { public ListingView87 Listing87; }

    internal sealed class ListingView87
    {
        public string Id, Name, Issue, SaleIssue, Summary;
        public bool Nhl, Sale, Legacy, Pending;
        public ListingRow87[] Rows;
    }

    internal sealed class ListingRow87
    {
        public string Id, Buyer, Return, Money, Until, Effect, Issue;
        public int Cash;
        public bool Negotiated;
    }

    public partial class Career
    {
        internal ListingView87 ListingView87(Player p)
        {
            if(p==null || p.Team!=Club)return null;
            var a=Ad87(p);
            var view=new ListingView87{Id=a?.Id,Name=p.Name,Nhl=Nhl82.Is(Club),Sale=a?.Sale==true,
                Legacy=a==null && Listed42(p),Issue=ListingIssue87(p,false),SaleIssue=ListingIssue87(p,true)};
            if(a==null)return view;
            view.Pending=Queued87(a);
            view.Summary=Headline87(a)+"\r\n"+
                (a.Sale?"Покупатель учитывает срочность и конкуренцию. Ориентир скидки · "+(100-a.Percent)+"%. ":
                "Клубы оценивают роль, срок договора и нагрузку на состав. ")+
                (a.Last+7<a.Until?"Следующий опрос "+DateOf(a.Last+7)+".":"Продления нет.");
            view.Rows=a.Bids.Where(b=>!b.Rejected && b.Until>=Day).Select(b=>{
                var other=Players.FirstOrDefault(x=>x.Id==b.Other && x.Team==b.Buyer);
                var issue=view.Pending?"Сделка передана на регистрацию. Дождитесь смены дня.":CheckBid87(a,p,b);
                if(issue==null && a.Sale && BuyingPrice(p,b.Buyer).Value!=b.Cash)
                    issue="Покупатель изменил цену. Дождитесь новой оферты.";
                return new ListingRow87{Id=b.Id,Buyer=Hockey.Clubs[b.Buyer],Cash=b.Cash,Until=DateOf(b.Until),
                    Return=other==null?(a.Sale?"Компенсация":"Игрок недоступен"):other.Name+" · "+other.Position,
                    Negotiated=b.Countered,Money=b.Cash==0?"Без доплаты":b.Cash.ToString("+0;-0")+" млн ₽",
                    Issue=issue,Effect=issue??ListingEffect87(p,other,b)};
            }).ToArray();
            return view;
        }

        string ListingEffect87(Player p,Player back,ListingBid87 b)
        {
            int Count(string role)=>Players.Count(x=>x.Team==Club && x!=p && !x.Retired && !x.Relief &&
                x.Position==role && x.ReturnDay<=Day)+(back?.Position==role?1:0);
            string depth="После сделки доступны · "+string.Join("   /   ",FarmRoles.Select(pos=>pos+" "+Count(pos)));
            if(Nhl82.Is(Club))
            {
                var before=Count82(Club,CapYear82);
                var after=Count82(Club,CapYear82,Main82(Club).Where(x=>x!=p).Concat(new[]{back}));
                string Usd(long n)=>PrivatePay41(back)?"≈ "+NhlRules82.Usd((long)Math.Round(n/500000m)*500000):NhlRules82.Usd(n);
                return "Контракты сохраняются. Изменение выплат за год "+Usd(after.Cash-before.Cash)+
                    ". Запас до потолка "+Usd(after.Limit(CapYear82)-after.Used)+".\r\n"+depth;
            }
            bool league=Desk73(Club,b.Buyer);
            var deal=back!=null && league?Draft73(back,Club,p):null;
            int wage=deal?.Wage??0;
            var afterPay=Limits41(Club,back,p,wage,registered:true);
            bool approx=back!=null && !league && PrivatePay41(back);
            string Rub(long n)=>approx?"≈ "+(Math.Round(n/20000000m)*20)+" млн ₽":Amount41(n)+" млн ₽";
            string terms=deal!=null?"Встречный контракт "+wage+" млн ₽ × "+deal.Years+" г. ":
                league?"Отдельный договор с согласия игрока. ":"Действующие договоры сохраняются. ";
            return terms+"Бюджет после сделки "+Amount41(Money(Club)+b.Cash*Million41)+" млн ₽.\r\n"+
                "Изменение расходов за год "+Rub(afterPay.Payroll-AnnualWages(Club))+
                " · запас при заявке "+Rub(Cap73(Club)*Million41-afterPay.Cap)+".\r\n"+depth;
        }
    }

    internal static class ListingDesk87
    {
        internal static Order Show(Form owner,ListingView87 v,bool sale,Func<string,Order> create,Action alternate,Action<Order> local=null,Func<bool> current=null)
        {
            if(v==null){Desk14.Note(owner,"Игрок недоступен. Проверьте владельца договора.");return null;}
            if(v.Legacy)
            {
                Order legacy=null;
                Desk14.Ask(owner,v.Name,"Игрок уже выставлен на обмен в прежней версии. Снять старое объявление перед изменением условий?",
                    ()=>{legacy=create("list").With(confirm:false);local?.Invoke(legacy);},current);
                return legacy;
            }
            if(v.Id==null && sale && !v.Nhl && v.SaleIssue!=null)
            {
                Desk14.Note(owner,v.SaleIssue+(v.Issue==null?" Доступен обмен.":""),v.Name);
                return null;
            }
            if(v.Id==null && v.Issue!=null){Desk14.Note(owner,v.Issue,v.Name);return null;}
            if(v.Id==null && sale && v.Nhl)
            {
                Order next=null;
                Desk14.Ask(owner,v.Name,"Внутри НХЛ денежная покупка контракта недоступна. Предложить обмен игроками?",
                    ()=>next=Show(owner,v,false,create,alternate,local,current),current);
                return next;
            }
            bool active=v.Id!=null;
            if(active)sale=v.Sale;
            var f=new Form{Text=(sale?"Предложить продажу":"Выставить на обмен")+" · "+v.Name,
                BackColor=Color.White,Font=new Font("Segoe UI",10),StartPosition=FormStartPosition.CenterParent,
                ClientSize=active?new Size(935,550):new Size(750,323),MinimumSize=active?new Size(800,510):new Size(690,350)};
            {
                var panel=Look73.Layout(active?new[]{47,72,0,100,60}:new[]{47,48,48,0,56});
                f.Controls.Add(panel);
                panel.Controls.Add(Look73.Title(v.Name+"    /    "+(sale?"Продажа":"Обмен"),15,true),0,0);
                FlowLayoutPanel Row(int index)
                {
                    var r=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false,AutoScroll=true};
                    panel.Controls.Add(r,0,index);return r;
                }
                Label Field(string caption)=>new Label{Text=caption,AutoSize=true,Margin=new Padding(8,9,10,3)};
                NumericUpDown Amount()=>new NumericUpDown{Minimum=0,Maximum=10000,Width=94,Margin=new Padding(5,7,5,0)};
                ComboBox Options(params string[] labels)
                {
                    var box=new ComboBox{Width=280,DropDownStyle=ComboBoxStyle.DropDownList};
                    box.Items.AddRange(labels);box.SelectedIndex=0;
                    return box;
                }
                Order result=null;
                void Done(Order o)
                {
                    if(result!=null || f.IsDisposed)return;
                    if(current!=null && !current()){Desk14.Note(f,Office.Stale14);return;}
                    if(local!=null && !((Office)owner).Writable14())return;
                    result=o;f.Close();local?.Invoke(o);
                }
                if(!active)
                {
                    var duration=Options("28 дней","7 дней · срочно");
                    Row(1).Controls.AddRange(new Control[]{Field("Срок публикации"),duration});
                    var floor=Amount();var role=Options(new[]{"Любое амплуа"}.Concat(Career.FarmRoles).ToArray());
                    if(sale)Row(2).Controls.AddRange(new Control[]{Field("Минимальная компенсация, млн ₽"),floor});
                    else Row(2).Controls.AddRange(new Control[]{Field("Нужен игрок взамен"),role});
                    var note=Look73.Title("Срок ограничен окном переходов. Спрос зависит от роли и бюджета. При срочном поиске клубы обычно предложат меньше. "+
                        "Отклики действуют до пяти дней, могут отсутствовать и требуют вашего решения. Откройте их из письма или меню игрока.",10);
                    note.BackColor=Look73.Pale;panel.Controls.Add(note,0,3);
                    var post=Look73.Button("Разместить объявление",true);
                    Row(4).Controls.Add(post);
                    post.Click+=(s,e)=>{
                        var o=create("post87").With(confirm:true,arg:sale?"sale":"trade");
                        o.Years=duration.SelectedIndex==0?28:7;o.Fee=(int)floor.Value;o.Role=role.SelectedIndex;
                        Done(o);
                    };
                }
                else
                {
                    panel.Controls.Add(Look73.Title(v.Summary,10),0,1);
                    var grid=Look73.Table(new[]{"Клуб","Получаем","В бюджет","Ответ до"},new[]{205,331,142,124});
                    panel.Controls.Add(grid,0,2);
                    var info=Look73.Title("",10);info.BackColor=Look73.Pale;panel.Controls.Add(info,0,3);
                    var yes=Look73.Button("Принять",true);var no=Look73.Button("Отклонить");
                    var cancel=Look73.Button("Снять объявление");cancel.Enabled=!v.Pending;
                    var counter=Look73.Button(sale?"Запросить цену":"Предложить");var amount=Amount();
                    var bar=Row(4);bar.Controls.AddRange(new Control[]{yes,no,cancel});
                    if(!v.Nhl)bar.Controls.AddRange(new Control[]{Field(sale?"Новая цена, млн ₽":"В нашу пользу, +млн ₽"),amount,counter});
                    else if(!v.Pending)
                    {
                        var more=Look73.Button("Другой вариант обмена");
                        more.Click+=(s,e)=>{f.Close();alternate();};
                        bar.Controls.Add(more);
                    }
                    ListingRow87 Current()=>grid.CurrentRow?.Tag as ListingRow87;
                    void Display()
                    {
                        var b=Current();
                        yes.Enabled=b!=null && b.Issue==null && !v.Pending;
                        no.Enabled=b!=null && !v.Pending;
                        counter.Enabled=amount.Enabled=yes.Enabled && !b.Negotiated && b.Cash<10000;
                        amount.Value=sale?Math.Min(10000,Math.Max(1,(b?.Cash??0)+1)):1;
                        info.Text=b?.Effect??"Действующих откликов нет. Дождитесь следующего опроса или снимите объявление для изменения условий.";
                    }
                    void Respond(string action)
                    {
                        var b=Current();if(b==null)return;
                        var o=create("respond87").With(confirm:true,arg:action);o.Ref23=b.Id;
                        if(action=="counter")o.Fee=(int)amount.Value;
                        if(action=="accept")Desk14.Ask(f,v.Name,b.Buyer+" · "+b.Return+" · "+b.Money+
                            "\r\n"+b.Effect+"\r\nПодтвердить сделку? Остальные отклики закроются после регистрации.",
                            ()=>Done(o),()=>Current()?.Id==b.Id && (current==null || current()));
                        else Done(o);
                    }
                    foreach(var b in v.Rows)grid.Rows[grid.Rows.Add(b.Buyer,b.Return,b.Money,b.Until)].Tag=b;
                    grid.SelectionChanged+=(s,e)=>Display();Display();
                    yes.Click+=(s,e)=>Respond("accept");no.Click+=(s,e)=>Respond("decline");counter.Click+=(s,e)=>Respond("counter");
                    cancel.Click+=(s,e)=>{
                        var o=create("cancel87").Confirmed();o.Ref23=v.Id;
                        Desk14.Ask(f,v.Name,"Снять объявление и закрыть все отклики на него?",()=>Done(o),current);
                    };
                }
                Desk14.Open(owner,f,()=>{
                    if(current!=null && !current())
                    {
                        foreach(var button in panel.Controls.OfType<FlowLayoutPanel>()
                            .SelectMany(row=>row.Controls.OfType<Button>()))button.Enabled=false;
                        f.Text=v.Name+" · "+Office.Stale14;
                    }
                });
                return result;
            }
        }
    }

    internal partial class Office
    {
        internal void Listing87(Player p,bool sale)
        {
            var view=game.ListingView87(p);
            var current=Current14(()=>{
                var next=game.ListingView87(p);
                return view!=null && next!=null && next.Id==view.Id && next.Legacy==view.Legacy &&
                    next.Summary==view.Summary && next.Pending==view.Pending &&
                    (view.Rows==null || next.Rows!=null && view.Rows.Select(x=>x.Id+x.Effect+x.Money)
                        .SequenceEqual(next.Rows.Select(x=>x.Id+x.Effect+x.Money)));
            });
            ListingDesk87.Show(this,view,sale,kind=>Order.Local(game,kind,p.Id),()=>OpenTrade82(p.Id),
                order=>Desk14.Note(this,Decide231(order),"Объявления клуба"),current);
        }
    }

    internal sealed partial class CoopDesk
    {
        internal void Listing87(PlayerRow p,bool sale)=>Inspect23(p,card=>{
            var state=State;
            var o=ListingDesk87.Show(this,card.Listing87,sale,kind=>Order.Make(state,kind,p.Id),()=>OpenNhl82(true,p.Id));
            if(o!=null)Send23(o);
        });
    }
}
