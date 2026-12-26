using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal static class Seasons22
    {
        static void Check(bool ok,string detail)
        {
            if(!ok)throw new InvalidDataException(detail);
        }

        static readonly string[] finals={
            "Металлург Мг|4:0|Локомотив","Нефтяник|4:0|АКМ","Флорида Пантерз|4:3|Эдмонтон Ойлерз",
            "Локомотив|4:1|Трактор","Торпедо-Горький|4:2|Химик","Флорида Пантерз|4:2|Эдмонтон Ойлерз",
            "Локомотив|4:2|Ак Барс","Югра|4:1|Химик","Каролина Харрикейнз|4:2|Вегас Голден Найтс"};
        static readonly int[] teams={23,29,32,23,33,32,22,32,32},counts={862,897,1400,869,1144,1398,824,1076,1394};

        static void Validate(int year,Division24 d,int index)
        {
            string tag=year+" "+d.League;
            Check(d.Stage86==-2 && d.Names22.Distinct().Count()==teams[index] && d.Table.Length==teams[index] &&
                d.Calendar.Length==counts[index] && d.Groups.Length==teams[index],tag+" size");
            Check(d.Calendar.All(g=>!g.Replay && !g.Future24 && g.Key==null && g.Home!=g.Away && g.Goals!=g.Against &&
                g.Day>=Career.August(year) && g.Day<Career.August(year+1)) &&
                d.Calendar.Select(g=>g.Day+"/"+g.Home+"/"+g.Away).Distinct().Count()==counts[index],tag+" calendar");
            Check(d.Calendar.Count(g=>g.Forfeit)==(index==0?4:0) &&
                d.Calendar.Count(g=>g.Finish22=="ОТ0")== (index==2?1:0),tag+" special results");
            Check(d.Champions86.Length==year-2022 && d.Champions86.First()[0]==Career.SeasonName(year) &&
                string.Join("|",d.Champions86.First().Skip(1))==finals[index],tag+" final");
            Check(d.Bracket.Length==15 && d.Bracket.All(s=>Math.Max(s.A,s.B)==4 && Math.Min(s.A,s.B)<4),tag+" series");
            for(int stage=2;stage<=5;stage++)
            {
                var ids=d.Bracket.Where(s=>s.Stage==stage).SelectMany(s=>new[]{s.Home,s.Away}).OrderBy(t=>t).ToArray();
                Check(ids.Length==(1<<(6-stage)) && ids.Distinct().Count()==ids.Length,tag+" unique pairs");
                if(stage>2)Check(ids.SequenceEqual(d.Bracket.Where(s=>s.Stage==stage-1).Select(s=>s.Winner).OrderBy(t=>t)),tag+" advancement");
                else if(d.League==History5.N)Check(ids.SequenceEqual(d.Groups.Where(g=>g.Seed!="").Select(g=>g.Club)),tag+" seeds");
            }
            int prev=int.MaxValue;
            foreach(var t in d.Table)
            {
                var games=d.Calendar.Where(g=>g.Stage==1 && (g.Home==t.Club || g.Away==t.Club)).ToArray();
                int goals=0,against=0,wins=0,points=0;
                foreach(var g in games)
                {
                    bool home=t.Club==g.Home;
                    if(!g.Forfeit){goals+=home?g.Goals:g.Against;against+=home?g.Against:g.Goals;}
                    bool homeWin=g.Forfeit?g.Finish22.StartsWith("+"):g.Goals>g.Against;
                    if(homeWin==home){wins++;points+=2;}
                    else if(g.Finish22=="ОТ" || g.Finish22=="Б")points++;
                }
                Check(games.Length==t.Played && wins==t.Wins && points==t.Points && t.Points<=prev &&
                    goals==t.Goals && against==t.Against,tag+" totals "+d.Names22[t.Club]);
                prev=t.Points;
            }
            Console.WriteLine("PASS "+tag+" "+d.Table.Length+" clubs, "+d.Calendar.Length+" games, 15 series, "+finals[index]);
        }

        static ComboBox Box(Form f,string name)=>(ComboBox)f.Controls.Find(name,true).Single();
        static void ScreenTest(SeasonData s,string root)
        {
            int year=0,league=-1;
            using(var f=CoopDesk.SeasonWindow24(s,3,Array.Empty<PlayerRow>(),null,null,(y,l)=>{year=y;league=l;}))
            {
                var divisions=Box(f,"League82");
                var tabs=f.Controls.OfType<TabControl>().Single();
                ListView list(int i)=>tabs.TabPages[i].Controls.OfType<ListView>().Single();
                Check(tabs.TabPages.Count==4 && divisions.Text==History5.N && list(0).Items.Count==32,"archive tabs");
                f.ShowInTaskbar=false;f.StartPosition=FormStartPosition.Manual;f.Left=-10000;f.Show();
                Check(list(0).Items[4].SubItems[11].Text=="Чемпион" && list(0).Items[8].SubItems[11].Text=="Финалист","NHL finish");
                ScoutingV2Smoke.Capture(f,Path.Combine(root,"nhl.png"));
                divisions.SelectedIndex=1;
                Check(list(0).Items.Count==29 && list(2).Items.Count==15 && list(3).Items.Count==1,"VHL tables");
                divisions.SelectedIndex=0;
                var club=Box(f,"LeagueClub22");
                club.SelectedItem="Сибирь";
                Check(list(0).SelectedItems.Count==1 && list(0).SelectedItems[0].SubItems[1].Text=="Сибирь","selected club");
                tabs.SelectedIndex=1;
                Check(list(1).Items.Count==68 && list(1).Items.Cast<ListViewItem>().Count(x=>x.SubItems[5].Text.StartsWith("На льду"))==4,"technical results");
                ScoutingV2Smoke.Capture(f,Path.Combine(root,"calendar.png"));
                Check(list(2).Items.Count==0 && f.Controls.Find("CupStatus22",true).Single().Text.Contains("не вышел"),"missed playoffs");
                club.SelectedItem="Локомотив";
                var stage=tabs.SelectedTab.Controls.OfType<FlowLayoutPanel>().Single().Controls.OfType<ComboBox>().Single();
                stage.SelectedIndex=2;
                Check(list(1).Items.Count==20 && list(2).Items.Count==4,"club playoffs");
                tabs.SelectedIndex=2;
                ScoutingV2Smoke.Capture(f,Path.Combine(root,"playoffs.png"));
                divisions.SelectedIndex=2;
                Box(f,"LeagueYear22").SelectedIndex=0;
                Check(year==2026 && league==3,"back to NHL");
            }
        }

        [STAThread] static int Main()
        {
            try
            {
                Application.EnableVisualStyles();
                string root=Directory.CreateDirectory("artifacts/seasons22-"+Guid.NewGuid().ToString("N")).FullName;
                Environment.SetEnvironmentVariable("HOCKEY_HOME",root);
                Console.WriteLine(root);
                var c=Career.NewOffice31(0,4222,true);
                string before=Path.Combine(root,"before.xml"),after=Path.Combine(root,"after.xml");
                Saves.Write(c,before);
                var json=Wire.Json();
                int index=0;
                foreach(int year in new[]{2023,2024,2025})
                {
                    var s=json.Deserialize<SeasonData>(json.Serialize(Projection.Year(c,year)));
                    Check(s.Year==year && s.CurrentYear==2026 && s.Years.SequenceEqual(new[]{2026,2025,2024,2023}) &&
                        s.Divisions.Select(d=>d.League).SequenceEqual(new[]{"КХЛ","ВХЛ","НХЛ"}),"season selection");
                    foreach(var d in s.Divisions)Validate(year,d,index++);
                    if(year==2023)ScreenTest(s,root);
                }
                Saves.Write(c,after);
                Check(File.ReadAllBytes(before).SequenceEqual(File.ReadAllBytes(after)),"archive changed save");
                var saved=Saves.Read(after);
                Check(saved.Years5().SequenceEqual(new[]{2026}) && saved.History72.Count==0 && saved.Games.Count==0,"career unchanged");
                var live=Projection.Year(saved,2026);
                Check(live.Divisions.Length==4 && live.Divisions.All(d=>d.Names22==null &&
                    d.Champions86.Length==(d.League==History5.M?0:3)),"live overview");
                int selected=0;
                using(var f=CoopDesk.SeasonWindow24(live,0,Array.Empty<PlayerRow>(),null,null,(y,l)=>selected=y))
                {
                    var pick=Box(f,"LeagueYear22");
                    var div=Box(f,"League82");
                    div.SelectedIndex=2;
                    Check(pick.Items.Count==1 && pick.Text=="2026/27","no junior history");
                    div.SelectedIndex=1;
                    Check(pick.Items.Count==4 && pick.Enabled,"archive restored");
                    pick.SelectedItem="2025/26";
                    Check(selected==2025,"live to archive");
                }
                Console.WriteLine("PASS archive navigation, public serialization, identical save bytes "+new FileInfo(before).Length+" and reload");
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }
}
