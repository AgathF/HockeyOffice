using System;
using System.Linq;

namespace HockeyOffice
{
    internal static partial class Projection
    {
        internal static bool PrivateReport9(Career c,Report r)
        {
            if(c==null || r==null || string.IsNullOrEmpty(r.PlayerId))return false;
            var s=r.Scan31;
            // Jobs without a scan live in the active manager's own queue.
            return s==null ? r.ReadyDay>c.Day || r.FinalTerms!=null :
                s.Club==c.Club && s.Id==r.PlayerId && r.ReadyDay<=c.Day && s.Day<=c.Day;
        }

        internal static string ReportNote9(Career c,Report r)
        {
            if(!PrivateReport9(c,r))return null;
            if(r.ReadyDay>c.Day)return r.PreliminaryTerms??"В работе";
            if(r.Scan31==null || r.Scan31.Migrated || !r.Scan31.Intel9)
                return "Архивное задание. Для свежей оценки закажите повторный анализ.";
            return r.FinalTerms??"Готов";
        }

        internal static string BodyNote9(Player p)
        {
            return p.BodyHistory9()+"\r\nБазовый вес "+p.BaseWeightKg+" кг  →  сейчас "+p.WeightKg.ToString("F1")+
                " кг   ·   мышцы "+Player.SignedBody(p.MuscleChangeKg)+" кг   ·   жир "+Player.SignedBody(p.FatChangeKg)+
                " кг\r\n"+(p.LowLoadDays>9?"После простоя возвращайте нагрузку постепенно.":
                "Регулярная нагрузка поддерживает форму. Оценивайте изменения вместе с игровой практикой.");
        }

        // All pre-match estimates on the desk use the viewer's observations.
        // Generate the match itself from its normal squad and simulation model.
        internal static SideProfile Preview9(Career c,int team,int style,Player goalie,int observer,
            Player[] available=null)
        {
            style=Math.Max(0,Math.Min(3,style));
            var players=(available??c.Players.Where(p=>p.Team==team && !p.Retired && !p.InSystem && p.ReturnDay<=c.Day)
                .ToArray()).OrderByDescending(p=>c.Estimate9(observer,p)).ThenBy(p=>p.Id,StringComparer.Ordinal).ToArray();
            if(goalie==null || !players.Contains(goalie))goalie=players.FirstOrDefault(x=>x.Position=="Вратарь");
            var forwards=players.Where(x=>x.Position=="Нападающий").Take(12).ToArray();
            var defenders=players.Where(x=>x.Position=="Защитник").Take(6).ToArray();
            double Grade(Player[] unit,int[] weights)
            {
                return unit.Select(x=>weights.Select((w,i)=>w*c.Attribute9(observer,x,i)).Sum()/(double)weights.Sum())
                    .DefaultIfEmpty(55).Average();
            }
            int[] attack={2,4,3,2,0,0},defence={1,0,1,0,5,2};
            return new SideProfile{Team=team,Style=style,Tempo=new[]{.98,1.06,1.09,.91}[style],
                Attack=.78*Grade(forwards,attack)+.22*Grade(defenders,attack)+new[]{1,2,2,-2}[style],
                Defence=.68*Grade(defenders,defence)+.32*Grade(forwards,defence)+new[]{1,-1,-2,3}[style],
                Starter=goalie?.Name??"Резерв",Goalie=goalie==null?55:c.Estimate9(observer,goalie),
                PowerPlay=c.Staff[team].PowerPlay,PenaltyKill=c.Staff[team].PenaltyKill};
        }
    }
}
