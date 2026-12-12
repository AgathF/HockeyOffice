using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Drawing;
using System.Windows.Forms;
using System.Globalization;
using System.Collections.Generic;

namespace HockeyOffice
{
    internal sealed class LeagueArchive
    {
        internal readonly string[][] Scores=LeagueData.ReadRows("LeagueScores_2026-12-06.csv");
        readonly string[][] books=LeagueData.ReadRows("MarketLines.csv"), checks=LeagueData.ReadRows("MarketValidation.csv"),
            sheets=LeagueData.ReadRows("MatchSheets.csv"), legacy=LeagueData.ReadRows("Matches_2026-27.csv");
        readonly Career baseline=Career.New(0);
        readonly Dictionary<string,string[]> archiveEvidence=LeagueData.ReadRows("ArchivePlayers.csv").ToDictionary(r=>Key(r[0]));
        static string Alias(string s){
            switch(s){case "Металлург Мг":return "Металлург";case "Динамо М":return "Динамо Москва";case "Динамо Мн":return "Динамо Минск";case "ХК Сочи":return "Сочи";default:return s;}
        }
        internal LeagueArchive(){foreach(var r in Scores){r[2]=Alias(r[2]);r[3]=Alias(r[3]);}}
        internal string[][] Prices(string[] r){return books.Where(b=>b[0]==r[1]&&b[1]==r[2]&&b[2]==r[3]).ToArray();}
        static string Key(string name){var words=name.ToLowerInvariant().Replace('ё','е').Split(' ');return words[0]+" "+words.Last();}
        Player Historical(string[] entry,int team)
        {
            string pos=entry[5]=="В"?"Вратарь":entry[5]=="З"?"Защитник":"Нападающий";
            var p=new Player{Id="archive-"+entry[4],Name=entry[4],Team=team,Position=pos,Overall=78,Ceiling=88,Attributes=Enumerable.Repeat(78,6).ToArray(),TrustCoach=50};
            string[] source;if(archiveEvidence.TryGetValue(Key(p.Name),out source))LeagueData.ApplySeason(p,source);
            p.Familiarity=Enumerable.Range(0,4).Select(k=>Career.StyleLimit(p,k)*(k==baseline.SystemFor(team)?.85:.62)).ToArray();
            return p;
        }
        static string Three(double h,double d,double a){return string.Format("{0:P1} / {1:P1} / {2:P1}",h,d,a);}
        internal string Detail(string[] r)
        {
            var prices=Prices(r);
            if(prices.Length==0 && !sheets.Any(x=>x[0]==r[1]&&x[1]==r[2]&&x[2]==r[3]))return "Итог за 60 минут "+r[7]+":"+r[8]+". В проверенной выборке по этой встрече нет предматчевой линии.";
            var info=new StringBuilder("П1 / Х / П2 за 60 минут\r\n");
            foreach(var b in prices){
                var p=b.Skip(4).Take(3).Select(x=>1/LeagueData.Number(x)).ToArray();double z=p.Sum();
                info.AppendLine(b[3]+"   "+string.Join(" / ",b.Skip(4).Take(3))+"   →   "+Three(p[0]/z,p[1]/z,p[2]/z)+(b.Length>9&&b[9].Length>0?" · "+b[9].Replace('T',' ')+" UTC":""));
            }
            string day=DateTime.ParseExact(r[1],"dd.MM.yyyy",CultureInfo.InvariantCulture).ToString("yyyy-MM-dd");
            var v=checks.SingleOrDefault(x=>x[0]==day&&x[1]==r[2]&&x[2]==r[3]);
            if(v!=null){
            info.AppendLine("Рынок без маржи (среднее)   "+Three(LeagueData.Number(v[6]),LeagueData.Number(v[7]),LeagueData.Number(v[8])));
            info.AppendLine("Командная модель по данным до дня игры   "+Three(LeagueData.Number(v[3]),LeagueData.Number(v[4]),LeagueData.Number(v[5])));
            }else info.AppendLine("Предматчевая линия не подтверждена.");
            var sides=new SideProfile[2];var individual=new StringBuilder();
            string fixture=r[1],home=r[2],away=r[3];int venue=Array.IndexOf(Hockey.Clubs,home);
            var sheet=sheets.Where(x=>x[0]==fixture&&x[1]==home&&x[2]==away).ToArray();
            for(int i=0;i<2;i++){
                string club=r[2+i];int team=Array.IndexOf(Hockey.Clubs,club);
                var names=sheet.Where(x=>x[3]==club).ToArray();
                var pool=baseline.Players.Where(p=>p.Team==team).ToArray();Player keeper=null;
                Player[] available=null;
                if(names.Length>0){
                    available=pool.Where(p=>names.Any(x=>Key(x[4])==Key(p.Name))).ToArray();
                    var g=names.Where(x=>x[5]=="В").OrderByDescending(x=>int.Parse(x[6])).FirstOrDefault();
                    
                    info.AppendLine(club+" · опознано "+available.Length+" из "+names.Length+" участников. Вратарь с наибольшим числом бросков: "+(g==null?"нет данных":g[4])+".");
                    var missing=names.Where(x=>available.All(p=>Key(p.Name)!=Key(x[4]))).Select(x=>x[4]).ToArray();
                    var initial=available;
                    available=names.Select(x=>initial.FirstOrDefault(p=>Key(p.Name)==Key(x[4]))??Historical(x,team)).ToArray();
                    if(g!=null)keeper=available.First(p=>Key(p.Name)==Key(g[4]));
                    else {keeper=pool.Where(p=>p.Position=="Вратарь").OrderByDescending(p=>p.Overall).FirstOrDefault();info.AppendLine("Вратарь протокола не определён, для расчёта выбран вратарь стартовой базы.");}
                    if(missing.Length>0)info.AppendLine("Для игроков вне стартовой базы использована архивная или позиционная оценка: "+string.Join(", ",missing));
                    individual.AppendLine(club+" · рейтинг модели и фактический протокол");
                    foreach(var x in names){
                        var p=available.First(vp=>Key(vp.Name)==Key(x[4]));
                        string grade=initial.Contains(p)?"":archiveEvidence.ContainsKey(Key(p.Name))?" (архив)":" (ориентир амплуа)";
                        individual.AppendLine(p.Name+" · "+p.Overall+grade+" · "+(x[5]=="В"?"отражено "+x[11]+" из "+x[6]:x[7]+" Г + "+x[8]+" П · броски "+x[9]+" · лёд "+x[10]));
                    }
                }else{
                    var old=legacy.FirstOrDefault(x=>x[0]==fixture&&x[1]==home&&x[2]==away&&x.Length>17);
                    if(old!=null)keeper=pool.FirstOrDefault(p=>p.Id==old[16+i]);
                    info.AppendLine(club+" · "+(keeper==null?"заявку выбрал игровой тренер.":"известен вратарь "+keeper.Name+", полевых выбрал игровой тренер."));
                }
                sides[i]=baseline.Profile(team,baseline.SystemFor(team),keeper,venue,available);
            }
            var odds=Career.Forecast(sides[0],sides[1],true);
            info.AppendLine("Ретроспектива 0.16 по доступным игрокам   "+Three(odds.HomeWin,odds.Draw,odds.AwayWin)+" · ожидаемые шайбы "+odds.HomeGoals.ToString("F2")+":"+odds.AwayGoals.ToString("F2"));
            info.AppendLine("В ретроспективе используются сезонные рейтинги. Фактический результат за 60 минут "+r[7]+":"+r[8]+".");
            info.Append(individual);
            info.AppendLine("Источник результата: "+(prices.Length>0?prices[0][8]:"https://www.hockeyreview.ru/khl/42973-khl-calendar.html"));foreach(var b in prices)info.AppendLine(b[3]+": "+b[7]);
            return info.ToString();
        }
    }
    partial class Office
    {
        void OpenHistory()
        {
            var data=new LeagueArchive();
            {
                var form=new Form{Text="Архив и проверка прогнозов КХЛ",ClientSize=new Size(930,640),Font=Font,StartPosition=FormStartPosition.CenterParent};
                var filter=Choice(new[]{"С предматчевой линией","Все матчи"}.Concat(Hockey.Clubs).ToArray());filter.Dock=DockStyle.Top;
                var table=new SortableTable{Dock=DockStyle.Fill};SetupTable(table);
                foreach(var column in new[]{"Дата","Хозяева","Гости","За 60 мин","Итог","Линии"})table.Columns.Add(column,column=="Хозяева"||column=="Гости"?180:107);
                var detail=new TextBox{Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,Dock=DockStyle.Bottom,Height=245};
                var summary=new Label{Dock=DockStyle.Bottom,Height=29};
                Action select=()=>detail.Text=table.SelectedItems.Count==0?"":data.Detail((string[])table.SelectedItems[0].Tag);
                Action render=()=>{table.BeginUpdate();table.Items.Clear();
                    foreach(var r in data.Scores){
                        var prices=data.Prices(r);
                        if(filter.SelectedIndex==0&&prices.Length==0||filter.SelectedIndex>1&&filter.Text!=r[2]&&filter.Text!=r[3])continue;
                        table.Items.Add(new ListViewItem(new[]{r[1],r[2],r[3],r[7]+":"+r[8],r[4]+":"+r[5]+" "+r[6],string.Join(", ",prices.Select(b=>b[3]))}){Tag=r});
                    }
                    table.EndUpdate();if(table.Items.Count>0)table.Items[0].Selected=true;
                    summary.Text="Матчей в выборке: "+table.Items.Count+". Выберите строку для разбора.";select();
                };
                table.SelectedIndexChanged+=(s,e)=>select();filter.SelectedIndexChanged+=(s,e)=>render();
                form.Controls.Add(table);form.Controls.Add(summary);form.Controls.Add(detail);form.Controls.Add(filter);
                form.Shown+=(s,e)=>render();ShowDesk(form);
            }
        }
    }
}