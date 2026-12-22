using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Globalization;

namespace HockeyOffice
{
    internal sealed partial class ChooseLeague73
    {
        readonly Button north=Look73.Button("НХЛ    32"),preview82=Look73.Button("Состав клуба");
        Label note;
        static string Cash82(string amount)=>(double.Parse(amount,CultureInfo.InvariantCulture)/1e6).ToString("0.00");
        void Populate82(int focus)
        {
            top.BackColor=lower.BackColor=Look73.Pale;
            top.ForeColor=lower.ForeColor=Look73.Ink;
            count.Text="Национальная хоккейная лига   /   Кубок Стэнли";
            table.Rows.Clear();int select=0;
            var rating=NhlData82.Rows("Camp").Where(r=>r["group"]!="reserve").GroupBy(r=>r["club"])
                .ToDictionary(g=>g.Key,g=>g.Average(r=>OpeningSkills341.OpeningRating("NHL","nhl"+r["nhl_id"])));
            var budget=NhlData82.Rows("RegularSeasonCap").ToDictionary(r=>r["club"]);
            foreach(int t in Nhl82.Teams.OrderBy(i=>Hockey.Clubs[i]))
            {
                string code=NhlData82.Codes[t-Nhl82.First];var arena=Arena.All[t];
                var row=rating[code];
                long amount=long.Parse(budget[code]["projected_usd"],CultureInfo.InvariantCulture);
                int i=table.Rows.Add(Hockey.Clubs[t],arena.City,arena.Seats.ToString("N0"),
                    row.ToString("0.0"),(amount/1e6).ToString("0.00"),
                    NhlCalendar82.Division(t),"Топ-"+ClubProfile.All[t].Target);
                table.Rows[i].Tag=t;if(t==focus)select=i;
                if(amount>104000000)table.Rows[i].Cells[4].Style.ForeColor=Color.FromArgb(167,68,17);
            }
            table.CurrentCell=table[0,select];Describe();
        }
        void Describe82(int t)
        {
            int k=t-Nhl82.First;
            var summer=NhlData82.Rows("OffseasonCap").First(r=>r["club"]==NhlData82.Codes[k]);
            detail.Text=Hockey.Clubs[t]+"    /    "+Arena.All[t].Name+"    /    Главный тренер — "+Hockey.Coaches[t]+
                "\r\n"+Nhl82.Division(t)+"    ·    Кубков Стэнли — "+NhlData82.Cups[k]+"    ·    Соперник — "+NhlData82.Rivals[k]+
                "\r\nЛетняя оценка до льгот — "+Cash82(summer["scenario_min_usd"])+"–"+Cash82(summer["scenario_max_usd"])+
                " млн USD. Летний предел — 114,40 млн. Регистрация открыта.";
        }
        void InspectCamp82()
        {
            if(!Nhl82.Is(Team))return;
            string code=NhlData82.Codes[Team-Nhl82.First];
            var form=new Form{Text=Hockey.Clubs[Team]+"   /   Кандидаты на 1 августа 2026",Font=Font,ClientSize=new Size(850,590),
                StartPosition=FormStartPosition.CenterParent,BackColor=Color.White};
            {
                var layout=Look73.Layout(new[]{48,0,45});
                var grid=Look73.Table(new[]{"Игрок","Амплуа","Прогноз","Срок, лет","Нагрузка, млн $"},new[]{240,110,142,110,162});
                layout.Controls.Add(Look73.Title(Hockey.Clubs[Team]+"    /    Тренировочный лагерь",15,true),0,0);
                layout.Controls.Add(grid,0,1);
                var rows=NhlData82.Rows("Camp").Where(r=>r["club"]==code).OrderBy(r=>r["group"]=="regular"?0:r["group"]=="bench"?1:2).ThenBy(r=>r["name"]);
                foreach(var r in rows)grid.Rows.Add(r["name"],r["position"],r["group"]=="regular"?"Основа":r["group"]=="bench"?"Запас":"Резерв",r["years"],Cash82(r["net"]));
                layout.Controls.Add(Look73.Title("Прогноз заявки. Нагрузка показана до применения исключений для резервистов.",10),0,2);
                form.Controls.Add(layout);
                Desk14.Lifetime(this,form);
                var office=Desk14.Host(this);
                if(office!=null)office.ShowDesk(form);else form.Show();
            }
        }
    }
}
