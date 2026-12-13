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
                    if (!existing.Add(PersonKey41(r[1],birth)) || other.Contains(PersonKey41(r[1],0))) continue;
                    int club=int.Parse(r[4]), games=int.Parse(r[7]);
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
        void NewJunior41(string id,string name,int club,string pos,int birth,double basis,int height,int weight,bool generated){
            var row=JuniorData41.Clubs[club];
            int team=int.Parse(row[2]);
            int[] skills=Enumerable.Range(0,6).Select(i=>(int)Math.Round(Measurements.Bound(
              basis+(Health.Risk(id+"j"+i)-50)*.135+((pos=="Защитник"&&i==4)||(pos=="Вратарь"&&i==1)?3:0),42,81))).ToArray();
            int grade=People.Rating(pos,skills);
            var p=new Player { Id=id, Name=name, Team=team, AffiliateId=1000+club, JuniorClub41=club,
              AssignedDay=Day, BirthYear=birth, Position=pos, HeightCm=height, BaseWeightKg=weight,
              VerifiedSize41=height>0&&weight>0, Attributes=skills, Overall=grade, StartingMarketRating=grade,
              Ceiling=Math.Min(94,grade+Math.Max(5,14+(birth-(SeasonYear-18))+(Health.Risk(id+"potential")-50)/5)),
              Wage=3,StartingMarketWage=3,Years=2,JuniorRights=true,TwoWay=true,FaceoffRating=skills[3],
              Familiarity=Enumerable.Repeat(35.0,4).ToArray(),InjuryRisk=Health.Risk(id),
              Source=row[1]+" · "+(generated?"Набор школы "+SeasonYear+" · игровой воспитанник":"МХЛ 2026/27 · права и потенциал смоделированы")};
            PlayerModel.Prospect(p);p.PrepareDevelopment();p.PreparePhysique();
            if(ProfileSchema31==1) p.Initialize31(Day);
            Youth41.Add(p);
        }
        void Replenish41(){
            string[] given="Марк Егор Илья Степан Пётр Михаил Ярослав Дмитрий Роман Вадим Никита Максим Александр Артур Антон Матвей Алексей Арсений Тимофей Павел Глеб Иван Фёдор Кирилл".Split(' ');
            string[] family="Зорин Петров Ершов Тихонов Рыбин Лунёв Орлов Костин Волков Виноградов Соболев Назаров Сафонов Марков Жуков Воробьёв Горшков Фомин Куликов Егоров Панов Козлов Шилов Макаров Руднев Чернов Семёнов Захаров Баландин Анохин Круглов Серов Мельников Никитин Кузнецов Лобанов".Split(' ');
            foreach (int club in JuniorData41.Clubs.Keys.OrderBy(i=>i)){
                var random=new Random(unchecked(BargainingSeed+SeasonYear*571+club*1187));
                var names=new HashSet<string>(Youth41.Where(p=>p.JuniorClub41==club).Select(p=>p.Name));
                int index=0;
                foreach(var pos in new[]{"Вратарь","Защитник","Нападающий"}){
                    int target=pos=="Вратарь"?3:pos=="Защитник"?9:15;
                    int count=Youth41.Count(p=>p.JuniorClub41==club&&p.Position==pos);
                    for(int i=count;i<target;i++){
                        string name;
                        do{name=given[random.Next(given.Length)]+" "+family[random.Next(family.Length)];}while(!names.Add(name));
                        int age=random.Next(16,count==0?21:19);
                        NewJunior41("intake-"+SeasonYear+"-"+club+"-"+index++,name,club,pos,SeasonYear-age,random.Next(51,63)+(age-16)*1.55,0,0,true);
                    }
                }
            }
        }
        internal double SchoolBoost41(int team){
            return team<0?1:1+Math.Sqrt(SchoolSpent41[team]/30.0)*.32;
        }
        internal string Invest41(int team,int amount) {
            if(!SchoolLevels41.Contains(amount)||amount<=SchoolSpent41[team])return "Выберите более высокий уровень. Вложения действуют до конца сезона.";
            int delta=amount-SchoolSpent41[team];
            if (Money(team)<delta*1000000L) return "Не хватает средств. Для перехода нужны ещё "+delta+" млн ₽.";
            Post(team,new ClubEntry {Day=Day,Investment=delta*1000000L,Description="Академия · развитие игроков, сезон "+SeasonName(SeasonYear)});
            SchoolSpent41[team]=amount;
            return "Школа получила "+delta+" млн ₽. Вложения действуют до 31 июля "+(SeasonYear+1)+".";
        }
        void SchoolYear41() {
            SchoolSpent41=new int[22];
            foreach(int team in Hockey.Teams.Where(t=>!Managed(t))){
                int cash=Cash[team]-ProtectedFunds(team);
                if(cash>=45) Invest41(team,cash>265 && FinanceSkill(team)>70?30:cash>110?15:6);
            }
        }
        internal void JuniorGrowth41(Player p,int minutes){
            if (minutes<=0 || p.Overall>=p.Ceiling || p.ReturnDay>Day) return;
            double staff = p.Team>=0 ? CoachDevelopment(p.Team,p) : 73;
            double relative=Measurements.Bound(1-(p.Overall-65)*.055,.33,1.20);
            double credit=minutes*(p.Position=="Вратарь"?.43:1)*relative*SchoolBoost41(p.Team)
               *Measurements.Bound(1+.021*(staff-74),.60,1.48)*(p.Fatigue>75?.85:1);
            p.MinutesCredit+=credit;
            while(p.MinutesCredit>=78 && p.Overall<p.Ceiling) {
                p.MinutesCredit-=78;
                int focus=(p.TrainingFocus>=0&&Day%3==0)?p.TrainingFocus:Health.Risk(p.Id+"growth"+Day)%6;
                if(p.Team>=0)focus=CoachedSkill41(TeachingStaff41(p.Team),p,focus,SeasonYear);
                for(int i=0;i<6;i++) {
                    int j=(focus+i)%6;
                    if (p.Attributes[j]>=Math.Min(99,p.Ceiling+4)) continue;
                    p.Attributes[j]++;p.Adjust31(j,1,true);p.Overall=People.Rating(p.Position,p.Attributes);break;
                }
            }
        }
        internal string Graduate41(Player p){
            if(p==null||!Youth41.Contains(p)||p.Team!=Club)return "Права на игрока не принадлежат вашей школе.";
            if(p.AgeIn(SeasonYear)<18)return "Переход в резерв доступен с 18 лет.";
            if(p.ReturnDay>Day)return "Дождитесь восстановления игрока.";
            if(p.LastFarmGame==Day)return "Игрок уже выходил на лёд сегодня.";
            if(!GraduateVhl41(p,Club))return "Не удалось перевести игрока. Проверьте свободные места в резерве.";
            Youth41.Remove(p);
            string result=p.Name+" переходит в резерв · "+Affiliate.NameOf(p.AffiliateId)+". Вызвать его можно в разделе «ВХЛ и резерв».";
            Log(result); return result;
        }
        void AcademyYear41() {
            int ours=0;
            foreach(var p in Youth41.Where(q=>q.AgeIn(SeasonYear)>20).OrderByDescending(q=>q.Overall).ToArray()){
                if (GraduateVhl41(p,p.Team)) {
                    Youth41.Remove(p);
                    if(p.Team==Club)ours++;
                }
            }
            ThinAcademy41(); Replenish41(); SchoolYear41();
            if(ours>0)Receive("Академия","Выпуск МХЛ", "Завершили обучение "+ours+" воспитанников. Отбор и переходы указаны в окне «ВХЛ и резерв». Бюджет школы на новый сезон устанавливается в академии.",Day);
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
                note.Text=Hockey.Clubs[t]+"   /   "+Career.SeasonName(game.SeasonYear)+"\r\nВложено "+paid+" млн ₽    ·    в кассе "+game.Cash[t]+" млн ₽\r\n\r\nДополнительные занятия ускоряют развитие за игровое время в МХЛ и в резерве до 23 лет. Без матчей прибавки нет. При достижении потенциала рост останавливается.\r\n\r\nОплата сразу, до 31 июля "+(game.SeasonYear+1)+". При повышении уровня списывается только разница. Вложения не возвращаются.";
                choice.Items.Clear();
                foreach(int n in Career.SchoolLevels41.Where(x=>x>paid))
                    choice.Items.Add(n+" млн ₽  ·  +"+Math.Round(32*Math.Sqrt(n/30.0))+"% к развитию  ·  доплата "+(n-paid)+" млн ₽");
                go.Enabled=choice.Enabled=choice.Items.Count>0;
                if(go.Enabled)choice.SelectedIndex=0;else result.Text="Максимальный уровень до конца сезона.";
            };
            go.Click+=delegate{int ix=choice.SelectedIndex;if(ix<0)return;int n=Career.SchoolLevels41.Where(x=>x>game.SchoolSpent41[game.Club]).ElementAt(ix); result.Text=Change(()=>game.Invest41(game.Club,n));};
            panel.Controls.Add(note,0,0);panel.Controls.Add(choice,0,1);panel.Controls.Add(go,0,2);panel.Controls.Add(result,0,3);f.Controls.Add(panel);refresh();ShowDesk(f,refresh);
        }
    }
}