using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
namespace HockeyOffice
{
    static partial class Check
    {
        static void CheckPeriods()
        {
            var c=Career.New(0);int[] styles={c.SystemFor(0),c.SystemFor(1)};
            var starters=new Player[2];
            var game=c.CreateMatch(0,styles,starters,true,813);
            Expect(c.PlayPeriod(game)&&game.Period==1,"opening period");
            string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".xml");
            try{
                Saves.Write(c,path);var loaded=Saves.Read(path);
                c.PlayPeriod(game);loaded.PlayPeriod(loaded.Games.Single());
                Expect(game.Events.SequenceEqual(loaded.Games[0].Events),"resume deterministic second period");
                c.Advance();loaded.Advance();
                Expect(game.Period==3&&c.Games.Count==1&&!c.PlayPeriod(game),"finish once on advance");
                Expect(game.Events.SequenceEqual(loaded.Games[0].Events) && game.Squad.Select(x=>x.IceSeconds).SequenceEqual(loaded.Games[0].Squad.Select(x=>x.IceSeconds)),"auto-finish and restore");
                for(int side=0;side<2;side++){
                    var own=game.Squad.Where(p=>p.Side==side).ToArray();
                    var other=game.Squad.Where(p=>p.Side!=side).ToArray();
                    Expect(own.Sum(p=>p.Goals)==game.Score[side]-(game.Shootout&&game.MatchPoints[side]==2?1:0)&&other.Sum(p=>p.Against)+game.EmptyNetGoals[side]==own.Sum(p=>p.Goals),"goal attribution");
                    Expect(own.Sum(p=>p.Shots)==other.Sum(p=>p.Saves+p.Against)+game.EmptyNetGoals[side],"shots accounted");
                    Expect(own.Sum(p=>p.Minutes)==game.BoxVisits.Where(v=>v.Side==side).Sum(v=>v.Minutes+v.Misconduct),"penalty minutes");
                }
            }finally{if(File.Exists(path))File.Delete(path);}
            Expect(HockeyHistory.Rows("ivanov").Where(r=>r[2]=="СКА"&&r[3]=="КХЛ").Sum(r=>int.Parse(r[5]))==39,"Ivanov archive");
            var before=c.Profile(0,styles[0],null);
            foreach(var p in c.Players.Where(p=>p.Team==0))p.TrustCoach+=20;
            Expect(c.Profile(0,styles[0],null).Attack>before.Attack,"coach trust changes execution");
            using(var list=new SortableTable()){
                list.View=View.Details;list.Columns.Add("Амплуа");list.Columns.Add("Ур.");list.CreateControl();
                foreach(var v in new[]{new[]{"Нападающий","100"},new[]{"Вратарь","8"},new[]{"Защитник","79"}})list.Items.Add(new ListViewItem(v));
                var handle=list.Handle;list.SortColumn(0);Expect(list.Items[0].Text=="Вратарь","position order");
                list.SortColumn(0);Expect(list.Items[0].Text=="Нападающий"&&list.Columns[0].Text.EndsWith("▼"),"descending");
                list.SortColumn(1);Expect(list.Items[0].SubItems[1].Text=="8"&&list.Columns[0].Text=="Амплуа","numeric column");
            }
            if(Environment.GetEnvironmentVariable("HOCKEY_SAMPLE")=="1")SampleMatches();
        }
        static void SampleMatches()
        {
            var c=Career.New(0);var styles=new[]{c.SystemFor(0),c.SystemFor(1)};var keepers=new Player[2];
            int n=20000,seven=0,eight=0,hg=0,ag=0,changes=0;
            var random=new Random(20260801);
            var template=c.CreateMatch(0,styles,keepers,true,0);
            for(int i=0;i<n;i++){
                var m=c.CreateMatch(0,styles,keepers,true,random.Next());
                while(m.NextPeriod()){}
                int h=m.Regulation[0],a=m.Regulation[1];hg+=h;ag+=a;
                if(Math.Min(h,a)==1){if(Math.Max(h,a)==7)seven++;if(Math.Max(h,a)==8)eight++;}
                if(m.Squad.Count(p=>p.Played&&p.Goalie)>2)changes++;
            }
            Console.WriteLine("N={0} rates={1:F4}:{2:F4} goals={3}:{4} 7-1={5} 8-1={6} switches={7}",n,template.Rates[0],template.Rates[1],hg,ag,seven,eight,changes);
        }
    }
}
