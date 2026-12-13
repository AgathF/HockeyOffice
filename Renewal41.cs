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
    internal void OpenRenewal41(Player p){
        string title="Продление · "+p.Name;
        if(FocusDesk(title))return;
        var f=new Form{Text=title,Font=Font,MinimumSize=new Size(555,570),Size=new Size(665,660),StartPosition=FormStartPosition.CenterParent};
        var table=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(17),RowCount=7,ColumnCount=2,BackColor=Color.FromArgb(242,247,252)};
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,42));table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,58));
        foreach(int px in new[]{0,42,42,42,120,46,74})table.RowStyles.Add(new RowStyle(px==0?SizeType.Percent:SizeType.Absolute,px==0?100:px));
        var head=new TextBox{ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,BackColor=table.BackColor,ForeColor=Color.FromArgb(17,54,90),Dock=DockStyle.Fill,BorderStyle=BorderStyle.None};
        var years=new NumericUpDown{Minimum=1,Maximum=4,Value=2,Dock=DockStyle.Fill};
        var cash=new NumericUpDown{Minimum=1,Maximum=250,Dock=DockStyle.Fill};
        var role=new ComboBox{Dock=DockStyle.Fill,DropDownStyle=ComboBoxStyle.DropDownList};
        
        role.Items.Clear();for(int idx=0;idx<3;idx++)role.Items.Add(Hockey.Roles[idx]+"  ·  "+(idx+1)+" из 3 игр");
        role.SelectedIndex=p.Overall>=83?2:p.Overall>=75?1:0;
        var quote=new TextBox{ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,BackColor=table.BackColor,BorderStyle=BorderStyle.None,Dock=DockStyle.Fill,ForeColor=Color.FromArgb(9,72,109)};
        var result=new Label{Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft};
        var ok=new Button{Text="Подписать продление",BackColor=Color.FromArgb(14,79,130),ForeColor=Color.White,Dock=DockStyle.Fill,FlatStyle=FlatStyle.Flat};
        var match=new Button{Text="Сумма по запросу",Dock=DockStyle.Fill};
        table.Controls.Add(head,0,0);table.SetColumnSpan(head,2);
        int row=1;
        foreach(string label in new[]{"Срок, сезоны","Обещанная роль","Гарантия, млн ₽ в год"})table.Controls.Add(new Label{Text=label,Dock=DockStyle.Fill},0,row++);
        table.Controls.Add(years,1,1);table.Controls.Add(role,1,2);table.Controls.Add(cash,1,3);
        table.Controls.Add(quote,0,4);table.SetColumnSpan(quote,2);table.Controls.Add(match,0,5);table.Controls.Add(ok,1,5);
        table.Controls.Add(result,0,6);table.SetColumnSpan(result,2);f.Controls.Add(table);
        Func<int> ask=()=>game.RenewalAsk41(p,(int)years.Value,role.SelectedIndex);
        Action refresh=delegate{
            if(p.Team!=game.Club||p.Retired||p.JuniorRights){ok.Enabled=match.Enabled=false;quote.Text="Игрок больше не доступен для продления.";return;}
            var market=game.MarketFactors41(p);
            head.Text=p.Name+"  ·  "+p.Position+"\r\n"+game.DealText41(p)+
                "\r\nРынок "+market.Value+" млн ₽. "+(p.Opening==null?"":"Рейтинг "+p.Opening.Rating+" → "+p.Overall+". ")+
                "Влияют результаты, возраст, срок, роль и доверие."+
                "\r\nДоверие к владельцу "+p.TrustOwner+"  ·  к тренеру "+p.TrustCoach+"  ·  мораль "+Math.Round(p.Morale)+
                "\r\nРоль определяет минимум выходов за три игры. Предложение ниже 82% запроса прервёт переговоры на неделю.";
            quote.Text="Запрос агента  "+ask()+" млн ₽   /   лимит "+(p.AgeIn(p.ContractEnd41+(int)years.Value-1)<=20?"по возрасту не применяется":game.FutureRoom41(p,(int)years.Value)+" млн ₽") +"\r\nС 01.06."+p.ContractEnd41+" по 31.05."+(p.ContractEnd41+(int)years.Value)+". Сейчас условия не меняются.\r\n"+game.RenewPreview41(p,(int)years.Value,(int)cash.Value);
            ok.Enabled=match.Enabled=p.NextWage41<=0&&game.Day>=p.Cooldown41;
            if(p.NextWage41>0)quote.Text="Продление уже подписано. Условия указаны выше.";
            else if(p.Cooldown41>game.Day)quote.Text="Агент вернётся "+game.DateOf(p.Cooldown41)+".";
        };
        match.Click+=(s,e)=>cash.Value=Math.Min(250,ask());
        cash.ValueChanged+=(s,e)=>refresh();years.ValueChanged+=(s,e)=>refresh();role.SelectedIndexChanged+=(s,e)=>refresh();
        ok.Click+=(s,e)=>{result.Text=Change(()=>game.Renew41(p,(int)years.Value,(int)cash.Value,role.SelectedIndex));refresh();};
        head.TabStop=false;quote.TabStop=false;f.ActiveControl=years;
        refresh();cash.Value=Math.Min(250,ask());ShowDesk(f,refresh);
    }
 }
}