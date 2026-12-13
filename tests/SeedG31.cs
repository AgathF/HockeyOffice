using System;
using System.IO;
using System.Linq;
using HockeyOffice;

// Compile this same probe against both tags. All input careers are disposable.
internal static class SeedG31
{
    static void Develop(Career c)
    {
        c.DelegateDepth = true;
        var p = c.Players.First(x => x.Team == c.Club && x.Position == "Нападающий");
        p.TrainingFocus = 2;
        p.PracticeProgress = 23.875;
        p.Attributes[2] = 87;
        p.FaceoffRating = 83;
        p.MuscleChangeKg = 0.125;
        p.Rhythm = 57.125;
        p.Morale = 62;
        p.Fatigue = 34.375;
        c.Reports.Add(new Report { PlayerId = c.Players.First(x => x.Team == 3).Id,
            Author = "Штаб", Span = 4, ReadyDay = c.Day, FinalTerms = "Сохранённые условия" });
    }

    public static void Main(string[] args)
    {
        var root = Directory.CreateDirectory(args[0]).FullName;
        if (args.Length == 1)
        {
            var c = Career.New(0,42191);
            c.DelegateDepth = true;
            while(c.Day < 44) c.Advance();
            Develop(c);
            Saves.Write(c,Path.Combine(root,"solo.xml"));
            var live = Career.New(1,42191);
            var match = live.CreateMatch(1,0,new int[2],new Player[2],true,8115);
            if (!live.PlayPeriod(match)) throw new Exception("live");
            Saves.Write(live,Path.Combine(root,"live.xml"));
            using(var s=Session.Create(Path.Combine(root,"coop.hcoop"),2,false,CoopChecks.People(2),42191))
            {
                var a=s.Enter(0,"6100");
                var b=s.Enter(1,"6101");
                var target=s.Model.Players.First(x=>x.Team==3 && !x.Known && !x.InSystem && !x.Retired);
                CoopChecks.Send(s,b,CoopChecks.Act(s,b,"scout",target.Id,0));
                CoopChecks.Step(s,a,30);
                CoopChecks.Step(s,a,11);
                Develop(s.Model);
                CoopChecks.Send(s,b,CoopChecks.Act(s,b,"ready"));
            }
        }
        foreach(string name in new[]{"solo.xml","live.xml","coop.hcoop"})
        {
            var path=Path.Combine(root,name);
            var game=Saves.Read(path);
            Console.WriteLine("{0}: day={1}, games={2}, roster={3}, farm={4}, ind={5}, youth={6}, sheets={7}, reports={8}",
                name, game.Day, game.Games.Count, game.Players.Count, game.Farm.Count, game.Independent41.Count,
                game.Youth41.Count, game.OfficialSheets.Count,game.Reports.Count);
            var prefix=Path.Combine(root,(args.Length==1?"old-":args[1]+"-")+name);
            Saves.Write(game,prefix+".read");
            game.Advance();
            Saves.Write(game,prefix+".day");
            Console.WriteLine("day={0}, games={1}, sheets={2}, impact={3}", game.Day,game.Games.Count,
                game.OfficialSheets.Count, Wire.Hash(Convert.ToBase64String(game.CurrentImpact.Pack())));
        }
    }
}
