using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal partial class Office
    {
        const string CoachCaption9="Карьеры тренеров";
        static string CoachKey9(string id,string name)=>string.IsNullOrEmpty(id)?"n/"+name:"p/"+id;
        static string[] Pupils9(Job9 j)=>(j.AlumniIds??"").Split(new[]{','},StringSplitOptions.RemoveEmptyEntries);

        Button CoachJobsButton9(StaffCandidate person,Func<StaffCandidate> selected=null)
        {
            var b=new Button{Text="Карьеры тренеров и стажёров",Dock=DockStyle.Bottom,Height=33};
            b.Click+=delegate
            {
                var p=person??selected?.Invoke();
                OpenCoachDesk9(p==null || p.Role==5?null:CoachKey9(p.FromId,p.Name));
            };
            return b;
        }

        Button CoachLink9(Player p)
        {
            if(p==null || string.IsNullOrEmpty(p.Id))return null;
            bool former=p.Retired && (game.Graduates.Any(x=>x.FromId==p.Id) ||
                game.StaffExits9.Any(x=>x.FromId==p.Id) || game.Jobs9.Any(j=>j.FromId==p.Id));
            var jobs=game.Jobs9.Where(j=>!string.IsNullOrEmpty(j.AlumniIds) &&
                j.AlumniIds.Contains(p.Id) && Pupils9(j).Contains(p.Id)).OrderByDescending(j=>j.Start)
                .GroupBy(j=>CoachKey9(j.FromId,j.Name)).Select(g=>g.First()).ToList();
            if(!former && jobs.Count==0)return null;
            var b=new Button{Text=former?"Тренерская карьера":"Наставники",Name="CoachLink9",Dock=DockStyle.Bottom,Height=34};
            var menu=new ContextMenuStrip();
            if(former)menu.Items.Add("Тренерская карьера",null,(s,e)=>OpenCoachDesk9(CoachKey9(p.Id,p.Name)));
            foreach(var j in jobs)
                menu.Items.Add(j.Name+" · "+j.Club+" · "+Career.SeasonName(j.Year),null,
                    (s,e)=>OpenCoachDesk9(CoachKey9(j.FromId,j.Name)));
            b.Click+=delegate
            {
                if(menu.Items.Count==1)menu.Items[0].PerformClick();
                else menu.Show(b,new Point(0,b.Height));
            };
            b.Disposed+=delegate{menu.Dispose();};
            return b;
        }

        sealed class CoachRow9
        {
            internal string Key,Id,Name,Status,Reason,League,Club,Role;
            internal bool InSchool,Current,Exit,OurClub;
            internal StaffCandidate Staff;
            internal readonly List<Job9> Jobs=new List<Job9>();
        }

        List<CoachRow9> CoachRows9()
        {
            var rows=new Dictionary<string,CoachRow9>();
            CoachRow9 Get(string id,string name)
            {
                string key=CoachKey9(id,name);
                if(!rows.TryGetValue(key,out var r))
                    rows.Add(key,r=new CoachRow9{Key=key,Id=id,Name=name});
                return r;
            }
            foreach(var s in game.PeopleMarket.Concat(game.Graduates))
                if(s.Role!=5 && !string.IsNullOrEmpty(s.Name) && (!s.Name.Contains(" · ") || !string.IsNullOrEmpty(s.FromId)))
                    Get(s.FromId,s.Name).Staff=s;
            foreach(var j in game.Jobs9.OrderByDescending(x=>x.Start))Get(j.FromId,j.Name).Jobs.Add(j);
            foreach(var x in game.Pensions19.Where(x=>x.Role!=5))
            {
                var r=Get(null,x.Name);
                r.Exit=true;
                r.Reason=x.Year+" · на пенсии, повторный найм недоступен";
            }
            foreach(var x in game.StaffExits9)
            {
                var r=Get(x.FromId,x.Name);
                r.Exit=true;
                r.Reason=x.Year+" · "+x.Reason;
            }
            foreach(var r in rows.Values)
            {
                var s=r.Staff;
                var active=r.Jobs.FirstOrDefault(x=>x.End<0);
                string origin=s?.Origin==null?null:game.MarketOrigin(s);
                bool external=!r.Exit && !string.IsNullOrEmpty(origin) && origin!="Свободен";
                r.InSchool=!r.Exit && s!=null && !string.IsNullOrEmpty(r.Id) && !game.ReadyStaff9(s);
                r.Current=!r.Exit && !r.InSchool && (active!=null || external);
                r.OurClub=r.Current && active?.Slot==game.Club;
                r.Status=r.Exit?"Выбыл":r.InSchool?"Стажировка до "+s.ReadyYear:r.Current?"Работает":"Без должности";
                r.League=active?.League??(external?origin:"—");
                r.Club=active?.Club??(external?s.Employer:"—");
                r.Role=active?.Title??(s!=null && s.Role>=0 && s.Role<StaffCandidate.Roles.Length?
                    StaffCandidate.Roles[s.Role]:r.Jobs.FirstOrDefault()?.Title??"—");
            }
            return rows.Values.OrderByDescending(r=>r.OurClub)
                .ThenByDescending(r=>r.Current).ThenBy(r=>r.Name).ToList();
        }

        string CoachReview9(CoachRow9 r)
        {
            var p=r.Staff;
            if(r.Exit)return r.Reason;
            if(r.InSchool)return "Стажировка до "+p.ReadyYear+" г. · для выхода на рынок требуется аттестация.";
            if(p==null)return "Сведения о квалификации отсутствуют.";
            string[] labels={"тактика","подготовка","общение","обучение","мотивация","адаптация"};
            string Band(int n)=>n>=90?"отлично":n>=80?"хорошо":n>=70?"средне":"базовый уровень";
            int rep=game.ReputationBench9(p);
            return "Квалификация · "+Band(game.Grade(p))+"    /    Репутация · "+(rep>=80?"выдающаяся":rep>=65?"высокая":rep>=50?"устойчивая":"ограниченная")+
                "\r\n"+string.Join("    ·    ",labels.Select((label,i)=>label+" — "+Band(game.BenchSkill9(p,i))))+
                "\r\n"+game.Evaluation(p);
        }

        void OpenCoachDesk9(string key=null,int school=0)
        {
            if(FocusDesk(CoachCaption9))
            {
                var active=Desks.First(d=>d.Text==CoachCaption9);
                ((Action<string,int>)active.Tag)(key,school);
                return;
            }
            var f=CoachWindow9(key,school,out var reload);
            ShowDesk(f,reload);
        }

        Form CoachWindow9(string key,int school,out Action update)
        {
            var f=new Form{Name="CoachDesk9",Text=CoachCaption9,Font=new Font("Segoe UI",10),
                MinimumSize=new Size(850,610),ClientSize=new Size(1140,725),BackColor=Color.White};
            var layout=Look73.Layout(new[]{40,44,0,39,80,0,49});
            f.Controls.Add(layout);
            var title=Look73.Title("",14,true);
            var filters=new FlowLayoutPanel{Dock=DockStyle.Fill,BackColor=Look73.Pale,Padding=new Padding(5,2,2,2)};
            var search=new TextBox{Width=176,Name="CoachSearch9",AccessibleName="Поиск по имени, клубу или должности"};
            var stage=Choice(new[]{"Все специалисты","Мой клуб","Стажировка","Бывшие игроки","Работают","Без должности","Выбыли"});
            stage.Name="CoachStage9";stage.Width=159;stage.SelectedIndex=0;
            var schools=Career.JuniorClubs41().OrderBy(x=>x[1]).ToList();
            var academy=Choice(new[]{"Все школы"}.Concat(schools.Select(x=>x[1])).ToArray());
            academy.Width=185;academy.DropDownWidth=275;academy.Name="CoachAcademy9";
            var clear=Look73.Button("Сброс");
            clear.Padding=new Padding(5,0,5,0);clear.Height=26;
            filters.Controls.AddRange(new Control[]{new Label{Text="Поиск",AutoSize=true,Margin=new Padding(3,6,3,2)},
                search,stage,academy,clear});
            var list=Look73.Table(new[]{"Специалист","Статус","Клуб","Должность","Лига","Ученики"},
                new[]{206,177,184,205,94,125});
            list.Name="CoachList9";list.Columns[0].Frozen=true;
            var name=Look73.Title("",12,true);
            name.ForeColor=Look73.Mint;
            var review=new TextBox{Name="CoachReview9",ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,
                ForeColor=Look73.Ink,BackColor=Look73.Pale,BorderStyle=BorderStyle.FixedSingle,Dock=DockStyle.Fill};
            var tabs=new TabControl{Dock=DockStyle.Fill,Name="CoachTabs9"};
            var work=Look73.Table(new[]{"Сезон","Лига","Клуб","Должность","Начало","Конец","Ученики"},
                new[]{149,88,170,208,120,124,105});
            work.Name="CoachJobs9";
            var people=Look73.Table(new[]{"Хоккеист","Амплуа","Сезон","Школа / клуб","Наставник в роли"},
                new[]{211,141,108,205,200});
            people.Name="CoachPupils9";
            tabs.TabPages.Add("Назначения");tabs.TabPages[0].Controls.Add(work);
            tabs.TabPages.Add("Воспитанники");tabs.TabPages[1].Controls.Add(people);
            var buttons=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoScroll=true,WrapContents=false};
            list.Columns[5].ToolTipText="Уникальные воспитанники с подтверждённой связью за все назначения.";
            work.Columns[6].ToolTipText="Воспитанники с 200 минутами МХЛ за сезон под руководством этого наставника.";
            var play=Look73.Button("Игровая карьера",true);play.Name="Former9";
            var dossier=Look73.Button("Досье");
            var alumnus=Look73.Button("Профиль воспитанника");
            var market=Look73.Button("Рынок тренеров");
            buttons.Controls.AddRange(new Control[]{play,dossier,alumnus,market});
            int line=0;
            foreach(Control x in new Control[]{title,filters,list,name,review,tabs,buttons})layout.Controls.Add(x,0,line++);

            bool busy=false;
            CoachRow9 Current()=>list.CurrentRow?.Tag as CoachRow9;
            Player Resolve(string id)=>!string.IsNullOrEmpty(id)?
                game.FindPro(id)??game.Youth41.Find(p=>p.Id==id)??game.Outside9.Find(p=>p.Id==id):null;
            void PupilButton()=>alumnus.Enabled=people.CurrentRow?.Tag is string;
            void Detail()
            {
                if(busy || f.IsDisposed)return;
                var r=Current();
                play.Enabled=Resolve(r?.Id)?.Retired==true;
                dossier.Enabled=r?.Staff!=null && !r.InSchool && !r.Exit;
                name.Text=r==null?"Нет результатов":r.Name+"    /    "+r.Status+"    ·    "+r.Role+"    ·    "+r.Club;
                review.Text=r==null?"Проверьте фильтры или нажмите «Сброс».":CoachReview9(r);
                work.Rows.Clear();people.Rows.Clear();
                if(r!=null)foreach(var j in r.Jobs)
                {
                    int last=j.End<0?game.SeasonYear:Fixture.Start.AddDays(j.End).Year-(Fixture.Start.AddDays(j.End).Month<8?1:0);
                    work.Rows.Add(Career.SeasonName(j.Year)+(last<=j.Year?"":"–"+Career.SeasonName(last)),j.League,j.Club,j.Title+(j.Slot==game.Club && j.SchoolPay30>0?
                        " · "+StaffPay30.Text(j.SchoolPay30/10m)+" млн ₽":""),game.DateOf(j.Start),
                        j.End<0?"По сей день":game.DateOf(j.End),j.Alumni);
                    foreach(var id in Pupils9(j).Distinct())
                    {
                        var p=Resolve(id);
                        var archive=p==null?game.Exits9.Find(x=>x.Id==id):null;
                        int index=people.Rows.Add(p?.Name??archive?.Name??"Нет карточки",p?.Position??archive?.Position??"—",
                            Career.SeasonName(j.Year),j.School>0?History5.School(j.School):j.Club,j.Title);
                        if(p!=null)people.Rows[index].Tag=id;
                    }
                }
                tabs.TabPages[0].Text="Назначения · "+work.Rows.Count;
                tabs.TabPages[1].Text="Воспитанники · "+people.Rows.Count;
                PupilButton();
            }

            var rows=new List<CoachRow9>();
            bool Matches(CoachRow9 r)
            {
                if(academy.SelectedIndex>0 && !r.Jobs.Any(j=>j.School==int.Parse(schools[academy.SelectedIndex-1][0])))return false;
                string q=search.Text.Trim();
                if(q.Length>0 && (r.Name+" "+r.Club+" "+r.Role).IndexOf(q,StringComparison.CurrentCultureIgnoreCase)<0 &&
                    !r.Jobs.Any(x=>(x.Club+" "+x.Title).IndexOf(q,StringComparison.CurrentCultureIgnoreCase)>=0))return false;
                switch(stage.SelectedIndex)
                {
                    case 1:return r.OurClub;
                    case 2:return r.InSchool;
                    case 3:return !string.IsNullOrEmpty(r.Id);
                    case 4:return r.Current;
                    case 5:return !r.Current && !r.Exit && !r.InSchool;
                    case 6:return r.Exit;
                    default:return true;
                }
            }
            void Render()
            {
                if(busy || f.IsDisposed)return;
                busy=true;
                string keep=key??Current()?.Key;key=null;
                list.SuspendLayout();
                try
                {
                    list.Rows.Clear();int index=0;
                    foreach(var r in rows.Where(Matches))
                    {
                        int i=list.Rows.Add(r.Name,r.Status,r.Club,r.Role,r.League,r.Jobs.SelectMany(Pupils9).Distinct().Count());
                        list.Rows[i].Tag=r;
                        if(r.Key==keep)index=i;
                    }
                    if(list.Rows.Count>0)list.CurrentCell=list[0,index];
                    title.Text=CoachCaption9+"    /    "+game.Date.ToString("dd.MM.yyyy")+"    ·    "+
                        list.Rows.Count+" из "+rows.Count+"    ·    на стажировке "+rows.Count(r=>r.InSchool);
                }
                finally{list.ResumeLayout();busy=false;}
                Detail();
            }
            void Reload()
            {
                if(f.IsDisposed || busy)return;
                rows=CoachRows9();Render();
            }
            void Reset(string id,int schoolId)
            {
                busy=true;
                key=id;search.Clear();stage.SelectedIndex=0;
                academy.SelectedIndex=schoolId<=0?0:schools.FindIndex(x=>int.Parse(x[0])==schoolId)+1;
                tabs.SelectedIndex=0;
                busy=false;
                Reload();
            }
            void OpenPupil()
            {
                var p=Resolve(people.CurrentRow?.Tag as string);
                if(p==null)return;
                if(p.Retired || game.Outside9.Contains(p))OpenPlayerHistory(p);
                else OpenProfile(p,f);
            }
            search.TextChanged+=(s,e)=>Render();
            stage.SelectedIndexChanged+=(s,e)=>Render();
            academy.SelectedIndexChanged+=(s,e)=>Render();
            clear.Click+=(s,e)=>Reset(null,0);
            list.CurrentCellChanged+=(s,e)=>Detail();
            people.CurrentCellChanged+=(s,e)=>PupilButton();
            people.CellDoubleClick+=(s,e)=>{if(e.RowIndex>=0)OpenPupil();};
            play.Click+=(s,e)=>OpenPlayerHistory(Resolve(Current()?.Id));
            dossier.Click+=(s,e)=>OpenEntity(f,Current()?.Staff);
            alumnus.Click+=delegate{if(tabs.SelectedIndex==1 || people.Rows.Count==1)OpenPupil();else tabs.SelectedIndex=1;};
            market.Click+=(s,e)=>OpenStaffMarket();
            f.Shown+=(s,e)=>Reset(key,school);
            f.Tag=(Action<string,int>)Reset;
            update=Reload;
            return f;
        }
    }
}
