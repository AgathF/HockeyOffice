using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    // Only persisted in the owning inbox. The guest never receives this object.
    public sealed class StaffThread64
    {
        public string Key, Author, Signature, LastResult;
        public int Until, WaitUntil, Severity, LastSent, Deferred, Reviewed, GateDay;
        public long InitialCash;
    }

    internal sealed class StaffOption64
    {
        public string Label, Detail, PlayerId, Action;
        public bool Scout, Own;
        public int Years;
    }
    internal sealed class StaffPitch64
    {
        public string Author, Key, Subject, Body, Signature, From;
        public int Severity, GateDay;
        public List<StaffOption64> Options=new List<StaffOption64>();
    }

    internal sealed partial class Letter { public bool Staff64; }
    internal sealed partial class Response { public StaffPitch64[] Briefs64; }
    internal sealed partial class Decision231
    {
        internal Answer Brief64(Response response)
        {
            if(!game.CanRead232(Actor))return invalid;
            if(o.Target=="desk")response.Briefs64=game.Pitches64().ToArray();
            else
            {
                var m=game.Inbox.Where((x,i)=>x.Staff64!=null && Projection.LetterKey23(x,i)==o.Target).FirstOrDefault();
                var current=game.CurrentPitch64(m);
                if(current==null)return Answer.No("Обращение утратило актуальность. Проверьте текущие рекомендации штаба.");
                response.Briefs64=new[]{current};
            }
            return Answer.Yes("Консультация. Состав и бюджет не меняются.");
        }
    }

    public partial class Career
    {
        static readonly string[] Authors64={"head","pp","pk","goalie","psych","finance"};
        static readonly string[] Titles64={"Главный тренер","Тренер большинства","Тренер меньшинства","Тренер вратарей","","Финансовый советник"};
        internal string Sender64(string author)
        {
            int role=Array.IndexOf(Authors64,author);
            var d=role<0?null:Post23(Club,role);
            if(d==null || d.Until<=Day)return null;
            return d.Name.StartsWith(StaffCandidate.Roles[role]+" · ",StringComparison.Ordinal)
                ?Titles64[role]+" · "+Hockey.Clubs[Club]:Titles64[role]+" · "+d.Name;
        }

        internal IEnumerable<StaffPitch64> Pitches64()
        {
            var signals=CoachSignals64().Concat(new[]{FinanceSignal64()});
            var seen=new HashSet<string>();
            foreach(var p in signals.Where(x=>x!=null).OrderByDescending(x=>x.Severity))
            {
                p.From=Sender64(p.Author);
                if(p.From==null || p.Options.Count==0 || !seen.Add(p.Key))continue;
                foreach(var option in p.Options)
                {
                    if(string.IsNullOrEmpty(option.PlayerId))continue;
                    var target=ScoutTarget36(option.PlayerId);
                    option.Own=target?.Team==Club;
                    option.Scout=target!=null && !option.Own && !target.Retired && !target.Relief;
                }
                yield return p;
            }
        }

        internal StaffPitch64 CurrentPitch64(ClubMessage m)
        {
            var h=m?.Staff64;
            if(h==null || Day>h.Until || !string.IsNullOrEmpty(m.Resolution) || h.WaitUntil>Day ||
                m.Sender!=Sender64(h.Author))return null;
            return Pitches64().FirstOrDefault(x=>x.Key==h.Key && x.Author==h.Author && x.GateDay==h.GateDay);
        }
        static readonly string[] Answers64={"Поддержать приоритет","Отложить на 7 дней","Отклонить"};
        internal static string[] StaffReplies64(ClubMessage m)=>m.Staff64.Deferred==0?
            Answers64.ToArray():new[]{Answers64[0],Answers64[2]};

        ClubPlan232 StaffAnswer64(ClubMessage m,string choice)
        {
            var h=m.Staff64;
            var fresh=CurrentPitch64(m);
            if(fresh==null || fresh.Signature!=h.Signature && choice==Answers64[0])
                return Denied232("Условия изменились. Обсудите актуальные варианты со штабом.");
            bool wait=choice==Answers64[1],agree=choice==Answers64[0];
            string result=wait?"Штаб вернётся к вопросу "+DateOf(Day+7)+" при сохранении проблемы.":
                agree?"Приоритет подтверждён. Состав, договоры и платежи остаются без изменений.":
                "Отклонено. Повтор возможен только при существенном изменении ситуации.";
            return Plan232(result,()=>{
                m.Seen=true;
                Resolve(m,result);
                h.LastResult=choice+" · "+DateOf(Day);
                h.WaitUntil=Day+(wait?7:agree?28:60);
                if(wait)h.Deferred=1;
                if(!wait && h.Author=="head")
                {
                    var a=Office62(Club);
                    a.Dialogue=Math.Max(-15,Math.Min(15,a.Dialogue+(agree?2:HeadDialogue(Club)>=80?-1:-2)));
                }
            });
        }

        static bool Changed64(StaffThread64 h,StaffPitch64 p)=>
            h.Signature!=p.Signature || p.Severity>h.Severity;
        static int Interval64(string author)=>author=="head"?21:author=="finance"?90:60;
        static string OptionsText64(StaffPitch64 p)=>string.Join("\r\n\r\n",p.Options.Take(3)
            .Select((o,i)=>(i+1)+". "+o.Label+"\r\n"+o.Detail));

        void Update64(ClubMessage m,StaffPitch64 p,bool send)
        {
            var h=m.Staff64;
            if(send)
            {
                m.Day=h.LastSent=Day;
                h.Until=p.GateDay>0?Math.Min(Day+21,p.GateDay):Day+(p.Author=="finance"?21:14);
                h.InitialCash=Money(Club); h.Reviewed=0; h.GateDay=p.GateDay;
                h.WaitUntil=0;
                m.Seen=false;
                m.Resolution=null;
            }
            m.Sender=p.From; m.Subject=p.Subject;
            h.Key=p.Key; h.Author=p.Author; h.Signature=p.Signature; h.Severity=p.Severity;
            // Do not fill the exchange/agent fields of a ClubMessage with unrelated links.
            m.Body=p.Body+"\r\n\r\n"+OptionsText64(p)+"\r\n\r\nАктуально по "+DateOf(h.Until)+
                ". Откройте «Обсудить», чтобы проверить варианты. Решение остаётся за вами."+
                (string.IsNullOrEmpty(h.LastResult)?"":"\r\nРанее · "+h.LastResult);
        }

        internal void StaffMail64()
        {
            if(!Managed(Club))return;
            var chain=Inbox.Where(m=>m.Staff64!=null).ToArray();
            foreach(var m in chain)
            {
                var h=m.Staff64;
                if(h.Author=="finance" && Day>h.Until && h.Reviewed==0)
                {
                    h.Reviewed=Day;
                    m.Body+=GateReview64(h);
                    m.Body+="\r\n\r\nИтог на "+DateOf(Day)+". Касса изменилась на "+StaffMoney86(Money(Club)-h.InitialCash)+
                        " по всем операциям клуба. Эффект одного решения отдельно не измерен.";
                }
                if(!string.IsNullOrEmpty(m.Resolution) && h.Deferred!=1)continue;
                if(m.Sender!=Sender64(h.Author) || Day>h.Until && h.Deferred!=1)
                {
                    m.Resolution=m.Sender!=Sender64(h.Author)?"Сотрудник сменился.":"Срок рекомендации истёк.";
                    h.LastResult=m.Resolution+" "+DateOf(Day); h.Deferred=0;
                }
            }
            bool CanSend(string author)=>!chain.Any(m=>{
                var s=m.Staff64;
                int distance=Day-s.LastSent;
                return distance<10 || s.Author==author && distance<Interval64(author) ||
                       author!="head" && s.Author!="head" && distance<35;
            });
            var active=chain.Where(m=>string.IsNullOrEmpty(m.Resolution) ||
                m.Staff64.Deferred==1 && m.Staff64.WaitUntil<=Day).ToArray();
            if(active.Length==0 && !CanSend("head") && !CanSend("pp") && !CanSend("pk") &&
               !CanSend("goalie") && !CanSend("finance"))return;
            var signals=Pitches64().ToArray();
            foreach(var m in active)
            {
                var h=m.Staff64;
                var current=signals.FirstOrDefault(x=>x.Key==h.Key && x.Author==h.Author && x.GateDay==h.GateDay);
                if(current==null)
                {
                    h.Deferred=0; h.Signature=null;
                    m.Resolution="Вопрос снят. Изменились состав, нагрузка или условия клуба.";
                    h.LastResult=m.Resolution+" "+DateOf(Day);
                }
                else if(h.Deferred==1)
                {
                    h.Deferred=2;
                    // A reminder requested by the manager is not a new unsolicited topic.
                    int last=h.LastSent;
                    Update64(m,current,true); h.LastSent=last;
                }
                else Update64(m,current,false);
            }
            foreach(var p in signals.Where(x=>CanSend(x.Author)).OrderByDescending(x=>x.Severity)
                .ThenBy(x=>x.Author=="head"?0:x.Author=="finance"?2:1))
            {
                var m=chain.FirstOrDefault(x=>x.Staff64.Key==p.Key);
                if(m!=null)
                {
                    var h=m.Staff64;
                    if(string.IsNullOrEmpty(m.Resolution) || h.Deferred==1 || h.WaitUntil>Day || !Changed64(h,p))continue;
                    h.Deferred=0;
                }
                else
                {
                    m=new ClubMessage{Staff64=new StaffThread64()};
                    Inbox.Add(m);
                }
                Update64(m,p,true);
                return;
            }
        }
    }
}
