using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    public partial class Career
    {
        public int DraftYear;
        public string DraftPick;
        // A voluntary club event. Reopening the window cannot reroll the class.
        internal Player[] ProspectClass(){
            var random=new Random(unchecked(BargainingSeed+SeasonYear*731+Club*31));
            var first=new[]{"Андрей","Михаил","Всеволод","Ярослав","Павел","Никита","Илья","Даниил","Антон","Егор","Матвей","Марк"};
            string[] last=new[]{"Ветров","Заречный","Берестов","Волнин","Сиверский","Рудин","Баженов","Вьюгин","Таланов","Вершинин","Озеров","Смолин"};
            int offset=random.Next(last.Length),given=random.Next(first.Length);
            return Enumerable.Range(0,6).Select(i=>{
                string position=i<3?"Нападающий":i<5?"Защитник":"Вратарь";
                var level=random.Next(66,76);
                var skills=Enumerable.Range(0,6).Select(j=>level+random.Next(-5,6)).ToArray();
                var id="rookie-"+SeasonYear+"-"+Club+"-"+i;
                var p=new Player{Id=id,Name=first[(given+i*5)%first.Length]+" "+last[(offset+i)%last.Length],
                    Team=-1,BirthYear=SeasonYear-random.Next(18,21),Position=position,Attributes=skills,
                    Overall=People.Rating(position,skills),Leadership=50,Teamwork=50,Discipline=50,FightTendency=50,
                    FaceoffRating=skills[3],Wage=3,Years=2,Role=Hockey.Roles[0],InjuryRisk=Health.Risk(id),
                    Source="Выпускник школы · игровая генерация "+SeasonYear+"."};
                PlayerModel.Prospect(p);p.PreparePhysique();p.Ceiling=p.Overall+random.Next(5,20);
                return p;
            }).ToArray();
        }
        internal string PickRookie(string id){
            if(DraftYear==SeasonYear)return "Выбор в этом сезоне уже сделан.";
            var draft=ProspectClass();
            var p=draft.FirstOrDefault(x=>x.Id==id);
            if(p==null||Players.Any(x=>x.Id==id))return "Список изменился. Выберите новичка заново.";
            if(Payroll(Club)+p.Wage>SalaryCap)return "Освободите 3 млн ₽ под потолком. Выбор сохранён за клубом.";
            p.TwoWay=true;p.Signed=true;p.ContractStartSeason=SeasonYear;p.ClubEntryDay=Day;p.LocationClub=Club;
            p.PrepareDevelopment();MovePlayer(p,Club);Players.Add(p);PrepareStyles();p.StartingMarketRating=p.Overall;p.StartingMarketWage=p.Wage;CaptureOpening(p,"Из школы");
            DraftYear=SeasonYear;DraftPick=p.Id;
            TrackDevelopment();
            if(p.Overall==draft.Min(x=>x.Overall))Unlock(75);
            ArenaAudio.Effect("sign");
            string message=p.Name+" выбран клубом «"+Hockey.Clubs[Club]+"». Контракт на два сезона, 3 млн ₽ в год. Роль — ротация.";
            Receive("Служба клуба","Выпускники школы",message,Day);Inbox.Last().PlayerId=p.Id;Log(message);return message;
        }
    }

    partial class Office
    {
        void OpenDraft(){
            const string title="Выпускники школы · права клуба";
            if(FocusDesk(title))return;
            var f=new Form{Text=title,Font=Font,ClientSize=new Size(938,385),MinimumSize=new Size(590,350)};
            var grid=new ListView{View=View.Details,FullRowSelect=true,MultiSelect=false,HideSelection=false,Dock=DockStyle.Fill};
            grid.Columns.Add("Новичок",190);grid.Columns.Add("Амплуа",122);grid.Columns.Add("Возраст",80);
            grid.Columns.Add("Уровень",80);grid.Columns.Add("Сильная сторона",210);grid.Columns.Add("Рост и вес",195);
            var note=new Label{Dock=DockStyle.Top,Height=88,Padding=new Padding(12),BackColor=Color.AliceBlue};
            var sign=new Button{Dock=DockStyle.Bottom,Height=44,Text="Выбрать и подписать на два сезона • 3 млн ₽ в год"};
            var reserve=new CheckBox{Dock=DockStyle.Bottom,Height=29,Text="Начать сезон в ВХЛ · отправить в свободный фарм-клуб после подписания"};
            f.Controls.Add(grid);f.Controls.Add(note);f.Controls.Add(reserve);f.Controls.Add(sign);
            Action render=()=>{
                string keep=grid.SelectedItems.Count==1?(string)grid.SelectedItems[0].Tag:null;
                bool picked=game.DraftYear==game.SeasonYear;
                int room=game.SalaryCap-game.Payroll(game.Club);
                note.Text=Career.SeasonName(game.SeasonYear)+"  •  Под потолком "+room+" млн ₽\r\n"+
                    (picked?"Выбор сделан. Дважды щёлкните по строке, чтобы открыть профиль. Новый набор 1 августа.":
                    "Здесь клуб выбирает одного из шести выпускников своей школы. Это игровой набор, общего драфта КХЛ нет. Для отказов откройте «ВХЛ и резерв». Договор двусторонний.");
                grid.BeginUpdate();grid.Items.Clear();
                foreach(var p in picked?game.Players.Concat(game.Farm).Where(x=>x.Id==game.DraftPick):game.ProspectClass()){
                    int skill=Array.IndexOf(p.Attributes,p.Attributes.Max());
                    var row=new ListViewItem(new[]{p.Name,p.Position,p.AgeIn(game.SeasonYear).ToString(),p.Overall.ToString(),
                        (p.Position=="Вратарь"?Hockey.GoalieSkills:Hockey.Skills)[skill]+"  "+p.Attributes[skill],p.MeasurementsText()}){Tag=p.Id};
                    grid.Items.Add(row);row.Selected=p.Id==keep;
                }
                reserve.Visible=!picked&&Affiliate.All.Any(a=>game.FarmSlot(game.Club,a.Id));grid.EndUpdate();sign.Visible=!picked;sign.Enabled=room>=3&&grid.SelectedItems.Count==1;
            };
            grid.SelectedIndexChanged+=(s,e)=>sign.Enabled=grid.SelectedItems.Count==1&&game.DraftYear!=game.SeasonYear&&game.Payroll(game.Club)+3<=game.SalaryCap;
            grid.DoubleClick+=(s,e)=>{if(game.DraftYear==game.SeasonYear)OpenProfile(game.FindPro(game.DraftPick),f);};
            sign.Click+=(s,e)=>{
                if(grid.SelectedItems.Count!=1)return;
                string id=(string)grid.SelectedItems[0].Tag;
                bool startInFarm=reserve.Visible&&reserve.Checked;
                Change(()=>{
                    string message=game.PickRookie(id);
                    var a=Affiliate.All.FirstOrDefault(x=>game.FarmSlot(game.Club,x.Id));
                    return startInFarm&&game.DraftPick==id&&a!=null?game.SendDown(game.FindPro(id),a.Id):message;
                });
            };
            f.Shown+=(s,e)=>render();ShowDesk(f,render);
        }
    }
}
