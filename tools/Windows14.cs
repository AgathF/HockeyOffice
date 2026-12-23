// Run from the extracted Windows directory. No installed profile, network or global input.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

#if RC14
[assembly: AssemblyInformationalVersion("0.42.0-rc14-integration")]
#endif
internal static class Windows14
{
    const BindingFlags Flags = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    static Form office;
    static string root, mode;
    static object Field(object o,string key){
        var field=o.GetType().GetField(key,Flags);
        if(field!=null)return field.GetValue(o);
        var property=o.GetType().GetProperty(key,Flags);
        if(property!=null)return property.GetValue(o);
        throw new MissingMemberException(o.GetType().Name,key);
    }
    static T Get<T>(string key) => (T)Field(office,key);
    static object Call(object o,string key,params object[] args)
    {
        var m=o.GetType().GetMethods(Flags).Single(x=>x.Name==key && x.GetParameters().Length==args.Length);
        return m.Invoke(o,args);
    }
    static object Run(string key,params object[] args) => Call(office,key,args);
    static IEnumerable<Control> Children(Control c)
    {
        foreach(Control x in c.Controls){yield return x;foreach(var y in Children(x))yield return y;}
    }
    static void Log(string text) => File.AppendAllText(Path.Combine(root,"ui.log"),text+Environment.NewLine);
    static void Check(bool ok,string text)
    {
        if(!ok)throw new Exception(text);
        Log("PASS "+text);
    }
    static void Fail(Exception ex){Log("FAIL "+ex);Environment.Exit(1);}
    [DllImport("user32.dll")] static extern bool IsWindowEnabled(IntPtr hwnd);
    [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr hwnd,IntPtr hdc,uint flags);
    static void Shot(Form f,string name)
    {
        f.Refresh();
        using(var b=new Bitmap(f.Width,f.Height))
        using(var g=Graphics.FromImage(b)){
            var dc=g.GetHdc();bool ok=PrintWindow(f.Handle,dc,2);g.ReleaseHdc(dc);
            if(ok)b.Save(Path.Combine(root,name+".png"),System.Drawing.Imaging.ImageFormat.Png);
        }
    }
    static Timer Watch(Action step)
    {
        var t=new Timer{Interval=180};
        t.Tick+=(s,e)=>{t.Stop();t.Dispose();try{step();}catch(Exception ex){Fail(ex);}};
        t.Start();
        return t;
    }
    static Form[] Desks => Get<IEnumerable<Form>>("Desks").ToArray();
    static ListView Roster => Get<ListView>("roster");
    static TabControl Tabs => Get<TabControl>("pages");
    static object Mine => Roster.Items[0].Tag;
    static void Before()
    {
        Action<string,Action> modal=(key,open)=>{
            bool found=false;
            using(Watch(()=>{
                var w=Application.OpenForms.Cast<Form>().Single(x=>x.Modal);
                Check(!IsWindowEnabled(office.Handle),key+" disables office HWND");
                found=true;w.Close();
            })){open();}
            Check(found,key+" modal");
        };
        modal("budget",()=>Run("OpenClub232","budget"));
        modal("jersey",()=>Run("EditNumber",Mine));
        modal("compare",()=>Run("OpenCompare36",Mine));
        modal("international",()=>Run("OpenInternational85",new object[]{null}));
        Run("OpenMatch",false);
        Check(Get<Form>("busyDesk")!=null && office.Enabled && !Roster.Enabled && !Tabs.Enabled &&
            !Children(Desks.First()).First(x=>x is Button).Enabled,"live match disables roster, tabs and card contents");
        Get<Form>("busyDesk").Close();
    }
    static async Task Test()
    {
        try{
            await Task.Delay(250);
            Check(Roster.Items.Count>0,"SKA roster");
            if(mode=="before")Before();
            else await After();
            await Task.Delay(450);
            office.Close();
            if(mode!="before"){
                var ask=Desks.Single(f=>f.Name=="Exit14");
                Back("exit",ask);
                ask.CancelButton.PerformClick();
                Check(office.Visible && ask.IsDisposed,"exit cancelled");
                office.Close();
                Button(Desks.Single(f=>f.Name=="Exit14"),"Выйти").PerformClick();
            }
        }catch(Exception ex){Fail(ex);}
    }
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr hwnd,int message,IntPtr wp,IntPtr lp);
    static Button Button(Control c,string caption) => Children(c).OfType<Button>().First(b=>b.Text==caption);
    [DllImport("user32.dll")] static extern IntPtr SetActiveWindow(IntPtr hwnd);
    [DllImport("user32.dll")] static extern IntPtr GetActiveWindow();
    static void Switch(Form f){SetActiveWindow(f.Handle); f.Activate();}
    static void Press(Control c,int key){
        c.Focus();
        SendMessage(c.Handle,256,(IntPtr)key,IntPtr.Zero);
        SendMessage(c.Handle,257,(IntPtr)key,IntPtr.Zero);
    }
    static void Back(string key,Form f){
        Check(!f.Modal && f.Owner==null && !f.TopMost && f.MinimizeBox && f.Visible && IsWindowEnabled(f.Handle),key+" independent");
        Switch(office);
        Check(GetActiveWindow()==office.Handle && IsWindowEnabled(office.Handle) && Tabs.Enabled && Roster.Enabled && IsWindowEnabled(Tabs.Handle),key+" office");
        int tab=Tabs.SelectedIndex;
        Press(Tabs,tab==0?39:37);
        Check(tab!=Tabs.SelectedIndex,key+" tab input");
        Tabs.SelectedIndex=tab;
        Switch(f);
        Check(GetActiveWindow()==f.Handle,key+" return");
    }
    static Form Open(string method,params object[] args){
        Log("OPEN "+method);
        var before=Desks;
        Run(method,args);
        var f=Desks.Except(before).Last();
        Back(method,f);
        return f;
    }
    static object Game=>Get<object>("game");
    static int Day=>(int)Field(Game,"Day");
    static int Club=>(int)Field(Game,"Club");
    static long Cash=>(long)Call(Game,"Money",Club);
    static IEnumerable<object> Players=>((IEnumerable)Field(Game,"Players")).Cast<object>();
    static int Team(string name){
        var names=(string[])office.GetType().Assembly.GetType("HockeyOffice.Hockey").GetField("Clubs",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic).GetValue(null);
        return Array.FindIndex(names,x=>x.Contains(name));
    }
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr hwnd,int message,IntPtr wp,IntPtr lp);
    static void RosterInput(){
        Control p=Roster;
        while(!(p is TabPage))p=p.Parent;
        Tabs.SelectedTab=(TabPage)p;
        Switch(office);
        Roster.Focus();
        Roster.Items[0].EnsureVisible();
        var pt=Roster.Items[0].Bounds;
        var lp=(IntPtr)(((pt.Y+pt.Height/2)<<16)+12);
        PostMessage(Roster.Handle,514,IntPtr.Zero,lp);
        SendMessage(Roster.Handle,513,(IntPtr)1,lp);
        SendMessage(Roster.Handle,514,IntPtr.Zero,lp);
        Check(Roster.Focused && Roster.SelectedIndices.Contains(0),"mouse roster");
        Press(Roster,40);
        Check(Roster.SelectedIndices.Contains(1),"key roster");
        Press(Roster,35);
        Check(Roster.SelectedIndices.Contains(Roster.Items.Count-1) && Roster.TopItem.Index>0,"scroll roster");
    }
    static async Task Match(){
        var fixture=Path.Combine(Directory.GetParent(root).FullName,"E07.xml");
        Run("ResumeSlot",fixture,false);
        int start=Day;
        Check(Club==0 && start==34,"04.09 SKA");
        var match=Open("ManualDay",office);
        Check(Get<Form>("busyDesk")==match,"official viewer");
        var card=Open("OpenAttributes",Mine);
        var cash=Open("OpenClub232","budget");
        RosterInput();
        int playing=Day;
        Run("ManualDay",office);
        Check(Get<Form>("busyDesk")==match && Day==playing && !Get<Button>("advanceDay").Enabled,"day protected");
        Back("live",match);
        Button(match,"Смотреть период").PerformClick();
        Switch(cash);
        await Task.Delay(1300);
        Check(GetActiveWindow()==cash.Handle,"timer did not steal focus");
        Switch(match);
        Shot(match,"Match");
        Button(match,"Площадка · повтор").PerformClick();
        var ice=Desks.Last();
        Back("rink",ice);ice.Close();
        Switch(cash);
        Shot(cash,"LiveBudget");
        match.Close();
        for(int i=0;i<100 && !Get<Button>("advanceDay").Enabled;i++)await Task.Delay(150);
        Check(Day==start+1 && Get<Form>("busyDesk")==null && Get<Button>("advanceDay").Enabled,"one completed day");
        Check(cash.Visible && card.Visible && GetActiveWindow()==cash.Handle,"day refresh leaves user in budget");
        var game=((IEnumerable)Call(Game,"MatchesOn",Day)).Cast<object>().First(x=>(int)Field(x,"Home")==Club || (int)Field(x,"Visitors")==Club);
        Open("OpenRink",office,game).Close();
        RosterInput();
    }
    static Form Edit(Form budget,string key){
        var panel=Field(budget,"Panel232");
        var grid=(ListView)Field(panel,"Grid");
        var row=grid.Items.Cast<ListViewItem>().First(x=>(string)Field(x.Tag,"Key")==key);
        Switch(budget);grid.SelectedItems.Clear();row.Selected=true;row.Focused=true;
        Call(panel,"Edit");
        var f=Desks.Last();
        Check(f.GetType().Name=="ClubEdit23",key);
        Back("editor",f);
        return f;
    }
    static void Enter(Form f){
        typeof(Form).GetMethod("ProcessDialogKey",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(f,new object[]{Keys.Enter});
    }
    static async Task Edits(){
        object target=null,proposal=null;
        foreach(var p in Players.Where(p=>(int)Field(p,"Team")==Team("Молот"))){
            var draft=Call(Game,"Draft73",p,Club,null);
            if((bool)Field(draft,"Rights"))continue;
            var reply=Call(Game,"Check73",draft,false);
            if((string)Field(reply,"Reason")==null){target=p;proposal=draft;break;}
        }
        Check(target!=null,"negotiable player");
        var offer=Open("OfferDesk73",target);
        var fee=Children(offer).OfType<NumericUpDown>().Single(x=>x.Maximum==10000);
        fee.Value+=1;
        Children(offer).OfType<NumericUpDown>().First(x=>x.Maximum==250).Value=(int)Field(proposal,"Wage");
        var price=fee.Value;
        var agree=Button(offer,"Подать заявку");
        Button(offer,"Запросить ответ").PerformClick();
        Log("TERMS "+string.Join(" | ",Children(offer).OfType<Label>().Select(l=>l.Text)));
        Check(agree.Enabled,"proposal reviewed");
        var package=Button(offer,"Обмен пакетом");
        if(package.Visible){package.PerformClick();var nested=Desks.Last();Back("package",nested);nested.Close();}
        var budget=Open("OpenClub232","budget");
        var card=Open("OpenAttributes",target);
        Switch(offer);
        Check(fee.Value==price && agree.Enabled,"draft retained");
        Shot(offer,"Offer");
        long start=Cash;
        Edit(budget,"budget/loan").Close();
        Edit(budget,"budget/loan").CancelButton.PerformClick();
        Check(start==Cash,"cancel and X");
        var first=Edit(budget,"budget/loan");
        var second=Edit(budget,"budget/loan");
        budget.Close();
        Check(second.Visible && first.Visible,"standalone editors");
        Switch(first);
        var accept=first.AcceptButton;
        Enter(first);accept.PerformClick();
        Check(first.IsDisposed && Cash==start+120000000,"one loan");
        Check(!((Button)second.AcceptButton).Enabled && second.Visible,"duplicate disabled");
        Switch(second);
        Enter(second);second.AcceptButton.PerformClick();
        Check(Cash==start+120000000,"duplicate Enter ignored");
        Check(offer.Visible && !agree.Enabled && fee.Value==price && card.Visible,"stale proposal rejected without losing draft");
        Shot(offer,"StaleOffer");
        agree.PerformClick();
        Check(Cash==start+120000000,"stale click");
        var copy=(string)Run("SaveSnapshot","RC14");
        var old=Desks;
        Run("ResumeSlot",copy,false);
        Check(old.All(f=>f.IsDisposed) && Desks.Length==0 && Cash==start+120000000,"snapshot and reload");
        accept.PerformClick();
        Check(Cash==start+120000000,"released controls inert");
        for(int i=0;i<3;i++){
            Open("OpenAttributes",Mine);
            var pick=Open("OpenCompare36",Mine);
            var temp=Open("OpenClub232","store");
            Desks[0].Close();temp.Close();
            Check(pick.IsDisposed && Desks.Length==0 && Get<IDictionary>("sync").Count==0 && Application.OpenForms.Count==1,"cleanup "+i);
        }
        await Task.Delay(50);
    }
    static void Visit(string name,params object[] args){
        var old=Desks;
        Run(name,args);
        var added=Desks.Except(old).ToArray();
        if(added.Length==0)throw new Exception("No new window for "+name);
        foreach(var f in added){
            Log("VISIT "+name+" "+f.GetType().Name+" "+f.Name+" "+f.Text);
            Back(name,f);
            f.Close();
        }
        Check(Desks.SequenceEqual(old),name+" released");
    }
    static Form From(Control source,string caption){
        var old=Desks;
        Button(source,caption).PerformClick();
        var f=Desks.Except(old).Last();
        Back(caption,f);
        return f;
    }
    static async Task Catalog(){
        var home=Mine;
        var away=Players.First(p=>(int)Field(p,"Team")==1);
        var menu=Open("OpenCareerMenu");
        var wizard=From(menu,"Новая карьера · выбрать лигу");
        ((Button)Field(wizard,"north")).PerformClick();
        From(wizard,"Состав клуба").Close();
        wizard.CancelButton.PerformClick();
        From(menu,"Звук и голы").Close();
        From(menu,"Настройки страницы").Close();
        From(menu,"Достижения").Close();
        menu.Close();
        foreach(var name in new[]{"OpenPsychologist","OpenFriendlySheet","OpenOdds","OpenDraft","OpenForeignDesk","OpenHistory","OpenClubPlans",
            "FinancialOpinion","OpenLeague","ConsultHead","ViewBrigades","OpenFunding41","Overview24","OpenStats41","OpenScoutMarket"}){
            Visit(name);
        }
        foreach(var name in new[]{"OpenLegacyAttributes","OpenPlayerHistory","OpenRole42","EditNumber","MentorWindow42","OpenRenewal41","OpenRelease42","OpenClubBids"})Visit(name,home);
        foreach(var name in new[]{"OpenSwap","OpenSingleSwap419","OpenScoutPickerV2"})Visit(name,away);
        Visit("TalkWindow42",home,Enum.ToObject(office.GetType().Assembly.GetType("HockeyOffice.Feedback42"),0));
        Visit("OpenTactics42",home,0);Visit("OpenProfile",home,office);
        Visit("Listing87",home,true);Visit("Listing87",home,false);
        Visit("OpenRoom",(object)null);Visit("OpenProgress",false);Visit("OpenProgress",true);
        Visit("OpenAcademy41",(object)null);Visit("OpenClub",1,office);
        Visit("OpenCombination",false);Visit("OpenCombination",true);
        Visit("OpenLicensing7",0);Visit("HistoryWindow5",0,-1,null,-1);
        Visit("Consult64",(object)null);
        var staff=Open("OpenStaffMarket",-1);
        var candidates=Children(staff).OfType<ListView>().SelectMany(l=>l.Items.Cast<ListViewItem>()).Select(x=>x.Tag).Where(t=>t?.GetType().Name=="StaffCandidate").ToArray();
        var deals=((IEnumerable)Field(Game,"StaffDeals")).Cast<object>();
        object Deal(object p)=>deals.FirstOrDefault(d=>(string)Field(d,"Name")== (string)Field(p,"Name"));
        var signed=candidates.FirstOrDefault(p=>Deal(p)!=null && (int)Field(Deal(p),"Club")!=Club);
        if(signed!=null)Visit("NegotiateStaff",signed,Deal(signed));
        var free=candidates.FirstOrDefault(p=>Deal(p)==null);
        if(free!=null)Visit("OfferOutside",free);
        Log("STAFF "+string.Join("/",Children(staff).OfType<Button>().Select(b=>b.Text)));
        staff.Close();
        foreach(var page in new[]{"budget","wages","flow","forecast","impact","sales","gate","store","partners","venue","works","health","staff","market","mail","news","moves","clubs","awards","players","records","allrecords","career"})
            Visit("OpenClub232",page);
        Visit("OpenMatch",true);
        // Same 1 August screen as the RC13 reproduction. No interval of play is requested.
        var practice=Open("OpenMatch",false);
        Check(Get<Form>("busyDesk")==practice,"practice viewer");
        var budget=Open("OpenClub232","budget");
        Back("practice with budget",practice);
        practice.Close();
        await Task.Delay(180);
        Check(budget.Visible && Get<Form>("busyDesk")==null && Day==0,"practice released");
        budget.Close();
        Visit("Prompt14","Проверка","Проверка",null,null,false);
        int calls=0;
        var q=Open("Prompt14","Проверка","Проверка",(Action)(()=>calls++),null,false);
        var yes=Button(q,"Подтвердить");yes.PerformClick();yes.PerformClick();
        Check(calls==1,"one confirmation");
        await Task.Delay(150);
    }
    static void Tab(Control c){
        while(!(c is TabPage))c=c.Parent;
        Tabs.SelectedTab=(TabPage)c;
    }
    static string Pay(string name,int filter){
        var box=Get<TextBox>("marketQuery");
        Tab(box);
        var list=Get<ListView>("players");
        var pool=Get<ComboBox>("pool73");
        pool.SelectedIndex=filter;
        box.Text=name;
        var rows=list.Items.Cast<ListViewItem>().Where(i=>i.Text.Contains(name)).ToArray();
        if(rows.Length==0)return "";
        var r=rows[0];r.Selected=true;r.EnsureVisible();
        string value=r.SubItems[r.SubItems.Count-1].Text;
        Log(name+" "+pool.Text+" "+value);
        return value;
    }
    static async Task Money(){
        string pan=Pay("Панарин",7);
        Check(pan=="10,1–12,0 млн USD","SKA Panarin");
        await Task.Delay(200);
        SendMessage(Get<ListView>("players").Handle,4116,(IntPtr)1400,IntPtr.Zero);
        Shot(office,"Dollar");
        var copy=(string)Run("SaveSnapshot","SKA");
        Run("StartCareer",Team("Лос-Анджелес"),"LAK",false);
        Tab(Roster);
        Check(Roster.Columns[8].Text.StartsWith("Под потолком, млн USD"),"cap caption");
        await Task.Delay(180);
        SendMessage(Roster.Handle,4116,(IntPtr)(Roster.Columns.Cast<ColumnHeader>().Take(8).Sum(c=>c.Width)-125),IntPtr.Zero);
        Shot(office,"Roster");
        var cap=Open("OpenCap82");
        await Task.Delay(220);
        var table=Children(cap).OfType<ListView>().Single();
        Check(table.Items.Count>20,"cap loaded");
        foreach(var name in new[]{"Панарин","Кларк"}){
            var person=Players.First(p=>(string)Field(p,"Name")!=null && ((string)Field(p,"Name")).Contains(name) && (int)Field(p,"Team")==Club);
            var row=table.Items.Cast<ListViewItem>().First(x=>(string)Field(x.Tag,"Id")== (string)Field(person,"Id"));
            table.SelectedItems.Clear();row.Selected=true;row.EnsureVisible();
            var nums=new[]{6,7,3}.Select(i=>long.Parse(new string(row.SubItems[i].Text.Where(char.IsDigit).ToArray()))).ToArray();
            Check(nums.SequenceEqual(name=="Панарин"?new long[]{1000000,12000000,11000000}:new long[]{1400000,7400000,7400000}),name+" salary cash charge");
            await Task.Delay(160);
            Shot(cap,name=="Панарин"?"Panarin":"Clarke");
        }
        Switch(office);
        foreach(int filter in new[]{1,7,0,1}){
            var gold=Pay("Голдобин",filter);var pedan=Pay("Педан",filter);
            Check(filter==7?gold=="" && pedan=="":gold=="81–100 млн ₽" && pedan=="41–60 млн ₽","filter "+filter);
        }
        await Task.Delay(200);
        SendMessage(Get<ListView>("players").Handle,4116,(IntPtr)1400,IntPtr.Zero);
        Shot(office,"Ruble");
        var list=Get<ListView>("players");
        Call(list,"SortColumn",list.Columns.Count-1);
        Run("Sync14",(object)null);
        Check(Get<TextBox>("marketQuery").Text=="Педан" && Get<ComboBox>("pool73").SelectedIndex==1 &&
            (int)Field(list,"Sorted14")==list.Columns.Count-1,"market search sort preserved");
        var old=Open("OpenAttributes",Mine);
        Run("ResumeSlot",copy,false);
        Check(Club==0 && cap.IsDisposed && old.IsDisposed && Desks.Length==0,"LAK to SKA slot");
        await Task.Delay(60);
    }
    static async Task Leagues(){
        Run("StartCareer",Team("Молот"),"VHL",false);
        var farm=Open("OpenFarm",7,null);
        await Task.Delay(260);
        var team=Children(farm).OfType<ComboBox>().Single(x=>x.Items.Contains("Все клубы ВХЛ"));
        team.SelectedItem="Молот";
        var grid=Children(farm).OfType<ListView>().Single();
        var row=grid.Items.Cast<ListViewItem>().First(x=>x.Text.Contains("Андриянов"));
        row.Selected=true;row.EnsureVisible();
        Check(row.SubItems[1].Text=="Молот" && row.SubItems[7].Text.Contains("Локомотив"),"assignment and owner");
        Shot(farm,"Molot");
        var profile=Open("OpenAttributes",row.Tag);
        Back("farm-card",farm);
        Check(row.Selected && team.Text=="Молот","VHL context");
        Button(farm,"Отказы").PerformClick();
        Back("farm-waivers",farm);
        var snapshot=(string)Run("SaveSnapshot","VHL");
        Run("StartCareer",Team("Лос-Анджелес"),"NHL",false);
        Check(farm.IsDisposed && profile.IsDisposed,"club switch");
        var cap=Open("OpenCap82");
        await Task.Delay(220);
        var question=From(cap,"Подбор советника");
        Check(question.Name=="Confirm14","NHL confirmation");
        var draft=Open("OpenDraft84");
        var market=Open("MarketDesk73");
        var trade=Open("OpenTrade82",(object)null);
        var world=Open("OpenInternational85",(object)null);
        await Task.Delay(190);
        Back("NHL stacked",cap);
        Shot(world,"International");
        question.CancelButton.PerformClick();
        var wire=Children(cap).OfType<Button>().Single(b=>b.Text.StartsWith("Отказы НХЛ ("));
        wire.PerformClick();
        var tip=Desks.Last();
        Back("waiver-tip",tip);
        tip.Close();
        // Seed an otherwise empty wire in this disposable career, using the game's own event.
        var other=Players.First(p=>(int)Field(p,"Team")==Club+1);
        Call(Game,"Start87",other);
        Run("Sync14",(object)null);
        wire.PerformClick();
        var nested=Desks.Last();
        Check(nested.Text.Contains("24 часа"),"waiver editor");
        Back("NHL waiver",nested);
        Shot(nested,"Waiver");
        cap.Close();
        Check(nested.Visible && market.Visible && draft.Visible && world.Visible,"nested window independent");
        var pending=Desks;
        Run("ResumeSlot",snapshot,false);
        Check(Club==Team("Молот") && pending.All(f=>f.IsDisposed) && Desks.Length==0,"switch to VHL slot");
        var menu=Open("OpenCareerMenu");
        await Task.Delay(120);
        var saves=Children(menu).OfType<ListView>().Single();
        var selected=saves.Items.Cast<ListViewItem>().Single(i=>Equals(i.Tag,snapshot));
        saves.SelectedItems.Clear();selected.Selected=true;
        var remove=From(menu,"Удалить выбранное");
        Check(remove.Name=="Confirm14","slot confirmation");
        remove.Close();
        Check(File.Exists(snapshot),"X kept slot");
        remove=From(menu,"Удалить выбранное");
        Button(remove,"Подтвердить").PerformClick();
        Check(!File.Exists(snapshot),"removed test copy only");
    }
    static async Task Economy(){
        var section=Get<Button[]>("sections");
        Tabs.SelectedTab=Get<TabPage>("economyPage");
        var body=Get<Control>("economyBody");
        section[9].PerformClick();
        Button(body,"Магазин").PerformClick();
        NumericUpDown Amount()=>Children(body).OfType<NumericUpDown>().First(x=>x.AccessibleName=="Заказать штук");
        Amount().Value=10;
        var card=Open("OpenAttributes",Mine);
        Run("Sync14",(object)null);
        Switch(office);
        Check(Amount().Value==10,"order quantity after tab and refresh");
        long start=Cash;
        var cancel=From(body,"Применить и заказать");
        cancel.CancelButton.PerformClick();
        Check(Cash==start && Amount().Value==10,"cancel purchase");
        var one=From(body,"Применить и заказать");
        var two=From(body,"Применить и заказать");
        Shot(one,"Purchase");
        var button=Button(one,"Подтвердить");
        button.PerformClick();
        long result=Cash;
        button.PerformClick();
        Button(two,"Подтвердить").PerformClick();
        Log("PAY "+start+" -> "+result+" -> "+Cash+" second="+Button(two,"Подтвердить").Enabled+" amount="+Amount().Value+" firstDisposed="+one.IsDisposed+" "+string.Join(" | ",Children(two).OfType<Label>().Select(l=>l.Text))+" "+Field(Get<object>("commerceState"),"Notice"));
        Check(result<start && Cash==result && !Button(two,"Подтвердить").Enabled && Amount().Value==0,"one paid purchase, duplicate stale");
        two.Close();
        Button(body,"Спонсоры").PerformClick();
        if(Children(body).OfType<Button>().Any(b=>b.Text=="Подписать" && b.Enabled))From(body,"Подписать").Close();
        section[2].PerformClick();
        await Task.Delay(170);
        var works=Children(body).First(c=>c.GetType().Name=="WorksDesk63");
        var project=Children(works).OfType<Button>().FirstOrDefault(c=>c.Text.StartsWith("Начать проект"));
        if(project!=null)From(works,project.Text).Close();
        Call(works,"SelectPage",6,-1);
        var loan=Children(works).OfType<Button>().FirstOrDefault(c=>c.Text.StartsWith("Оформить кредит"));
        if(loan!=null)From(works,loan.Text).Close();
        section[1].PerformClick();
        NumericUpDown Ticket()=>Children(body).OfType<NumericUpDown>().First(c=>c.AccessibleName=="Билет");
        decimal ticket=Ticket().Value+1;
        Ticket().Value=ticket;
        Switch(card);Run("Sync14",(object)null);
        Check(Ticket().Value==ticket,"ticket draft");
        Tabs.SelectedIndex=0;
        var cal=Open("RunCalendar",office,Day+1);
        for(int i=0;i<30 && !Get<Button>("advanceDay").Enabled;i++)await Task.Delay(200);
        Check(Day==1 && cal.Visible && Get<Button>("advanceDay").Enabled && Get<Form>("busyDesk")==null,"calendar released at target");
        var following=Open("RunCalendar",office,Day+1);
        cal.Close();
        Check(Get<Form>("busyDesk")==following,"old report cannot finish following day");
        following.Close();
        await Task.Delay(300);
        Check(Day==1 && Get<Button>("advanceDay").Enabled,"calendar cancelled without another day");
    }
    static object Make(string type,params object[] pairs){
        var t=office.GetType().Assembly.GetType("HockeyOffice."+type,true);
        var obj=Activator.CreateInstance(t,true);
        for(int i=0;i<pairs.Length;i+=2)t.GetField((string)pairs[i],Flags).SetValue(obj,pairs[i+1]);
        return obj;
    }
    static async Task Links(){
        foreach(TabPage page in Tabs.TabPages){
            Tabs.SelectedTab=page;
            Check(Tabs.SelectedTab==page,"page "+page.Text);
        }
        Tabs.SelectedIndex=0;
        var pt=Roster.Items[0].Bounds;
        Switch(office);
        Roster.Focus();
        Call(Roster,"OnMouseUp",new MouseEventArgs(MouseButtons.Right,1,17,pt.Y+pt.Height/2,0));
        var context=Get<ContextMenuStrip>("currentActions42");
        Check(context!=null && context.Visible,"right click");
        context.Items.Cast<ToolStripItem>().Single(x=>x.Text=="Характеристики").PerformClick();
        context.Close();
        var card=Desks.Single();
        Back("context menu",card);
        card.WindowState=FormWindowState.Minimized;
        Switch(office);
        Check((bool)Run("PreFilterMessage",Message.Create(Tabs.Handle,256,(IntPtr)Keys.F6,IntPtr.Zero)),"F6 message");
        var selector=Get<ContextMenuStrip>("windowMenu14");
        Check(selector!=null && selector.Visible,"F6");
        selector.Items[1].PerformClick();
        selector.Close();
        Check(card.WindowState!=FormWindowState.Minimized && GetActiveWindow()==card.Handle,"window list restored card");
        Back("card",card);
        var budget=Open("OpenClub232","budget");
        var panel=Field(budget,"Panel232");
        var rows=(ListView)Field(panel,"Grid");
        rows.SelectedItems.Clear();
        rows.Items.Cast<ListViewItem>().First(r=>(string)Field(r.Tag,"Key")=="budget/loan").Selected=true;
        Call(rows,"OnDoubleClick",EventArgs.Empty);
        var edit=Desks.Last();
        Check(edit.GetType().Name=="ClubEdit23","double-click");
        Back("double-click",edit);edit.Close();
        budget.Close();
        Run("EnqueueAward",1);
        Check(Get<Form>("notice").Visible,"award shown");
        Back("award",card);
        await Task.Delay(120);
        var award=Get<Form>("notice");
        award.Close();
        var player=Players.First(p=>(int)Field(p,"Team")==1);
        var report=Make("Report","PlayerId",Field(player,"Id"),"ReadyDay",Day,"Span",5,"Author","Скаут");
        ((IList)Field(Game,"Reports")).Add(report);
        Call(Game,"Observe31",player,report,false);
        var mail=Make("ClubMessage","PlayerId",Field(player,"Id"),"Day",Day,"Sender","Скаут","Subject","Отчёт готов","Body",(string)Field(player,"Name"));
        ((IList)Field(Game,"Inbox")).Add(mail);
        Run("Sync14",(object)null);
        var letters=Get<ListView>("letters");
        Tab(letters);
        letters.SelectedItems.Clear();
        letters.Items.Cast<ListViewItem>().Single(i=>i.Tag==mail).Selected=true;
        Call(letters,"OnDoubleClick",EventArgs.Empty);
        var reportForm=Desks.Last();
        Check(reportForm.Name=="ScoutReportV2","mail report");
        Back("mail",reportForm);
        var letter=Get<LinkLabel>("letterBody");
        if(letter.Links.Count!=0){
            Call(letter,"OnLinkClicked",new LinkLabelLinkClickedEventArgs(letter.Links[0]));
            Back("mail link",Desks.Last());
        }
        Run("CloseDesks");
        var staff=Open("OpenStaffMarket",5);
        var list=Children(staff).OfType<ListView>().First(l=>l.Items.Count>0);
        list.SelectedItems.Clear();list.Items[0].Selected=true;
        Visit("OpenEntity",staff,list.Items[0].Tag);
        var advice=From(staff,"Заключить контракт на 365 дней");
        Check(advice.Name=="Confirm14","staff terms");
        var yes=Button(advice,"Подтвердить");yes.PerformClick();
        long after=Cash;yes.PerformClick();
        Check(Cash==after && Call(Game,"ActiveFinancier")!=null,"one staff hire");
        Visit("FinancialOpinion");
        Visit("Consult64",(object)null);
        var coach=Call(Game,"HeadCard",Club);
        if(coach!=null)Visit("OpenCoachCard",coach);
    }
    static Type Kind(string type)=>office.GetType().Assembly.GetType("HockeyOffice."+type,true);
    static Form Create(string type,params object[] args)=>(Form)Activator.CreateInstance(Kind(type),Flags,null,args,null);
    static object Static(string type,string method,params object[] args)=>
        Kind(type).GetMethod(method,BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public).Invoke(null,args);
    static async Task Components(){
        var choice=Make("StaffOption64","Label","Бюджет","Detail","Тест","Action","budget");
        var pitch=Make("StaffPitch64","Subject","Тест","Body","Бюджет","Author","finance","From","Штаб");
        ((IList)Field(pitch,"Options")).Add(choice);
        var pitches=Array.CreateInstance(pitch.GetType(),1);pitches.SetValue(pitch,0);
        var staff=Create("StaffDesk64",office.Font,pitches,new string[0]);
        staff.GetType().BaseType.GetField("Accepted14",Flags).SetValue(staff,(Action)(()=>Run("OpenStaffOption64",choice,"budget")));
        Open("ShowDesk",staff,null);
        var second=From(staff,"Проверить бюджет");
        Check(staff.Visible && second.GetType().Name=="ClubWindow232","staff advice and budget");
        staff.Close();second.Close();
        var trophy=Open("ShowTrophies",office);
        var icons=Children(trophy).OfType<ListView>().Single();
        icons.Items[0].Selected=true;
        Call(icons,"OnDoubleClick",EventArgs.Empty);
        var badge=Desks.Last();Check(badge!=trophy,"badge");
        Back("badge",badge);badge.Close();
        From(trophy,"Сбросить выбранное").Close();trophy.Close();
        var other=Players.First(p=>(int)Field(p,"Team")==1);
        var counter=Make("ClubMessage","PlayerId",Field(Mine,"Id"),"OfferedId",Field(other,"Id"),"Day",Day,"Sender","Северсталь","Subject","Предложение обмена","Body","Тест");
        ((IList)Field(Game,"Inbox")).Add(counter);
        Visit("OpenCounter",counter);
        Run("ResumeSlot",Path.Combine(Directory.GetParent(root).FullName,"E05.xml"),false);
        Check(Club==0 && Day==35,"postgame fixture");
        var match=((IEnumerable)Call(Game,"MatchesOn",Day)).Cast<object>().First(x=>(int)Field(x,"Home")==Club || (int)Field(x,"Visitors")==Club);
        Visit("ShowMatchResult",match);
        Visit("ShowMatchSummary",match);
        var data=Static("Projection","Replay",Game,Static("Projection","GameId",match));
        var viewer=Create("CoopReplay",data);
        Open("ShowDesk",viewer,null);
        await Task.Delay(180);
        Back("season replay",viewer);
        viewer.Close();
        Visit("Consult64",(object)null);
    }
    static async Task Sale(){
        var budget=Open("OpenClub232","budget");
        var gate=Open("OpenClub232","impact");
        var grid=(ListView)Field(Field(gate,"Panel232"),"Grid");
        string quote=grid.Items.Cast<ListViewItem>().Select(i=>(string)Field(i.Tag,"Key")).First(k=>k?.StartsWith("quote/")==true);
        var editor=Edit(gate,quote);
        long cash=Cash;
        editor.AcceptButton.PerformClick();
        var report=Desks.Last();
        Back("preview",report);
        Check(report.Text=="Пробный расчёт" && Cash==cash,"no preview charge");
        report.Close();editor.Close();gate.Close();
        object selected=null;Form sale=null;
        foreach(ListViewItem who in Roster.Items){
            var bids=Open("OpenClubBids",who.Tag);
            var table=Children(bids).OfType<ListView>().Single();
            var bid=table.Items.Cast<ListViewItem>().FirstOrDefault(x=>(int)Field(x.Tag,"Buyer")<22 && (bool)Field(x.Tag,"Available"));
            if(bid!=null){
                bid.Selected=true;selected=who.Tag;sale=bids;break;
            }
            bids.Close();
        }
        Check(selected!=null,"buyer found");
        int count=Roster.Items.Count;
        var card=Open("OpenAttributes",selected);
        var history=Open("OpenPlayerHistory",selected);
        var market=Open("MarketDesk73");
        var release=Open("OpenRelease42",selected);
        if(Button(release,"Подтвердить расторжение").Enabled)
            From(release,"Подтвердить расторжение").Close();
        var first=From(sale,"Продать выбранному клубу");
        var second=From(sale,"Продать выбранному клубу");
        var ok=Button(first,"Подтвердить");
        ok.PerformClick();
        long result=Cash;
        Log("SALE "+((string)Field(selected,"Name"))+" "+(result-cash)+" "+Get<Control>("reply").Text);
        ok.PerformClick();Button(second,"Подтвердить").PerformClick();
        await Task.Delay(180);
        Check((int)Field(selected,"Team")!=Club && result>cash && result==Cash && Roster.Items.Count==count-1,"one sale");
        Check(!Button(second,"Подтвердить").Enabled && !Button(release,"Подтвердить расторжение").Enabled,"incompatible actions blocked");
        Check(card.Visible && history.Visible && market.Visible && budget.Visible && sale.IsDisposed,"views survive transaction");
        Check(Get<ListView>("players").Items.Cast<ListViewItem>().Any(item=>item.Tag==selected),"sold player on market");
        Shot(budget,"SaleBudget");
        Shot(second,"SaleReview");
    }
    static async Task Questions(){
        var reference=Path.GetFullPath(Path.Combine(root,"..","..","KHL_2026-08-01_research.json"));
        if(File.Exists(reference)){
            var legacy=Create("ResearchBook",reference);
            Open("ShowDesk",legacy,null);
            Check(legacy.Text.StartsWith("База КХЛ"),"legacy research book");
            legacy.Close();
        }
        var picker=Open("OpenScoutMarket");
        await Task.Delay(150);
        var scouts=Children(picker).OfType<ListView>().First(l=>l.Name=="SpecialistsV2");
        TabPage staffTab=null;
        for(Control parent=scouts.Parent;parent!=null;parent=parent.Parent)
            if(parent is TabPage page)staffTab=page;
        if(staffTab!=null)((TabControl)staffTab.Parent).SelectedTab=staffTab;
        foreach(string label in new[]{"Уволить","Нанять за"}){
            var action=Children(picker).OfType<Button>().First(b=>b.Text.StartsWith(label));
            foreach(ListViewItem item in scouts.Items){
                scouts.SelectedItems.Clear();item.Selected=true;
                if(action.Enabled && action.Visible)break;
            }
            if(action.Enabled && action.Visible)From(picker,action.Text).Close();
            else Log("UNAVAILABLE "+label);
        }
        var target=Players.First(p=>(int)Field(p,"Team")==1);
        var assign=Open("OpenScoutPickerV2",target);
        await Task.Delay(100);
        Children(assign).OfType<ComboBox>().Single(b=>b.Name=="Deep36").SelectedIndex=1;
        if(Button(assign,"Назначить").Enabled){
            var q=From(assign,"Назначить");Check(q.Name=="Confirm14","deep assignment");q.Close();
        }
        Run("CloseDesks");
        var listing=Open("Listing87",Mine,true);
        Button(listing,"Разместить объявление").PerformClick();
        Check(listing.IsDisposed,"post listing");
        var ad=Open("Listing87",Mine,true);
        var closeAd=From(ad,"Снять объявление");
        closeAd.CancelButton.PerformClick();
        Run("CloseDesks");
        var players=Get<ListView>("players");
        Tab(players);
        Get<ComboBox>("pool73").SelectedIndex=3;
        var send=Get<Button>("send");
        foreach(ListViewItem item in players.Items){
            players.SelectedItems.Clear();item.Selected=true;
            if(send.Enabled && (bool)Call(Game,"Domestic82",Club,item.Tag))break;
        }
        Check(send.Enabled,"free agent offer enabled");
        var question=From(office,send.Text);
        var wage=Get<NumericUpDown>("wage");
        wage.Value+=wage.Value==wage.Maximum?-1:1;
        Button(question,"Подтвердить").PerformClick();
        Check(!question.IsDisposed && !Button(question,"Подтвердить").Enabled,"edited terms stale");
        question.Close();
        var proposal=From(office,send.Text);
        var other=From(office,send.Text);
        Button(proposal,"Подтвердить").PerformClick();
        Button(other,"Подтвердить").PerformClick();
        Check(!Button(other,"Подтвердить").Enabled,"double offer blocked");
        Run("CloseDesks");
        Tabs.SelectedIndex=0;
        Run("StartCareer",Team("Лос-Анджелес"),"LAK",false);
        var trade=Open("OpenTrade82",(object)null);
        var confirm=From(trade,"Предложить обмен");
        var own=Children(trade).OfType<ComboBox>().First();
        own.SelectedIndex=1;
        Button(confirm,"Подтвердить").PerformClick();
        Check(!confirm.IsDisposed && !Button(confirm,"Подтвердить").Enabled,"changed NHL trade");
        confirm.Close();
        var world=Open("OpenInternational85",(object)null);
        await Task.Delay(250);
        ((CheckBox)Field(world,"available")).Checked=true;
        var grid=(ListView)Field(world,"Table");
        Log("INTERNATIONAL "+grid.Items.Count+" "+string.Join(",",Children(world).OfType<Button>().Where(b=>b.Enabled && b.Visible).Select(b=>b.Text)));
        var action85=Children(world).OfType<Button>().FirstOrDefault(b=>b.Visible && b.Enabled && (b.Text=="Предложить контракт" || b.Text=="Приобрести права"));
        if(grid.Items.Count!=0 && action85!=null)From(world,action85.Text).Close();
        var draft=Open("OpenDraft84");
        await Task.Delay(200);
        ((TabControl)Field(draft,"tabs")).SelectedIndex=2;
        var list=Children(draft).OfType<ListView>().Single(l=>l.Name=="DraftTable84_2");
        foreach(ListViewItem item in list.Items){
            if((bool)Field(item.Tag,"CanPass") || (bool)Field(item.Tag,"CanSign")){
                list.SelectedItems.Clear();item.Selected=true;item.EnsureVisible();break;
            }
        }
        Log("DRAFT "+string.Join(",",Children(draft).OfType<Button>().Where(b=>b.Enabled && b.Visible).Select(b=>b.Text)));
        var rights=Children(draft).OfType<Button>().FirstOrDefault(b=>b.Visible && b.Enabled && (b.Text.Contains("Отказаться") || b.Text.Contains("первый контракт")));
        if(rights!=null)From(draft,rights.Text).Close();
    }
    static async Task NhlReturn(){
        string path=Path.Combine(Directory.GetParent(root).FullName,"Nhl14-Manual.xml");
        Run("ResumeSlot",path,false);
        Check(Day==106 && Club==83 && !(bool)Field(Game,"DelegateDepth"),"N3 local manual copy");
        object Issue()=>Call(Game,"CheckRegistration82",Club);
        Check(Issue()!=null,"blocked before filing");
        Run("ManualDay",office);
        await Task.Delay(250);
        var cap=Desks.Single(f=>f.Text.Contains("регистрация и ведомость"));
        var alert=Desks.Single(f=>f.Name=="Notice14");
        Check(Children(alert).OfType<TextBox>().Any(x=>x.Text.Contains("Превышение")) && Day==106,"refusal without losing day");
        alert.Close();
        Back("filing",cap);
        var table=Children(cap).OfType<ListView>().Single();
        var row=table.Items.Cast<ListViewItem>().First(x=>(bool)Field(x.Tag,"Eligible") && (bool)Field(x.Tag,"Active"));
        table.SelectedItems.Clear();row.Selected=true;row.EnsureVisible();
        var question=From(cap,"Заявить LTIR");
        Check(question.Name=="Confirm14","non-modal LTIR approval");
        Switch(office);
        Check((bool)Run("PreFilterMessage",Message.Create(Tabs.Handle,256,(IntPtr)Keys.F6,IntPtr.Zero)),"F6");
        var list=Get<ContextMenuStrip>("windowMenu14");
        Check(list!=null && list.Visible,"window list during approval");
        list.Close();Switch(cap);Switch(question);
        Check(Day==106 && Issue()!=null,"focus did not approve");
        Button(question,"Подтвердить").PerformClick();
        await Task.Delay(250);
        Check(Issue()==null && Day==106,"LTIR applied once");
        Button(cap,"Подать заявку").PerformClick();
        await Task.Delay(200);
        Check(Children(cap).OfType<Label>().Any(l=>l.Text.Contains("Заявка принята")) && Day==106,"filed on the same day");
        cap.Close();
        string copy=(string)Run("SaveSnapshot","N3 refiled");
        Run("ResumeSlot",copy,false);
        Check(Day==106 && Issue()==null,"filed roster reload");
        Run("RunCalendar",office,(int?)107);
        for(int i=0;i<120 && (Day!=107 || (bool)Field(office,"Running14"));i++)await Task.Delay(100);
        Check(Day==107 && Issue()==null,"next date unlocked");
        foreach(var f in Desks.ToArray())f.Close();
    }

    static async Task Finance(){
        string fixture=Path.Combine(Directory.GetParent(root).FullName,"FinanceRequest14.xml");
        Run("ResumeSlot",fixture,false);
        await Task.Delay(250);
        var budget=Open("OpenClub232","budget");
        var other=Open("OpenClub232","budget");
        ListView grid(Form f)=>(ListView)Field(Field(f,"Panel232"),"Grid");
        string key(Form f)=>grid(f).Items.Cast<ListViewItem>().Select(x=>(string)Field(x.Tag,"Key"))
            .SingleOrDefault(x=>x!=null && x.StartsWith("budget/farm-41-"));
        var request=key(budget);
        Check(request!=null && key(other)==request,"two budgets, same request");
        budget.WindowState=FormWindowState.Minimized;
        Switch(office);
        Check((bool)Run("PreFilterMessage",Message.Create(Tabs.Handle,256,(IntPtr)Keys.F6,IntPtr.Zero)),"F6 message");
        var selector=Get<ContextMenuStrip>("windowMenu14");
        Check(selector.Visible,"F6 list");
        selector.Items[1].PerformClick();
        selector.Close();
        Check(budget.WindowState!=FormWindowState.Minimized,"budget restored");
        var first=Edit(budget,request);
        var second=Edit(other,request);
        Children(first).OfType<NumericUpDown>().Single().Value=50;
        long before=Cash;
        Switch(first);
        first.AcceptButton.PerformClick();
        await Task.Delay(300);
        Check(Cash==before-6000000 && key(budget)==null && key(other)==null,"both views updated, half paid");
        Check(!((Button)second.AcceptButton).Enabled,"stale reply");
        second.AcceptButton.PerformClick();
        Check(Cash==before-6000000,"duplicate ignored");
        second.Close();
        Shot(budget,"FarmAid");
        var slot=(string)Run("SaveSnapshot","Finance14");
        Run("ResumeSlot",slot,false);
        await Task.Delay(250);
        Check(Cash==before-6000000 && key(Open("OpenClub232","budget"))==null,"saved answer restored");
        Run("StartCareer",Team("СКА-ВМФ"),"VHL",false);
        var child=Open("OpenClub232","budget");
        Check(grid(child).Items.Cast<ListViewItem>().Any(x=>x.Text.StartsWith("Родитель")),"farm view");
        Shot(child,"Parent");
        Run("StartCareer",Team("Буран"),"VHL",false);
        var solo=Open("OpenClub232","budget");
        Check(grid(solo).Items.Cast<ListViewItem>().Any(x=>x.Text=="Своя выручка") &&
            !grid(solo).Items.Cast<ListViewItem>().Any(x=>x.Text.StartsWith("Родитель")),"independent view");
        Shot(solo,"Independent");
    }

    static async Task Starts(){
        foreach(var team in new[]{0,Team("Буран"),Team("Лос-Анджелес")}){
            if(team!=0)Run("StartCareer",team,"Integration "+team,false);
            Check(Club==team && Day==0 && (DateTime)Field(Game,"Date")==new DateTime(2026,8,1) &&
                (bool)Field(Game,"Active65") && (bool)Field(Game,"ValidData11") &&
                ((IEnumerable)Field(Game,"Offices7")).Cast<int>().Distinct().Count()==84,
                "three-league start "+team);
            var prior=Game;
            var cash=Cash;
            var counts=Roster.Items.Count;
            var slot=(string)Run("SaveSnapshot","Day zero "+team);
            Run("ResumeSlot",slot,false);
            Check(Game!=prior && Day==0 && Club==team && Cash==cash && counts>0 &&
                Roster.Items.Count==counts && (bool)Field(Game,"ValidData11"),"new career round trip "+team);
            Run("RunCalendar",office,(int?)1);
            for(int i=0;i<120 && (Day!=1 || (bool)Field(office,"Running14"));i++)await Task.Delay(100);
            Check(Day==1 && !(bool)Field(office,"Running14"),"next day "+team);
            foreach(var f in Desks.ToArray())f.Close();
        }
    }

    static async Task After(){
        if(mode=="starts"){await Starts();return;}
        if(mode=="finance"){await Finance();return;}
        if(mode=="nhl"){await NhlReturn();return;}
        if(mode=="questions"){await Questions();return;}
        if(mode=="sale"){await Sale();return;}
        if(mode=="components"){await Components();return;}
        if(mode=="links"){await Links();return;}
        if(mode=="economy"){await Economy();return;}
        if(mode=="leagues"){await Leagues();return;}
        if(mode=="money"){await Money();return;}
        if(mode=="catalog"){await Catalog();return;}
        if(mode=="edits"){await Edits();return;}
        if(mode=="match"){await Match();return;}
        var a=Open("OpenAttributes",Mine);
        var b=Open("OpenAttributes",Roster.Items[1].Tag);
        var cash=Open("OpenClub232","budget");
        var market=Open("MarketDesk73");
        a.Location=new Point(4,20);b.Location=new Point(70,50);
        b.WindowState=FormWindowState.Minimized;
        Switch(a);
        Run("OpenAttributes",Roster.Items[1].Tag);
        Check(GetActiveWindow()==b.Handle && b.WindowState==FormWindowState.Normal && Desks.Length==4,"restore by ID");
        var picker=Open("OpenCompare36",Mine);
        await Task.Delay(180);
        var search=Children(picker).OfType<TextBox>().First(x=>!x.ReadOnly);
        var ranking=Children(picker).OfType<ListView>().Single();
        search.Focus();
        SendMessage(search.Handle,258,(IntPtr)'а',IntPtr.Zero);
        Log("FILTER "+search.Text+" "+ranking.Items.Count);
        Check(search.Text=="а" && ranking.Items.Count>=3,"comparison text input");
        Call(ranking,"SortColumn",0);
        ranking.Items[2].Selected=true;
        var id=ranking.Items[2].Tag;
        Switch(b);
        Run("Sync14",(object)null);
        await Task.Delay(180);
        Check(GetActiveWindow()==b.Handle && search.Text=="а" && ranking.SelectedItems.Count==1 &&
            Equals(ranking.SelectedItems[0].Tag,id) && (int)Field(ranking,"Sorted14")==0,"comparison sort and ID");
        Switch(picker);
        Shot(picker,"Compare");
        picker.Close();
        Open("OpenCompare36",Mine).Close();
        Back("budget/card",a);
        var pt=a.Location;
        Run("Sync14",new object[]{null});
        await Task.Delay(350);
        Check(GetActiveWindow()==a.Handle && a.Location==pt && b.Visible && market.Visible,"sync keeps focus");
        Shot(a,"Card");
        Shot(cash,"Budget");
        cash.Close();Back("market",market);
        Check(a.Visible && b.Visible,"independent close");
    }
    [STAThread] static int Main(string[] args)
    {
        root=Path.GetFullPath(args[0]);mode=args[1];
        if(Directory.Exists(root))throw new IOException("New test profile required");
        Directory.CreateDirectory(root);
        Environment.SetEnvironmentVariable("HOCKEY_HOME",root);
        Environment.SetEnvironmentVariable("HOCKEY_FINANCE_RC10",null);
        Environment.SetEnvironmentVariable("HOCKEY_OPENING31",null);
        Application.ThreadException+=(s,e)=>Fail(e.Exception);
        var app=Assembly.LoadFrom(Path.GetFullPath("HockeyOffice.exe"));
        try{
            EventHandler ready=null;
            ready=(s,e)=>{
                Application.Idle-=ready;
                var pick=Application.OpenForms.Cast<Form>().Single(x=>x.GetType().Name=="ChooseLeague73");
                pick.AcceptButton.PerformClick();
                Watch(()=>{office=Application.OpenForms.Cast<Form>().Single(x=>x.GetType().Name=="Office");_ = Test();});
            };
            Application.Idle+=ready;
            app.EntryPoint.Invoke(null,new object[]{new string[0]});
            Check(office!=null && office.IsDisposed && Application.OpenForms.Count==0,"exit and cleanup");
            return 0;
        }catch(Exception ex){Log(ex.ToString());return 1;}
    }
}
