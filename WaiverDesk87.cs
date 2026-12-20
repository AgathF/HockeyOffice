using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    // One scoped option per eligible destination. Nothing here describes
    // other bidders, the owner's budget, internal IDs or scouting evidence.
    public sealed class WaiverChoice87
    {
        public string Id,Name,Label,Text,Kind,Arg;
        public int Option;
        public bool Submit;
    }
    public partial class Career
    {
        internal IEnumerable<WaiverChoice87> WaiverChoices87(Player p,int t)
        {
            if(p==null || p.Retired || p.Team<0 || p.Relief || p.JuniorRights)yield break;
            bool nhl=Nhl82.Is(t),lower=Lower7(t);
            const string label="Выставить в список отказов";
            WaiverChoice87 Choice(string caption,string text,string kind=null,string arg=null,int option=0,bool submit=false)=>
                new WaiverChoice87{Id=p.Id,Name=p.Name,Label=caption,Text=text,Kind=kind,Arg=arg,Option=option,Submit=submit};
            if(p.Team!=t)
            {
                if(Loan24(p,t))
                    yield return Choice(label+" · недоступно","Командированным игроком распоряжается головной клуб.");
                if(p.WaiverUntil<=Day || !WaiverPool87(t).Contains(p))yield break;
                bool existing=p.Claims.Contains(t);
                string issue=existing?null:nhl || lower?ClaimIssue87(p,t):MayClaim(p,t)?null:"Проверьте лимиты клуба, сроки и регистрацию.";
                string terms=nhl?"Нагрузка "+NhlRules82.Usd(Rate82(p,CapYear82).Net)+", тариф ≈ "+NhlRules82.Usd(WaiverFee87(p))+".":
                    p.Wage+" млн ₽ в год без компенсации.";
                string text=p.Name+" · "+Hockey.Clubs[p.Team]+" · решение "+DateOf(p.WaiverUntil)+
                    ".\r\nПрежний договор до "+p.ContractEnd41+" г. "+terms+"\r\n"+
                    (existing?"Ваша заявка принята.":issue??"Отзыв заявки возможен до расчёта.");
                yield return Choice(existing?"Отозвать заявку с отказов…":issue==null?"Забрать с отказов…":"Отказы · почему нельзя подать заявку?",
                    text,issue!=null?null:nhl?"cap82":"claim",nhl?(existing?"unclaim87":"claim87"):null,submit:!nhl && !existing);
                yield break;
            }
            if(p.WaiverUntil>Day){yield return Choice("Список отказов · до "+DateOf(p.WaiverUntil),WaiverText87(p));yield break;}
            if(!Players.Contains(p))yield break;
            if(nhl)
            {
                bool applies=ReserveIssue36(p,false)==null && !Exempt87(p,out _);
                yield return Choice(label+(applies?"…":" · условия"),WaiverText87(p),applies?"cap82":null,applies?"send":null);
                yield break;
            }
            if(lower)
            {
                var issue=VhlIssue87(p,t);
                yield return Choice(label+(issue==null?"…":" · условия"),issue??WaiverText87(p),issue==null?"vhlwaiver87":null);
                yield break;
            }
            string reason=p.CanGoDirect?WaiverText87(p):!OpenWaiverDate?"Процедура КХЛ закрыта после 23 января.":
                p.ReturnDay>Day?"Игрок травмирован.":p.ListedUntil42>Day?"Прежде снимите объявление с рынка.":null;
            var farms=Farms7().Where(a=>a.Parent==t && FarmSlot(t,a.Id)).ToArray();
            if(reason==null && farms.Length==0)reason="Нет свободного места у партнёра ВХЛ.";
            if(reason!=null){yield return Choice(label+" · условия",reason);yield break;}
            foreach(var a in farms)
            {
                string issue=Registration73(Registry7.VSlot(a.Id),p,loan:true);
                yield return issue==null
                    ? Choice(label+" · "+a.Name+"…",WaiverText87(p)+" Партнёр — "+a.Name+".","down",option:a.Id)
                    : Choice(label+" · "+a.Name+" · условия",issue);
            }
        }

        internal WaiverChoice87[] WaiverBoard87(int t)=>Players.Where(p=>p.Team==t)
            .Concat(WaiverPool87(t)).Concat(Farm.Where(p=>Loan24(p,t))).Distinct()
            .SelectMany(p=>WaiverChoices87(p,t)).ToArray();
    }

    internal static class WaiverDesk87
    {
        internal static void Confirm(IWin32Window owner,WaiverChoice87 choice,Action send)
        {
            if(choice.Kind==null)MessageBox.Show(owner,choice.Text,choice.Name);
            else if(DeskCommands231.Confirm(owner,choice.Name,choice.Text+"\r\n\r\n"+choice.Label.TrimEnd('…')+"?"))send();
        }
    }

    internal partial class Office
    {
        void WaiverMenu87(Player p,Action<string,Action> add)
        {
            foreach(var choice in game.WaiverChoices87(p,game.Club))
                add(choice.Label,()=>{
                    var order=choice.Kind==null?null:NewOrder231(choice.Kind,p,choice.Option,choice.Submit,choice.Arg);
                    WaiverDesk87.Confirm(this,choice,()=>Decide231(order));
                });
        }
    }
    internal sealed partial class CoopDesk
    {
        void WaiverMenu87(PlayerRow p,Action<string,Action> add)
        {
            var state=State;
            foreach(var choice in state.Sport.Waivers87.Where(x=>x.Id==p.Id))
                add(choice.Label,()=>WaiverDesk87.Confirm(this,choice,
                    ()=>Send23(Order.Make(state,choice.Kind,p.Id).With(choice.Option,choice.Submit,choice.Arg))));
        }
    }
}
