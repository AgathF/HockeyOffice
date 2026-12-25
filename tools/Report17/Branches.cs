using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Text;
using System.Reflection;
using System.Collections.Generic;
using System.Security.Cryptography;
using HockeyOffice;
using static Acceptance17.Read17;

namespace Acceptance17
{
    // Private throwaway copies only. Never called by the career controller.
    static class Branches
    {
        static string root,slots;
        static StreamWriter log;
        static void Check(bool ok,string s){if(!ok)throw new InvalidDataException(s);}
        static void Set(object o,string k,object v)=>o.GetType().GetField(k,
            BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).SetValue(o,v);
        static void Row(params object[] v)=>log.WriteLine(string.Join(";",v.Select(x=>
            (Convert.ToString(x)??"").Replace(';',',').Replace('\n',' ').Replace('\r',' '))));
        static Career Read(int day)
        {
            var c=Saves.Read(Path.Combine(slots,"K1-"+day+"-flow","input.xml"));
            Check(c.Club==0 && c.Room==null && c.Day==day && c.BargainingSeed==42191,"sealed control");
            Call(c,"OpenPlans17");
            return c;
        }
        static OfficePlan62 Office(Career c,int t)=>c.Offices62.Single(x=>x.Team==t);
        static StaffContract Head(Career c,int t)=>c.StaffDeals.SingleOrDefault(x=>x.Club==t && x.Role==0);
        static string Finger(Career c,int t)
        {
            string f(object o)=>string.Join("|",o.GetType().GetFields(BindingFlags.Instance|BindingFlags.Public)
                .Where(x=>x.FieldType.IsPrimitive||x.FieldType.IsEnum||x.FieldType==typeof(string))
                .OrderBy(x=>x.Name,StringComparer.Ordinal).Select(x=>x.Name+"="+x.GetValue(o)));
            var p=Office(c,t);
            var text=string.Join("\n",new[]{c.Day+" "+Cash17(c,t)+" "+c.Accounts[t].Journal.Count,f(p),f(p.Manager)}
                .Concat(BoardState(p).Select(f)).Concat(c.StaffDeals.Where(x=>x.Club==t).Select(f))
                .Concat(c.AgentOffers.Where(x=>x.Club==t).Select(f))
                .Concat(c.Transactions41.Where(x=>x.Buyer==t || x.Seller==t).Select(f)));
            using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-","");
        }
        static Career Copy(Career c,int t,string key)
        {
            var file=Path.Combine(root,key+".xml");var before=Finger(c,t);
            Saves.Write(c,file);
            var x=Saves.Read(file);
            Check(Finger(x,t)==before && Finger(c,t)==before,key+" roundtrip");
            return x;
        }
        static void Compare(string test,int t,Career c,Career copy)
        {
            var a=Finger(c,t);var b=Finger(copy,t);
            Row("compare",test,t,a,b,a==b);
            Check(a==b,test+" continuation");
        }
        static void Input(Career c,int t,Direction62 course,int target,int cup)
        {
            var a=Office(c,t);var b=a.Board17;
            Check(b.Late,"legacy case");
            // Hypothetical objective, supplied before any synthetic outcome.
            b.Late=false;b.Fixed=c.Day;b.Target=target;b.Cup=cup;b.Original=course;
            b.Goal=course.ToString();a.Course=a.Pending=course;
            Call(c,"Changed62",t);
        }
        static string Needs(Career c,int t)
        {
            var n=Get(Call(c,"SnapshotFor62",t),"Needs");
            return Get(n,"Main")+"/"+string.Join("|",((double[])Get(n,"Gap")).Select(x=>x.ToString("0.00")));
        }
        static void Staff(string mode)
        {
            var c=Read(120);int t=mode=="human"?0:4;
            int target=mode=="youth"?17:3;
            int rank=mode=="rank"?2:mode=="severe" || mode=="cash" || t==0?21:10;
            Input(c,t,mode=="youth"?Direction62.Youth:Direction62.Cup,target,target==3?4:0);
            var recent=c.Games.Where(m=>m.Day<=c.Day && m.Stage==1 && m.MatchPoints!=null && (m.Home==t||m.Visitors==t))
                .Reverse().Take(12).ToArray();
            Check(recent.Length==12,"form");
            // Historical matches are archived separately. Keep real scores for the save/reload pair.
            int losses=rank==21?recent.TakeWhile(m=>m.Score[m.Home==t?0:1]<m.Score[m.Home==t?1:0]).Count():5;
            if(rank!=21)for(int i=0;i<12;i++){
                var m=recent[i];bool home=(m.Home==t)==(i>=losses);
                m.Score=home?new[]{3,1}:new[]{1,3};m.MatchPoints=home?new[]{2,0}:new[]{0,2};m.Forfeit=false;
            }
            void Review(Career g,string phase,int games,int earned)
            {
                var a=Office(g,t);var b=a.Board17;var s=Call(g,"SnapshotFor62",t);
                Set(s,"Rank",rank);Set(s,"Target",target);Set(s,"Games",games);Set(s,"Points",32+earned);
                Set(s,"Injured",mode=="injury"?4:0);Set(s,"Shallow",0);
                if(mode=="cash"){Set(s,"Low",0.0);Set(Get(s,"Cash17"),"Danger",true);}
                var old=Head(g,t);var style=Call(g,"ClubStyle",t);var need=Needs(g,t);
                long before=Cash17(g,t);int n=g.Accounts[t].Journal.Count;
                int exit=(int)Call(g,"Severance62",old);int seq=b.Sequence;
                bool changed=(bool)Call(g,"HeadReview62",s,true);
                var after=Head(g,t);
                long cost=before-Cash17(g,t);
                var entries=g.Accounts[t].Journal.Skip(n).Where(x=>x.StaffCost!=0).ToArray();
                var discussion=a.History17.FirstOrDefault(x=>x.Number>seq);
                Row("staff",mode,phase,t,g.Day,target,rank,games,earned,losses,Get(s,"Injured"),a.Course,
                    discussion?.Coach,b.Decision,a.Warnings,b.ReviewDue,b.DueGames,b.Required,changed,old?.Name,after?.Name,
                    exit,after?.Salary,cost,entries.Length,style,Call(g,"ClubStyle",t),need,Needs(g,t),discussion?.Reason);
                Check(changed== (old?.Name!=after?.Name),"actual hire");
                if(changed)Check(entries.Length==1 && cost==(after.Salary+exit)*1000000L && entries.Sum(x=>x.StaffCost)==cost,"cost");
                else Check(entries.Length==0 && cost==0,"unexpected payment");
                if(t==0||mode=="cash"||phase=="repeat"||phase=="early")Check(!changed,phase);
                if(phase=="repeat"||phase=="early")Check(b.Sequence==seq,"duplicate discussion");
            }
            Review(c,"initial",32,0);
            var board=Office(c,t).Board17;
            if(board.DueGames<=32)return;
            int due=board.ReviewDue,more=board.DueGames-32;
            var reload=mode=="severe"?Copy(c,t,"warning"):null;
            void Continue(Career g,bool good)
            {
                var dates=Items(Call(g,"Fixtures7",t,g.SeasonYear)).Where(x=>(int)Get(x,"Day")>g.Day &&
                    ((int)Get(x,"Home")==t || (int)Get(x,"Away")==t)).OrderBy(x=>(int)Get(x,"Day")).Take(more).ToArray();
                Check(dates.Length==more && (int)Get(dates.Last(),"Day")==due,"due date");
                for(int i=0;i<more;i++){
                    var x=dates[i];g.Day=(int)Get(x,"Day");
                    int rival=(int)Get(x,"Home")+(int)Get(x,"Away")-t;
                    g.Games.Add(new PeriodGame{Day=g.Day,Home=t,Away=rival,Stage=1,Period=3,
                        Score=good?new[]{3,1}:new[]{1,3},MatchPoints=good?new[]{2,0}:new[]{0,2}});
                    if(i==more-2)Review(g,"early",32+i+1,good?2*(i+1):0);
                }
                Review(g,good?"recovered":"decline",32+more,good?2*more:0);
                Review(g,"repeat",32+more,good?2*more:0);
            }
            if(reload!=null){
                Continue(Copy(c,t,"recovery"),true);
                Continue(reload,false);
            }
            Continue(c,false);
            if(reload!=null)Compare("warning",t,c,reload);
        }
        static Player Offer(Career c,int t)
        {
            var p=c.Players.Where(x=>x.Team<0 && !x.Retired && !x.Relief && !x.InSystem && !x.JuniorRights &&
                x.Position!="Вратарь" && (int)Call(x,"AgeIn",c.SeasonYear)>=29 && !c.AgentOffers.Any(y=>y.PlayerId==x.Id))
                .OrderBy(x=>x.Id,StringComparer.Ordinal).First();
            c.AgentOffers.Add(new AgentOffer{PlayerId=p.Id,Club=t,Wage=18,Years=1,Role=0,Due=c.Day+1,Automatic41=true});
            return p;
        }
        static void Post(string mode)
        {
            var c=Read(150);int t=4;
            int cup=mode=="modest"?1:4,achieved=mode=="success"?4:1;
            var a=Office(c,t);var b=a.Board17;
            if(mode!="legacy")Input(c,t,Direction62.Cup,3,cup);
            if(mode=="twice"){b.PreviousBet="Cup";b.Failures=1;}
            if(mode!="legacy"){
                var p=c.Players.First(x=>x.Team==t && !x.InSystem && !x.Retired && x.Position=="Нападающий");
                var injuries=c.Players.Where(x=>x.Team==t && x!=p && x.Position==p.Position).ToDictionary(x=>x,x=>x.ReturnDay);
                if(mode=="emergency")foreach(var item in injuries)item.Key.ReturnDay=c.Day+16;
                string intent=(string)Call(c,"Purpose17",t,p,36,24);
                foreach(var item in injuries)item.Key.ReturnDay=item.Value;
                var d=new Decision41{Id="test-only",Kind="переход",Day=c.Day,Player=p.Id,Buyer=t,Seller=-1,
                    Wage=36,Fee=24,CashBefore=24000000,PayrollAfter=36000000,End=c.SeasonYear+1};
                Set(d,"Plan17","Cup");Set(d,"Intent17",intent);
                Call(c,"Deal17",d,p);
                Check(b.Additions.Single().Purpose==(mode=="emergency"?"замена":"усиление"),"purpose");
            }
            var copy=mode=="early"?Copy(c,t,"beforeCup"):null;
            void End(Career g){
                var op=Office(g,t);var goal=op.Board17;var before=goal.Cup;
                g.Day=246;Call(g,"Changed62",t);
                if(goal.Additions.Count>0){
                    var h=goal.Additions.Single();h.Starts=11;h.Available=12;h.Minutes=150;
                }
                var bid=Offer(g,t);var s=Call(g,"SnapshotFor62",t);
                Set(s,"Rank",3);Set(s,"Games",68);Set(s,"Injured",mode=="injury"||mode=="twice"?3:0);
                Set(s,"Target",3);
                var old=op.Course;var money=Cash17(g,t);
                int seq=goal.Sequence;
                Call(g,"FinishSeason17",s,achieved,1,2);
                bool present=g.AgentOffers.Any(x=>x.PlayerId==bid.Id && x.Club==t);
                var list=op.History17.Where(x=>x.Number>seq).ToArray();
                var fingerprint=Finger(g,t);
                Call(g,"FinishSeason17",s,achieved,1,2);
                Check(Finger(g,t)==fingerprint && goal.Cup==before,"same outcome counted twice");
                Row("post",mode,t,goal.Fixed,goal.Target,before,goal.Additions.FirstOrDefault()?.Purpose,achieved,old,
                    op.Course,goal.CutRentals,goal.Failures,goal.Decision,goal.ReviewDue,bid.Id,present,money-Cash17(g,t),
                    string.Join("|",list.Select(x=>x.Trigger)),goal.Outcome);
            }
            End(c);
            if(copy!=null){End(copy);Compare("reinforcement",t,c,copy);}
        }
        static void Style()
        {
            var c=Read(120);int t=4;
            int old=(int)Call(c,"ClubStyle",t);var need=Needs(c,t);var plan=Office(c,t).Course;
            long money=Cash17(c,t);
            var alternatives=Items(Get(c,"PeopleMarket")).Where(x=>(int)Get(x,"Role")==0 &&
                (int)Call(c,"Preferred41",x)!=old && Call(c,"StaffAvailability232",t,x,null)==null &&
                (Get(x,"Origin")==null || (string)Call(c,"MarketOrigin",x)=="Свободен"))
                .OrderBy(x=>(string)Get(x,"Name"),StringComparer.Ordinal).ToArray();
            foreach(var p in alternatives){
                var s=Call(c,"SnapshotFor62",t);
                int cost=(int)Call(c,"Request23",p,null)+(int)Call(c,"Fee23",p,null,t)+(int)Call(c,"Severance62",Head(c,t));
                if(!(bool)Call(c,"CanPayStaff62",s,cost)||!(bool)Call(c,"Appoint62",s,p))continue;
                Row("style",t,old,Call(c,"ClubStyle",t),plan,Office(c,t).Course,need,Needs(c,t),money-Cash17(c,t),Head(c,t).Name);
                Check(plan==Office(c,t).Course && old!=(int)Call(c,"ClubStyle",t) && need!=Needs(c,t),"style comparison");
                return;
            }
            throw new InvalidDataException("alternative style");
        }
        static void Risk()
        {
            var c=Read(120);int t=4,normal=c.Cash[t],day=c.Day;var a=Office(c,t);
            var p=Offer(c,t);
            void Step(string mode,int offset,bool shock)
            {
                c.Cash[t]=shock?0:normal;c.Day=day+offset;Call(c,"Changed62",t);
                var initial=a.Course;var before=a.Board17.Sequence;
                Call(c,"CheckCash17",t);var s=Call(c,"SnapshotFor62",t);
                Row("risk",mode,t,c.Day,initial,a.Course,a.Board17.Crisis,a.Board17.SafeFrom,
                    Get(Get(s,"Cash17"),"Low"),Call(c,"Room17",s,p,18,0),c.AgentOffers.Any(x=>x.PlayerId==p.Id),
                    c.Accounts[t].Transport,c.Accounts[t].CampMode,Head(c,t)?.Name,
                    string.Join("|",a.History17.Where(x=>x.Number>before).Select(x=>x.Trigger)));
            }
            Step("normal",0,false);Step("shock",0,true);
            for(int i=1;i<=8;i++)Step("cover",i,false);
        }
        static void Season()
        {
            var c=Read(360);int t=4;
            for(int i=0;i<4;i++)c.Advance();
            var other=Copy(c,t,"july31");
            for(int i=0;i<2;i++){
                c.Advance();other.Advance();
                Compare("august"+(i+1),t,c,other);
            }
            Check(Office(c,t).Board17.Fixed==365 && Office(c,t).History17.Count(x=>x.Year==2027 && x.Trigger=="задача")==1,
                "new season");
        }
        static int Main(string[] args)
        {
            try{
                CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
                slots=args[0];root=Directory.CreateDirectory(args[1]).FullName;
                Environment.SetEnvironmentVariable("HOCKEY_HOME",Path.Combine(root,"home"));
                using(log=new StreamWriter(Path.Combine(root,"private.csv"),false,new UTF8Encoding(false)){AutoFlush=true}){
                    foreach(var x in args.Skip(2)){
                        Console.WriteLine(x);
                        if(x=="season")Season();
                        else if(x=="style")Style();
                        else if(x=="risk")Risk();
                        else if(x.StartsWith("cup-"))Post(x.Substring(4));
                        else Staff(x);
                    }
                }
                return 0;
            }catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }
}
