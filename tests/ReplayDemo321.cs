using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Text;
using System.Globalization;
using HockeyOffice;

internal static class ReplayDemo321
{
    static string path;
    static void Picture(PeriodGame g,int frame,string scene,int scale)
    {
        using(var board=new RinkBoard {Game=g,Frame=frame,Mode=0,Size=new Size(680*scale/100,476*scale/100)})
        using(var bitmap=new Bitmap(board.Width,board.Height))
        {
            board.CreateControl();
            board.DrawToBitmap(bitmap,board.ClientRectangle);
            bitmap.Save(Path.Combine(path,scene+"-"+scale+".png"),ImageFormat.Png);
        }
    }

    static void Export(Career c,PeriodGame g,string scenario)
    {
        c.Games.Add(g);
        var b=Projection.Replay(c,Projection.GameId(g));
        c.Games.Remove(g);
        if(b==null || b.Decisions==null || b.ForBoard().Playback321!=g.Playback321)throw new Exception("incomplete replay");
        var json=Wire.Json().Serialize(b);
        string name=scenario+"-"+g.Seed;
        File.WriteAllText(Path.Combine(path,name+".json"),json,new UTF8Encoding(false));
        File.WriteAllLines(Path.Combine(path,name+".txt"),g.Events,Encoding.UTF8);
        using(var w=new StreamWriter(Path.Combine(path,name+"-events.csv"),false,new UTF8Encoding(false)))
        {
            w.WriteLine("order;ms;kind;side;actor;other;receiver;xCm;yCm;home;away;dot;text");
            int order=0;
            foreach(var e in b.Decisions.Log)
                w.WriteLine(string.Join(";",++order,e.Time,e.Kind,e.Side,e.Actor,e.Other,e.Receiver,e.X,e.Y,e.Home,e.Away,e.Dot,
                    (e.Text??"").Replace(';',',')));
        }
        var board=b.ForBoard();
        using(var f=new CoopReplay(b))
        {
            f.Show();
            Application.DoEvents();
            foreach(int width in new[]{700,1000,1250,1500})
            {
                f.ClientSize=new Size(width,Math.Max(500,width*2/3));
                f.Seek.Value=f.Seek.Maximum;
                Application.DoEvents();
                if(f.Board.Width<270 || f.Board.Height<220)throw new Exception("replay layout");
                using(var bitmap=new Bitmap(f.Width,f.Height))
                {
                    f.DrawToBitmap(bitmap,new Rectangle(Point.Empty,f.Size));
                    bitmap.Save(Path.Combine(path,name+"-window-"+width+".png"));
                }
            }
            f.Close();
        }
        foreach(int scale in new[]{100,125,150})
        {
            if(g.Shootout)
            {
                Picture(board,board.Playback321-1,"series",scale);
                Picture(board,board.FrameCount,"first",scale);
                var stop=g.Rules.Calls.First(e=>e.Kind=="stop" && e.Text.Contains("проброс"));
                Picture(board,(stop.Time-1)/5000,"icing",scale);
                Picture(board,(stop.Time-1)/5000+1,"draw",scale);
            }
            if(scenario=="penalty")
                Picture(board,g.Rules.Attempts.First(a=>!a.Series).Time/5-1,"penalty",scale);
        }
        Console.WriteLine("PASS "+name+" frames="+board.FrameCount+" attempts="+g.Rules.Attempts.Count+" final="+string.Join(":",g.Score));
    }

    static void Pair(Career c)
    {
        const int count=4000;
        using(var w=new StreamWriter(Path.Combine(path,"pairs.csv"),false,new UTF8Encoding(false)))
        {
            int previous=0;
            w.WriteLine("skill;level;trials;validShots;wins;possession;goals;saves;read;back;wing;self;takeaway");
            foreach(string key in new[]{"faceoff","puck_battle","shootout","g_shootout","g_breakaway"})
            foreach(int value in new[]{50,90})
            {
                var g=Series321.Match(c,0);
                g.Rules=new State321();
                var u=new[]{0,1}.Select(side=>g.Squad.Where(p=>p.Side==side&&!p.Goalie&&!p.Defender).Take(3)
                    .Concat(g.Squad.Where(p=>p.Side==side&&p.Defender&&!p.Goalie).Take(2)).ToArray()).ToArray();
                foreach(var p in u.SelectMany(row=>row)){p.FaceoffRating=70;p.Battle321=70;}
                var shooter=u[0][0];
                var goalie=g.Squad.First(p=>p.Side==1&&p.Goalie);
                if(key=="faceoff") { u[0][1].FaceoffRating=u[0][2].FaceoffRating=35; shooter.FaceoffRating=value; }
                if(key=="puck_battle")u[0][4].Battle321=value;
                if(key=="shootout")shooter.Duel321=value;
                if(key=="g_shootout")goalie.Duel321=value;
                if(key=="g_breakaway")goalie.Read321=value;
                int back=0,wing=0,self=0,takeaway=0;
                int valid=0,wins=0,possession=0,goals=0,saves=0,read=0;
                for(int i=0;i<count;i++)
                {
                    int seed=71473+i*19;
                    if(key=="faceoff" || key=="puck_battle")
                    {
                        g.Stop321(0,"начало периода",0);
                        g.LegalDraw321(new Random(seed),u);
                        if(g.Owner==0)possession++;
                        var call=g.Rules.Calls.Last();
                        if(call.Text.Contains("назад"))back++;
                        if(call.Text.Contains("фланг"))wing++;
                        if(call.Text.Contains("себе"))self++;
                        if(call.Text.Contains("перехват"))takeaway++;
                        if(g.Rules.Calls.Last().Side==0)wins++;
                        g.Rules.Calls.Clear();g.Events.Clear();
                    }
                    else
                    {
                        var a=PeriodGame.Try321(new Random(seed),shooter,goalie,0,1,key!="g_breakaway",0,false);
                        if(a.Voided)continue;
                        valid++;
                        if(a.Goal)goals++;
                        if(a.Result=="сейв")saves++;
                        if(a.Reply!="выкат навстречу")read++;
                    }
                }
                int effect=key=="faceoff"?wins:key=="puck_battle"?possession:key=="shootout"?goals:saves;
                if(value==90 && effect<=previous)throw new Exception("paired skill check "+key);
                if(key=="faceoff" || key=="puck_battle")
                    if(back+wing+self+takeaway!=count)throw new Exception("draw direction");
                previous=effect;
                w.WriteLine(string.Join(";",key,value,count,valid,wins,possession,goals,saves,read,back,wing,self,takeaway));
            }
        }
    }
    [STAThread]
    public static void Main(string[] args)
    {
        if(args.Length>0 && args[0]=="--show")
        {
            var data=Wire.Json().Deserialize<BroadcastData>(File.ReadAllText(args[1]));
            using(var f=new CoopReplay(data))
            {
                if(args.Length>2)f.Seek.Value=Math.Min(f.Seek.Maximum,int.Parse(args[2]));
                Application.Run(f);
            }
            return;
        }
        path=Directory.CreateDirectory(args[0]).FullName;
        var c=Career.New(0,42191);
        Pair(c);
        bool series=false,penalty=false,playoff=false;
        for(int i=0;i<240 && !(series&&penalty&&playoff);i++)
        {
            var g=Series321.Match(c,i);
            while(g.NextPeriod()) {}
            if(!series && g.Shootout && g.Rules.Attempts.Count(a=>a.Series && !a.Voided)>6 &&
                g.Rules.Calls.Any(e=>e.Kind=="stop" && e.Text.Contains("проброс")))
            {Export(c,g,"shootout");series=true;}
            else if(!penalty && g.Rules.Attempts.Any(a=>!a.Series) && !g.Shootout)
            {Export(c,g,"penalty");penalty=true;}
            else if(!playoff && g.Stage==2 && g.OvertimeSeconds>0)
            {Export(c,g,"playoff");playoff=true;}
        }
        if(!(series&&penalty&&playoff))throw new Exception("No example");
    }
}
