using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    public class StaffContract {public string Name;public int Club,Role,Until,Previous,Salary;}
    public class StaffCandidate
    {
        public string Name,Origin,Employer;public int Role,Skill,Price,Profile,Native=-1;
        public StaffCandidate(string name,int role,int skill,int price,int profile)
        {Name=name;Role=role;Skill=skill;Price=price;Profile=profile;}
        public int StyleRating(int style){var card=Role==0?CoachCard.Find(Name):null;return card!=null?card.Styles[style]:Skill+(Profile==0?new[]{7,-2,0,-10}:new[]{-5,7,-2,3})[style];}
        public static readonly string[] Roles={"Главный тренер","Большинство","Меньшинство","Вратари","Психолог"};
        public static readonly StaffCandidate[] Pool={
            new StaffCandidate("Андрей Снегирёв",0,86,18,0),new StaffCandidate("Борис Лапшин",0,82,13,1),
            new StaffCandidate("Илья Луговой",1,90,8,0),new StaffCandidate("Роман Долинин",1,81,4,0),
            new StaffCandidate("Фёдор Сомов",2,89,7,1),new StaffCandidate("Михаил Ардин",2,81,4,1),
            new StaffCandidate("Антон Рощин",3,91,9,0),new StaffCandidate("Денис Ольхов",3,83,5,0),
            new StaffCandidate("Вера Озерова",4,92,7,0),new StaffCandidate("Мария Лескова",4,83,4,1),
            new StaffCandidate("Григорий Котов",0,79,10,1),new StaffCandidate("Евгений Громов",1,85,6,0),
            new StaffCandidate("Денис Князев",2,84,5,1),new StaffCandidate("Артём Ухов",3,77,3,1),new StaffCandidate("Полина Торопова",4,79,3,0)};
    }
    public partial class Career
    {
        public List<StaffContract> StaffDeals=new List<StaffContract>();
        StaffCandidate Head(int team){
            var deal=StaffDeals.FirstOrDefault(d=>d.Club==team&&d.Role==0);
            return deal==null?null:Candidates.FirstOrDefault(p=>p.Name==deal.Name);
        }
        public string HeadName(int team){var h=Head(team);return h==null?"Исполняющий обязанности":h.Name;}
        public int HeadProfile(int team){var h=Head(team);return h==null?(team==0||team==3?0:1):h.Profile;}
        public int HeadFlex(int team){var h=Head(team);return h==null?65:CoachCard.Find(h.Name)!=null?CoachCard.Find(h.Name).Flex:h.Skill-5;}
        public int HeadCommunication(int team){var h=Head(team);return h==null?70:h.Skill;}
        public int HeadStyle(int team,int style){var h=Head(team);return h==null?70:
            h.StyleRating(style);}
        int StaffValue(int role,int team){
            var s=Staff[team];return role==1?s.PowerPlay:role==2?s.PenaltyKill:role==3?s.Goalkeeping:s.Psychology;
        }
        void SetStaffValue(int role,int team,int value){
            var s=Staff[team];
            switch(role){case 1:s.PowerPlay=value;break;case 2:s.PenaltyKill=value;break;case 3:s.Goalkeeping=value;break;case 4:s.Psychology=value;break;}
        }
        internal string SignStaff(StaffCandidate candidate){
            if(candidate==null||!Candidates.Contains(candidate)||StaffDeals.Any(d=>d.Name==candidate.Name))return "Этот специалист недоступен.";
            if(candidate.Origin!=null)return HireOutside(candidate,RequestedStaffSalary(candidate));
            if(Cash[Club]<candidate.Price)return "Клубу не хватает средств на контракт.";
            var previous=StaffDeals.FirstOrDefault(d=>d.Role==candidate.Role&&d.Club==Club);
            int baseline=70;
            if(previous!=null)EndStaffContract(previous);
            Cash[Club]-=candidate.Price;
            StaffDeals.Add(new StaffContract{Name=candidate.Name,Role=candidate.Role,Club=Club,Until=Day+365,Previous=baseline,Salary=candidate.Price});
            SetStaffValue(candidate.Role,Club,candidate.Skill);
            string result=candidate.Name+" возглавляет направление «"+StaffCandidate.Roles[candidate.Role]+"» до "+DateOf(Day+365)+".";
            Log(result);return result;
        }
        void ExpireStaff(){
            foreach(var d in StaffDeals.Where(x=>x.Until<=Day).ToArray()){
                SetStaffValue(d.Role,d.Club,d.Previous);EndStaffContract(d);
                Log(Hockey.Clubs[d.Club]+": контракт "+d.Name+" завершён. Обязанности принимает штатный специалист.");
            }
        }
    }
    partial class Office
    {
        void ConsultHead(){
            var candidates=game.Players.Where(p=>!p.Retired && p.Team!=game.Club).OrderBy(p=>p.Name).ToArray();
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
                var filter=Choice(new[]{"Весь рынок","Свободные главные","ВХЛ","НХЛ","Другие зарубежные лиги","Штаб КХЛ"});filter.Dock=DockStyle.Top;
                var details=new Label{Dock=DockStyle.Bottom,Height=134,Padding=new Padding(8)};
                var dossier=new Button{Dock=DockStyle.Bottom,Height=32,Text="Досье тренера"};
                var sign=new Button{Dock=DockStyle.Bottom,Height=38,Text="Заключить контракт на 365 дней"};
                Func<StaffCandidate> selected=()=>table.SelectedItems.Count==0?null:table.SelectedItems[0].Tag as StaffCandidate;
                Action show=()=>{
                    var p=selected();var contract=p==null?null:game.StaffDeals.FirstOrDefault(d=>d.Name==p.Name);
                    var card=p==null?null:CoachCard.Find(p.Name);
                    dossier.Enabled=card!=null;
                    sign.Enabled=p!=null && (contract==null||contract.Club!=game.Club);
                    sign.Text=contract==null?"Заключить контракт на 365 дней":"Переговоры с клубом";
                    details.Text=p==null?"Выберите специалиста.":(p.Role==0?(p.Profile==0?"Атакующие сочетания и больше времени лидерам.":"Скорость, отбор и равномерная ротация."):"Подготовка по направлению «"+StaffCandidate.Roles[p.Role]+"», "+p.Skill+"/100.")+
                        "\r\nГодовой оклад "+p.Price+" млн ₽ списывается при подписании. Новый специалист занимает место действующего. Игровые кандидаты.";
                    if(card!=null)details.Text=card.Groups+"\r\nОсновной стиль — "+Hockey.Styles[card.Preferred]+". Оклад "+p.Price+" млн ₽ за год.";
                    if(p!=null&&p.Role==0)details.Text+="\r\n"+string.Join(" · ",Hockey.Styles.Select((style,i)=>style+" "+p.StyleRating(i)))+
                        "\r\nГибкость "+(card!=null?card.Flex:p.Skill-5)+" · общение "+p.Skill+".";
                    if(p!=null&&contract==null&&p.Origin!=null){details.Text=game.ExternalTerms(p)+"\r\n"+card.CareerNote+"\r\n"+card.Groups;sign.Text="Условия найма";}
                };
                Action refresh=()=>{table.Items.Clear();foreach(var p in Career.Candidates){
                    var d=game.StaffDeals.FirstOrDefault(x=>x.Name==p.Name);
                    var origin=game.MarketOrigin(p);
                    if(filter.SelectedIndex==1&&(d!=null||p.Role!=0||(p.Origin!=null&&origin!="Свободен")) || filter.SelectedIndex==2&&(d!=null||origin!="ВХЛ") || filter.SelectedIndex==3&&(d!=null||origin!="НХЛ") || filter.SelectedIndex==4&&(d!=null||game.MovePremium(p)==0||origin=="НХЛ") || filter.SelectedIndex==5&&d==null)continue;
                    table.Items.Add(new ListViewItem(new[]{p.Name,StaffCandidate.Roles[p.Role],(p.Role==0 && CoachCard.Find(p.Name)!=null?CoachCard.Find(p.Name).Overall:p.Skill).ToString(),(p.Origin!=null&&d==null?game.RequestedStaffSalary(p):d!=null&&d.Salary>0?d.Salary:p.Price).ToString(),d==null?(p.Origin==null||origin=="Свободен"?"Свободен":origin+" · "+p.Employer):Hockey.Clubs[d.Club]+" до "+game.DateOf(d.Until)}){Tag=p});
                }show();};
                table.SelectedIndexChanged+=(s,e)=>show();sign.Click+=(s,e)=>{var p=selected();if(p==null)return;
                    var contract=game.StaffDeals.FirstOrDefault(d=>d.Name==p.Name);
                    var result=contract==null?(p.Origin==null?Change(()=>game.SignStaff(p)):OfferOutside(p)):NegotiateStaff(p,contract);refresh();details.Text=result;};
                dossier.Click+=(s,e)=>{var p=selected();if(p!=null)OpenCoachCard(CoachCard.Find(p.Name));};
                filter.SelectedIndexChanged+=(s,e)=>refresh();form.Controls.Add(table);form.Controls.Add(filter);form.Controls.Add(details);form.Controls.Add(dossier);form.Controls.Add(sign);refresh();form.ShowDialog(this);
            }
        }
    }
}
