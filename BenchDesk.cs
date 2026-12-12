using System;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal static class BenchReport
    {
        public static string Text(PeriodGame match,int side)
        {
            if(match.BenchVersion==0)return "В этом протоколе версии 0.11 время смен не записывалось.";
            var squad=match.Squad.Where(x=>x.Side==side).ToArray();
            var s=new StringBuilder();
            int team=match.TeamAt(side);
            s.AppendLine(ClubStaff.Approach(match.LiveModel?match.BenchProfile[side]:team));
            if(match.ClockSeconds>0)s.AppendLine(string.Format("Голы ББ: {0}. Удаления соперника: {1}. Время ББ: {2}. Удаления своей команды: {3}.",
                match.PowerGoals[side],match.Penalties[1-side],MatchPlayer.Clock(match.PowerSeconds[side]),
                match.Penalties[side]));
            for(int special=0;special<2;special++){
                bool power=special==0;int backs=power && match.UnitMovement && match.Systems[side]!=2?1:2;
                int forwards=power?5-backs:2;
                var f=ShiftRotation.SpecialOrder(squad.Where(p=>!p.Goalie&&!p.Defender),power);
                var d=ShiftRotation.SpecialOrder(squad.Where(p=>p.Defender),power);
                for(int i=0;i<2;i++){
                    var members=f.Skip(i*forwards).Take(forwards).Concat(d.Skip(i*backs).Take(backs));
                    s.AppendLine((power?"ББ ":"БМ ")+(i+1)+"   "+string.Join(", ",members.Select(p=>p.Name)));
                }
            }
            s.AppendLine();
            foreach(var p in squad){
                string slot=p.Goalie?"Вратарь":p.Defender?"Пара "+(p.Order/2+1):"Тройка "+(p.Order/3+1);
                string time=match.ClockSeconds==0?"":("    "+MatchPlayer.Clock(p.IceSeconds)+(p.Goalie?"":"    ББ "+MatchPlayer.Clock(p.PowerSeconds)+"    БМ "+MatchPlayer.Clock(p.KillSeconds)));
                s.AppendLine(slot+"   "+p.Name+time);
            }
            return s.ToString();
        }
    }
    partial class Office
    {
        readonly Label staffRoles=new Label(),benchPolicy=new Label();
        void DescribeSelection()
        {
            var p=SelectedFrom(lines);
            string policy=ClubStaff.Approach(game.HeadProfile(game.Club))+" В последние 10 минут распределение смен зависит от счёта.";
            if(p!=null){
                policy+="\r\n\r\n"+p.Name+" · "+lines.SelectedItems[0].SubItems[4].Text;
                if(p.Position=="Вратарь")policy+=". Учитываются три матча, качество бросков и вчерашняя нагрузка. Вклад формы "+game.RecentSelection(p,game.Club).ToString("+0.0;-0.0;0")+".";
                else policy+=". Настроение "+p.Morale.ToString("F0")+"/100. Вклад трёх предыдущих матчей в оценку выбора: "+
                    game.RecentSelection(p,game.Club).ToString("+0.0;-0.0;0")+".";
            }
            benchPolicy.Text=policy;
        }
        void ViewBrigades()
        {
            if(!game.CanPlay(game.Club,Hockey.DefaultOpponent(game.Club))){MessageBox.Show(this,"Для заявки нужны здоровые вратарь и минимум два полевых у каждого клуба.");return;}
            var preview=game.CreateMatch(game.Club,new[]{game.Style,game.SystemFor(Hockey.DefaultOpponent(game.Club))},new[]{game.ClubSelection().Keepers.FirstOrDefault(),null},true,0);
            {
                var dlg=new Form{Text="Бригады клуба",ClientSize=new Size(795,490),Font=Font,StartPosition=FormStartPosition.CenterParent};
                var box=new LinkLabel();PlaceLinkedText(dlg,box,8,8,775,470);
                box.Parent.Dock=DockStyle.Fill;SetLinkedText(box,BenchReport.Text(preview,0));ShowDesk(dlg);
            }
        }
        void OpenPsychologist()
        {
            var roster=game.Players.Where(p=>p.Team==game.Club).OrderBy(p=>p.Morale).ThenBy(p=>p.Name).ToArray();
            if(roster.Length==0)return;
            {
                var dlg=new Form{Text="Индивидуальная встреча с психологом",ClientSize=new Size(510,170),Font=Font,StartPosition=FormStartPosition.CenterParent};
                var pick=Choice(roster.Select(p=>p.Name+"  ·  настроение "+p.Morale.ToString("F1")+"/100").ToArray());
                pick.SetBounds(12,14,480,30);dlg.Controls.Add(pick);
                var note=new Label{Text="Одна встреча за игровой день. Психолог помогает хоккеисту восстановить настроение до нейтральной отметки 50.",AutoSize=false};
                note.SetBounds(12,54,480,64);dlg.Controls.Add(note);
                var talk=new Button{Text="Провести встречу",AutoSize=true};talk.SetBounds(12,120,195,32);
                talk.Click+=(s,e)=>{var p=roster[pick.SelectedIndex];note.Text=Change(()=>game.Session(p));pick.Items[pick.SelectedIndex]=p.Name+"  ·  настроение "+p.Morale.ToString("F1")+"/100";};
                dlg.Controls.Add(talk);ShowDesk(dlg);
            }
        }
    }
}
