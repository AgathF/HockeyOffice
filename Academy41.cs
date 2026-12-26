using System;
using System.Collections.Generic;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Xml.Serialization;
namespace HockeyOffice
{
    public partial class Player {
        [XmlAttribute] public bool VerifiedSize41;
        [XmlAttribute] public int JuniorClub41;
    }
    public partial class Career {
        public List<Player> Youth41 = new List<Player>();
        public int YouthStartDay41;
        public int[] SchoolSpent41 = new int[22];
        internal static readonly int[] SchoolLevels41={0,6,15,30};

        static string PersonKey41(string name,int birth) {
            return string.Join(" ",(name??"").Trim().ToLowerInvariant().Replace('ё','е')
                .Split(new[]{' ','-'},StringSplitOptions.RemoveEmptyEntries).OrderBy(n=>n))+"#"+birth;
        }
        void SeedAcademies41() {
            YouthStartDay41 = Day;
            var roster = Players.Concat(Farm).Concat(Independent41).ToList();
            var existing = new HashSet<string>(roster.Select(p=>PersonKey41(p.Name,p.BirthYear)));
            var other = new HashSet<string>(roster.Where(p=>p.BirthYear<=0).Select(p=>PersonKey41(p.Name,0)));
            if (SeasonYear==2026) {
                foreach (var r in LeagueData.ReadRows("YouthFull.csv")){
                    int birth = int.Parse(r[3]);
                    if (Dates9.Alias(r[0]) || !existing.Add(PersonKey41(r[1],birth)) || other.Contains(PersonKey41(r[1],0))) continue;
                    int club=int.Parse(r[4]);
                    if(OpeningSkills341.Modern(SkillsVersion341))
                    {
                        // Only registry and physical fields. The future 2026/27 totals in this
                        // old MHL input must never participate in a new career's skill estimates.
                        NewJunior41(r[0],r[1],club,r[2],birth,58,int.Parse(r[5]),int.Parse(r[6]),false);
                        continue;
                    }
                    int games=int.Parse(r[7]);
                    bool goalie=r[2]=="Вратарь", defender=r[2]=="Защитник";
                    double stat=LeagueData.Number(r[8]);
                    double above = goalie ? (stat>0 ? (stat-90)*games/(games+17.0)*1.5 : 0)
                        : (stat-(defender?.3:.52)*games)/(games+24.0)*(defender?14:12);
                    double basis = 55.8+1.65*(2009-birth)+Math.Min(5.5,games/(goalie?4.5:9)) + above;
                    NewJunior41(r[0],r[1],club,r[2],birth,basis,int.Parse(r[5]),int.Parse(r[6]),false);
                }
            } else Replenish41();
            SchoolYear41();
        }
        void NewJunior41(string id,string name,int club,string pos,int birth,double basis,int height,int weight,bool generated,Candidate9 candidate=null,Mammoth9 special=null){
            var row=JuniorData41.Clubs[club];
            int team=int.Parse(row[2]);
            bool modern=generated || OpeningSkills341.Modern(SkillsVersion341);
            int[] skills=modern ? new int[6] : Enumerable.Range(0,6).Select(i=>(int)Math.Round(Measurements.Bound(
              basis+(Health.Risk(id+"j"+i)-50)*.135+((pos=="Защитник"&&i==4)||(pos=="Вратарь"&&i==1)?3:0),42,81))).ToArray();
            int grade=modern ? 0 : People.Rating(pos,skills);
            var p=new Player { Id=id, Name=name, Team=team, AffiliateId=1000+club, JuniorClub41=club,
              AssignedDay=Day, BirthYear=birth, Position=pos, HeightCm=height, BaseWeightKg=weight,
              VerifiedSize41=height>0&&weight>0, Attributes=skills, Overall=grade, StartingMarketRating=grade,
              Ceiling=modern ? 0 : Math.Min(94,grade+Math.Max(5,14+(birth-(SeasonYear-18))+(Health.Risk(id+"potential")-50)/5)),
              Wage=3,StartingMarketWage=3,Years=2,JuniorRights=true,TwoWay=true,FaceoffRating=skills[3],
              Familiarity=Enumerable.Repeat(35.0,4).ToArray(),InjuryRisk=Health.Risk(id),
              Source=row[1]+" · "+(generated?"Набор школы "+SeasonYear+" · игровой воспитанник":"МХЛ 2026/27 · права и потенциал смоделированы")};
            if(candidate!=null)candidate.Develop(p,Day);
            else if(modern)
            {
                if(generated || Day!=0 || id==Skills31.Hold || !OpeningSkills341.TryApply(p,"NHL",id))
                {
                    var rng=new Random(unchecked((generated?BargainingSeed:3422026)+SeasonYear*379+club*223+Youth41.Count*71));
                    if(id==Skills31.Hold)
                    {
                        // Quarantine retains a full roster placeholder without a detailed profile.
                        p.Attributes=Enumerable.Repeat(58,6).ToArray();
                        p.Overall=p.StartingMarketRating=58;
                        p.PrepareDevelopment();
                    }
                    else GeneratedSkills342.Create(p,Day,generated?basis:58+Math.Max(0,Math.Min(6,1.65*(2009-birth)))+rng.Next(-4,5),rng);
                    p.Ceiling=Math.Min(94,p.Overall+rng.Next(6,23));
                }
            }
            else
            {
                PlayerModel.Prospect(p);p.PrepareDevelopment();
                if(ProfileSchema31==3) p.Initialize31(Day);
            }
            special?.Prepare(p);
            Paper9(p);
            if(generated){p.Learn9(BargainingSeed);p.Body9(SeasonYear);}
            p.PreparePhysique();
            Youth41.Add(p);
        }
        void Replenish41(){
            string[] given="Марк Егор Илья Степан Пётр Михаил Ярослав Дмитрий Роман Вадим Никита Максим Александр Артур Антон Матвей Алексей Арсений Тимофей Павел Глеб Иван Фёдор Кирилл".Split(' ');
            string[] family="Зорин Петров Ершов Тихонов Рыбин Лунёв Орлов Костин Волков Виноградов Соболев Назаров Сафонов Марков Жуков Воробьёв Горшков Фомин Куликов Егоров Панов Козлов Шилов Макаров Руднев Чернов Семёнов Захаров Баландин Анохин Круглов Серов Мельников Никитин Кузнецов Лобанов".Split(' ');
            foreach(int club in JuniorData41.Clubs.Keys.OrderBy(i=>i))AcademyIntake9(club,given,family);
        }
        internal double SchoolBoost41(int team){
            if(team<0 || team>=SchoolSpent41.Length)return 1;
            return 1+.065*Math.Sqrt(SchoolSpent41[team]/30.0)+.035*(Accounts?[team]?.Site63?.Pipeline??0);
        }
        internal string Invest41(int team,int amount) => Academy232(Legacy232(team),amount,true).Text;
        void SchoolYear41() {
            SchoolSpent41=new int[Accounts.Length];
            if(!Forming23) FundSchools23();
        }
        void FundSchools23() {
            foreach(int team in Playing16.Where(t=>!Nhl82.Is(t) && !Managed(t))){
                int cash=Cash[team]-ProtectedFunds(team);
                if(cash>=45) Academy232(Computer232(team),cash>265 && FinanceSkill(team)>70?30:cash>110?15:6,true);
            }
        }
        internal string Graduate41(Player p){
            if(!ClearYouth9(p)||!Youth41.Contains(p)||p.Team!=Club)return "Права на игрока не принадлежат вашей школе.";
            if(p.AgeIn(SeasonYear)<18)return "Переход в резерв доступен с 18 лет.";
            if(p.ReturnDay>Day)return "Дождитесь восстановления игрока.";
            if(p.LastFarmGame==Day)return "Игрок уже выходил на лёд сегодня.";
            if(!YouthDepth9(p) || p.MoveDay9==Day+1 || !WindowG41(Date))return "Проверьте глубину состава, окно и дату перемещения.";
            if(!GraduateVhl41(p,Club))return "Не удалось перевести игрока. Проверьте свободные места в резерве.";
            Youth41.Remove(p);
            string result=p.Name+" переходит в резерв · "+Affiliate.NameOf(p.AffiliateId)+". Вызвать его можно в разделе «ВХЛ и резерв».";
            Log(result); return result;
        }
        void AcademyYear41() {
            foreach(var q in Players.Concat(Farm).Where(x=>x.Called9 && (x.Team<0 || !AgeMhl9(x) || x.JuniorEnd9<=SeasonYear || x.AffiliateId!=0)))q.Called9=q.Registered9=false;
            Mature63();
            PrepareGrowth9(false);
            foreach(var s in Schools9)s.Promoted=Players.Count(p=>p.Team>=0 && p.JuniorClub41==s.School && p.AppearanceDays.Count>0);
            foreach(var p in Youth41) AgeSeason33(p);
            int ours=0,reserve=0;
            foreach(var p in Youth41.Where(q=>q.AgeIn(SeasonYear)>20 || q.AgeIn(SeasonYear)==20 && q.BirthMD9>0 && !AgeMhl9(q))
                .OrderByDescending(x=>x.Holder9>0).ThenByDescending(x=>x.Owner9>=0?Estimate9(x.Owner9,x):0)
                .ThenBy(x=>x.Id,StringComparer.Ordinal).ToArray()){
                bool owned=p.Owner9==Club;
                ExitSchool9(p);
                if(owned){ours++;if(Farm.Contains(p))reserve++;}
            }
            ThinAcademy41();
            // Count only eligible registrations after expiry and the limit on overage players.
            RegisterYouth9(); Replenish41(); RegisterYouth9(); SchoolYear41();
            if(ours>0)Receive("Академия","Выпуск МХЛ", "Завершили обучение "+ours+" воспитанников. В резерве "+reserve+", вышли на рынок "+(ours-reserve)+". При отборе учтены права клуба, оценка скаутов и глубина по позиции.",Day);
        }
    }

    internal partial class Office {
        void OpenFunding41(){
            const string title="Бюджет академии";
            if(FocusDesk(title))return;
            var f=new Form{Text=title,Font=Font,MinimumSize=new Size(495,360),Size=new Size(620,430),StartPosition=FormStartPosition.CenterParent};
            var panel=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(17),RowCount=4,ColumnCount=1,BackColor=Color.FromArgb(242,247,252)};
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            panel.RowStyles.Add(new RowStyle(SizeType.Percent,100));panel.RowStyles.Add(new RowStyle(SizeType.Absolute,42));panel.RowStyles.Add(new RowStyle(SizeType.Absolute,48));panel.RowStyles.Add(new RowStyle(SizeType.Absolute,59));
            var note=new TextBox{Dock=DockStyle.Fill,ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,BackColor=panel.BackColor,BorderStyle=BorderStyle.None,ForeColor=Color.FromArgb(21,48,76)};
            var choice=new ComboBox{Dock=DockStyle.Fill,DropDownStyle=ComboBoxStyle.DropDownList};
            var result=new Label{Dock=DockStyle.Fill};
            var go=new Button{Text="Вложить в академию",Dock=DockStyle.Fill,FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(15,77,123),ForeColor=Color.White};
            Action refresh=delegate{
                int t=game.Club,paid=game.SchoolSpent41[t];
                note.Text=Hockey.Clubs[t]+"   /   "+Career.SeasonName(game.SeasonYear)+"\r\nВложено "+paid+" млн ₽    ·    в бюджете "+game.Cash[t]+" млн ₽\r\n\r\nШкола учитывает ежемесячный бюджет, наставников и доступный лёд. Качество и охват растут несколько лет. Поздний платёж не меняет готовый выпуск.\r\n"+string.Join("\r\n",Career.JuniorClubs41().Where(x=>int.Parse(x[2])==t).Select(x=>x[1]+" · "+game.IntakeText9(int.Parse(x[0]))))+"\r\n\r\nОплата сразу, до 31 июля "+(game.SeasonYear+1)+". При повышении уровня списывается только разница. Вложения не возвращаются.";
                choice.Items.Clear();
                foreach(int n in Career.SchoolLevels41.Where(x=>x>paid))
                    choice.Items.Add(n+" млн ₽  ·  +"+Math.Round(6.5*Math.Sqrt(n/30.0))+"% к эффекту практики  ·  доплата "+(n-paid)+" млн ₽");
                go.Enabled=choice.Enabled=choice.Items.Count>0;
                if(go.Enabled)choice.SelectedIndex=0;else result.Text="Максимальный уровень до конца сезона.";
            };
            go.Click+=delegate{int ix=choice.SelectedIndex;if(ix<0)return;int n=Career.SchoolLevels41.Where(x=>x>game.SchoolSpent41[game.Club]).ElementAt(ix); result.Text=Decide231(Order.ClubLocal231(game,"health/school-"+n));};
            panel.Controls.Add(note,0,0);panel.Controls.Add(choice,0,1);panel.Controls.Add(go,0,2);panel.Controls.Add(result,0,3);f.Controls.Add(panel);refresh();ShowDesk(f,refresh);
        }
    }
}
