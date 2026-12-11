using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace HockeyOffice
{
    partial class Office
    {
        readonly TabPage matchTab=new TabPage("Матч-центр");
        readonly ComboBox homeClub=Choice(Hockey.Clubs),awayClub=Choice(Hockey.Clubs);
        readonly ComboBox[] trialStyle={Choice(Hockey.Styles),Choice(Hockey.Styles)};
        readonly ComboBox[] trialGoalie={Choice(new[]{"Выбор тренера"}),Choice(new[]{"Выбор тренера"})};
        readonly Label[] profiles={new Label(),new Label()};
        readonly Label projection=new Label(), matchContext=new Label();
        readonly CheckBox homeAdvantage=new CheckBox{Text="Домашний лёд",Checked=true};
        bool changingPreview;
        void BuildMatchDesk()
        {
            Title(LabelAt(matchTab,"Прогноз на 60 минут",16,14,510,38),16);
            LabelAt(matchTab,"Хозяева",18,66,90,27);Place(matchTab,homeClub,115,62,180,30);
            LabelAt(matchTab,"Гости",308,66,56,27);Place(matchTab,awayClub,365,62,145,30);
            Place(matchTab,homeAdvantage,323,16,175,30);awayClub.SelectedIndex=1;
            ActionAt(matchTab,"Сравнить с КХЛ",526,58,190,(s,e)=>CompareScores());
            ActionAt(matchTab,"Архив сезона",733,58,220,(s,e)=>OpenHistory());
            for(int i=0;i<2;i++){
                int x=18+480*i;
                Place(matchTab,profiles[i],x,118,450,83);
                LabelAt(matchTab,"Система",x,208,110,24);
                LabelAt(matchTab,"Вратарь",x+206,208,155,24);
                Place(matchTab,trialStyle[i],x,236,195,31);
                Place(matchTab,trialGoalie[i],x+206,236,238,31);
                trialStyle[i].SelectedIndexChanged+=(s,e)=>RenderPreview();
                trialGoalie[i].SelectedIndexChanged+=(s,e)=>RenderPreview();
            }
            Place(matchTab,projection,18,308,937,86);Title(projection,14);
            Place(matchTab,matchContext,18,404,935,72);
            ActionAt(matchTab,"Вернуть выбор тренеров",18,480,268,(s,e)=>ResetPreview());
            ActionAt(matchTab,"Калькулятор разницы сил",310,480,282,(s,e)=>OpenOdds());
            ActionAt(matchTab,"Контрольный матч по периодам",613,480,350,(s,e)=>OpenMatch());
            homeClub.SelectedIndexChanged+=(s,e)=>{if(homeClub.SelectedIndex==awayClub.SelectedIndex)awayClub.SelectedIndex=Hockey.DefaultOpponent(homeClub.SelectedIndex);ResetPreview();};
            awayClub.SelectedIndexChanged+=(s,e)=>{if(awayClub.SelectedIndex==homeClub.SelectedIndex)homeClub.SelectedIndex=Hockey.DefaultOpponent(awayClub.SelectedIndex);ResetPreview();};
            homeAdvantage.CheckedChanged+=(s,e)=>RenderPreview();
        }
        void ResetPreview()
        {
            if(game==null)return;
            changingPreview=true;
            for(int i=0;i<2;i++){
                int clubId=i==0?homeClub.SelectedIndex:awayClub.SelectedIndex;
                trialStyle[i].SelectedIndex=game.SystemFor(clubId);
                trialGoalie[i].Items.Clear();trialGoalie[i].Items.Add("Выбор тренера");
                foreach(var p in game.Players.Where(p=>p.Team==clubId && p.ReturnDay<=game.Day && p.Position=="Вратарь"))trialGoalie[i].Items.Add(p.Name);
                trialGoalie[i].SelectedIndex=0;
            }
            changingPreview=false;RenderPreview();
        }
        void RenderPreview()
        {
            if(changingPreview || game==null)return;
            var sides=new SideProfile[2];
            for(int i=0;i<2;i++){
                int team=i==0?homeClub.SelectedIndex:awayClub.SelectedIndex;
                var keeper=game.Players.FirstOrDefault(p=>p.Team==team && p.Name==trialGoalie[i].Text);
                sides[i]=game.Profile(team,trialStyle[i].SelectedIndex,keeper,homeClub.SelectedIndex);
                var side=sides[i];
                profiles[i].Text=string.Format("{0}  ·  {1}\r\nАтака {2:F1}    Оборона {3:F1}    Вратарь {4:F1}\r\n{5}  ·  освоение системы {6:F0}/100",
                    Hockey.Clubs[team],i==0?"хозяева":"гости",side.Attack,side.Defence,side.Goalie,side.Starter,side.Learning);
            }
            var odds=Career.Forecast(sides[0],sides[1],homeAdvantage.Checked);
            projection.Text=string.Format("Ожидаемые шайбы   {0:F2}  :  {1:F2}      ·      всего {2:F2}\r\nП1   {3:P1}        Ничья за 60 мин   {4:P1}        П2   {5:P1}",
                odds.HomeGoals,odds.AwayGoals,odds.HomeGoals+odds.AwayGoals,odds.HomeWin,odds.Draw,odds.AwayWin);
            matchContext.Text="В расчёте четыре тройки, три пары и один вратарь. Атака каждой стороны сопоставляется с обороной и вратарём соперника. Темп обеих систем меняет число моментов. Общение с составом и доверие тренеру влияют на исполнение тактики.";
        }
        static double ExactScore(double rate,int goals)
        {
            double probability=Math.Exp(-rate);
            for(int n=1;n<=goals;n++)probability*=rate/n;
            return probability;
        }
        void CompareScores()
        {
            var sides=new SideProfile[2];
            for(int i=0;i<2;i++){
                int team=i==0?homeClub.SelectedIndex:awayClub.SelectedIndex;
                var keeper=game.Players.FirstOrDefault(p=>p.Team==team&&p.Name==trialGoalie[i].Text);
                sides[i]=game.Profile(team,trialStyle[i].SelectedIndex,keeper,homeClub.SelectedIndex);
            }
            var o=Career.Forecast(sides[0],sides[1],homeAdvantage.Checked);
            string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"LeagueScores_2026-12-06.csv");
            if(!File.Exists(path)){MessageBox.Show(this,"Распакуйте таблицу счетов рядом с приложением.");return;}
            var scores=File.ReadAllLines(path).Skip(1).Select(l=>l.Split(';')).Select(r=>new[]{int.Parse(r[7]),int.Parse(r[8])}).ToArray();
            string summary=string.Format("{0} — {1}   ·   прогноз на 60 минут {2:F2} : {3:F2}\r\nКХЛ с 5 сентября по 6 декабря 2026 года   ·   {4} матчей   ·   средний тотал {5:F2}",
                Hockey.Clubs[homeClub.SelectedIndex],Hockey.Clubs[awayClub.SelectedIndex],o.HomeGoals,o.AwayGoals,scores.Length,scores.Average(x=>x[0]+x[1]));
            foreach(int goals in new[]{7,8}){
                double forward=ExactScore(o.HomeGoals,goals)*ExactScore(o.AwayGoals,1);
                double reverse=ExactScore(o.HomeGoals,1)*ExactScore(o.AwayGoals,goals);
                int count=scores.Count(x=>x.Min()==1&&x.Max()==goals);
                summary+=string.Format("\r\n\r\n{0}:1 · победа хозяев {1:P2}, любой победитель {2:P2}.\r\nВ КХЛ с любым победителем {3} из {4} ({5:P2}).",
                    goals,forward,forward+reverse,count,scores.Length,(double)count/scores.Length);
            }
            MessageBox.Show(this,summary+"\r\n\r\nПрогноз использует распределение Пуассона. В матче по периодам также действуют удаления и возможна замена вратаря.","Счета и результативность КХЛ");
        }
        void OpenClubPlans()
        {
            using(var dialog=new Form{Text="Составы и планы клубов",ClientSize=new Size(720,405),StartPosition=FormStartPosition.CenterParent,Font=new Font("Segoe UI",10)}){
                var list=new SortableTable{Dock=DockStyle.Fill};SetupTable(list);
                list.Columns.Add("Клуб",150);list.Columns.Add("Позиция",150);list.Columns.Add("В клубе",85);
                list.Columns.Add("Мест в заявке",130);list.Columns.Add("Резерв",85);
                for(int team=0;team<Hockey.Clubs.Length;team++){
                    foreach(var position in new[]{"Нападающий","Защитник","Вратарь"}){
                        int target=position=="Нападающий"?12:position=="Защитник"?6:2;
                        int count=game.Players.Count(p=>p.Team==team && p.Position==position);
                        list.Items.Add(new ListViewItem(new[]{Hockey.Clubs[team],position,count.ToString(),target.ToString(),
                            (count>=target?"+":"")+(count-target)}));
                    }
                }
                var balance=new Label{Dock=DockStyle.Top,Height=64,Padding=new Padding(8),Text=
                    string.Join("\r\n",Hockey.Teams.Select(t=>Hockey.Clubs[t]+"  ·  "+Hockey.Styles[game.SystemFor(t)]+"  ·  под потолком "+(950-game.Payroll(t))+" млн ₽").ToArray())};
                var note=new Label{Dock=DockStyle.Bottom,Height=88,Padding=new Padding(8),Text="Директор ищет усиление на незакрытую позицию или игрока сильнее замыкающего заявку. Учитывает зарплату, совместимость и глубину резерва. «Северсталь» придаёт больше веса окладу. Конкретные предложения приходят во входящие."};
                dialog.Controls.Add(list);dialog.Controls.Add(balance);dialog.Controls.Add(note);dialog.ShowDialog(this);
            }
        }
        void OpenHistory()
        {
            string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Matches_2026-27.csv");
            if(!File.Exists(path)){MessageBox.Show(this,"Распакуйте архив сезона рядом с приложением.");return;}
            using(var dialog=new Form{Text="Архив КХЛ · СКА и Северсталь · по 6 декабря",ClientSize=new Size(875,540),MinimumSize=new Size(580,420),StartPosition=FormStartPosition.CenterParent,Font=new Font("Segoe UI",10)}){
                var bar=new FlowLayoutPanel{Dock=DockStyle.Top,Height=44,Padding=new Padding(4)};
                var filter=Choice(new[]{"Очные встречи","Все встречи","СКА","Северсталь"});bar.Controls.Add(filter);
                var summary=new Label{AutoSize=true,Padding=new Padding(5)};bar.Controls.Add(summary);
                var table=new SortableTable{Dock=DockStyle.Fill};SetupTable(table);
                string[] names={"Дата","Хозяева","Гости","За 60 мин","Итог","БК","П1 / Х / П2"};
                int[] widths={100,145,145,80,85,90,150};
                for(int i=0;i<names.Length;i++)table.Columns.Add(names[i],widths[i]);
                var detail=new TextBox{Multiline=true,ReadOnly=true,Dock=DockStyle.Bottom,Height=156,ScrollBars=ScrollBars.Vertical,BackColor=Color.White};
                var rows=File.ReadAllLines(path).Skip(1).Where(l=>l.Length>0).Select(l=>l.Split(';')).ToArray();
                var start=Career.New(0);
                Action explain=()=>{
                    if(table.SelectedItems.Count==0){detail.Clear();return;}
                    var r=(string[])table.SelectedItems[0].Tag;
                    string note="Протокол: "+r[13];
                    if(r[8]!=""){
                        var inv= r.Skip(9).Take(3).Select(s=>1/double.Parse(s,CultureInfo.InvariantCulture)).ToArray();
                        int h=Array.IndexOf(Hockey.Clubs,r[1]),a=1-h;
                        var starting=start.Players.Where(p=>p.Id==r[16] || p.Id==r[17]).ToArray();
                        var odds=Career.Forecast(start.Profile(h,start.SystemFor(h),starting.Single(p=>p.Team==h)),start.Profile(a,start.SystemFor(a),starting.Single(p=>p.Team==a)),true);
                        note=string.Format("Рынок без маржи  П1 {0:P1}  Х {1:P1}  П2 {2:P1}\r\nСтартовые рейтинги, вратари из протокола  П1 {3:P1}  Х {4:P1}  П2 {5:P1}  ·  шайбы {6:F2} : {7:F2}",
                            inv[0]/inv.Sum(),inv[1]/inv.Sum(),inv[2]/inv.Sum(),odds.HomeWin,odds.Draw,odds.AwayWin,odds.HomeGoals,odds.AwayGoals)+
                            "\r\n"+r[12]+"\r\n"+note+"\r\nПредматчевая линия: "+r[14]+"\r\nРазбор: "+r[15];
                    }
                    detail.Text=note;
                };
                Action render=()=>{
                    var selected=rows.Where(r=>filter.SelectedIndex==1 || (filter.SelectedIndex==0?r[8]!="":r[1]==filter.Text || r[2]==filter.Text)).ToArray();
                    table.BeginUpdate();table.Items.Clear();
                    foreach(var r in selected){
                        table.Items.Add(new ListViewItem(new[]{r[0],r[1],r[2],r[3]+":"+r[4],r[5]+":"+r[6]+(r[7]=="60"?"":" "+r[7]),r[8],string.Join(" / ",r.Skip(9).Take(3).Where(s=>s!="").ToArray())}){Tag=r});
                    }
                    table.EndUpdate();if(table.Items.Count>0)table.Items[0].Selected=true;
                    summary.Text=string.Format("{0} игр  ·  {1:F2} шайбы за 60 мин  ·  {2} ничьих",selected.Length,
                        selected.Average(r=>int.Parse(r[3])+int.Parse(r[4])),selected.Count(r=>r[3]==r[4]));explain();
                };
                filter.SelectedIndexChanged+=(s,e)=>render();table.SelectedIndexChanged+=(s,e)=>explain();
                dialog.Controls.Add(table);dialog.Controls.Add(detail);dialog.Controls.Add(bar);
                dialog.Shown+=(s,e)=>render();dialog.ShowDialog(this);
            }
        }
    }
}
