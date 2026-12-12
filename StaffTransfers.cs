using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    public partial class Career
    {
        public bool StaffMarketReady;
        public int StaffClubs;
        static readonly string[,] Assistants={
            {"Вадим Епанчинцев","Борис Миронов","Юрий Ключников","Наталья Ильина"},
            {"Евгений Ставровский","Вадим Хомицкий","Виталий Чумичев","Психолог · Северсталь"},
            {"Юрий Бабенко","Александр Перов","Андрей Малков","Психолог · Локомотив"},
            {"Денис Ячменёв","Александр Макрицкий","Георгий Гелашвили","Психолог · Ак Барс"}};
        static readonly int[,] OpeningSkills={{85,76,82,78},{78,86,79,84},{80,88,85,80},{86,81,83,78}};
        internal static readonly StaffCandidate[] Candidates=StaffCandidate.Pool.Concat(Hockey.Teams.SelectMany(team=>
            Enumerable.Range(0,5).Select(role=>{
                int skill=role==0?Hockey.CoachCommunication[team]:team<4?OpeningSkills[team,role-1]:78;
                var specialist=new StaffCandidate(role==0?Hockey.Coaches[team]:team<4?Assistants[team,role-1]:StaffCandidate.Roles[role]+" · "+Hockey.Clubs[team],role,skill,
                    role==0?16:4+(skill-75)/3,team==0||team==3?0:1);
                if(role==0)specialist.Profile=Hockey.StartingStyle[team]==0?0:1;
                specialist.Native=team;return specialist;
            }))).Concat(OutsideMarket.Rows.Select(OutsideMarket.Candidate)).Concat(RecruitmentStaff.Directors()).ToArray();
        internal void PrepareStaffMarket()
        {
            PrepareDirectors();
            int first=StaffMarketReady?Math.Max(4,StaffClubs):0;
            if(first>=Hockey.Clubs.Length)return;
            foreach(var p in Candidates.Where(x=>x.Native>=first && x.Role!=5)){
                if(!StaffDeals.Any(d=>d.Role==p.Role&&d.Club==p.Native))
                    StaffDeals.Add(new StaffContract{Name=p.Name,Role=p.Role,Club=p.Native,Previous=70,Until=Day+730});
            }
            StaffMarketReady=true;StaffClubs=Hockey.Clubs.Length;
        }
        internal int AskFee(StaffCandidate p,StaffContract deal)
        {
            return Math.Max(2,(int)Math.Ceiling(p.Price*(.65+Math.Min(730,Math.Max(0,deal.Until-Day))/365.0)));
        }
        internal string TransferStaff(StaffCandidate p,int seller,int fee,int salary)
        {
            var deal=StaffDeals.FirstOrDefault(d=>d.Club==seller&&d.Name==p.Name&&d.Until>Day);
            if(deal==null||seller==Club||fee<0||salary<1)return "Специалист недоступен для этого перехода.";
            int asking=AskFee(p,deal);
            if(fee<(int)Math.Ceiling(asking*.84))return Hockey.Clubs[seller]+" отклоняет предложение. Встречная цена "+Math.Max((int)Math.Ceiling(asking*.84),asking-(int)Math.Ceiling(fee*.1))+" млн ₽.";
            if(salary<p.Price)return p.Name+" согласует переход за "+p.Price+" млн ₽ в год.";
            if((long)fee+salary>Cash[Club])return "Клубу не хватает средств на компенсацию и контракт.";
            EndStaffContract(deal);SetStaffValue(p.Role,seller,70);
            var old=StaffDeals.FirstOrDefault(d=>d.Club==Club&&d.Role==p.Role);
            if(old!=null)EndStaffContract(old);
            Cash[Club]-=fee+salary;Cash[seller]+=fee;
            StaffDeals.Add(new StaffContract{Name=p.Name,Role=p.Role,Club=Club,Previous=70,Until=Day+365,Salary=salary});
            SetStaffValue(p.Role,Club,Grade(p));
            string result=p.Name+" переходит из клуба «"+Hockey.Clubs[seller]+"» в «"+Hockey.Clubs[Club]+"». Компенсация "+fee+" млн ₽, оклад "+salary+" млн ₽ за год.";
            Log(result);return result;
        }
    }
    partial class Office
    {
        void NegotiateStaff(StaffCandidate p,StaffContract deal)
        {
            string result="";
            {var dlg=new Form{Text="Переговоры · "+p.Name,Font=Font,StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(500,230)};
                int seller=deal.Club;
                var note=new Label{Text=Hockey.Clubs[seller]+" запрашивает "+game.AskFee(p,deal)+" млн ₽ за досрочный переход."};
                note.SetBounds(14,12,465,52);dlg.Controls.Add(note);
                LabelAt(dlg,"Компенсация клубу, млн ₽",14,70,275,28);LabelAt(dlg,"Оклад за год, млн ₽",14,110,275,28);
                var fee=new NumericUpDown{Maximum=1000,Value=game.AskFee(p,deal)};
                var pay=new NumericUpDown{Minimum=1,Maximum=1000,Value=p.Price};
                fee.SetBounds(300,68,110,28);pay.SetBounds(300,110,110,28);dlg.Controls.Add(fee);dlg.Controls.Add(pay);
                var button=new Button{Text="Сделать предложение",AutoSize=true};
                button.SetBounds(14,164,215,34);dlg.Controls.Add(button);
                button.Click+=(s,e)=>{result=Change(()=>game.TransferStaff(p,seller,(int)fee.Value,(int)pay.Value));note.Text=result;
                    if(game.StaffDeals.Any(d=>d.Club==game.Club&&d.Name==p.Name))dlg.Close();};
                ShowDesk(dlg);
            }
        }
    }
}
