using System;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    public sealed class FarmRequest14
    {
        [XmlAttribute] public int Parent,Day,Due;
        [XmlAttribute] public long Amount;
    }

    public partial class Career
    {
        internal int PayingParent14(int farm)
        {
            int parent=Parent14(farm);
            return parent>=0 && Finance65[farm].Bills.Any(x=>x.Year==SeasonYear && x.Source=="farm" &&
                x.Peer==parent && x.Value>0)?parent:-1;
        }

        int LatestWage14(int t)=>Finance65[t].Bills.Where(x=>x.Source=="pay" && x.Remaining<0)
            .Select(x=>x.Due).DefaultIfEmpty(-1).Max();

        long Need14(int t)
        {
            var a=Accounts[t];var b=Finance65[t];
            return Math.Min(b.Left(a.Trust),Math.Min(a.Unpaid73,Math.Max(0,a.Unpaid73-Money(t))));
        }

        internal long Offer14(int farm)
        {
            var r=Finance65[farm].Request14;
            if(r==null || r.Parent!=PayingParent14(farm))return 0;
            int parent=r.Parent;
            if(Finance65[parent].Drawn>0 || Finance65[parent].Bad>0)return 0;
            long spare=Math.Min(Available14(parent)-Accounts[parent].Accrued,Project65(parent,30).Plan.Low);
            return Math.Max(0,Math.Min(spare,Math.Min(Need14(farm),r.Amount)));
        }

        ClubPlan232 AskFarm14(int t,int parent,long amount)
        {
            var book=Finance65[t];
            int due=LatestWage14(t);
            if(amount<=0 || due<0 || book.LastAsk14>=due || book.Request14!=null)
                return Denied232(HelpText65(t));
            return Plan232("Заявка на "+ClubMoney86.Amount(t,amount)+" в клуб «"+Hockey.Clubs[parent]+
                "». Только на долг игрокам. Возможна частичная выплата или отказ. Лимит зарплат не изменится.",()=>{
                book.Version=2;
                book.LastAsk14=due;
                book.Request14=new FarmRequest14{Parent=parent,Day=Day,Due=due,Amount=amount};
                Changed62(parent);
                if(Managed(parent) && !Finance65[parent].DelegateFarm14)
                    MailTo(parent,"Бухгалтерия","Запрос помощи от клуба «"+Hockey.Clubs[t]+"»",
                        "Запрошено "+ClubMoney86.Amount(parent,amount)+". Бюджет → Мой клуб → Помощь фарму.",Day);
                else AnswerFarm14(Computer232(parent),t,due,100,true);
            },pending:true);
        }

        internal ClubResult232 AnswerFarm14(ClubActor232 actor,int farm,int due,int percent,bool apply)
        {
            return Decide232(actor,apply,t=>{
                if(!Active65 || farm<0 || farm>=Finance65.Length || percent<0 || percent>100)
                    return Denied232("Проверьте запрос и долю выплаты.");
                var book=Finance65[farm];var r=book.Request14;
                if(r==null || r.Parent!=t || due!=r.Due || PayingParent14(farm)!=t)
                    return Denied232("Запрос закрыт или соглашение изменилось.");
                long amount=Offer14(farm)*percent/100;
                if(percent>0 && amount==0 && !actor.Automatic)
                    return Denied232("Свободных средств или подтверждённого долга нет.");
                string text=(amount>0?"Выплата "+ClubMoney86.Amount(t,amount):"Отказ")+
                    " · "+Hockey.Clubs[farm]+". Свободно после решения "+ClubMoney86.Amount(t,Available14(t)-amount)+
                    ". Расход уменьшит результат года. Лимит зарплат не меняется.";
                return Plan232(text,()=>{
                    book.Request14=null;
                    if(amount>0)
                    {
                        var a=Accounts[farm];
                        if(book.Drawn==0)a.Trust=Math.Max(0,a.Trust-14);
                        book.Drawn+=amount;a.RescueYear73=SeasonYear;
                        string id=SeasonYear+"/farmAid/"+Terms65.Club(t)+"/"+book.Club+"/"+due;
                        Bill65 leg(int team,int peer,long value)
                        {
                            var bill=new Bill65{Contract=id,Id=id+"/"+Terms65.Club(team),Source="farmAid",
                                From=Terms65.Club(t),To=book.Club,Peer=peer,Year=SeasonYear,Currency="RUB",
                                Accrued=r.Day,Due=Day,Value=value};
                            Finance65[team].Bills.Add(bill);
                            return bill;
                        }
                        var debit=leg(t,farm,-amount);
                        var credit=leg(farm,t,amount);
                        SettleBill65(t,debit);SettleBill65(farm,credit);
                        PayWages65(farm,false,amount);
                    }
                    Changed62(farm);
                    if(Managed(farm))MailTo(farm,"Бухгалтерия","Ответ клуба «"+Hockey.Clubs[t]+"»",
                        amount==0?"Помощь не согласована. Долг сохранён.":
                        "Направлено игрокам "+ClubMoney86.Amount(farm,amount)+". "+PayInfo73(farm),Day);
                },-amount);
            },Delegation232.FarmAid);
        }

        internal void ReviewRequests14()
        {
            foreach(int farm in Vhl7())
            {
                var b=Finance65[farm];var r=b.Request14;
                if(r==null)continue;
                if(Need14(farm)==0 || r.Parent!=PayingParent14(farm))
                {
                    b.Request14=null;Changed62(r.Parent);Changed62(farm);
                }
                else if(!Managed(r.Parent) || Finance65[r.Parent].DelegateFarm14)
                    AnswerFarm14(Computer232(r.Parent),farm,r.Due,100,true);
            }
        }
    }
}
