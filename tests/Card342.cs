using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using HockeyOffice;

// Local, offline projection and WinForms check. No real save, season, or session.
internal static class Card342
{
    static void Check(bool ok,string reason)
    {
        if(!ok)throw new InvalidOperationException(reason);
    }

    static Player Example(bool goalie,bool peer)
    {
        var points=Skills31.For(goalie).Select(d=>(byte)(65+((peer?9:5)*d.Index)%22)).ToArray();
        if(!goalie)
        {
            foreach(var d in Skills31.Skaters)
            {
                if(d.Key=="speed")points[d.Index]=(byte)(peer?92:71);
                if(d.Key=="acceleration")points[d.Index]=(byte)(peer?73:91);
                if(d.Key=="agility")points[d.Index]=(byte)(peer?75:78);
            }
        }
        var v=new PlayerProfileV1{Kind=goalie?"G":"S",Schema=2,Points=points,Map=goalie?"?????3":"3?1???",
            Aggression342=peer?30:62,Decisiveness342=peer?55:64,Communication342=0};
        return new Player { Id=peer?"sample-b":"sample-a",Name=peer?"Пример Б":"Пример А",
            Position=goalie?"Вратарь":"Нападающий",Team=peer?1:0,Profile31=v,
            Overall=(Skills341.Role(goalie?"G":"F").Score(points)+50)/100,Ceiling=95,
            BirthYear=2000,Attributes=new[]{76,71,77,76,71,74} };
    }

    static void Show(Career game,Player a,Player b,string path)
    {
        var list=new[]{a,b};
        var rows=list.Select(p=>{ var r=Office.Summary31(p); r.Age=p.AgeIn(game.SeasonYear);return r; }).ToArray();
        using(var f=new SkillWindow31(rows[0],x=>{}))
        {
            f.Opacity=0;
            f.Home=game.Club;
            f.StateLine=id=>game.ConditionV2(list.Single(p=>p.Id==id));
            f.Populate(rows,list.Select(game.View31));f.Show();Application.DoEvents();
            var sheet=f.Controls.OfType<TabControl>().Single().TabPages[0].Controls.OfType<ProfileSheetV2>().Single();
            string key="Ключевой навык · ";
            bool goalie=a.Position=="Вратарь";
            string kind=goalie?"Goalie":"Skater";
            Check(f.FocusChoice.Items.Count==(goalie?21:29),"training picker");
            string before=sheet.AccessibleDescription;
            f.Role.SelectedIndex=f.Role.Items.Count-1;
            Check(before!=sheet.AccessibleDescription && sheet.AccessibleDescription.Split(new[]{key},StringSplitOptions.None).Length==4,"role highlights");
            if(!goalie)f.Role.SelectedIndex=f.Role.Items.IndexOf("Прессинг");
            Check(sheet.AccessibleDescription.Contains("Особенности") &&
                sheet.AccessibleDescription.Contains("Катание · среднее")!=goalie,"traits and skating summary");
            if(path!=null)ScoutingV2Smoke.Capture(f,Path.Combine(path,kind+"342.png"));
            f.Compare(b.Id);
            Check(f.Detail.Columns[3].Text==b.Name && f.Detail.Items.Count==Skills31.For(goalie).Length+
                Skills31.Roles.Count(role=>role.Goalie==goalie),"comparison size");
            if(path!=null)ScoutingV2Smoke.Capture(f,Path.Combine(path,kind+"Comparison342.png"));
            f.ClientSize=new Size(810,640);Application.DoEvents();
            Check(sheet.AutoScroll && sheet.AutoScrollMinSize.Height>0,"narrow scrollable layout");
            f.Close();
        }
    }

    [STAThread] public static int Main(string[] args)
    {
        try
        {
            Application.EnableVisualStyles();
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            string path=args.Length==0?null:Directory.CreateDirectory(args[0]).FullName;
            // Optional host-only visual probe. Use an isolated disposable game
            // directory, with no simulation or edits to the real player's saves.
            if(args.Length>=4)
            {
                string home=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"ho-card-"+Guid.NewGuid().ToString("N"))).FullName;
                Environment.SetEnvironmentVariable("HOCKEY_HOME",home);
                Environment.SetEnvironmentVariable("HOCKEY_OPENING31",null);
                OpeningSkills341.Require();
                int team=int.Parse(args[1]);
                string Slot(int index) => Path.Combine(home,"club-"+index+".xml");
                Saves.Write(Career.NewOffice31(team,42191,solo73:true),Slot(team));
                using(var office=new Office(Slot))
                    office.CapturePair342(path,args[2],args[3],args.Length>=5?args[4]:"Меньшинство");
                return 0;
            }
            foreach(bool goalie in new[]{false,true})
            {
                var game=new Career{Club=0,Day=1};
                var a=Example(goalie,false);var b=Example(goalie,true);
                var groups=goalie?SkillGuideV2.Net:SkillGuideV2.Field;
                Check(groups.Select(g=>g.Length).SequenceEqual(goalie?new[]{11,4,5}:new[]{10,9,9}),"column sizes");
                var own=game.View31(a);
                Check(own.Skills.Count==(goalie?20:28) && a.Profile31.Keys.All(d=>own.Skills[d.Key]==a.Profile31.Points[d.Index].ToString()),"own skills");
                Check(a.Profile31.Keys.All(d=>SkillGuideV2.Hint(d).Length>12),"complete key descriptions");
                Check(game.Skill(a,0)=="76" && (own.Traits342==null)==goalie,"staff display");
                var unseen=game.View31(b);
                Check(unseen.Traits342==null && unseen.Focus==null && unseen.Skills.All(x=>{
                    var band=SkillGuideV2.Band(x.Value);int mark=b.Profile31.Mark(x.Key);
                    return band!=null && band[0]<band[1] && mark>=band[0] && mark<=band[1];
                }),"public bands without observations");
                Check(Enumerable.Range(97,3).All(n=>ScoutSlice31.Bottom36(n,2)==97 &&
                    ScoutSlice31.Top36(ScoutSlice31.Bottom36(n,2),2)==99),"no singleton at 99");
                string json=Wire.Json().Serialize(unseen);
                Check(!new[]{"Origin341","Aggression342","Communication342","Ceiling","PriorMask","Points"}.Any(json.Contains),"private detail not serialized");
                game.Club=1;
                if(!goalie)Check(SkillGuideV2.Skating(own)=="80" && SkillGuideV2.Skating(game.View31(b))=="80" &&
                    SkillGuideV2.Skating(game.View31(a)).Contains("–"),"summary follows permissions");
                game.Club=0;
                var scan=ScoutSlice31.Make(b,game.Day,game.Club,4);
                game.Reports.Add(new Report{PlayerId=b.Id,ReadyDay=1,Scan31=scan,Author="Скаут",Span=4});
                var report=game.View31(b);
                Check(report.Skills.Values.All(x=>x.Contains("–")) && (report.Traits342==null)==goalie,"scout intervals");
                b.Profile31.Aggression342=80;b.Profile31.Communication342=85;b.Profile31.Points[0]=99;
                var frozen=game.View31(b);
                Check(report.Traits342==frozen.Traits342 && report.Skills.SequenceEqual(frozen.Skills),"frozen scout snapshot");
                Show(game,a,b,path);
                game.Club=2;
                var third=game.View31(b);
                Check(third.Traits342==null && third.Focus==null && third.Observed.Contains("Публичная") &&
                    third.Skills.Values.All(x=>x.Contains("–")) && !third.Skills.SequenceEqual(report.Skills),
                    "a report belongs only to the viewing club");
            }
            Console.WriteLine("PASS 28/20, visible ranges, frozen traits, role change, comparison, layout");
            return 0;
        }
        catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
}

namespace HockeyOffice
{
    internal partial class Office
    {
        internal void CapturePair342(string path,string first,string second,string role)
        {
            var a=game.FindPro(first);var b=game.FindPro(second);
            if(a==null || b==null || !a.Detailed341 || !b.Detailed341 || a.Position!=b.Position ||
                a.Team!=game.Club || b.Team!=game.Club || game.Day!=0)throw new InvalidDataException("Opening pair");
            Action refresh;
            using(var f=DetailWindow342(a,out refresh))
            {
                f.Opacity=0;
                f.ClientSize=new Size(1300,940);
                f.Role.SelectedIndex=f.Role.Items.IndexOf(role);
                if(f.Role.SelectedIndex<0)throw new InvalidDataException("Role");
                f.Show();Application.DoEvents();
                ScoutingV2Smoke.Capture(f,Path.Combine(path,"Card-"+first+".png"));
                f.Compare(second);
                if(f.Detail.Columns[3].Text!=b.Name)throw new InvalidDataException("No comparison");
                ScoutingV2Smoke.Capture(f,Path.Combine(path,"Compare-"+first+"-"+second+".png"));
                f.Close();
                Console.WriteLine("PASS {0}, {1} {2}, {3} {4}",game.DateOf(game.Day),a.Name,a.Overall,b.Name,b.Overall);
            }
        }
    }
}
