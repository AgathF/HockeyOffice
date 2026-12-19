using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal sealed partial class HistoryDesk5
    {
        readonly ComboBox clubPick=Pick(220);

        sealed class Result5
        {
            internal int Year,Team;
            internal Feeder5 Minor;
            internal string Text;
        }
        Result5 TeamRow(SortableTable grid,int y,int t,bool manager)
        {
            if(Nhl82.Is(t))return NorthRow82(grid,y,t);
            var s=c.Closed5(y);
            var team=s?.Clubs.FirstOrDefault(x=>x.Team==t);
            var stats=c.Stats5(y);
            if(c.Lower7(t,y))
            {
                FeederRow(grid,y,new Feeder5{Id=Registry7.VId(t),League=History5.V,Name=History5.Club(t)});
                return null;
            }
            var table=stats.Table.First(x=>x.Club==t);
            var leaders=stats.Rows.Where(x=>x.Team==t && x.League==History5.K && x.Stage==1 && !x.Goalie && x.Points>0)
                .OrderByDescending(x=>x.Points).ThenByDescending(x=>x.Goals).Take(3);
            var coaches=stats.Coaches.Where(x=>x.Team==t).OrderByDescending(x=>x.Games).Select(x=>x.Name+" ("+x.Games+" игр)");
            var deals=moves.Where(x=>x.Year==y && x.HasClub(t)).ToList();
            int wins=table.Wins+table.Overtime+table.Shootouts;
            var titles=new List<string>();
            if(stats.Final?.Champion()==t)titles.Add("Кубок Гагарина");
            if(s?.First==t || s==null && stats.Series.Count>0 && stats.Table[0].Club==t && table.Played>0)titles.Add("Кубок Континента");
            string trophies=titles.Count==0?"—":string.Join(", ",titles);
            bool live=y==c.SeasonYear && team==null;
            string cap=team!=null?History5.Millions(team.Cap):live?History5.Millions(c.Limits41(t).Cap):"—";
            string wage=team!=null?History5.Millions(team.Wage):live?History5.Millions(c.AnnualWages(t)):"—";
            var details=new List<string>{History5.Results(stats,t)+"    /    Трофеи   "+trophies,
                "Главные тренеры   ·   "+(coaches.Any()?string.Join(", ",coaches):"—"),
                "Лидеры регулярки   ·   "+(leaders.Any()?string.Join("    /    ",leaders.Select(x=>x.Label)):"—"),
                (team==null?"Финансы":"На "+History5.Date(s.Day))+"   ·   расходы на состав "+wage+" млн ₽   ·   под потолком "+cap+" млн ₽"};
            if(manager && (live || team!=null))
            {
                details.Add("Касса "+History5.Millions(team?.Cash??c.Money(t))+" млн ₽   ·   долг "+History5.Millions(team?.Debt??c.Accounts[t].Debt)+" млн ₽");
                var badges=c.DatedBadges5.Where(b=>b.Owner==c.Badges.Key && b.Year==y && b.Team==t && c.Badges.Earned.Contains(b.Number));
                details.Add("Достижения   ·   "+string.Join(", ",badges.Select(b=>Career.Awards[b.Number-1][1]).Distinct().DefaultIfEmpty("—")));
                var alumni=new HashSet<string>(moves.Where(m=>m.Buyer==t && m.Year<=y && (m.Kind=="выпуск МХЛ" || m.Kind=="новичок" || m.Kind=="выпуск школы")).SelectMany(m=>m.Assets.Select(a=>a.Player)));
                foreach(var p in people.Values.Where(p=>p.Id.StartsWith("academy-") || p.Id.StartsWith("rookie-")))
                {
                    var fields=p.Id.Split('-');
                    if(fields.Length>2 && fields[2]==t.ToString())alumni.Add(p.Id);
                }
                var graduates=stats.Totals.Where(x=>x.League==History5.K && alumni.Contains(x.Id) && x.Games>0)
                    .OrderByDescending(x=>x.Games).ToList();
                details.Add("Воспитанники в КХЛ   ·   "+string.Join("    /    ",graduates.Select(x=>x.Name+" ("+x.StageName+", "+x.Games+" игр, "+x.Result+")").DefaultIfEmpty("—")));
                if(team?.Limits!=null)details.Add(team.Limits);
            }
            foreach(bool buy in new[]{true,false})
            {
                var deal=deals.Where(x=>x.Fee!=0 && (x.Fee>0?x.Buyer==t:x.Seller==t)==buy)
                    .OrderByDescending(x=>Math.Abs((long)x.Fee)).FirstOrDefault();
                if(deal!=null)details.Add((buy?"Крупнейшая покупка":"Крупнейшая продажа")+"   ·   "+deal.Side(false)+"   ·   "+deal.Amount+"   ·   "+deal.Route);
            }
            details.AddRange(deals.Take(5).Select(d=>History5.Date(d.Day)+"   ·   "+d.Kind+"   ·   "+d.Side(false)+"   ·   "+d.Route));
            var item=new Result5{Team=t,Year=y,Text=string.Join("\r\n",details)};
            string conf=c.West7(t,y)?"Запад":"Восток";
            Row(grid,item,Career.SeasonName(y),stats.Clubs[t],table.Played==0?"—":(team?.Rank??History5.Rank(stats,t)).ToString(),
                conf+(table.Played>0?" · "+(team?.Conference??History5.Conference(stats,t)):""),table.Played,wins,table.Played-wins,table.For+":"+table.Against,
                table.Points,History5.Round(stats,t),deals.Count,cap,trophies);
            return item;
        }
        void ClubPage(){TeamPage(false);}
        void ManagerPage(){TeamPage(true);}
        void TeamPage(bool manager)
        {
            var grid=Grid(manager?"ManagerSeasons":"ClubSeasons","Сезон|Клуб|Место|Конференция|И|В|П|Шайбы|О|Плей-офф|Сделки|Зачёт|Трофеи",
                84,140,66,119,42,45,43,82,44,156,79,79,199);
            var note=Note(235);var top=Bar();var tools=Bar(DockStyle.Bottom);
            var heading=Ribbon(48);
            string achievements="";
            if(!manager)
            {
                Fill(clubPick,c.OfficeNames7().Concat(minors.Select(x=>x.Label)));clubPick.SelectedItem=Hockey.Clubs[firstTeam>=0?firstTeam:c.Club];
                top.Controls.AddRange(new Control[]{Caption("Клуб"),clubPick,Button5("Карточка клуба",()=>{if(clubPick.SelectedIndex>=0 && clubPick.SelectedIndex<c.Offices7.Count())OpenClub(c.Offices7.ElementAt(clubPick.SelectedIndex));else MessageBox.Show(this,"Составы доступны в разделах резерва и академии.");})});
                Listen(clubPick);
            }
            var page=Page(manager?"Менеджер":"Клубы",()=>{
                int pick=clubPick.SelectedIndex;
                var minor=!manager && pick>=c.Offices7.Count()?minors[pick-c.Offices7.Count()]:null;
                int club=manager||minor!=null||pick<0?c.Club:c.Offices7.ElementAt(pick);
                heading.Text=manager?"Моя карьера    /    "+History5.Club(c.Club)+"    /    "+c.Badges.Earned.Count+" достижений":
                    (minor?.Label??History5.Club(club))+"    /    История сезонов";
                achievements=manager?"\r\n\r\nДостижения за карьеру   ·   "+string.Join(", ",c.Badges.Earned.Select(i=>Career.Awards[i-1][1]).DefaultIfEmpty("—")):"";
                note.Text=manager?"За этот период нет сохранённых данных об управлении."+achievements:"";
                Populate(grid,()=>{
                    foreach(int y in SelectedYears)
                    {
                        if(minor!=null){FeederRow(grid,y,minor);continue;}
                        if(!c.Offices7.Contains(club))continue;
                        var owner=c.Closed5(y,Nhl82.Is(club)?History5.N:History5.K)?.Clubs.FirstOrDefault(x=>x.Owner==c.Badges.Key);
                        if(manager && owner==null && y!=c.SeasonYear && c.FieldFor7(y)==null)continue;
                        int past=c.FieldFor7(y)?.Manager??-1;
                    TeamRow(grid,y,manager?owner?.Team??(past>=0?past:club):club,manager);
                    }
                });
                status.Text="В и П включают овертайм и буллиты. Зачёт КХЛ в млн ₽. Ведомость НХЛ доступна в финансовом разделе.";
            });
            grid.SelectedIndexChanged+=(a,b)=>{var r=Selected<Result5>(grid);if(r!=null)note.Text=r.Text+achievements;};
            grid.ItemActivate+=(a,b)=>{var r=Selected<Result5>(grid);if(r?.Minor!=null)ClubMoves(r);else if(r!=null)Navigate(1,r.Year);};
            tools.Controls.Add(Button5("Операции клуба",()=>{var r=Selected<Result5>(grid);ClubMoves(r);},true));
            if(manager)tools.Controls.Add(Button5("Бюджет",()=>Budget()));
            tools.Controls.Add(Button5("Итоги КХЛ",()=>{var r=Selected<Result5>(grid);if(r!=null)Navigate(1,r.Year);}));
            page.Controls.Add(grid);page.Controls.Add(note);page.Controls.Add(tools);page.Controls.Add(heading);if(!manager)page.Controls.Add(top);
        }
        void RecordPage()
        {
            var span=Pick(154);var stage=Pick(140);var top=Bar();var recordLeague=Pick(90);
            Fill(recordLeague,c.HasNhl82?new[]{History5.K,History5.V,History5.M,History5.N}:new[]{History5.K,History5.V,History5.M});
            recordLeague.SelectedItem=c.LeagueName7(c.Club);
            Fill(span,new[]{"Все рекорды","Матч","Сезон","Карьера","Серия","Рынок","Титулы"});
            Fill(stage,new[]{"Все этапы","Регулярка","Плей-офф"});
            var grid=Grid("HistoryRecords","Период|Этап|Показатель|Обладатель|Итог|Сезон|Подробности",105,106,210,239,92,95,285);
            var findRecord=new TextBox{Width=240};
            var help=Ribbon(48);help.Text="Рекорды в этой карьере    /    Реальная статистика до старта учитывается отдельно";
            top.Controls.AddRange(new Control[]{recordLeague,span,stage,Caption("Поиск"),findRecord,Button5("Все сезоны",()=>season.SelectedIndex=0)});
            var page=Page("Рекорды",()=>{
                Populate(grid,()=>{
                    foreach(var r in Records5.Book(c,Year,recordLeague.Text).Where(r=>(Value(span)==null || span.Text==r.Category) &&
                        (stage.SelectedIndex==0 || stage.SelectedIndex==r.Stage) && History5.Contains(r.Title+" "+r.Name+" "+r.Info,findRecord.Text)))
                        Row(grid,r,r.Category,r.Stage==0?"—":r.Stage==1?"Регулярка":"Плей-офф",r.Title,r.Name,r.Result,r.Year==0?"Карьера":Career.SeasonName(r.Year),r.Info);
                });
                status.Text="Серии внутри сезона и этапа. Технические матчи исключены. При равенстве показан один лидер. Карьерные итоги доступны в «Все сезоны».";
            });
            grid.ItemActivate+=(a,b)=>{
                var r=Selected<Record5>(grid);
                if(r?.Player!=null)Navigate(2,0,id:r.Player);
                else if(r!=null && r.Team>=0 && (recordLeague.Text==History5.K || recordLeague.Text==History5.N))Navigate(3,r.Year,r.Team);
            };
            Listen(recordLeague,span,stage,findRecord);
            page.Controls.Add(grid);page.Controls.Add(top);page.Controls.Add(help);
        }
    }
}
