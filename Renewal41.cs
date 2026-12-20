using System;
using System.Drawing;
using System.Windows.Forms;
namespace HockeyOffice {
 internal partial class Office {
    string ShortDevelopment41(Player p){
        string line=game.DevelopmentText(p);
        int start=line.IndexOf("физический пик",StringComparison.Ordinal);
        return start<0?line:"Физический пик"+line.Substring(start+"физический пик".Length);
    }
    internal void OpenRenewal41(Player p)=>RenewalDesk64(p,2);
    internal void RenewalDesk64(Player p,int initialYears){
        bool nhl=Nhl82.Is(p.Team);
        string title="Продление · "+p.Name;
        if(FocusPlayerDesk42(title,p))return;
        var f=new Form{Text=title,Tag=p.Id,Font=Font,MinimumSize=new Size(555,600),Size=new Size(685,730),StartPosition=FormStartPosition.CenterParent};
        var table=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(17),RowCount=7,ColumnCount=2,BackColor=Color.FromArgb(242,247,252)};
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,42));table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,58));
        foreach(int px in new[]{0,42,42,42,177,46,74})table.RowStyles.Add(new RowStyle(px==0?SizeType.Percent:SizeType.Absolute,px==0?100:px));
        var head=new TextBox{ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,BackColor=table.BackColor,ForeColor=Color.FromArgb(17,54,90),Dock=DockStyle.Fill,BorderStyle=BorderStyle.None};
        var years=new NumericUpDown{Minimum=1,Maximum=4,Value=initialYears,Dock=DockStyle.Fill};
        var cash=new NumericUpDown{Minimum=nhl?NhlRules82.MinOffer(p.ContractEnd41):1,Maximum=250,Dock=DockStyle.Fill};
        var role=new ComboBox{Dock=DockStyle.Fill,DropDownStyle=ComboBoxStyle.DropDownList};
        
        role.Items.AddRange(Hockey.Roles);
        role.SelectedIndex=game.RenewalRole64(p);
        var quote=new TextBox{ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,BackColor=table.BackColor,BorderStyle=BorderStyle.None,Dock=DockStyle.Fill,ForeColor=Color.FromArgb(9,72,109)};
        var result=new Label{Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft};
        var ok=new Button{Text="Подписать продление",BackColor=Color.FromArgb(14,79,130),ForeColor=Color.White,Dock=DockStyle.Fill,FlatStyle=FlatStyle.Flat};
        var match=new Button{Text="Сумма по запросу",Dock=DockStyle.Fill};
        table.Controls.Add(head,0,0);table.SetColumnSpan(head,2);
        int row=1;
        foreach(string label in new[]{"Срок, сезоны","Обещанная роль",nhl?"Оклад, × 100 тыс. USD за сезон":"Зарплата, млн ₽ за сезон"})table.Controls.Add(new Label{Text=label,Dock=DockStyle.Fill},0,row++);
        table.Controls.Add(years,1,1);table.Controls.Add(role,1,2);table.Controls.Add(cash,1,3);
        table.Controls.Add(quote,0,4);table.SetColumnSpan(quote,2);table.Controls.Add(match,0,5);table.Controls.Add(ok,1,5);
        table.Controls.Add(result,0,6);table.SetColumnSpan(result,2);f.Controls.Add(table);
        Func<int> ask=()=>game.RenewalAsk41(p,(int)years.Value,role.SelectedIndex);
        Action refresh=delegate{
            if(p.Team!=game.Club||p.Retired||p.JuniorRights){ok.Enabled=match.Enabled=false;quote.Text="Игрок больше не доступен для продления.";return;}
            var market=game.MarketFactors41(p);
            head.Text=p.Name+"  ·  "+p.Position+"\r\n"+game.DealText41(p)+
                "\r\nРынок "+(nhl?NhlRules82.Usd((long)Math.Round(game.LeagueWage42(p,p.Team)*100000)):market.Value+" млн ₽")+". "+(p.Opening==null?"":"Рейтинг "+p.Opening.Rating+" → "+p.Overall+". ")+
                "Влияют результаты, возраст, срок, роль и доверие."+
                "\r\nДоверие к владельцу "+p.TrustOwner+"  ·  к тренеру "+p.TrustCoach+"  ·  мораль "+Math.Round(p.Morale)+
                "\r\nНовая роль действует с начала продления. Ниже 82% запроса — пауза на неделю.";
            quote.Text=Estimate231(Contract231(p,"renew",(int)cash.Value,(int)years.Value,role.SelectedIndex))+
                (nhl?"\r\nС 01.07.":"\r\nС 01.06.")+p.ContractEnd41+(nhl?" по 30.06.":" по 31.05.")+(p.ContractEnd41+(int)years.Value)+".";
            ok.Enabled=match.Enabled=p.NextWage41<=0 && game.Day>=p.Cooldown41 && !Career.Refuses42(p);
            if(nhl && game.RenewalWindow82(p)!=null)ok.Enabled=match.Enabled=false;
            if(p.NextWage41>0)quote.Text="Продление уже подписано. Условия указаны выше.";
            else if(p.Cooldown41>game.Day)quote.Text="Агент вернётся "+game.DateOf(p.Cooldown41)+".";
        };
        match.Click+=(s,e)=>cash.Value=Math.Min(250,ask());
        cash.ValueChanged+=(s,e)=>refresh();years.ValueChanged+=(s,e)=>refresh();role.SelectedIndexChanged+=(s,e)=>refresh();
        ok.Click+=(s,e)=>{result.Text=Decide231(Contract231(p,"renew",(int)cash.Value,(int)years.Value,role.SelectedIndex).Confirmed());refresh();};
        head.TabStop=false;quote.TabStop=false;f.ActiveControl=years;
        refresh();cash.Value=Math.Min(250,ask());ShowDesk(f,refresh);
    }
 }
}
