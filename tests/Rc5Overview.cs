using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal static class Rc5Overview
    {
        static void Check(bool ok,string detail)
        {
            if(!ok) throw new InvalidDataException(detail);
            Console.WriteLine("PASS "+detail);
        }

        [STAThread] static int Main(string[] args)
        {
            Console.OutputEncoding=Encoding.UTF8;
            try
            {
                var c=Career.NewOffice31(0,4205,true);
                int club=c.Club;
                int a=Registry7.VId(c.Vhl7()[0]),b=Registry7.VId(c.Vhl7()[1]);
                for(int n=0;n<4;n++)
                {
                    if(n==3)Check(Projection.Champions86(c,History5.V,2026).Length==0,"3 wins leave final open");
                    c.VhlGames.Add(new VhlGame{Year=2026,Day=260+2*n,Stage=4,Home=a,Away=b,A=2,B=1});
                }
                var json=Wire.Json();
                string payload=json.Serialize(Projection.Year(c,2026));
                var s=json.Deserialize<SeasonData>(payload);
                Check(!payload.Contains("NhlPay") && !payload.Contains("NhlModel") && !payload.Contains("Claims") &&
                    !payload.Contains("Forecast") && s.Divisions.Length==4,"public league view");
                var v=s.Divisions.Single(x=>x.League==History5.V);
                Check(v.Champions86.Single(r=>r[0]==Career.SeasonName(2026))[2]=="4:0" && v.Stage86==-2,"Petrov Cup from RC4 game rows");
                var pool=Projection.Additional36(c,c.PublicPool24().Select(x=>x.Id));
                var person=pool.First(x=>x.Reserve86 && x.Team!=c.Club);
                Check(person.Wage==0 && person.RatingText36.Contains("–"),"reserve scouting interval");
                using(var f=CoopDesk.SeasonWindow24(s,3,pool,k=>{},(p,k)=>{}))
                {
                    var div=(ComboBox)f.Controls.Find("League82",true).Single();
                    var roster=(ListView)f.Controls.Find("LeagueRoster86",true).Single();
                    var history=(ListView)f.Controls.Find("Champions86",true).Single();
                    Check(roster.Items.Cast<ListViewItem>().Any(item=>(string)item.Tag==person.Id && item.SubItems[6].Text=="Резерв НХЛ"),
                        "NHL reserve available from KHL without invented stats");
                    div.SelectedIndex=1;
                    Check(history.Items.Count==4 && c.Club==club,"switching league leaves manager intact");
                }
                if(args.Length==1)
                {
                    var old=Saves.Read(args[0]);
                    string path=Path.Combine(Environment.GetEnvironmentVariable("HOCKEY_HOME"),"copy.xml");
                    Saves.Write(old,path);
                    var copy=Saves.Read(path);
                    Check(copy.Day==old.Day && copy.Club==old.Club && copy.Players.Count==old.Players.Count &&
                        copy.Reserve82.Count==old.Reserve82.Count && copy.HasNhl82,"RC4 slot load/save/load, day "+old.Day);
                }
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }
}
