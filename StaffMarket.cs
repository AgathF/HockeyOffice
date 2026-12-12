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
        public StaffCandidate(){}
        public int ReadyYear;
        public string FromId;
        public StaffCandidate(string name,int role,int skill,int price,int profile)
        {Name=name;Role=role;Skill=skill;Price=price;Profile=profile;}
        public int StyleRating(int style){var card=Role==0?CoachCard.Find(Name):null;return card!=null?card.Styles[style]:Skill+(Profile==0?new[]{7,-2,0,-10}:new[]{-5,7,-2,3})[style];}
        public static readonly string[] Roles={"Главный тренер","Большинство","Меньшинство","Вратари","Психолог","Финансовый советник"};
        public static readonly StaffCandidate[] Pool={
            new StaffCandidate("Инна Баринова",5,94,12,0),new StaffCandidate("Игорь Корнеев",5,83,6,0),new StaffCandidate("Лев Громов",5,70,2,0),
            new StaffCandidate("Дмитрий Рябыкин",0,82,16,1),new StaffCandidate("Роман Ротенберг",0,79,18,0),
            new StaffCandidate("Максим Смельницкий",1,90,8,0),new StaffCandidate("Алексей Емелин",2,84,6,1),
            new StaffCandidate("Алексей Семёнов",3,83,5,0),new StaffCandidate("Антон Зеленов",3,78,3,1),
            new StaffCandidate("Татьяна Огородова",4,84,5,0),new StaffCandidate("Константин Бочавер",4,91,9,1),
            new StaffCandidate("Станислав Наумов",4,80,4,0)};
    }
    public partial class Career
    {
        public List<StaffContract> StaffDeals=new List<StaffContract>();
        StaffCandidate Head(int team){
            var deal=StaffDeals.FirstOrDefault(d=>d.Club==team&&d.Role==0);
            return deal==null?null:PeopleMarket.FirstOrDefault(p=>p.Name==deal.Name);
        }
        public string HeadName(int team){var h=Head(team);return h==null?"Исполняющий обязанности":h.Name;}
        public int HeadProfile(int team){var h=Head(team);return h==null?(team==0||team==3?0:1):h.Profile;}
        public int HeadFlex(int team){var h=Head(team);return h==null?65:CoachCard.Find(h.Name)!=null?CoachCard.Find(h.Name).Flex:h.Skill-5;}
        public int HeadCommunication(int team){var h=Head(team);return h==null?70:Math.Min(99,h.Skill+ChangeOf(h.Name));}
        public int HeadStyle(int team,int style){var h=Head(team);return h==null?70:
            Math.Min(99,h.StyleRating(style)+ChangeOf(h.Name));}
        int StaffValue(int role,int team){
            var s=Staff[team];return role==1?s.PowerPlay:role==2?s.PenaltyKill:role==3?s.Goalkeeping:s.Psychology;
        }
        void SetStaffValue(int role,int team,int value){
            var s=Staff[team];
            switch(role){case 1:s.PowerPlay=value;break;case 2:s.PenaltyKill=value;break;case 3:s.Goalkeeping=value;break;case 4:s.Psychology=value;break;}
        }
        internal string SignStaff(StaffCandidate candidate){
            if(candidate==null||!PeopleMarket.Contains(candidate)||StaffDeals.Any(d=>d.Name==candidate.Name))return "Этот специалист недоступен.";
            if(candidate.Origin!=null)return HireOutside(candidate,RequestedStaffSalary(candidate));
            if(Cash[Club]<candidate.Price)return "Клубу не хватает средств на контракт.";
            var previous=StaffDeals.FirstOrDefault(d=>d.Role==candidate.Role&&d.Club==Club);
            int baseline=70;
            if(previous!=null)EndStaffContract(previous);
            Cash[Club]-=candidate.Price;
            StaffDeals.Add(new StaffContract{Name=candidate.Name,Role=candidate.Role,Club=Club,Until=Day+365,Previous=baseline,Salary=candidate.Price});
            SetStaffValue(candidate.Role,Club,Grade(candidate));
            string result=candidate.Name+" возглавляет направление «"+StaffCandidate.Roles[candidate.Role]+"» до "+DateOf(Day+365)+".";
            Log(result);return result;
        }
        void ExpireStaff(){
            ReviewBench();
            foreach(var d in StaffDeals.Where(x=>x.Until<=Day).ToArray()){
                if(d.Club!=Club && d.Role>=1 && d.Role<=4){
                    // Synchronise the review with the start of the season, including leap years.
                    d.Until=August(SeasonYear+1);continue;
                }
                SetStaffValue(d.Role,d.Club,d.Previous);EndStaffContract(d);
                Log(Hockey.Clubs[d.Club]+": контракт "+d.Name+" завершён. Обязанности принимает штатный специалист.");
            }
            ReviewDirectors();
        }
    }
    partial class Office
    {
        void ConsultHead(){
            var candidates=game.Players.Where(p=>!p.Retired && p.Team!=game.Club).OrderBy(p=>p.Name).ToArray();
            if(candidates.Length==0)return;
            {
                var dlg=new Form{Text="Обсудить кандидата со штабом",ClientSize=new Size(640,230),Font=Font,StartPosition=FormStartPosition.CenterParent};
                var pick=Choice(candidates.Select(p=>p.Name+" · "+p.Position).ToArray());pick.Dock=DockStyle.Top;
                var note=new LinkLabel();PlaceLinkedText(dlg,note,12,42,610,140);
                var offer=new Button{Text="К переговорам",Dock=DockStyle.Bottom,Height=36,DialogResult=DialogResult.OK};
                Action refresh=()=>{if(pick.SelectedIndex<0)return;var candidate=candidates[pick.SelectedIndex];
                    SetLinkedText(note,candidate.Name+"\r\n"+game.CoachOpinion(candidate));offer.Enabled=candidate.Team!=game.Club&&!candidate.Retired;};
                pick.SelectedIndexChanged+=(s,e)=>refresh();
                dlg.Controls.Add(offer);dlg.Controls.Add(pick);refresh();
                offer.Click+=(s,e)=>{ApproachPlayer(candidates[pick.SelectedIndex]);dlg.Close();};ShowDesk(dlg,refresh);
            }
        }
        void OpenStaffMarket(int roleFilter=-1){
            if(FocusDesk("Рынок тренерского штаба")){
                if(roleFilter>=0){
                    var bar=Desks.First(x=>x.Text=="Рынок тренерского штаба").Controls.OfType<FlowLayoutPanel>().First();
                    bar.Controls.OfType<Button>().Single().PerformClick();
                    bar.Controls.OfType<ComboBox>().First().SelectedIndex=roleFilter+1;
                }
                return;
            }
            {
                var form=new Form{Text="Рынок тренерского штаба",ClientSize=new Size(965,640),MinimumSize=new Size(650,520),Font=Font,StartPosition=FormStartPosition.CenterParent};
                var table=new SortableTable{Dock=DockStyle.Fill};SetupTable(table);
                string[] headers={"Специалист","Должность","Оценка","За год, млн ₽","Статус"};
                int[] widths={175,155,80,115,245};for(int i=0;i<headers.Length;i++)table.Columns.Add(headers[i],widths[i]);
                var filter=Choice(new[]{"Весь рынок","Свободные главные","ВХЛ","НХЛ","Другие зарубежные лиги","Штаб КХЛ","Бывшие игроки"});filter.Dock=DockStyle.Top;
                var criteria=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true,Padding=new Padding(4)};
                var search=new TextBox{Width=140};var job=Choice(new[]{"Любая должность"}.Concat(StaffCandidate.Roles).ToArray());job.Width=182;job.SelectedIndex=roleFilter+1;
                var skillLow=Number(0,100);var skillHigh=Number(0,100);skillHigh.Value=100;
                var feeLow=Number(0,1000);var feeHigh=Number(0,1000);feeHigh.Value=1000;
                foreach(var n in new[]{skillLow,skillHigh,feeLow,feeHigh})n.Width=58;
                var clear=new Button{Text="Сброс",AutoSize=true};
                criteria.Controls.AddRange(new Control[]{Line("Имя"),search,job,Line("Рейтинг от / до"),skillLow,skillHigh,Line("млн ₽/год от / до"),feeLow,feeHigh,clear});
                var details=new TextBox{Dock=DockStyle.Bottom,Height=126,Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,BackColor=Color.White};
                var dossier=new Button{Dock=DockStyle.Bottom,Height=32,Text="Досье тренера"};
                var sign=new Button{Dock=DockStyle.Bottom,Height=38,Text="Заключить контракт на 365 дней"};
                Func<StaffCandidate> selected=()=>table.SelectedItems.Count==0?null:table.SelectedItems[0].Tag as StaffCandidate;
                Action show=()=>{
                    var p=selected();var contract=p==null?null:game.StaffDeals.FirstOrDefault(d=>d.Name==p.Name);
                    var card=p==null?null:CoachCard.Find(p.Name);
                    dossier.Enabled=p!=null;
                    sign.Enabled=p!=null && (contract==null||contract.Club!=game.Club);
                    sign.Text=contract==null?"Заключить контракт на 365 дней":"Переговоры с клубом";
                    details.Text=p==null?"Выберите специалиста.":(p.Role==0?(p.Profile==0?"Атакующие сочетания и больше времени лидерам.":"Скорость, отбор и равномерная ротация."):"Подготовка по направлению «"+StaffCandidate.Roles[p.Role]+"», "+game.Grade(p)+"/100.")+
                        "\r\nГодовой оклад "+p.Price+" млн ₽ списывается при подписании. Новый специалист занимает место действующего. Игровые кандидаты.";
                    if(p!=null&&p.Role==5)details.Text="Финансовый советник • "+p.Skill+"/100. На рынке игроков оценит оклад и компенсацию. В «Экономика → Продажи» появится диапазон цен с обоснованием. Повышает точность оценки цены сделки и учитывает риски долгих контрактов. У клуба ИИ влияет на ставки и резерв бюджета. Стоимость за год списывается при подписании.";
                    if(card!=null)details.Text=card.Groups+"\r\nОсновной стиль — "+Hockey.Styles[card.Preferred]+". Оклад "+p.Price+" млн ₽ за год.";
                    if(p!=null&&p.Role==0)details.Text+="\r\n"+string.Join(" · ",Hockey.Styles.Select((style,i)=>style+" "+Math.Min(99,p.StyleRating(i)+game.ChangeOf(p.Name))))+
                        "\r\nГибкость "+(card!=null?card.Flex:p.Skill-5)+" · общение "+p.Skill+".";
                    if(p!=null&&contract==null&&p.Origin!=null){details.Text=game.ExternalTerms(p)+"\r\n"+card.CareerNote+"\r\n"+card.Groups;sign.Text="Условия найма";}
                    if(p!=null)details.Text+="\r\n"+game.Evaluation(p);
                };
                Action refresh=()=>{table.Items.Clear();foreach(var p in game.PeopleMarket){
                    if(p.Role!=5&&p.Name.Contains(" · "))continue;
                    var d=game.StaffDeals.FirstOrDefault(x=>x.Name==p.Name);
                    if(p.Role==5&&p.Native==game.Club&&d==null)continue;
                    int rating=game.Grade(p);
                    int cost=p.Origin!=null&&d==null?game.RequestedStaffSalary(p):d!=null&&d.Salary>0?d.Salary:p.Price;
                    if(job.SelectedIndex>0&&p.Role!=job.SelectedIndex-1||!FoldName(p.Name).Contains(FoldName(search.Text.Trim()))||
                       rating<skillLow.Value||rating>skillHigh.Value||cost<feeLow.Value||cost>feeHigh.Value)continue;
                    var origin=game.MarketOrigin(p);
                    if(filter.SelectedIndex==1&&(d!=null||p.Role!=0||(p.Origin!=null&&origin!="Свободен")) || filter.SelectedIndex==2&&(d!=null||origin!="ВХЛ") || filter.SelectedIndex==3&&(d!=null||origin!="НХЛ") || filter.SelectedIndex==4&&(d!=null||game.MovePremium(p)==0||origin=="НХЛ") || filter.SelectedIndex==5&&d==null || filter.SelectedIndex==6&&p.FromId==null)continue;
                    table.Items.Add(new ListViewItem(new[]{p.Name,StaffCandidate.Roles[p.Role],rating.ToString(),(p.Origin!=null&&d==null?game.RequestedStaffSalary(p):d!=null&&d.Salary>0?d.Salary:p.Price).ToString(),d==null?(p.Origin==null||origin=="Свободен"?"Свободен":origin+" · "+p.Employer):Hockey.Clubs[d.Club]+" до "+game.DateOf(d.Until)}){Tag=p});
                }show();if(table.Items.Count==0)details.Text="Нет кандидатов по выбранным условиям.";};
                table.SelectedIndexChanged+=(s,e)=>show();sign.Click+=(s,e)=>{var p=selected();if(p==null)return;
                    var contract=game.StaffDeals.FirstOrDefault(d=>d.Name==p.Name);
                    if(contract!=null)NegotiateStaff(p,contract);
                    else if(p.Origin!=null)OfferOutside(p);
                    else details.Text=Change(()=>game.SignStaff(p));};
                dossier.Click+=(s,e)=>{var p=selected();if(p!=null)OpenEntity(form,p);};
                filter.SelectedIndexChanged+=(s,e)=>refresh();
                job.SelectedIndexChanged+=(s,e)=>refresh();search.TextChanged+=(s,e)=>refresh();
                foreach(var n in new[]{skillLow,skillHigh,feeLow,feeHigh})n.ValueChanged+=(s,e)=>refresh();
                clear.Click+=(s,e)=>{job.SelectedIndex=filter.SelectedIndex=0;search.Clear();skillLow.Value=feeLow.Value=0;skillHigh.Value=100;feeHigh.Value=1000;};
                form.Controls.Add(table);form.Controls.Add(criteria);form.Controls.Add(filter);form.Controls.Add(details);form.Controls.Add(dossier);form.Controls.Add(sign);refresh();ShowDesk(form,refresh);
            }
        }
    }
}
