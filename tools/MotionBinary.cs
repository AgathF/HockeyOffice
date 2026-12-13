using System;
using System.IO;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;
using System.Xml.Serialization;
using HockeyOffice;

// Compile next to the unpacked game. One isolated process per mode.
internal static class MotionBinary
{
    const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;
    static string Hash(byte[] bytes)
    {
        using (var h=SHA256.Create()) return BitConverter.ToString(h.ComputeHash(bytes)).Replace("-","");
    }

    static string Xml(object data)
    {
        using(var s=new MemoryStream())
        {
            new XmlSerializer(data.GetType()).Serialize(s,data);
            return Hash(s.ToArray());
        }
    }

    [STAThread] public static void Main(string[] args)
    {
        var career=(Career)typeof(Career).GetMethod("New",BindingFlags.Static|BindingFlags.NonPublic,null,
                            new[]{typeof(int),typeof(int?)},null).Invoke(null,new object[]{0,(int?)42191});
        var game=career.CreateMatch(0,1,new[]{0,1},new Player[2],true,7741);
        var step=typeof(PeriodGame).GetMethod("Step",Instance);
        Type type=typeof(Career).Assembly.GetType("HockeyOffice.RinkBoard",true);
        using(var f=new Form{ShowInTaskbar=false,StartPosition=FormStartPosition.Manual,Location=new Point(-16000,-16000)})
        using(var board=(Control)Activator.CreateInstance(type,true))
        using(var bmp=new Bitmap(680,476))
        {
            bool before=args[0]=="base", smooth=args[0]=="on";
            f.Controls.Add(board);
            board.Size=bmp.Size;
            type.GetField("Mode",Instance).SetValue(board,1);
            if(!before) type.GetProperty("Smooth",Instance).SetValue(board,smooth,null);
            f.Show();
            int moves=0;
            for(int i=0;(bool)step.Invoke(game,new object[]{5,true});i++)
            {
                if(i>1600) throw new InvalidDataException("step limit");
                int k=(int)typeof(PeriodGame).GetProperty("Playback321",Instance).GetValue(game,null)-1;
                if(before)
                {
                    type.GetField("Game",Instance).SetValue(board,game);
                    type.GetField("Frame",Instance).SetValue(board,k);
                }
                else
                {
                    type.GetMethod("ShowFrame",Instance).Invoke(board,new object[]{game,k,1000,0.0});
                    if((bool)type.GetProperty("InMotion",Instance).GetValue(board,null)) moves++;
                }
                board.DrawToBitmap(bmp,board.ClientRectangle);
            }
            if(smooth!=(moves>0)) throw new Exception("smoothing mismatch");
            Console.Error.WriteLine(args[0]+" transitions="+moves);
            f.Close();
        }
        if(args.Length>1 && args[0]=="on") MotionClip.Save(game,414,args[1]);
        byte[] bytes=game.PositionFrames;
        Console.WriteLine("score="+string.Join(":",game.Score)+" frames="+bytes.Length/48+" bytes="+bytes.Length+" events="+game.Events.Count);
        Console.WriteLine("frames="+Hash(bytes));
        Console.WriteLine("events="+Hash(Encoding.UTF8.GetBytes(string.Join("\n",game.Events))));
        Console.WriteLine("squad="+Xml(game.Squad));
        Console.WriteLine("shots="+Xml(game.ShotLog));
        Console.WriteLine("match="+Xml(game));
    }
}