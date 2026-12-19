using System;
using System.Linq;
using static HockeyOffice.EpisodeSkills32;

namespace HockeyOffice
{
    public partial class Career
    {
        internal void FreezeTactics42(PeriodGame match)
        {
            match.GoaliePlay42=true;
            match.IceRules322=Lower7(match.Home)?League322.Vhl:League322.Khl;
            var frozen=match.Live418.ToDictionary(x=>x.Id);
            var people=MatchPool73(match.Home).ToDictionary(p=>p.Id);
            for(int side=0;side<2;side++)
            {
                int style=match.Systems[side];
                // Squad order is club relative. The visitor's Order is mirrored only for skating.
                var all=match.Squad.Where(p=>p.Side==side).Select(p=>people[p.Id]).ToArray();
                var lineup=new MatchSelection {Forwards=all.Where(p=>p.Position=="Нападающий").ToArray(),
                    Defenders=all.Where(p=>p.Position=="Защитник").ToArray(),Keepers=all.Where(p=>p.Position=="Вратарь").ToArray()};
                var even=LineRoles42(lineup,style);
                var plans=Enumerable.Range(0,4).Select(n=>BrigadePlan42(all,match.Units418[side*4+n],n<2,style)).ToArray();
                foreach(var p in all)
                {
                    var v=frozen[p.Id];
                    string Other(int start)
                    {
                        for(int i=start;i<start+2;i++) if(plans[i].Has(p))return plans[i].Get(p).Key;
                        return new UnitRoles42(this,new[]{p},style,start==0?1:2).Get(p).Key;
                    }
                    v.Even42=even[p.Id].Key;
                    v.Power42=Other(0);v.Kill42=Other(2);
                    if(plans[1].Has(p) && plans[0].Has(p)) v.PowerAlt42=plans[1].Get(p).Key;
                    if(plans[3].Has(p) && plans[2].Has(p)) v.KillAlt42=plans[3].Get(p).Key;
                }
            }
            foreach(var p in match.Squad)p.LoadTactics42(frozen[p.Id]);
        }
    }

    public partial class MatchPlayer
    {
        internal Tactic42 IceRole42;
        internal LiveSkill418 Snapshot42;
        Tactic42[] contexts42;
        internal double WorkFactor42 => IceSeconds<=0 || Snapshot42==null ? 1 :
            1+Clamp(Snapshot42.Work42/(100.0*IceSeconds),-.04,.12);

        internal void LoadTactics42(LiveSkill418 v)
        {
            Snapshot42=v;
            IceRole42=null; contexts42=null;
            if(v?.Even42==null)return; // A game already in progress before T1 keeps its rules.
            string position=Goalie?"Вратарь":Defender?"Защитник":"Нападающий";
            contexts42=new[]{v.Even42,v.Power42,v.Kill42,v.PowerAlt42??v.Power42,v.KillAlt42??v.Kill42}
                .Select(k=>Tactic42.Find(position,k)).ToArray();
            IceRole42=contexts42[0];
        }

        internal void UseOrder42(int box,int index,bool draw)
        {
            if(contexts42==null)return;
            int mode=box<0?0:(box==Side?2:1)+(index>=0 && index%2==1?2:0);
            IceRole42=contexts42[mode]??contexts42[0];
            if(!draw && IceRole42!=null)Snapshot42.Work42+=5*IceRole42.Work;
        }
    }

    public partial class PeriodGame
    {
        internal void RolesForShift42(MatchPlayer[][] units,MatchPlayer[] keepers,int box)
        {
            for(int s=0;s<2;s++)
            {
                foreach(var p in units[s]) p.UseOrder42(box,active418[s],DrawPending);
                if(!EmptyNet[s])keepers[s].UseOrder42(box,active418[s],DrawPending);
            }
        }

        // Passing is chosen before delivery. Shooting is considered only when the play survives.
        internal double ChoosePass42(MatchPlayer p,double original)
        {
            var r=p.IceRole42;
            if(r==null)return original;
            double x=Forward(p.Side,p.X);
            double threat=Clamp((x-33)/12,0,1);
            double outlet=x<28 && r.Key=="outlet"?.28:0;
            return Clamp(Odds(original,.19*r.Make-.20*r.Shoot*threat-.055*r.Battle+outlet),.29,.94);
        }

        internal double Route42(MatchPlayer from,MatchPlayer to,double x,double y,double risk)
        {
            var a=from.IceRole42;var b=to.IceRole42;
            if(a==null || b==null)return 1;
            double aim=Forward(from.Side,x);
            double advance=Clamp((aim-Forward(from.Side,from.X))/15,-1,1);
            bool slot=aim>48 && Math.Abs(y-14)<6;
            bool cross=(from.Y-14)*(y-14)<0 && Math.Abs(y-from.Y)>5;
            double value=aim>38?.105*b.Shoot+.06*b.Join+(slot?.08*b.Net:0):.08*b.Make;
            value+=.13*a.Risk*Clamp(risk,0,1)+.09*a.Make*advance;
            if(cross && aim>39)value+=.08*a.Make;
            if(advance<0 && risk<.5)value+=.08*a.Cover;
            return Math.Exp(Clamp(value,-.72,.72));
        }

        internal double Attempt42(MatchPlayer p)
        {
            var r=p?.IceRole42;
            if(r==null)return 1;
            double x=Forward(p.Side,PuckX);
            // Initiative changes the decision to shoot, not shot quality.
            double initiative=Clamp(((p.Snapshot42?.Initiative342??50)-50)/50.0,-1,1);
            double intent=.074*r.Shoot-.038*r.Make+.09*initiative;
            if(r.Net>0 && x>50 && Math.Abs(PuckY-14)<5)intent+=.035*r.Net;
            if(r.Key=="screen" && x<45)intent-=.21;
            if(r.Key=="attack" && x<45)intent+=.06;
            return Math.Exp(Clamp(intent,-.32,.32));
        }

        private double ShotWindow42(int side,MatchPlayer[] group)
        {
            if(Active322 && IceFor322(1-side).D(Puck322)<=0) return 0;
            double baseline=ShotOpportunity(side);
            if(baseline==0 || Episodes32==null || !Experiment32 || group==null)return baseline;
            return baseline*Attempt42(Array.Find(group,p=>p.Id==Carrier))*Window322(side);
        }

        // x is always measured from the team's own goal. y is the world coordinate.
        // Adjust targets before acceleration, timed entries and the rule checks.
        internal void Aim42(MatchPlayer p,MatchPlayer[] team,int box,double px,double py,ref double x,ref double y)
        {
            var r=p.IceRole42;
            if(r==null)return;
            double puck=Forward(p.Side,px);
            double ready=Clamp(1-.004*Math.Max(0,p.Wear-30)-.00008*p.IceSeconds*p.WorkFactor42,.62,1);
            double intensity=ready*(box>=0?.43:1);
            bool trailing=Score[p.Side]<Score[1-p.Side],late=(Active322?time322:ClockSeconds)>=3000;
            if(Owner==p.Side)
            {
                bool joined=team.Any(other=>other!=p && other.Defender && other.IceRole42?.Join>=2);
                bool carrying=Carrier==p.Id;
                if(p.Defender)
                {
                    double side=(y<14?-1:1);
                    double push=intensity*(r.Join*(late?(trailing?1.32:.78):1));
                    if(puck>37)
                    {
                        x+=push*(carrying?1.35:1.75);
                        y+=side*intensity*(.38*r.Join-.36*r.Cover);
                        if(joined)x-=intensity*r.Cover*1.35;
                        if(r.Cover>1 && !carrying) x=Math.Min(x,40.5+(box>=0?2:0));
                    }
                    else
                    {
                        x+=push-.7*r.Cover*intensity;
                        if(r.Key=="outlet" && !carrying) {x+=intensity*2;y+=(14-y)*.28*intensity;}
                    }
                }
                else if(!carrying)
                {
                    if(puck>37)
                    {
                        double drive=(r.Key=="power" && Math.Abs(py-14)>8?.08:.23)*r.Net*intensity;
                        y+=(14-y)*drive;
                        x+=(55-x)*drive;
                        if(r.Key=="sniper") { x+=(51-x)*.35*intensity; y+=(14-y)*.09*intensity; }
                        if(r.Key=="creator") { x-=intensity*2.1; y+=(y<14?-1:1)*1.3*intensity; }
                    }
                    x-=intensity*r.Cover*(joined?2.45:1.35);
                    if(r.Cover>=2)y+=(14-y)*.12*r.Cover*intensity;
                }
                else if(puck>38 && r.Net>0)y+=(14-y)*.11*r.Net*intensity;
                if(r.Key=="power" && Math.Abs(py-14)>8 && puck>24)
                {
                    y+=(py-y)*.43*intensity;
                    x+=(puck-x)*.28*intensity;
                }
            }
            else
            {
                bool loose=Owner<0;
                double pursuit=loose?.16*r.Battle:.15*r.Press;
                if(!loose && puck>36 && !p.Defender)pursuit*=1.24;
                if(p.Defender && Math.Abs(py-14)<7)pursuit*=.5;
                pursuit=Clamp(pursuit*intensity,0,.68);
                x+=(puck-x)*pursuit;
                y+=(py-y)*pursuit;
                x-=r.Cover*intensity*(puck>24?1.7:.6);
                y+=(14-y)*r.Cover*intensity*.09;
                if(p.Defender && puck>37)x+=r.Join*intensity;
            }
            x=Clamp(x,3.8,57);y=Clamp(y,1.3,26.7);
        }

        internal void Guard42(MatchPlayer keeper,double distance,double puckY,ref double x,ref double y)
        {
            string key=keeper.IceRole42?.Key;
            if(key=="challenge" && distance>6 && distance<27)
            {
                x+=.62*Clamp((distance-6)/5,0,1);
                y+=.06*(puckY-14);
            }
            if(key=="deep") { x=3+(x-3)*.51; y=14+(y-14)*.64; }
            if(key=="stick" && Owner<0 && distance<3 && Math.Abs(puckY-14)>5)
            {
                x=2.25; y=14+.36*(puckY-14);
            }
        }

        internal double LeaveNet42(int side)
        {
            var k=keepers32?[side];
            if(k?.IceRole42==null)return .11;
            if(k.IceRole42.Key=="safe")return .045;
            if(k.IceRole42.Key!="stick")return .11;
            return Clamp(.245+.003*(Episodes32[k].Retrieve()-78),.14,.33);
        }
    }
}
