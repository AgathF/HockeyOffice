using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    // Private read model, intentionally disjoint from host payroll records.
    public sealed class NhlCapView82
    {
        public string Team,Stage,Summary,Issue,Detail;
        public long Used,Limit,Floor,Room,SummerExcess;
        public NhlCapRow82[] Rows;
        public WaiverChoice87[] Wire87;
    }
    public sealed class NhlCapRow82
    {
        public string Name,Id,Status,Position,Notes,Waiver87;
        public long Aav,Cap,Charge,Base,Cash,Kept;
        public bool Active,Reserve,Eligible,Proxy,CanSend87;
    }
    public partial class Career
    {
        string CapText82(int t)
        {
            var v=CapView82(t);
            return v==null?"Загрузите локальный пакет НХЛ.":v.Summary+"\r\n"+v.Detail+"\r\n"+v.Issue;
        }
        internal NhlCapView82 CapView82(int t)
        {
            int y=CapYear82;
            var office=Book82(t);
            if(!Nhl82.Is(t) || office==null)return null;
            var numbers=Count82(t,y);
            bool summer=Date<NhlRules82.Filing(y);
            var view=new NhlCapView82 {Team=Hockey.Clubs[t],Used=numbers.Used,Limit=numbers.Limit(y),
                Floor=NhlRules82.Lower(y),Room=numbers.Limit(y)-numbers.Used,
                SummerExcess=summer?Math.Max(0,numbers.SummerGap(y)):0,Stage=summer?"Межсезонье · проект заявки":Date==NhlRules82.Filing(y)?"Регистрация":Date<=new DateTime(y+1,4,10)?"Регулярный чемпионат":"Плей-офф"};
            var list=new List<NhlCapRow82>();
            string Money(long x)=>NhlRules82.Usd(x);
            string Mark(string id)=>office.Exempt.Contains(id)?" · LTIR":office.Emergency88?.Ir.Contains(id)==true?" · IR":
                office.Emergency88?.Calls.Any(c=>c.Id==id && c.Exception)==true?" · 50.10(e)":
                office.Emergency88?.Calls.Any(c=>c.Id==id)==true?" · экстренный вызов":"";
            void Add(NhlPay82 a,Player p,bool down)
            {
                bool medical=p==null;
                bool eligible=(a.LongTerm || !down && p!=null && CanExempt82(t,p)) && !office.Exempt.Contains(a.Id);
                string agreement=a.TwoWay?"двусторонний":"односторонний";
                string term=p==null?"":" · до 30.06."+p.ContractEnd41;
                string state=medical?a.Medical?"Недоступен":"Вне заявки":down?"Резерв":p.ReturnDay>Day?"Травма":"Заявка";
                string note=agreement+term+(string.IsNullOrEmpty(a.Clause)?"":" · "+a.Clause)+
                    (a.Proxy?" · оценка cap hit":"")+(a.UnknownCash?" · оценка выплат":"")+
                    (a.TwoWay?" · ставка резерва "+Money(a.Minor):"")+
                    (a.Retainer<0?"":" · удерживает "+Hockey.Clubs[a.Retainer]+" "+Money(a.Kept))+
                    (eligible && a.LongTerm?" · возможен игровой сценарий LTIR без возврата до конца плей-офф":"");
                if(down && !medical) note+="\r\n"+ReserveNote84(p);
                list.Add(new NhlCapRow82 {Id=medical&&!eligible?null:a.Id,Name=a.Name,
                    Status=p!=null && p.WaiverUntil>Day?"Отказы до "+DateOf(p.WaiverUntil):state+Mark(a.Id),
                    Waiver87=!down && p!=null?WaiverText87(p):null,Position=p?.Position??"",Notes=note,Eligible=eligible,Proxy=a.Proxy,
                    CanSend87=!medical && !down && ReserveIssue36(p,false)==null,
                    Active=!medical&&!down,Reserve=!medical&&down,Aav=a.Aav,Cap=a.Cap,Base=a.Base,Cash=a.Cost(down),
                    Charge=a.Charge(down),Kept=a.Kept});
            }
            foreach(var p in Main82(t).OrderByDescending(p=>Rate82(p,y).Net))Add(Rate82(p,y),p,false);
            foreach(var p in Subs82(t).OrderBy(p=>p.Position).ThenBy(p=>p.Name))Add(Rate82(p,y),p,true);
            foreach(var a in Other82(t,y))
            {
                if(a.Retainer==t)list.Add(new NhlCapRow82 {Name=a.Name,Status="Удержание",Charge=a.Kept,Kept=a.Kept,Cash=a.Cash-a.Due,Notes="Обязательство прежнего клуба"});
                else if(a.Kind!=null)list.Add(new NhlCapRow82 {Name=string.IsNullOrEmpty(a.Name)?"Прошлый сезон":a.Name,Status=a.Kind=="prior_overage"?"Перенос":"Выкуп",
                    Charge=a.Cap,Notes="Отдельная нагрузка на потолок. Выкуп не приравнивается к сумме выплаты."});
                else Add(a,null,true);
            }
            if(numbers.Bonuses>0)list.Add(new NhlCapRow82 {Name="Обязательства по старым договорам",Status="Сверх резерва",
                Charge=numbers.Bonuses,Notes="Превышение над допустимым резервом 7,5%. В игре нет новых индивидуальных премий."});
            view.Rows=list.ToArray();
            view.Wire87=WaiverPool87(t).Where(p=>p.Team!=t).SelectMany(p=>WaiverChoices87(p,t)).ToArray();
            view.Summary=view.Stage+"     •     "+numbers.Active+" в заявке     •     "+Money(view.Used)+" из "+Money(view.Limit)+
                "     •     "+(view.Room<0?"сверх лимита ":"свободно ")+Money(Math.Abs(view.Room))+
                "\r\nПол "+Money(numbers.Floor)+" / "+Money(view.Floor)+"     •     LTIR "+Money(numbers.Relief)+
                "     •     будущий сезон "+Money(Projection82(t,y+1,null,null,0,0)/10);
            view.Detail=(summer?"Летняя оценка до льгот "+Money(numbers.Low)+" – "+Money(numbers.High)+
                ". С учётом LTIR и переноса от "+Money(numbers.SummerCharge)+" из "+Money(NhlRules82.SummerLimit(y))+".\r\n":"")+
                "Выплаты за год по текущему плану "+Money(numbers.Cash)+". Выплачено клубом с начала карьеры "+
                Money(Accounts!=null && Accounts.Length>t && Accounts[t]!=null?Accounts[t].Paid73/10:0)+
                ". Строки с «≈» используют оценку.";
            var e=office.Emergency88;
            if(e!=null)
            {
                var emergency=e.Emergency();
                view.Detail+="\r\n"+emergency.Name+" · "+(e.Eligible(Day+1)?"зарегистрирован":"нет допуска")+
                    " · сила "+emergency.Overall+" · игр "+e.Appearances+(e.UsedLast?" · повтор только при двух травмах в игре":"")+
                    ". Снижение потолка "+Money(numbers.Carry)+", далее "+Money(Carry88(t,y+1))+".";
            }
            view.Issue=SummerIssue13(numbers,y)??Valid82(numbers,y)??(office.Filed==y?(summer?"План сохранён. Регистрация 28 сентября.":"Заявка принята.") :
                summer?"Проект заявки укладывается в лимиты. Проверьте состав к 28 сентября.":"Состав укладывается в лимиты.");
            if(!summer && Date<=new DateTime(y+1,4,10) && Valid82(numbers,y)!=null)
                view.Issue+=" "+ReturnHelp14(t);
            if(Date>new DateTime(y+1,4,10))
            {
                string problem=PlayoffIssue82(t,out long cost);
                view.Issue="Плей-офф · заявка на матч "+Money(cost)+" / "+Money(NhlRules82.Upper(y)-numbers.Carry)+". "+
                    (problem??(SelectSquad(t,SystemFor(t),ManagerGoalie(t)).All.Count()==20
                        ?"Прогнозная двадцатка допущена."
                        :"Травмы, доступных замен нет. Заявка сокращена. При нехватке игроков для матча возможен технический результат."));
            }
            return view;
        }
    }

    internal static class NhlCapDesk82
    {
        internal static void Show(IWin32Window owner,Func<NhlCapView82> refresh,Func<string,string,string> command,
            Action<ListView> bind36=null,string focus36=null)
        {
            var f=new Form{Text="НХЛ · регистрация и ведомость в USD",StartPosition=FormStartPosition.CenterParent,
                Font=new Font("Segoe UI",9.5f),MinimumSize=new Size(880,570),ClientSize=new Size(1150,705),
                BackColor=Color.FromArgb(242,246,250)};
            {
                var layout=new TableLayoutPanel {Dock=DockStyle.Fill,ColumnCount=1,RowCount=7,Padding=new Padding(14)};
                layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
                foreach(float h in new float[]{32,55,100,49,0,48,44})
                    layout.RowStyles.Add(h==0?new RowStyle(SizeType.Percent,100):new RowStyle(SizeType.Absolute,h));
                f.Controls.Add(layout);
                Label TextRow(int row,float size,bool bold=false)
                {
                    var label=new Label{Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true,
                        Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular),ForeColor=Color.FromArgb(29,53,82)};
                    layout.Controls.Add(label,0,row);return label;
                }
                var title=TextRow(0,14,true);
                var summary=TextRow(1,10,true);
                var detail=TextRow(2,9);
                var issue=TextRow(3,10,true);
                var note=TextRow(5,9);
                var grid=new ListView{Dock=DockStyle.Fill,View=View.Details,FullRowSelect=true,MultiSelect=false,GridLines=false,
                    HideSelection=false,BorderStyle=BorderStyle.FixedSingle,HeaderStyle=ColumnHeaderStyle.Nonclickable};
                layout.Controls.Add(grid,0,4);
                foreach(var c in new[]{new ColumnHeader{Text="Игрок / статья",Width=199},new ColumnHeader{Text="Статус",Width=125},
                    new ColumnHeader{Text="Амплуа",Width=112}})grid.Columns.Add(c);
                foreach(string s in new[]{"Под потолком","Cap hit","AAV","Оклад","Выплаты / год","Удержано"})
                    grid.Columns.Add(s,111,HorizontalAlignment.Right);
                var buttons=new FlowLayoutPanel {Dock=DockStyle.Fill,WrapContents=false,AutoScroll=true};
                layout.Controls.Add(buttons,0,6);
                NhlCapRow82 Current()=>grid.SelectedItems.Count==1?(NhlCapRow82)grid.SelectedItems[0].Tag:null;
                var wire=new Button{AutoSize=true,Height=33,Padding=new Padding(6,0,6,0),BackColor=Color.White,FlatStyle=FlatStyle.Flat};
                wire.FlatAppearance.BorderColor=Color.FromArgb(163,181,201);
                string Value(long n)=>n==0?"—":n.ToString("N0",System.Globalization.CultureInfo.GetCultureInfo("ru-RU"));
                void Update(string id=null)
                {
                    var v=refresh(); if(v==null){f.Close();return;}
                    title.Text=v.Team+"    /    Заявка НХЛ    ·    USD";
                    summary.Text=v.Summary;detail.Text=v.Detail;issue.Text=v.Issue;
                    issue.ForeColor=v.Room<0 || v.SummerExcess>0?Color.Firebrick:Color.FromArgb(8,94,83);
                    grid.BeginUpdate();grid.Items.Clear();note.Text="";
                    ListViewItem focus=null;
                    wire.Text="Отказы НХЛ ("+v.Wire87.Length+")";
                    foreach(var row in v.Rows)
                    {
                        var item=new ListViewItem(new[]{row.Name,row.Status,row.Position,Value(row.Charge),
                            (row.Proxy?"≈ ":"")+Value(row.Cap),Value(row.Aav),Value(row.Base),Value(row.Cash),Value(row.Kept)}){Tag=row};
                        if(row.Eligible)item.ForeColor=Color.DarkRed;
                        if(row.Reserve)item.BackColor=Color.FromArgb(232,241,249);
                        if(!row.Reserve && !row.Active)item.BackColor=Color.FromArgb(255,244,218);
                        grid.Items.Add(item);
                        if(id!=null && id==row.Id || id==null && row.Eligible)focus=item;
                    }
                    grid.EndUpdate();
                    if(focus==null && grid.Items.Count>0)focus=grid.Items[0];
                    if(focus!=null){focus.Selected=true;focus.Focused=true;if(grid.IsHandleCreated)focus.EnsureVisible();note.Text=Current()?.Notes;}
                }
                Button AddButton(string label,string kind)
                {
                    var btn=new Button{Text=label,AutoSize=true,Height=33,Padding=new Padding(6,0,6,0),BackColor=Color.White,FlatStyle=FlatStyle.Flat};
                    btn.FlatAppearance.BorderColor=Color.FromArgb(163,181,201);
                    buttons.Controls.Add(btn);
                    btn.Click+=(sender,e)=>{
                        string id=kind=="auto" || kind=="register"?null:Current()?.Id;
                        string confirm=kind=="auto"?"Подобрать и подать заявку? Советник переводит в резерв только без риска потери на отказах. Для подтверждённого длительного отсутствия возможен игровой сценарий LTIR до конца плей-офф.":
                            kind=="ltir"?"Подать заявление на исключение LTIR? Для игрока вне заявки моделируется разрешение на замену до конца плей-офф без права возврата. Это игровое допущение.":
                            kind=="send"?Current()?.Waiver87+"\r\n\r\nПродолжить перевод?":null;
                        void Send()
                        {
                            var error=command(kind,id);
                            if(error!=null){Desk14.Note(f,error,label);return;}
                            if(Desk14.Host(f)==null)Update(id);
                        }
                        if(confirm==null)Send();
                        else
                        {
                            var prior=Current();
                            string stamp=summary.Text;
                            Desk14.Ask(f,label,confirm,Send,()=>summary.Text==stamp && (id==null ||
                                (Current()?.Id==id && prior.Waiver87==Current().Waiver87 && prior.Status==Current().Status)));
                        }
                    };
                    return btn;
                }
                var demote=AddButton("В резерв","send");
                var recall=AddButton("В заявку","recall");
                buttons.Controls.Add(wire);
                wire.Click+=(s,e)=>{
                    var options=refresh()?.Wire87;
                    if(options==null || options.Length==0){Desk14.Note(f,"Нет игроков для заявки. Отказы НХЛ длятся 24 часа.","Список отказов");return;}
                    var w=new Form{Text="Отказы НХЛ · 24 часа",StartPosition=FormStartPosition.CenterParent,
                        ClientSize=new Size(650,300),MinimumSize=new Size(545,288),Font=f.Font};
                    {
                        var names=new ComboBox{Dock=DockStyle.Top,DropDownStyle=ComboBoxStyle.DropDownList};
                        var detail87=new Label{Dock=DockStyle.Fill,Padding=new Padding(15),TextAlign=ContentAlignment.MiddleLeft};
                        var decide=new Button{Dock=DockStyle.Bottom,Height=40};
                        names.Items.AddRange(options.Select(x=>x.Name+"    ·    "+x.Label).ToArray());
                        names.SelectedIndexChanged+=(a,b)=>{
                            var o=options[names.SelectedIndex];
                            decide.Text=o.Label;
                            decide.Enabled=o.Kind!=null;
                            detail87.Text=o.Text+"\r\n\r\nДо 1 ноября и вне регулярки приоритет по прошлой таблице. Иначе преимущество у клуба с меньшей долей набранных очков на момент помещения.";
                        };
                        names.SelectedIndex=0;
                        w.Controls.Add(detail87);w.Controls.Add(names);w.Controls.Add(decide);
                        var host=Desk14.Host(f);
                        var current=host?.Current14();
                        void ReviewWire()
                        {
                            var pick=options[names.SelectedIndex];
                            bool valid=(current==null || current()) && refresh().Wire87.Any(x=>x.Id==pick.Id &&
                                x.Arg==pick.Arg && x.Kind==pick.Kind && x.Text==pick.Text);
                            decide.Enabled=pick.Kind!=null && valid;
                            if(!valid)detail87.Text=Office.Stale14;
                        }
                        names.SelectedIndexChanged+=(a,b)=>ReviewWire();
                        decide.Click+=(a,b)=>{
                            ReviewWire();
                            if(!decide.Enabled || host!=null && !host.Writable14())return;
                            var pick=options[names.SelectedIndex];
                            string error=command(pick.Arg,pick.Id);
                            if(error!=null){Desk14.Note(w,error,"Отказы НХЛ");return;}
                            w.Close();
                            if(host==null)Update();
                        };
                        Desk14.Open(f,w,ReviewWire);
                    }
                };
                var relief=AddButton("Заявить LTIR","ltir");
                AddButton("Подбор советника","auto");
                var submit=AddButton("Подать заявку","register");
                submit.BackColor=Color.FromArgb(15,77,118);submit.ForeColor=Color.White;
                void Selection()
                {
                    var row=Current();note.Text=row?.Notes;
                    if(row?.Active==true && !row.CanSend87)note.Text=row.Waiver87+"\r\n"+row.Notes;
                    demote.Enabled=row?.CanSend87==true;
                    demote.Text=row?.Waiver87?.Contains("Список отказов НХЛ")==true?"На отказы…":"В резерв";
                    recall.Enabled=row?.Reserve==true;
                    relief.Enabled=row?.Eligible==true;
                }
                grid.SelectedIndexChanged+=(s,e)=>Selection();
                bind36?.Invoke(grid);
                f.Shown+=(s,e)=>{Update(focus36);Selection();};
                Desk14.Open(owner,f,()=>{Update(Current()?.Id);Selection();});
            }
        }
    }
}
