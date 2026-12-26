using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        const string Pool15="solidarity15";
        static long RecoveryIncome15(ClubEntry e)=>e.Trace65?.Source==Pool15?e.League:0;

        // All arithmetic in ledger units, never payroll-display millions. A league
        // can share realised surpluses only with clubs in its own current field.
        internal long ReferencePay15(int t)=>Nhl82.Is(t)?10*NhlRules82.Lower(SeasonYear):
            Lower7(t)?Base14.Payroll(Terms65.All[t]):KhlRules41.Floor(SeasonYear)*Million41;
        internal long RecoveryLimit15(int t)=>ReferencePay15(t)/(Lower7(t)?4:2);
        internal long RecoveryUsed15(int t)=>Accounts[t].Journal.Where(e=>e.Day>=August(SeasonYear) &&
            e.Trace65?.Source==Pool15).Sum(e=>e.Net);

        long Need15(int t,int month)
        {
            var a=Accounts[t];var b=Finance65[t];
            if(a.Unpaid73<=0 || b.Bought || b.Request14!=null)return 0;
            // Do not subsidise an isolated late cheque or a spending spree. Previous
            // July arrears qualify even if subsequent FIFO payments moved the oldest bill.
            if(!b.History.Any(h=>h.Year==SeasonYear-1 && h.Arrears>0) &&
                !b.Bills.Any(x=>x.Source=="pay" && x.Remaining<0 && Day-x.Due>=30))return 0;
            long basis=ReferencePay15(t);
            long ceiling=basis*(Lower7(t)?105:Nhl82.Is(t)?125:120)/100;
            long billed=b.Bills.Where(x=>x.Year==SeasonYear && x.Source=="pay").Sum(x=>-x.Value);
            if(Math.Max(AnnualWages(t),billed*12/month)>ceiling)return 0;
            long used=RecoveryUsed15(t);
            if(used<0)return 0;
            return Math.Max(0,Math.Min(a.Unpaid73,RecoveryLimit15(t)*month/12-used));
        }

        long Excess15(int t)
        {
            var a=Accounts[t];var b=Finance65[t];var p=Terms65.All[t];
            if(a.Unpaid73>0 || b.Drawn>0 || b.Bad>0 || Money(t)<=p.Reserve)return 0;
            long already=-RecoveryUsed15(t);
            if(already<0)return 0;
            long surplus=a.Journal.Where(e=>e.Day>=August(SeasonYear) && e.Trace65.Source!=Pool15)
                .Sum(e=>e.Net-e.Rescue73-Aid20(e)-Capital21(e)-Math.Max(0,e.DebtFlow)-Math.Max(0,e.Other));
            // Up to one fifth of realised surplus, capped at 1/8 of CF1 reference.
            long room=Math.Min(surplus/5,p.Reference/8)-already;
            if(room<=0)return 0;
            var view=Project65(t,90).Plan;
            long safe=Math.Min(Available14(t)-a.Accrued-a.Debt,view.Low-view.Bids)-p.Reserve;
            return Math.Max(0,Math.Min(safe,room));
        }

        // Pro rata with exact integer conservation. Only the last positive
        // participant may receive the final remainder. No implicit fund balance.
        static long[] Shares15(long[] weights,long total)
        {
            long sum=weights.Sum();
            var parts=new long[weights.Length];
            for(int i=0;i<parts.Length && sum>0;i++)
            {
                parts[i]=(long)((decimal)total*weights[i]/sum);
                total-=parts[i];sum-=weights[i];
            }
            return parts;
        }

        void PairRecovery15(int payer,int receiver,long amount)
        {
            string from=Terms65.Club(payer),to=Terms65.Club(receiver);
            string contract=Pool15+"/"+Day+"/"+from+"/"+to;
            void Leg(int team,int peer,long value)
            {
                var trace=new Bill65{Contract=contract,Source=Pool15,Peer=peer,From=from,To=to,Accrued=Day,Due=Day};
                Post(team,new ClubEntry{Day=Day,Description="Распределение лиги · зарплатный долг",
                    League=Math.Max(0,value),Operations=Math.Max(0,-value),Trace65=trace});
                Changed62(team);
            }
            Leg(payer,receiver,-amount);
            Leg(receiver,payer,amount);
        }

        internal void Recover15()
        {
            if(!Active65 || Date.AddDays(1).Month==Date.Month)return;
            int month=(Date.Month+4)%12+1;
            foreach(var league in Offices7.Where(t=>!Khl7().Contains(t) && (Vhl7().Contains(t) || Nhl82.Is(t)))
                .GroupBy(t=>Nhl82.Is(t)?2:1))
            {
                var teams=league.OrderBy(t=>t).ToArray();
                if(teams.Any(t=>Accounts[t].Journal.Any(e=>e.Day==Day && e.Trace65?.Source==Pool15)))continue;
                var needs=teams.Select(t=>Need15(t,month)).ToArray();
                if(needs.Sum()==0)continue;
                var excess=teams.Select(Excess15).ToArray();
                long total=Math.Min(needs.Sum(),excess.Sum());
                if(total<=0)continue;
                var send=Shares15(excess,total);var take=Shares15(needs,total);
                int donor=0;
                for(int i=0;i<take.Length;i++)
                {
                    if(take[i]==0)continue;
                    long left=take[i];
                    while(left>0)
                    {
                        while(send[donor]==0)donor++;
                        long part=Math.Min(left,send[donor]);
                        PairRecovery15(teams[donor],teams[i],part);
                        send[donor]-=part;left-=part;
                    }
                    int t=teams[i];
                    // The payment goes directly to the oldest wage bills even
                    // at negative cash. Do not forgive debt or reorder payables.
                    PayWages65(t,false,take[i]);
                    if(Managed(t))MailTo(t,"Лига","Выплата игрокам из распределения лиги",
                        ClubMoney86.Amount(t,take[i])+" направлено на старейшие счета. "+PayInfo73(t),Day);
                }
            }
        }

        internal void ValidateRecovery15()
        {
            var entries=Offices7.SelectMany(t=>Accounts[t].Journal.Where(e=>e.Trace65?.Source==Pool15)
                .Select(e=>new{Team=t,Entry=e,Bill=e.Trace65}));
            foreach(var pair in entries.GroupBy(x=>x.Bill.Contract))
            {
                var p=pair.First();var q=pair.Last();
                if(pair.Count()!=2 || p.Team==q.Team || p.Bill.Peer!=q.Team || q.Bill.Peer!=p.Team ||
                    p.Entry.Net==0 || p.Entry.Net!=-q.Entry.Net || p.Entry.Day!=q.Entry.Day ||
                    pair.Key!=Pool15+"/"+p.Entry.Day+"/"+p.Bill.From+"/"+p.Bill.To ||
                    p.Bill.From!=q.Bill.From || p.Bill.To!=q.Bill.To || p.Bill.Currency!=q.Bill.Currency ||
                    pair.Any(x=>x.Bill.Due!=x.Entry.Day || x.Bill.Accrued!=x.Entry.Day ||
                        x.Entry.League!=Math.Max(0,x.Entry.Net) || x.Entry.Operations!=Math.Max(0,-x.Entry.Net) ||
                        (x.Entry.Net<0?x.Bill.From:x.Bill.To)!=Terms65.Club(x.Team)))
                    throw new InvalidDataException("Расхождение распределения лиги "+pair.Key);
            }
        }
    }
}
