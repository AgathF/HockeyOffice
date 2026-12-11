using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    public class StaffContract {public string Name;public int Club,Role,Until,Previous;}
    public class StaffCandidate
    {
        public string Name;public int Role,Skill,Price,Profile;
        public StaffCandidate(string name,int role,int skill,int price,int profile)
        {Name=name;Role=role;Skill=skill;Price=price;Profile=profile;}
        public int StyleRating(int style){return Skill+(Profile==0?new[]{7,-2,0,-10}:new[]{-5,7,-2,3})[style];}
        public static readonly string[] Roles={"Главный тренер","Большинство","Меньшинство","Вратари","Психолог"};
        public static readonly StaffCandidate[] Pool={
            new StaffCandidate("Андрей Снегирёв",0,86,18,0),new StaffCandidate("Борис Лапшин",0,82,13,1),
            new StaffCandidate("Илья Луговой",1,90,8,0),new StaffCandidate("Роман Долинин",1,81,4,0),
            new StaffCandidate("Фёдор Сомов",2,89,7,1),new StaffCandidate("Михаил Ардин",2,81,4,1),
            new StaffCandidate("Антон Рощин",3,91,9,0),new StaffCandidate("Денис Ольхов",3,83,5,0),
            new StaffCandidate("Вера Озерова",4,92,7,0),new StaffCandidate("Мария Лескова",4,83,4,1)};
    }
    public partial class Career
    {
        public List<StaffContract> StaffDeals=new List<StaffContract>();
        StaffCandidate Head(int team){
            var deal=StaffDeals.FirstOrDefault(d=>d.Club==team&&d.Role==0);
            return deal==null?null:StaffCandidate.Pool.FirstOrDefault(p=>p.Name==deal.Name);
        }
        public string HeadName(int team){var h=Head(team);return h==null?Hockey.Coaches[team]:h.Name;}
        public int HeadProfile(int team){var h=Head(team);return h==null?(team==0||team==3?0:1):h.Profile;}
        public int HeadFlex(int team){var h=Head(team);return h==null?Hockey.CoachAdaptability[team]:h.Skill-5;}
        public int HeadCommunication(int team){var h=Head(team);return h==null?Hockey.CoachCommunication[team]:h.Skill;}
        public int HeadStyle(int team,int style){var h=Head(team);return h==null?Hockey.CoachSkill(team,style):
            h.StyleRating(style);}
        int StaffValue(int role,int team){
            var s=Staff[team];return role==1?s.PowerPlay:role==2?s.PenaltyKill:role==3?s.Goalkeeping:s.Psychology;
        }
        void SetStaffValue(int role,int team,int value){
            var s=Staff[team];
            switch(role){case 1:s.PowerPlay=value;break;case 2:s.PenaltyKill=value;break;case 3:s.Goalkeeping=value;break;case 4:s.Psychology=value;break;}
        }
        internal string SignStaff(StaffCandidate candidate){
            if(candidate==null||!StaffCandidate.Pool.Contains(candidate)||StaffDeals.Any(d=>d.Name==candidate.Name))return "Этот специалист недоступен.";
            if(Cash[Club]<candidate.Price)return "Клубу не хватает средств на контракт.";
            var previous=StaffDeals.FirstOrDefault(d=>d.Role==candidate.Role&&d.Club==Club);
            int baseline=previous!=null?previous.Previous:candidate.Role==0?0:StaffValue(candidate.Role,Club);
            if(previous!=null)StaffDeals.Remove(previous);
            Cash[Club]-=candidate.Price;
            StaffDeals.Add(new StaffContract{Name=candidate.Name,Role=candidate.Role,Club=Club,Until=Day+365,Previous=baseline});
            SetStaffValue(candidate.Role,Club,candidate.Skill);
            string result=candidate.Name+" возглавляет направление «"+StaffCandidate.Roles[candidate.Role]+"» до "+DateOf(Day+365)+".";
            Log(result);return result;
        }
        void ExpireStaff(){
            foreach(var d in StaffDeals.Where(x=>x.Until<=Day).ToArray()){
                SetStaffValue(d.Role,d.Club,d.Previous);StaffDeals.Remove(d);
                Log(Hockey.Clubs[d.Club]+": контракт "+d.Name+" завершён. Обязанности принимает штатный специалист.");
            }
        }
    }
    partial class Office
    {
        void ConsultHead(){
            var candidates=game.Players.Where(p=>p.Team!=game.Club).OrderBy(p=>p.Name).ToArray();
            if(candidates.Length==0)return;
            using(var dlg=new Form{Text="Обсудить кандидата со штабом",ClientSize=new Size(640,230),Font=Font,StartPosition=FormStartPosition.CenterParent}){
                var pick=Choice(candidates.Select(p=>p.Name+" · "+p.Position).ToArray());pick.Dock=DockStyle.Top;
                var note=new Label{Dock=DockStyle.Fill,Padding=new Padding(12)};
                var offer=new Button{Text="К переговорам",Dock=DockStyle.Bottom,Height=36,DialogResult=DialogResult.OK};
                pick.SelectedIndexChanged+=(s,e)=>note.Text=game.CoachOpinion(candidates[pick.SelectedIndex]);
                dlg.Controls.Add(note);dlg.Controls.Add(offer);dlg.Controls.Add(pick);note.Text=game.CoachOpinion(candidates[0]);
                if(dlg.ShowDialog(this)==DialogResult.OK)ApproachPlayer(candidates[pick.SelectedIndex]);
            }
        }
        void OpenStaffMarket(){
            using(var form=new Form{Text="Рынок тренерского штаба",ClientSize=new Size(820,515),Font=Font,StartPosition=FormStartPosition.CenterParent}){
                var table=new SortableTable{Dock=DockStyle.Fill};SetupTable(table);
                string[] headers={"Специалист","Должность","Оценка","За год, млн ₽","Статус"};
                int[] widths={175,155,80,115,245};for(int i=0;i<headers.Length;i++)table.Columns.Add(headers[i],widths[i]);
                var details=new Label{Dock=DockStyle.Bottom,Height=106,Padding=new Padding(8)};
                var sign=new Button{Dock=DockStyle.Bottom,Height=38,Text="Заключить контракт на 365 дней"};
                Func<StaffCandidate> selected=()=>table.SelectedItems.Count==0?null:table.SelectedItems[0].Tag as StaffCandidate;
                Action show=()=>{
                    var p=selected();sign.Enabled=p!=null && !game.StaffDeals.Any(d=>d.Name==p.Name)&&game.Cash[game.Club]>=p.Price;
                    details.Text=p==null?"Выберите специалиста.":(p.Role==0?(p.Profile==0?"Атакующие сочетания и больше времени лидерам.":"Скорость, отбор и равномерная ротация."):"Подготовка по направлению «"+StaffCandidate.Roles[p.Role]+"», "+p.Skill+"/100.")+
                        "\r\nГодовой оклад "+p.Price+" млн ₽ списывается при подписании. Новый специалист занимает место действующего. Игровые кандидаты.";
                    if(p!=null&&p.Role==0)details.Text+="\r\n"+string.Join(" · ",Hockey.Styles.Select((style,i)=>style+" "+p.StyleRating(i)))+
                        "\r\nГибкость "+(p.Skill-5)+" · общение "+p.Skill+".";
                };
                Action refresh=()=>{table.Items.Clear();foreach(var p in StaffCandidate.Pool){
                    var d=game.StaffDeals.FirstOrDefault(x=>x.Name==p.Name);
                    table.Items.Add(new ListViewItem(new[]{p.Name,StaffCandidate.Roles[p.Role],p.Skill.ToString(),p.Price.ToString(),d==null?"Свободен":Hockey.Clubs[d.Club]+" до "+game.DateOf(d.Until)}){Tag=p});
                }show();};
                table.SelectedIndexChanged+=(s,e)=>show();sign.Click+=(s,e)=>{var p=selected();if(p==null)return;
                    var result=Change(()=>game.SignStaff(p));refresh();details.Text=result;};
                form.Controls.Add(table);form.Controls.Add(details);form.Controls.Add(sign);refresh();form.ShowDialog(this);
            }
        }
    }
}
