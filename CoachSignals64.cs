using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // VHL does not keep a PeriodGame in Career.Games. Keep the same, small
    // observation window for its managers, never a roster of live Player objects.
    public sealed class UnitReview64
    {
        [XmlAttribute] public int Team, Day, Draws, Won;
        [XmlAttribute] public string Starter;
        public UnitResult418[] Units;
        public string[] Sets;
        public Workload64[] Work;
    }

    public sealed class Workload64
    {
        [XmlAttribute] public string Id;
        [XmlAttribute] public int Kill, Net;
    }

    public partial class Career
    {
        string CoachRange9(Player p,string key)
        {
            MarkBand9(Club,p,key,out int lo,out int hi);
            return lo<hi ? lo+"–"+hi : "нужны наблюдения";
        }

        public List<UnitReview64> LowerReviews64=new List<UnitReview64>();
        public bool ShouldSerializeLowerReviews64()=>LowerReviews64.Count!=0;

        static string Shape64(Brigade418 group) => group?.Ids==null ? null :
            group.Scheme+"|"+string.Join("|",group.Ids);

        static UnitReview64 Review64(PeriodGame game,int team)
        {
            int side=game.Home==team ? 0 : 1;
            var squad=game.Squad.Where(x=>x.Side==side).ToArray();
            var review=new UnitReview64 {
                Team=team,Day=game.Day,
                Starter=squad.FirstOrDefault(x=>x.Goalie && x.Played)?.Id,
                Work=squad.Where(x=>x.KillSeconds>0 || x.Goalie).Select(x=>new Workload64{
                    Id=x.Id,Kill=x.KillSeconds,Net=x.Goalie ? x.IceSeconds : 0
                }).ToArray(),
                Units=game.Results418?.Skip(4*side).Take(4).ToArray(),
                Sets=game.Units418?.Skip(4*side).Take(4).Select(Shape64).ToArray()
            };
            // Only legal drops in our end, with an actual manpower disadvantage.
            // A retry or a win in the neutral zone never enters the denominator.
            if(game.Rules?.Calls!=null)
                foreach(var call in game.Rules.Calls)
                    if((call.Kind=="draw" || call.Kind=="loose") && (call.Side==0 || call.Side==1) &&
                        (call.Dot==Rules321.End(side,true) || call.Dot==Rules321.End(side,false)) &&
                        (side==0 ? call.Home<call.Away : call.Home>call.Away))
                    {
                        review.Draws++;
                        if(call.Side==side)review.Won++;
                    }
            return review;
        }

        internal void CaptureLower64(PeriodGame game)
        {
            if(game.Forfeit || game.Period!=3 || game.Stage<1)return;
            foreach(int team in new[]{game.Home,game.Visitors}.Where(Managed))
            {
                LowerReviews64.RemoveAll(x=>x.Team==team && x.Day==game.Day || x.Day<Day-21);
                LowerReviews64.Add(Review64(game,team));
                foreach(var old in LowerReviews64.Where(x=>x.Team==team).OrderByDescending(x=>x.Day).Skip(ReplayDepth).ToArray())
                    LowerReviews64.Remove(old);
            }
        }

        UnitReview64[] Recent64()
        {
            int from=Math.Max(August(SeasonYear),Day-21);
            if(World73 && Lower7(Club))
                return LowerReviews64.Where(x=>x.Team==Club && x.Day>=from && x.Day<=Day)
                    .OrderByDescending(x=>x.Day).Take(ReplayDepth).ToArray();
            var recent=Games.Where(g=>g.Stage>0 && g.Period==3 && !g.Forfeit && !g.SummaryOnly &&
                g.Day>=from && g.Day<=Day && (g.Home==Club || g.Visitors==Club));
            return recent.OrderByDescending(g=>g.Day).Take(ReplayDepth).Select(g=>{
                bool parked=g.DetailsParkedG1;
                try { return Review64(g,Club); }
                finally { if(parked)g.ParkDetailsG1(); }
            }).ToArray();
        }

        internal IEnumerable<StaffPitch64> CoachSignals64()
        {
            bool active(int role)=>Post23(Club,role)?.Until>Day;
            if(active(0))
            {
                var depth=Depth64();
                if(depth!=null)yield return depth;
            }
            if(!active(1) && !active(2) && !active(3))yield break;
            var recent=Recent64();
            if(recent.Length<2)yield break;
            var roster=ClubSelection();
            if(active(3))
            {
                var rotation=Rotation64(recent,roster.Keepers);
                if(rotation!=null)yield return rotation;
            }
            if(recent.Length<3 || (!active(1) && !active(2)))yield break;
            var pool=roster.Skaters.ToArray();
            if(pool.Length<5)yield break;
            var groups=Pick418(pool,Style,Request418(Club));
            if(!Valid418(groups))yield break;
            foreach(bool power in new[]{true,false})
            {
                int role=power ? 1 : 2;
                if(!active(role))continue;
                var signal=Special64(recent,pool,groups,power,StaffValue(role,Club)>=80 ? 3 : 4);
                if(signal!=null)yield return signal;
            }
        }

        StaffPitch64 Depth64()
        {
            var own=Players.Where(p=>p.Team==Club && !p.InSystem && !p.Retired && !p.Relief).ToArray();
            var available=own.Where(p=>p.ReturnDay<=Day && p.WaiverUntil==0);
            if(World73 && Lower7(Club))
                available=Eligible73(Club).Where(p=>p.ReturnDay<=Day && p.LastFarmGame!=Day &&
                    (p.AffiliateId==0 || p.AssignedDay<Day));
            var ready=available.ToArray();
            var need=StaffNeeds86(ready);
            // Count loans once by broad position. The parent club's private map
            // and training/scout information never become our observations.
            var missing=Enumerable.Range(0,7).Select(i=>Math.Max(0,Places86(i)-need.Filled[i])).ToArray();
            foreach(var loan in ready.Where(p=>p.Team!=Club))
            {
                int cover=Enumerable.Range(0,7).Where(i=>Need62.Position(i)==loan.Position && missing[i]>0)
                    .OrderByDescending(i=>missing[i]).ThenByDescending(i=>need.Gap[i]).DefaultIfEmpty(-1).First();
                if(cover>=0)missing[cover]--;
            }
            var slots=Enumerable.Range(0,7).Where(i=>missing[i]>0)
                .OrderByDescending(i=>need.Gap[i]).ThenBy(i=>i).ToArray();
            if(slots.Length==0)return null;
            int slot=slots[0], shortage=missing[slot];
            string pos=Need62.Position(slot);
            int count=ready.Count(p=>p.Position==pos);
            // Do not let age or a forthcoming renewal on a full unit steer the
            // shortlist away from the missing position.
            need.Gap[slot]=need.Gap.Max()+1;
            string name=Need62.Names[slot];
            var note=new StaffPitch64 {
                Author="head",Key="depth-"+slot,Subject="Нужна подмена · "+name,
                Severity=count<RoleSlots(pos) ? 3 : shortage>1 ? 2 : 1,
                Body="Позиция «"+name+"». По оценке штаба закрыто мест — "+(Places86(slot)-shortage)+
                    " из "+Places86(slot)+". "+(slot<3?"Нападающих":slot<5?"Защитников":"Вратарей")+
                    " доступно "+count+", для полной заявки нужно "+RoleSlots(pos)+"."
            };
            var injured=own.Where(p=>p.Position==pos && p.ReturnDay>Day).OrderBy(p=>p.ReturnDay).FirstOrDefault();
            if(injured!=null)note.Body+=" Ближайший ожидаемый допуск — "+injured.Name+", "+Return63(injured)+".";
            var leads=StaffShortlist86(need);
            if(leads.Length>0)note.Body+="\r\n"+Resources86();
            var change=Reshuffle64(slot,ready);
            bool spare=leads.Any(x=>ScoutTarget36(x.Id)?.Team==Club && !x.Conditional);
            if(change!=null && !spare)note.Options.Add(change);
            foreach(var lead in leads)
            {
                if(note.Options.Count>=3)break;
                var p=ScoutTarget36(lead.Id);
                if(p==null || p.Position!=pos || Loan24(p,Club))continue;
                note.Options.Add(Candidate64(p,lead,slot));
            }
            if(note.Options.Count<3 && change!=null && !note.Options.Contains(change))note.Options.Add(change);
            if(note.Options.Count==0)
                note.Options.Add(new StaffOption64 { Action="market", Label="Следить за рынком",
                    Detail="Подходящий переход пока не найден. Просмотр бесплатный. До усиления придётся совмещать роли." });
            note.Signature=shortage+"/"+note.Severity+"/"+(spare?"reserve":"other");
            return note;
        }

        StaffOption64 Reshuffle64(int slot,Player[] ready)
        {
            if(slot>=5)return null;
            bool defence=slot>=3;
            if(CurrentAgreement(defence)!=null)return null;
            var roster=ClubSelection();
            var group=defence ? roster.Defenders : roster.Forwards;
            int width=defence ? 2 : 3;
            int index=defence ? slot-3 : slot;
            for(int start=0;start+width<=group.Length;start+=width)
            {
                int target=start+index;
                var old=group[target];
                if(old.Team!=Club || OutOfRole419(Map419(old,Club),slot)<3)continue;
                var choices=ready.Where(p=>p.Team==Club && p!=old && p.Position==old.Position &&
                    p.RehabDays==0 && OutOfRole419(Map419(p,Club),slot)<3 &&
                    (!group.Contains(p) || OutOfRole419(Map419(p,Club),(defence?3:0)+Array.IndexOf(group,p)%width)>=3))
                    .OrderBy(p=>p.Fatigue).ThenBy(p=>p.Id,StringComparer.Ordinal);
                foreach(var p in choices)
                {
                    var proposed=(Player[])group.Clone();
                    if(group.Contains(p))proposed[Array.IndexOf(group,p)]=old;
                    proposed[target]=p;
                    int number=1+start/width;
                    if(CheckDraft32(roster,defence,number,proposed.Skip(start).Take(width).Select(x=>x.Id).ToArray())!=null)continue;
                    return new StaffOption64 { PlayerId=p.Id,Action="lines",Label=CombinationName(defence,number)+" · "+p.Name,
                        Detail="Вариант для обсуждения на позиции «"+Need62.Names[slot]+"». "+old.Name+" → "+p.Name+
                            ". Без доплаты. Проверьте сыгранность и распределение минут." };
                }
            }
            return null;
        }

        StaffOption64 Candidate64(Player p,StaffLead86 lead,int slot)
        {
            bool own=p.Team==Club;
            var report=LeadingV2(p,true);
            bool study=!own && (report==null || AgePenaltyV2(report)>0);
            string blocked=own || !Domestic82(Club,p) ? null : Block87(p,Club);
            string status=lead.Conditional || blocked!=null ? "Есть ограничения" : study ? "Сначала изучить" : "Доступно сейчас";
            string source=own ? lead.Route : p.Team<0 ? "Свободный агент" : LeagueName7(p.Team)+" · "+lead.Route;
            string action=own ? (Youth41.Contains(p) ? "youth" : "reserve") :
                study ? "scout" : lead.Conditional || blocked!=null ? "player" : "deal";
            string reason=StaffFit64(p,slot).Trim();
            var terms=lead.Conditions64;
            if(blocked!=null)terms=blocked+" Условия нового пакета нужно рассчитать отдельно.";
            var job=PendingV2(p);
            if(action=="scout")
            {
                if(job!=null) { action="player"; terms+=" Ждём отчёт к "+DateOf(job.ReadyDay)+"."; }
                else
                {
                    var scout=ScoutProfile.Market.FirstOrDefault(s=>EmployedThrough(s)>Day && AssignmentIssue(p,s,false)==null);
                    terms+=scout==null ? " Нужен доступный скаут с действующим договором." :
                        " Обычный анализ без доплаты, "+scout.Name+" успеет к "+DateOf(PlanV2(p,scout,false).ReadyDay)+".";
                }
            }
            return new StaffOption64 { PlayerId=p.Id,Action=action,Label=p.Name+" · "+source+" · "+status,
                Detail=reason+" "+terms };
        }

        StaffPitch64 Special64(UnitReview64[] recent,Player[] pool,Brigade418[] groups,bool power,int minGames)
        {
            var samples=recent.Where(x=>x.Units?.Length==4 && x.Units.All(y=>y!=null)).ToArray();
            if(samples.Length<minGames)return null;
            int draws=samples.Sum(x=>x.Draws),wins=samples.Sum(x=>x.Won);
            bool faceoffs=!power && draws>=10 && wins*100<=35*draws &&
                samples.Count(x=>x.Draws>=2 && 2*x.Won<x.Draws)>=2;
            var work=samples.SelectMany(x=>x.Work).GroupBy(x=>x.Id)
                .ToDictionary(g=>g.Key,g=>g.Sum(x=>x.Kill));
            int kill(Player p)=>work.TryGetValue(p.Id,out int n)?n:0;
            int total=samples.Sum(x=>x.Units[2].Seconds+x.Units[3].Seconds);
            var results=new List<StaffPitch64>();
            foreach(int i in power ? new[]{0,1} : new[]{2,3})
            {
                var group=groups[i];
                // After a deliberate reshuffle require a fresh run of results.
                var history=samples.Where(x=>x.Units[i].Seconds>0);
                if(Request418(Club)!=null)
                    history=history.TakeWhile(x=>x.Sets?.Length==4 && x.Sets[i]==Shape64(group));
                var used=history.Select(x=>x.Units[i]).ToArray();
                int seconds=used.Sum(u=>u.Seconds);
                if(used.Length<minGames || seconds<300)continue;
                var members=group.Ids.Select(id=>pool.FirstOrDefault(p=>p.Id==id)).ToArray();
                if(members.Where((p,j)=>p==null || (p.Position=="Защитник")!=group.Back(j)).Any())continue;
                int shots=used.Sum(u=>power?u.Shots:u.Faced), goals=used.Sum(u=>power?u.Goals:u.Against);
                int close=used.All(u=>u.CloseFaced64>=0) ? used.Sum(u=>u.CloseFaced64) : -1;
                int repeated=used.Count(u=>u.Seconds>=45 && u.Shots*90<=u.Seconds);
                bool creation=shots*100<=seconds && repeated>=2;
                bool finishing=shots>=9 && goals==0 && used.Count(u=>u.Shots>=2)>=3;
                bool pressure=shots*50>=seconds && used.Count(u=>u.Faced>=2 && u.Faced*50>=u.Seconds)>=2;
                bool danger=close>=4 && used.Count(u=>u.CloseFaced64>=2)>=2;
                bool beaten=goals>=3 && used.Count(u=>u.Against>0)>=2;
                var heavy=members.Where(p=>p.Team==Club && p.Fatigue>=50 && total>0 &&
                    kill(p)>=.70*total && samples.Count(x=>x.Work.Any(w=>w.Id==p.Id && w.Kill>=60))>=2)
                    .OrderByDescending(kill).FirstOrDefault();
                if(power ? goals>0 || !(creation || finishing) : !(danger || pressure || beaten || faceoffs || heavy!=null))continue;
                string unit=Brigade418.Title(i),action=power?"pp":"pk";
                string cause=power ? creation?"мало бросков":"нужен завершитель" :
                    danger?"допускаем броски вблизи":beaten?"часто пропускаем":
                    pressure?"много бросков по воротам":faceoffs?"проигрываем точку":"перегрузка";
                string body=unit+" · "+group.Scheme+". Матчей с выходом бригады — "+used.Length+
                    ", время "+MatchPlayer.Clock(seconds)+". "+(power?"Наши броски в створ — ":"Броски в створ наших ворот — ")+
                    shots+(power?", забито голов — ":", пропущено голов — ")+goals+".";
                if(!power)
                {
                    if(close>=0)body+=" Из слота и с пятака — "+close+".";
                    if(draws>0)body+=" В меньшинстве в своей зоне команда выиграла "+wins+" из "+draws+" вбрасываний.";
                    var most=members.OrderByDescending(kill).First();
                    if(kill(most)>0)body+=" "+most.Name+" сыграл в меньшинстве "+MatchPlayer.Clock(kill(most))+" за этот период.";
                }
                var note=new StaffPitch64 {
                    Author=action,Key=power?"power":"kill",Signature=i+"/"+cause,
                    Subject=unit+" · "+cause,Body=body,
                    Severity=power ? shots<=2 || shots>=12 ? 3 : 2 : beaten || danger ? 3 : faceoffs || pressure ? 2 : 1
                };
                // A legal, dressed replacement only. Reports about a second club's
                // players on loan must not reveal that club's ratings or instructions.
                bool drawing=faceoffs && !danger && !beaten;
                bool rest=!power && heavy!=null && !drawing;
                int slot=power ? creation ? (group.Alternate?3:1) : (group.Alternate?2:3) :
                    rest ? Array.IndexOf(members,heavy) : drawing ? 0 : 3;
                string key=power ? creation?"passing":"finishing" : drawing?"faceoff":
                    group.Back(slot)?"shot_block":"stick_check";
                string task=power ? creation?"вести розыгрыш":"завершать атаки" :
                    drawing?"играть на точке":group.Back(slot)?"прикрывать пятак":"встречать соперника выше";
                var old=members[slot];
                var other=groups[i^1];
                var candidate=pool.Where(p=>p.Team==Club && !group.Ids.Contains(p.Id) && p.Position==old.Position &&
                        !p.Relief && p.RehabDays==0 && p.WaiverUntil==0 && p.Profile31!=null && p.Fatigue<65 &&
                        (!rest || kill(p)<kill(old) && p.Fatigue<old.Fatigue))
                    .OrderByDescending(p=>.48*Special62(p,Club,power)+.52*Reading9(Club,p,key)-
                        .10*p.Fatigue+(other.Ids.Contains(p.Id)?-4:0)+
                        .08*members.Where(m=>m!=old && m.Team==Club).Select(m=>BondLevel(Bond(p.Id,m.Id))).DefaultIfEmpty().Average())
                    .ThenBy(p=>p.Id,StringComparer.Ordinal).FirstOrDefault();
                if(candidate!=null)
                {
                    string tradeoff=other.Ids.Contains(candidate.Id)?"Снимите часть нагрузки в другой бригаде.":
                        "Понадобится время на сыгранность.";
                    if(rest)tradeoff=old.Name+" · усталость "+old.Fatigue.ToString("F0")+"/100. Это даст ему передышку.";
                    note.Options.Add(new StaffOption64 { Action=action,PlayerId=candidate.Id,
                        Label=old.Name+" → "+candidate.Name,
                        Detail="Доступно в заявке без доплаты. "+unit+", позиция «"+group.Role(slot)+"». Задача — "+task+
                            ". "+candidate.Profile31.Find(key).Name+" · "+CoachRange9(candidate,key)+". "+tradeoff });
                }
                if(faceoffs && !drawing)
                {
                    var centre=pool.Where(p=>p.Team==Club && !p.Relief && p.WaiverUntil==0 && p.RehabDays==0 &&
                            p.Position=="Нападающий" && p.Profile31!=null && p.Fatigue<55 &&
                            !group.Ids.Contains(p.Id) && p!=candidate && "123".Contains(Map419(p,Club)[1]))
                        .OrderByDescending(p=>Reading9(Club,p,"faceoff")+.20*Special62(p,Club,false)-.10*p.Fatigue)
                        .ThenBy(p=>p.Id,StringComparer.Ordinal).FirstOrDefault();
                    if(centre!=null)
                        note.Options.Add(new StaffOption64 { Action="pk",PlayerId=centre.Id,
                            Label="Вбрасывания · "+members[0].Name+" → "+centre.Name,
                            Detail="Без доплаты. Проверьте сочетание на позиции «"+group.Role(0)+"». "+
                                centre.Name+" · вбрасывания "+CoachRange9(centre,"faceoff")+
                                ". Придётся заново согласовать выход из зоны." });
                }
                string scheme=power ? group.Alternate ? "1–3–1" : "Перегруз" : group.Alternate ? "Квадрат" : "Ромб";
                string effect=power ? group.Alternate ?
                    "Дадим больше бросков с фланга. Потеря на синей линии грозит контратакой." :
                    "Разыграем через борт под бросок. Придётся следить за дальним краем." :
                    group.Alternate ? "Прикроем пятак плотнее. Соперник получит время на синей линии." :
                    "Сыграем выше против разыгрывающего. Важно успевать на края.";
                note.Options.Add(new StaffOption64 { Action=action,Label=unit+" · проверить «"+scheme+"»",
                    Detail="Без доплаты. "+effect+(power && group.TwoBack?" Перераспределите роли второго защитника и нападающего.":"") });
                results.Add(note);
            }
            return results.OrderByDescending(x=>x.Severity).FirstOrDefault();
        }

        StaffPitch64 Rotation64(UnitReview64[] recent,Player[] keepers)
        {
            var starts=recent.Where(x=>x.Starter!=null).ToArray();
            if(starts.Length<2)return null;
            var primary=keepers.Where(p=>p.Team==Club && !p.Relief && p.WaiverUntil==0)
                .OrderByDescending(p=>starts.Count(x=>x.Starter==p.Id)).FirstOrDefault();
            if(primary==null)return null;
            var games=starts.Where(x=>x.Starter==primary.Id && x.Day>=primary.ClubEntryDay).ToArray();
            bool heavy=games.Length>=2 && (primary.Fatigue>=65 ||
                primary.Fatigue>=50 && games.Count(x=>x.Day>=Day-4)>=2);
            var spare=keepers.FirstOrDefault(p=>p!=primary && p.Team==Club && p.WaiverUntil==0 &&
                p.RehabDays==0 && !p.Relief && p.Fatigue<50 && p.Fatigue<=primary.Fatigue);
            int min=StaffValue(3,Club)>=80 ? 4 : 5;
            bool idle=spare!=null && games.Length>=min && starts.Count(x=>x.Day>=spare.ClubEntryDay &&
                x.Work.Any(w=>w.Id==spare.Id && w.Net==0))>=min;
            if(!heavy && !idle || spare!=null && NextStartingGoalie==spare.Id)return null;
            int time=starts.Sum(x=>x.Work.Where(w=>w.Id==primary.Id).Sum(w=>w.Net));
            var note=new StaffPitch64 {
                Author="goalie",Key="rotation",Signature=primary.Id+(heavy?"/fatigue":"/practice"),
                Severity=primary.Fatigue>=65 ? 3 : heavy ? 2 : 1,
                Subject="Ротация в воротах · "+primary.Name,
                Body=primary.Name+" начал "+games.Length+" из "+starts.Length+" последних матчей. В воротах "+
                    MatchPlayer.Clock(time)+", усталость "+primary.Fatigue.ToString("F0")+"/100."+
                    (idle?" "+spare.Name+" оставался в запасе без выхода на лёд. Таких матчей как минимум "+min+".":"")
            };
            if(spare!=null)
                note.Options.Add(new StaffOption64 { Action="goalie",PlayerId=spare.Id,
                    Label="Дать старт · "+spare.Name,Detail="В заявке, усталость "+spare.Fatigue.ToString("F0")+
                        "/100. Без доплаты. Второй номер получит практику, основной отдохнёт один матч." });
            if(primary.Profile31!=null)
                note.Options.Add(new StaffOption64 { Action="training",PlayerId=primary.Id,
                    Label="Пересмотреть подготовку · "+primary.Name,
                    Detail="Без трансферных расходов. Проверьте нагрузку, временно отдайте приоритет восстановлению. На отработку техники останется меньше времени." });
            return note.Options.Count>0 ? note : null;
        }
    }
}
