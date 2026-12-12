using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    public class DressingBond
    {
        public string First,Second,Reason;
        public int Value,LastDay,Games,ReviewGames,GoodGames,LastComplaint=-100;
    }
    public partial class MatchPlayer
    {
        public int SocialSlot;
        public int[] PartnerRatings;
        internal double PassAdjustment(MatchPlayer to){
            return PartnerRatings==null || to.SocialSlot>=PartnerRatings.Length?0:PartnerRatings[to.SocialSlot]*.0015;
        }
    }
    public partial class PeriodGame
    {
        public bool RelationshipsRecorded;
        public string[] MatchCoaches;
    }
    public partial class Career
    {
        public class MentoringPair {public string Mentor,Student;public int Club,Sessions;}
        public List<MentoringPair> Mentoring=new List<MentoringPair>();
        public List<DressingBond> Relationships=new List<DressingBond>();
        readonly Dictionary<string,DressingBond> bondIndex=new Dictionary<string,DressingBond>();
        static string CoachKey(string coach){return "coach:"+coach;}
        internal DressingBond Bond(string a,string b,bool create=false){
            if(String.CompareOrdinal(a,b)>0){string tmp=a;a=b;b=tmp;}
            if(bondIndex.Count!=Relationships.Count){
                bondIndex.Clear();foreach(var entry in Relationships)bondIndex[entry.First+"|"+entry.Second]=entry;
            }
            string key=a+"|"+b;DressingBond bond;
            if(!bondIndex.TryGetValue(key,out bond)&&create){
                bond=new DressingBond{First=a,Second=b,LastDay=Day};Relationships.Add(bond);bondIndex[key]=bond;
            }
            return bond;
        }
        internal int BondLevel(DressingBond b){
            if(b==null)return 0;
            return Math.Sign(b.Value)*Math.Max(0,Math.Abs(b.Value)-Math.Max(0,Day-b.LastDay-28)/10);
        }
        void NoteBond(DressingBond b,int delta,string reason){
            b.Value=Math.Max(-32,Math.Min(32,BondLevel(b)+delta));b.LastDay=Day;b.Reason=reason;
        }
        internal double TeamClimate(int team){
            var roster=Players.Where(p=>p.Team==team).ToArray();
            if(roster.Length==0)return 0;
            return roster.Sum(p=>CoachRelation(p,team)*(.5+p.Leadership/100.0+(p.Role==Hockey.Roles[2]?.35:0)))/
                roster.Sum(p=>.5+p.Leadership/100.0+(p.Role==Hockey.Roles[2]?.35:0));
        }
        internal bool CanMentor(Player mentor,Player student){
            return mentor!=null&&student!=null&&mentor.Team==Club&&student.Team==Club&&mentor.BirthYear>0&&student.BirthYear>0
                && Date.Year-student.BirthYear<=23 && student.BirthYear-mentor.BirthYear>=8 && !Mentoring.Any(x=>x.Mentor==mentor.Id || x.Student==student.Id);
        }
        internal string LinkMentor(Player mentor,Player student){
            PruneMentors();
            if(!CanMentor(mentor,student))return "Нужны свободный опытный партнёр и игрок до 23 лет, разница в возрасте от 8 лет.";
            if(BondLevel(Bond(mentor.Id,student.Id))<-6)return "Игроки хотят сперва уладить разногласия.";
            Mentoring.Add(new MentoringPair{Club=Club,Mentor=mentor.Id,Student=student.Id});return "Наставник назначен: "+mentor.Name+".";
        }
        internal void PruneMentors(){
            Mentoring.RemoveAll(m=>!Players.Any(p=>p.Team==m.Club&&p.Id==m.Mentor)||!Players.Any(p=>p.Team==m.Club&&p.Id==m.Student&&p.BirthYear>=Date.Year-23));
        }
        double MentorPractice(Player p){
            var pair=Mentoring.FirstOrDefault(x=>x.Club==p.Team&&x.Student==p.Id);
            if(pair==null)return 1;
            var mentor=Players.Find(x=>x.Id==pair.Mentor&&x.Team==p.Team&&x.ReturnDay<=Day);
            if(mentor==null||mentor.AppearanceDays.Contains(Day))return 1;
            var bond=Bond(p.Id,mentor.Id,true);
            if(++pair.Sessions==10&&pair.Club==Club&&p.Id.StartsWith("rookie-",StringComparison.Ordinal)
                &&p.Id.Split('-').ElementAtOrDefault(2)==Club.ToString())Unlock(73);
            if(pair.Sessions%5==0)NoteBond(bond,2,"Пять совместных тренировок с наставником");
            return 1.04+Math.Max(0,BondLevel(bond))*.001+.0003*(mentor.Teamwork-55);
        }
        internal int CoachRelation(Player p,int team){return BondLevel(Bond(p.Id,CoachKey(HeadName(team))));}
        void SnapshotRelationships(PeriodGame m){
            m.MatchCoaches=new[]{HeadName(m.Home),HeadName(m.Visitors)};
            for(int i=0;i<m.Squad.Count;i++){
                var p=m.Squad[i];p.SocialSlot=i;p.PartnerRatings=new int[m.Squad.Count];
                for(int j=0;j<m.Squad.Count;j++)if(p.Side==m.Squad[j].Side && i!=j)
                    p.PartnerRatings[j]=BondLevel(Bond(p.Id,m.Squad[j].Id));
            }
        }
        void ReviewPartners(PeriodGame m){
            int n=m.Squad.Count;
            var passes=new int[n,n];var misses=new int[n,n];var shifts=new int[n,n];
            for(int f=0;f<m.FrameCount;f++){
                int outcome=m.PassOutcome(f),a=m.FrameValue(f,4),b=m.FrameValue(f,5);
                if(outcome>0 && a<n && b<n){if(outcome==1)passes[Math.Min(a,b),Math.Max(a,b)]++;else misses[Math.Min(a,b),Math.Max(a,b)]++;}
                if(f%12!=0)continue;
                for(int side=0;side<2;side++)for(int i=0;i<5;i++)for(int j=i+1;j<5;j++){
                    a=m.FrameValue(f,12+3*(6*side+i));b=m.FrameValue(f,12+3*(6*side+j));
                    if(a<n && b<n)shifts[Math.Min(a,b),Math.Max(a,b)]++;
                }
            }
            for(int i=0;i<n;i++)for(int j=i+1;j<n;j++){
                if(m.Squad[i].Side!=m.Squad[j].Side)continue;
                bool friction=misses[i,j]>=3 && misses[i,j]>passes[i,j];
                int support=m.Squad[i].Support+m.Squad[j].Support;
                int delta=friction?(support>=140?-2:support>0&&support<100?-4:-3):passes[i,j]>=4?(support>=140?3:2):shifts[i,j]>=5?1:0;
                if(delta==0)continue;
                var bond=Bond(m.Squad[i].Id,m.Squad[j].Id,true);
                bond.Games++;NoteBond(bond,delta,friction?"Несколько передач между партнёрами сорвались":passes[i,j]>=4?"Удачные передачи в матче":"Совместные смены");
                if(friction && bond.Value<=-5 && m.TeamAt(m.Squad[i].Side)==Club && Day-bond.LastComplaint>=28){
                    bond.LastComplaint=Day;
                    Receive(m.Squad[i].Name,"Взаимопонимание в звене","У нас с "+m.Squad[j].Name+" снова не прошли передачи ("+misses[i,j]+" за матч). Хотелось бы вместе отработать розыгрыш.",Day);
                    Inbox.Last().PlayerId=m.Squad[i].Id;Inbox.Last().OfferedId=m.Squad[j].Id;
                }
            }
        }
        void EndStaffContract(StaffContract d){
            StaffDeals.Remove(d);if(d.Role!=0)return;
            string key=CoachKey(d.Name);
            foreach(var p in Players.Where(x=>x.Team==d.Club)){
                var bond=Bond(p.Id,key);if(bond!=null)bond.ReviewGames=0;
            }
            if(d.Club!=Club)return;
            CoachPick=null;CoachPickUntil=-1;
            foreach(var msg in Inbox.Where(x=>x.Subject==Grievance&&x.CoachAtIssue==d.Name&&string.IsNullOrEmpty(x.Resolution)))
                Resolve(msg,"Штаб сменился. Договорённости с прежним тренером закрыты.");
        }
        void EndPlayerCommitments(Player p){
            foreach(var bond in Relationships.Where(x=>x.ReviewGames>0&&(x.First==p.Id||x.Second==p.Id)))bond.ReviewGames=0;
            Mentoring.RemoveAll(x=>x.Student==p.Id||x.Mentor==p.Id);
            foreach(var msg in Inbox.Where(x=>x.Subject==Grievance&&x.PlayerId==p.Id&&string.IsNullOrEmpty(x.Resolution)))
                Resolve(msg,"Игрок сменил клуб.");
        }
        const string Grievance="Разговор о работе с тренером";
        internal void ReviewDressingRoom(PeriodGame m){
            if(m.RelationshipsRecorded||m.Period<3||m.Forfeit||m.MatchCoaches==null)return;
            m.RelationshipsRecorded=true;ReviewPartners(m);
            for(int side=0;side<2;side++){
                int team=m.TeamAt(side);string coach=m.MatchCoaches[side];
                var used=m.Squad.Where(s=>s.Side==side).ToDictionary(s=>s.Id);
                foreach(var p in Players.Where(p=>p.Team==team&&p.ReturnDay<=Day)){
                    MatchPlayer sk;used.TryGetValue(p.Id,out sk);
                    bool appeared=sk!=null&&sk.IceSeconds>0;
                    bool important=p.Role==Hockey.Roles[2]||p.Overall>=86;
                    bool regular=p.Role==Hockey.Roles[1]||important;
                    if(!regular && !appeared)continue;
                    bool enough=appeared && (!important || sk.IceSeconds>=(p.Position=="Вратарь"?1800:780));
                    bool shortRole=regular && !enough;
                    var bond=Bond(p.Id,CoachKey(coach),true);bond.Games++;
                    int delta=shortRole?-3:enough?1:0;
                    string reason=shortRole?"Роль сократилась в последнем матче":"Тренер доверил игровое время";
                    if(enough&&sk.Goals+sk.Assists>0)delta++;
                    if(appeared && (sk.Dismissed || sk.Minutes>=5)){
                        delta-=sk.Dismissed?4:2;
                        reason="Тренер недоволен дисциплиной · "+sk.Minutes+" штрафных минут";
                    }
                    if(bond.ReviewGames>0){
                        if(enough)bond.GoodGames++;
                        if(--bond.ReviewGames==0){
                            bool kept=bond.GoodGames>=2;delta+=kept?6:-7;reason=kept?"Договорённость о роли выполнена":"Договорённость о роли сорвана";
                            if(team==Club){Receive(p.Name,"Итог разговора",reason+". Достаточное время в "+bond.GoodGames+" матчах из 3.",Day);Inbox.Last().PlayerId=p.Id;}
                        }
                    }
                    NoteBond(bond,delta,reason);
                    if(team==Club && shortRole && bond.Value<=-8 && bond.ReviewGames==0 && Day-bond.LastComplaint>=21 &&
                        !Inbox.Any(x=>x.Subject==Grievance&&x.PlayerId==p.Id&&string.IsNullOrEmpty(x.Resolution))){
                        bond.LastComplaint=Day;
                        Receive(p.Name,Grievance,"Хочу обсудить свою роль. "+coach+" дал мне "+MatchPlayer.Clock(sk==null?0:sk.IceSeconds)+" в последнем матче. Прошу встречи со штабом.",Day);
                        var msg=Inbox.Last();msg.PlayerId=p.Id;msg.CoachAtIssue=coach;
                    }
                }
            }
        }
        internal string ReplyComplaint(ClubMessage m,string choice){
            var p=Players.Find(x=>x.Id==m.PlayerId&&x.Team==Club);
            if(p==null||HeadName(Club)!=m.CoachAtIssue)choice="Обращение закрыто после изменения состава или штаба.";
            else{
                var bond=Bond(p.Id,CoachKey(m.CoachAtIssue),true);
                if(choice=="Отстранить главного тренера"){
                    var head=StaffDeals.FirstOrDefault(d=>d.Club==Club&&d.Role==0&&d.Name==m.CoachAtIssue);
                    if(head==null||!Inbox.Contains(m)||m.Subject!=Grievance||!string.IsNullOrEmpty(m.Resolution))return "Нет действующего обращения к главному тренеру.";
                    choice="По обращению "+p.Name+" отстранён "+head.Name+". Контракт расторгнут. Назначьте нового главного тренера на рынке штаба.";
                    Resolve(m,choice);EndStaffContract(head);Log(choice);Unlock(74);return choice;
                }
                if(choice=="Согласовать пробу на три матча"){
                    bond.ReviewGames=3;bond.GoodGames=0;p.TrustOwner=Trust(p.TrustOwner+2);
                    NoteBond(bond,2,"Назначен пересмотр роли через три матча");
                }else if(choice=="Поддержать решение штаба"){p.TrustOwner=Trust(p.TrustOwner-2);NoteBond(bond,-1,"Менеджер поддержал решение штаба");}
                else return "";
            }
            Resolve(m,choice);return choice;
        }
        internal string RoomReport(Player p){
            if(p==null||p.Team<0)return "";
            string head=HeadName(p.Team);
            var coach=Bond(p.Id,CoachKey(head));
            var team=Players.Where(x=>x.Team==p.Team).ToList();
            var mentor=Mentoring.FirstOrDefault(x=>x.Club==p.Team&&x.Student==p.Id);
            var partners=team.Where(x=>x!=p).Select(x=>new{Player=x,Link=Bond(p.Id,x.Id)}).Where(x=>x.Link!=null)
                .OrderByDescending(x=>Math.Abs(BondLevel(x.Link))).ThenBy(x=>x.Player.Name);
            return head+" · отношения с игроком "+(50+BondLevel(coach))+"/100 · среднее по команде "+(50+TeamClimate(p.Team)).ToString("F0")+"/100\r\n"+
                (coach==null?"Совместная история в этой карьере ещё не началась.":coach.Reason+" · "+DateOf(coach.LastDay)+(coach.ReviewGames>0?". Пересмотр через "+coach.ReviewGames+" матча.":""))+
                (mentor==null?"":"\r\nНаставник: "+team.Where(x=>x.Id==mentor.Mentor).Select(x=>x.Name).FirstOrDefault()+" · совместных тренировок "+mentor.Sessions)+"\r\n\r\nПартнёры по команде\r\n"+string.Join("\r\n",partners.Select(x=>x.Player.Name+" · "+(50+BondLevel(x.Link))+"/100 · "+x.Link.Reason+" · "+DateOf(x.Link.LastDay)));
        }
    }
    partial class Office
    {
        void OpenRoom(){
            var roster=game.Players.Where(p=>p.Team==game.Club).OrderBy(p=>p.Name).ToArray();if(roster.Length==0)return;
            {
                var f=new Form{Text="Отношения в команде",StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(650,420),Font=Font};
                var select=Choice(roster.Select(p=>p.Name).ToArray());select.Dock=DockStyle.Top;
                var hint=new Label{Dock=DockStyle.Bottom,Height=88,Padding=new Padding(8),BackColor=Color.AliceBlue};
                var report=new TextBox{ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,Dock=DockStyle.Fill};
                Action paint=()=>report.Text=game.RoomReport(roster[select.SelectedIndex]);select.SelectedIndexChanged+=(s,e)=>paint();
                var bar=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=46,AutoScroll=true};
                var mentors=Choice(new[]{"Выбрать наставника"});mentors.Width=235;
                var assign=new Button{Text="Назначить",AutoSize=true};var stop=new Button{Text="Завершить пару",AutoSize=true};
                Player[] options=null;
                Action choices=()=>{game.PruneMentors();var p=roster[select.SelectedIndex];options=roster.Where(x=>game.CanMentor(x,p)).ToArray();
                    mentors.Items.Clear();mentors.Items.AddRange(options.Select(x=>x.Name).ToArray());if(options.Length>0)mentors.SelectedIndex=0;
                    assign.Enabled=mentors.Enabled=options.Length>0;stop.Enabled=game.Mentoring.Any(x=>x.Student==p.Id&&x.Club==game.Club);
                    string reason=stop.Enabled?"Наставник уже назначен.":p.BirthYear==0?"Нет года рождения.":game.Date.Year-p.BirthYear>23?"Выберите игрока не старше 23 лет.":options.Length==0?"Нет свободных наставников старше минимум на 8 лет.":"Выберите наставника внизу и нажмите «Назначить».";
                    if(options.Length==0){mentors.Items.Add("Нет доступных кандидатов");mentors.SelectedIndex=0;}
                    hint.Text=reason+"\r\nУченик до 23 лет включительно. Наставник минимум на 8 лет старше. На совместной тренировке ученик получает от +4% к прогрессу, каждые 5 занятий укрепляют отношения.";
                };
                assign.Click+=(s,e)=>{var p=roster[select.SelectedIndex];var mentor=options[mentors.SelectedIndex];var result=Change(()=>game.LinkMentor(mentor,p));choices();paint();report.AppendText("\r\n"+result);};
                stop.Click+=(s,e)=>{var id=roster[select.SelectedIndex].Id;Change(()=>{game.Mentoring.RemoveAll(x=>x.Student==id&&x.Club==game.Club);return "Пара завершена.";});choices();paint();};
                select.SelectedIndexChanged+=(s,e)=>choices();bar.Controls.AddRange(new Control[]{mentors,assign,stop});
                f.MinimumSize=new Size(570,410);f.Controls.Add(report);f.Controls.Add(hint);f.Controls.Add(select);f.Controls.Add(bar);choices();paint();ShowDesk(f,()=>{
                    if(!roster.OrderBy(p=>p.Id).SequenceEqual(game.Players.Where(p=>p.Team==game.Club).OrderBy(p=>p.Id))){f.Close();return;}
                    choices();paint();});
            }
        }
    }
}
