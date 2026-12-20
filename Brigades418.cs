using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // Roles are indexed in attack-relative order, independent of the bench and the period.
    public sealed class Brigade418
    {
        [XmlAttribute] public bool Alternate, TwoBack;
        [XmlAttribute] public int Pins;
        public string[] Ids;
        internal Brigade418 Copy()
        {
            return new Brigade418 { Alternate=Alternate, TwoBack=TwoBack, Pins=Pins, Ids=(string[])Ids.Clone() };
        }
        internal bool Back(int slot)
        {
            if (Ids.Length==4) return slot>=2; // The triangle keeps both defenders.
            return slot==4 || (TwoBack && slot==(Alternate?3:2));
        }
        internal string Role(int slot)
        {
            if (Ids.Length==4) return (Alternate ? new[]{"Прессинг","Левый край","Правый край","Страховка"}
                : new[]{"Левый верх","Правый верх","Левый низ","Правый низ"})[slot];
            return (Alternate ? new[]{"У борта","Пятак","Под бросок","Розыгрыш","Синяя линия"}
                : new[]{"Левый край","Центр","Правый край","Пятак","Синяя линия"})[slot];
        }
        internal string Scheme => Ids.Length==4 ? (Alternate?"Ромб":"Квадрат") :
            (Alternate?"Перегруз":"1–3–1")+(TwoBack?" · 3+2":" · 4+1");
        internal static string Title(int index) => (index%4<2?"ББ ":"БМ ")+(1+index%2);
        internal int[] Roles(int count)
        {
            if(count==Ids.Length) return Enumerable.Range(0,count).ToArray();
            if(count==3 && Ids.Length==4) return new[]{0,2,3};
            if(count==4 && Ids.Length==5) return Alternate?new[]{0,1,2,4}:new[]{0,3,2,4};
            return null;
        }
    }

    public sealed class UnitAgreement418
    {
        public int Club;
        public string Coach;
        public Brigade418[] Groups;
    }

    public partial class Career
    {
        public UnitAgreement418 Special418;
        internal bool CompareOnly418;
        internal Brigade418[] Request418(int club)
        {
            var choice=club==Club ? Special418 : Managed(club) ? Desk(club).Units23 : null;
            return choice?.Club==club && choice.Coach==HeadName(club) ? choice.Groups : null;
        }
        internal static Brigade418[] Defaults418(int style)
        {
            return Enumerable.Range(0,4).Select(n=>new Brigade418 {Alternate=style==2,
                TwoBack=n>=2 || style==2, Ids=new string[n<2?5:4]}).ToArray();
        }
        internal static bool Valid418(Brigade418[] groups)
        {
            return groups!=null && groups.Length==4 && !groups.Where((u,n)=>u?.Ids==null ||
                u.Ids.Length!=(n<2?5:4) || u.Pins<0 || u.Pins>=(1<<u.Ids.Length) ||
                u.Ids.Any(String.IsNullOrEmpty) || u.Ids.Distinct().Count()!=u.Ids.Length).Any();
        }
        internal string Agree418(Brigade418[] proposed)
        {
            if(proposed==null) { Special418=null; return "Подбор передан тренеру."; }
            if(!Valid418(proposed)) return "Заполните все места без повторов внутри бригады.";
            var squad=ClubSelection().Skaters.ToDictionary(p=>p.Id);
            for(int i=0;i<4;i++)
            {
                var u=proposed[i];
                for(int j=0;j<u.Ids.Length;j++)
                {
                    Player p;
                    if(!squad.TryGetValue(u.Ids[j],out p)) return "Заявка изменилась. Обновите подбор.";
                    if((p.Position=="Защитник")!=u.Back(j))
                        return Brigade418.Title(i)+" · "+u.Role(j)+" — нужен "+(u.Back(j)?"защитник.":"нападающий.");
                }
            }
            Special418=new UnitAgreement418{Club=Club,Coach=HeadName(Club),Groups=proposed.Select(x=>x.Copy()).ToArray()};
            return "Штаб принял четыре состава. При недоступности игрока выйдет замена.";
        }

        // Fill holes in a legal dressed roster only. A replacement must not take another pinned slot.
        internal Brigade418[] Pick418(Player[] pool,int style,Brigade418[] request,bool optimize=false)
        {
            var result=request==null?Defaults418(style):request.Select(u=>u.Copy()).ToArray();
            var skills=pool.ToDictionary(p=>p,p=>new EpisodeSkills32(p.Profile31,
                PublicPositions32.Hand(this,p),PublicPositions32.Recorded(this,p)));
            var used=new HashSet<string>();
            for(int i=0;i<4;i++)
            {
                bool pp=i<2;
                if(i%2==0) used.Clear();
                var u=result[i];
                var reserved=new HashSet<string>();
                for(int j=0;j<u.Ids.Length;j++)
                {
                    var p=pool.FirstOrDefault(x=>x.Id==u.Ids[j]);
                    if((optimize && (u.Pins&(1<<j))==0) || p==null || (p.Position=="Защитник")!=u.Back(j)
                        || !reserved.Add(p.Id)) { u.Ids[j]=null; u.Pins &= ~(1<<j); }
                }
                for(int j=0;j<u.Ids.Length;j++)
                {
                    if(u.Ids[j]!=null) continue;
                    bool back=u.Back(j);
                    var candidates=pool.Where(p=>!reserved.Contains(p.Id));
                    var chosen=candidates.OrderByDescending(p=>(p.Position=="Защитник")==back)
                        .ThenBy(p=>used.Contains(p.Id) || (i%2==0 && result[i+1].Ids.Where((id,k)=>
                            !optimize || (result[i+1].Pins&(1<<k))!=0).Contains(p.Id)))
                        .ThenByDescending(p=>{
                            var s=skills[p];
                            double grade=SpecialSkill(p,p.Team,pp)/10.0;
                            if(s.Available)
                            {
                                grade=.50*grade+.25*s.Special(pp,back)+.25*SpecialPlan32.Job(s,j,u.Ids.Length,pp,u.Alternate,0);
                                if(back) grade+=s.Familiarity(j==4 || j==3 && !pp?4:3);
                                else if(!pp || u.Alternate) grade+=s.Familiarity(j==0?0:j==1?2:1);
                            }
                            double bond=reserved.Select(id=>BondLevel(Bond(p.Id,id))).DefaultIfEmpty().Average();
                            var order=Tactic42.Find(p.Position,p.Order42(pp?1:2));
                            double task=order==null?0:UnitRoles42.Job(order,u,j);
                            return grade*p.Efficiency()+task+.07*bond-.5*Math.Max(0,(p.Progress33?.Acute??0)-1);
                        }).ThenBy(p=>p.Id,StringComparer.Ordinal).FirstOrDefault();
                    if(chosen==null) continue;
                    u.Ids[j]=chosen.Id;
                    reserved.Add(chosen.Id);
                }
                used.UnionWith(reserved);
            }
            return result;
        }

        internal void StartUnits418(PeriodGame game)
        {
            var players=MatchPool73(game.Home).ToDictionary(p=>p.Id);
            game.Units418=Enumerable.Range(0,2).SelectMany(side=>Pick418(
                game.Squad.Where(p=>p.Side==side && !p.Goalie).Select(p=>players[p.Id]).ToArray(),
                game.Systems[side],Request418(game.TeamAt(side)))).ToArray();
            game.Results418=Enumerable.Range(0,8).Select(i=>new UnitResult418 {
                CloseFaced64=game.TrackLocations && game.Spatial ? 0 : -1
            }).ToArray();
            new EpisodeModel32(this,game,true);
            FreezeTactics42(game);
        }
    }

    public sealed class UnitResult418
    {
        [XmlAttribute] public int Seconds, Shots, Faced, Goals, Against;
        // Legacy sheets have no locations broken down by unit. Zero is a measurement.
        [XmlAttribute,System.ComponentModel.DefaultValue(-1)] public int CloseFaced64=-1;
        internal string Summary => MatchPlayer.Clock(Seconds)+" · броски "+Shots+"–"+Faced+
            " · голы "+Goals+"–"+Against+(Seconds>0?" · голы за 60 мин "+(Goals*3600.0/Seconds).ToString("F1")+
            " / "+(Against*3600.0/Seconds).ToString("F1"):"");
    }

    public partial class PeriodGame
    {
        public Brigade418[] Units418;
        public UnitResult418[] Results418;
        readonly int[] active418={-1,-1};

        private int UnitIndex418(int side,int t,bool pp)
        {
            int shift=t<3600?t/45:(t-3600)/40;
            return 4*side+(pp?0:2)+(shift+(BenchProfile[side]==1?1:0))%2;
        }

        internal MatchPlayer[] SpecialIce418(int side,int t,int down,MatchPlayer[] initial,
            MatchPlayer[] pool,PenaltyVisit[] serving)
        {
            active418[side]=-1;
            if(Units418==null || Episodes32?.UnitsEnabled418==false || down<0 || serving==null) return initial;
            bool pp=down!=side;
            int index=UnitIndex418(side,t,pp);
            var unit=Units418[index];
            var roles=unit.Roles(initial.Length);
            if(roles==null) return initial;
            active418[side]=index;
            var eligible=pool.Where(p=>!p.Goalie && !p.Dismissed && p.FightUntil<=t &&
                !serving.Any(v=>v.Player==p.Id) && !BoxVisits.Any(v=>v.Side==side && v.Player==p.Id && v.Start<=t && v.Released>t)).ToList();
            var lineup=roles.Select(j=>eligible.Find(p=>p.Id==unit.Ids[j])).ToArray();
            for(int j=0;j<roles.Length;j++)
            {
                if(lineup[j]!=null) continue;
                bool back=unit.Back(roles[j]);
                lineup[j]=ShiftRotation.SpecialOrder(eligible.Except(lineup),pp)
                    .OrderByDescending(p=>p.Defender==back).FirstOrDefault();
                if(lineup[j]==null) { active418[side]=-1; return initial; }
            }
            return lineup;
        }

        private void UnitTime418(int down)
        {
            if(Results418==null) return;
            for(int s=0;s<2;s++)
            {
                if(down<0 || EmptyNet[0] || EmptyNet[1]) active418[s]=-1;
                if(active418[s]>=0) Results418[active418[s]].Seconds+=5;
            }
        }
        private void UnitShot418(int side,bool goal)
        {
            for(int s=0;s<2;s++)
            {
                if(active418[s]<0) continue;
                var r=Results418[active418[s]];
                if(s==side) { r.Shots++; if(goal) r.Goals++; }
                else
                {
                    r.Faced++;
                    if(goal) r.Against++;
                    if(r.CloseFaced64<0)continue;
                    var shot=Spatial && TrackLocations ? ShotLog.LastOrDefault() : null;
                    if(shot==null || shot.Side!=side) r.CloseFaced64=-1;
                    else if(!shot.Empty && (shot.Zone==2 || shot.Zone==3)) r.CloseFaced64++;
                }
            }
        }
        internal string UnitReport418(int side)
        {
            return string.Join(Environment.NewLine,Enumerable.Range(side*4,4).Select(i=>{
                var u=Units418[i];
                return Brigade418.Title(i)+" · "+u.Scheme+"   "+string.Join(", ",u.Ids.Select(id=>
                    Squad.FirstOrDefault(p=>p.Id==id)?.Name??"—"))+"\r\n"+Results418[i].Summary;
            }));
        }
    }
}
