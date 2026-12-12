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
            Place(matchTab,projection,18,298,937,83);Title(projection,14);
            Place(matchTab,matchContext,18,384,935,48);
            ActionAt(matchTab,"Календарь и таблица",18,435,270,(s,e)=>OpenLeague());
            ActionAt(matchTab,"Новый тестовый матч",613,435,350,(s,e)=>OpenMatch(true));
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
            matchContext.Text="В расчёте четыре тройки, три пары и один вратарь. База расчёта — результаты КХЛ и предматчевые линии. Звенья, вратарь, форма и штаб меняют ожидаемые шайбы. Тестовые матчи можно повторять в тот же день.";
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
            MessageBox.Show(this,summary+"\r\n\r\nРедкие точные счета здесь оценены по независимому Пуассону с указанными средними. Основной прогноз дополнительно учитывает снижение темпа при равном счёте в последние 10 минут.","Счета и результативность КХЛ");
        }
        void OpenClubPlans()
        {
            {
                var dialog=new Form{Text="Составы и планы клубов",ClientSize=new Size(920,505),StartPosition=FormStartPosition.CenterParent,Font=new Font("Segoe UI",10)};
                var list=new SortableTable{Dock=DockStyle.Fill};SetupTable(list);
                list.Columns.Add("Клуб",150);list.Columns.Add("Позиция",150);list.Columns.Add("В клубе",85);
                list.Columns.Add("Мест в заявке",130);list.Columns.Add("Резерв",85);list.Columns.Add("Скауты",92);list.Columns.Add("Финансы",98);
                for(int team=0;team<Hockey.Clubs.Length;team++){
                    foreach(var position in new[]{"Нападающий","Защитник","Вратарь"}){
                        int target=position=="Нападающий"?12:position=="Защитник"?6:2;
                        int count=game.Players.Count(p=>p.Team==team && p.Position==position);
                        list.Items.Add(new ListViewItem(new[]{Hockey.Clubs[team],position,count.ToString(),target.ToString(),
                            (count>=target?"+":"")+(count-target),game.MarketScoutGrade(team,position),game.MarketDirectorGrade(team)}));
                    }
                }
                var balance=new TextBox{Dock=DockStyle.Top,Height=75,Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,Text=
                    string.Join("\r\n",Hockey.Teams.Select(t=>Hockey.Clubs[t]+"  ·  "+Hockey.Styles[game.SystemFor(t)]+"  ·  под потолком "+(game.SalaryCap-game.Payroll(t))+" млн ₽").ToArray())};
                var note=new Label{Dock=DockStyle.Bottom,Height=88,Padding=new Padding(8),Text="Скауты оценивают кандидатов по позициям. Чем выше оценка отдела, тем точнее прогноз. Финансист определяет размер заявки и резерв под потолком зарплат. Оценки служб — игровые, до 100 баллов."};
                dialog.Controls.Add(list);dialog.Controls.Add(balance);dialog.Controls.Add(note);ShowDesk(dialog);
            }
        }
    }
}
