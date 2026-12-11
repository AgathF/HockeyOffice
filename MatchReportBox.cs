using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace HockeyOffice
{
    public partial class PeriodGame
    {
        internal static bool GoalEvent(string line){
            return Regex.IsMatch(line,@"^\d+:\d+\s+\d+:\d+\s") || line.Contains("· решающая шайба ·");
        }
        internal IEnumerable<string> Moments(){
            var goals=Events.Where(e=>GoalEvent(e)||e.StartsWith("Решающий буллит")).ToList();
            var names=Squad.ToDictionary(x=>x.Id,x=>x.Name);
            var danger=ShotLog.Where(s=>!s.Goal&&s.Chance>=.20)
                .Select(s=>MatchPlayer.Clock(s.Second)+"   Опасный бросок · "+names[s.Shooter]+" · "+Zones[s.Zone]+
                    " · шанс "+s.Chance.ToString("P0")+" · сейв "+names[s.Keeper]);
            return goals.Where(e=>!e.StartsWith("Решающий буллит")).Concat(danger)
                .OrderBy(e=>{int i=e.IndexOf(':');return int.Parse(e.Substring(0,i))*60+int.Parse(e.Substring(i+1,2));})
                .Concat(goals.Where(e=>e.StartsWith("Решающий буллит"))).DefaultIfEmpty("Голы и опасные броски пока не зафиксированы.");
        }
    }
    sealed class MatchReportBox : RichTextBox
    {
        string previous;
        public MatchReportBox(){Dock=DockStyle.Fill;ReadOnly=true;BackColor=Color.White;DetectUrls=false;}
        internal void Display(string value,bool follow){
            if(previous==value)return;previous=value;
            var lines=value.Replace("\r\n","\n").Split('\n');
            Text=string.Join("\n",lines.Select(line=>PeriodGame.GoalEvent(line)?"ГОЛ   "+line:line));
            SelectAll();SelectionFont=Font;SelectionColor=ForeColor;SelectionBackColor=BackColor;
            int offset=0;
            using(var bold=new Font(Font,FontStyle.Bold)){
                foreach(var line in Lines){
                    bool goal=line.StartsWith("ГОЛ   ")||line.EndsWith(" · гол")||line.StartsWith("Решающий буллит");
                    bool danger=line.Contains("   Опасный бросок ·");
                    if(goal||danger){Select(offset,line.Length);SelectionFont=bold;
                        SelectionColor=goal?Color.DarkGreen:Color.SaddleBrown;
                        SelectionBackColor=goal?Color.Honeydew:Color.Cornsilk;}
                    offset+=line.Length+1;
                }
            }
            Select(follow?TextLength:0,0);ScrollToCaret();
        }
    }
}

