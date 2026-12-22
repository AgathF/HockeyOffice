using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace HockeyOffice
{
    // Owner-only, explicit offline smoke mode. An existing save can never be exported.
    internal static class OwnerStart11
    {
        static void Check(bool ok,string detail)
        {
            if(!ok)throw new InvalidDataException("RC14 · "+detail);
        }

        internal static void Run()
        {
            var root=Environment.GetEnvironmentVariable("HOCKEY_HOME");
            Check(!string.IsNullOrEmpty(root) && !Directory.Exists(root),"Требуется новый каталог проверки.");
            Directory.CreateDirectory(root);
            bool picked=false, finished=false;
            using(var timer=new Timer{Interval=140})
            {
                timer.Tick+=delegate {
                    var pick=Application.OpenForms.OfType<ChooseLeague73>().FirstOrDefault();
                    if(pick==null || !pick.Visible)return;
                    timer.Stop();
                    picked=true;
                    using(var image=new Bitmap(pick.Width,pick.Height))
                    {
                        pick.DrawToBitmap(image,new Rectangle(Point.Empty,pick.Size));
                        image.Save(Path.Combine(root,"Version.png"),System.Drawing.Imaging.ImageFormat.Png);
                    }
                    pick.AcceptButton.PerformClick();
                };
                timer.Start();
                using(var office=new Office(Saves.FileFor,Saves.PreviousFileFor,4204))
                {
                    office.Opened14=delegate {
                        Check(picked,"Ожидался выбор клуба в пустом профиле.");
                        office.ExportOpening11(root);
                        finished=true;
                        office.BeginInvoke(new Action(office.Exit14));
                    };
                    Application.Run(office);
                }
            }
            Check(finished,"Нет выгрузки новой карьеры.");
            File.WriteAllText(Path.Combine(root,"PASS.txt"),Snapshots11.Title);
        }

        internal static void Export(Career c,string root)
        {
            var all=c.Everyone31().Concat(c.Reserve82).Concat(c.DeferredAgents84).Concat(c.Draft84.Unsigned).ToArray();
            int rows=0,roles=0;
            using(var output=new StreamWriter(Path.Combine(root,"loaded.tsv"),false,Encoding.UTF8))
            {
                foreach(var p in all)
                {
                    var v=p.Profile31;
                    if(v==null) { Check(p.Id==Skills31.Hold,"HOLD");continue; }
                    v.Check(p,c.Day);
                    var o=v.Origin341;
                    bool club=o?.Selection=="v6";
                    var results=new List<string>();
                    if(club)
                    {
                        rows++;
                        Check(p.Room343==Math.Max(0,o.Adjusted1000-10*o.Opening100) &&
                            o.Used100343==0 && o.Lost343==0 && p.Ceiling==Skills341.Round(o.AdjustedPotential),"initial budget "+p.Id);
                        foreach(var role in Skills31.Roles.Where(x=>x.Applies344(p.Position)))
                            results.Add(role.Key+"="+role.Score(v.Points));
                        foreach(var tactic in Tactic42.For(p.Position)) results.Add("t_"+tactic.Key+"="+tactic.Grade.Score(v.Points));
                        results.Add((v.Goalie?"G_load":"load")+"="+Skills31.Load100344(v));
                        roles+=results.Count;
                    }
                    string pool=c.DeferredAgents84.Contains(p)?"deferred":c.Reserve82.Contains(p)?"reserve":
                        c.Draft84.Unsigned.Contains(p)?"draft":c.Youth41.Contains(p)?"youth":c.Farm.Contains(p)?"farm":p.Team<0?"free":"active";
                    output.WriteLine(string.Join("\t",p.Id,o?.RatingId,o?.SourceId,pool,p.Team,p.Position,
                        v.Model,Convert.ToBase64String(v.Points),o?.Evidence,o?.Baseline1000,o?.Adjusted1000,o?.Weight100000,
                        o?.Opening100,p.Overall,p.PeakAge,p.Uses343?p.Room343:-1,v.Recovery344,
                        v.RecoveryGrade344,Archive51.For(p.Id,v.Goalie).Count(),p.DisplayAge344(c.Date),p.DevelopmentAge343(2026),
                        Tactic42.Leading344(p.Position,v.Points).Title,string.Join(",",results),p.Wage,p.ContractEnd41,
                        v.Aggression342,v.Decisiveness342,p.BirthYear,ForeignQuota.Country(p),v.Map,v.Catches,v.Shoots));
                }
            }
            Check(rows==2428 && roles==38263,"club count or roles "+rows+" "+roles);
            Console.WriteLine("PASS loaded {0} entries · {1} statistical rows · {2} role scores",all.Length,rows,roles);
        }

    }

    internal partial class Office
    {
        internal void ExportOpening11(string root)
        {
            if(game.Day!=0 || game.Club!=0 || game.Active65!=Snapshots11.FinanceStart || !game.ValidData11 || game.DataStamp11!=Snapshots11.Client ||
               !File.Exists(activeSave) || !Path.GetFullPath(activeSave).StartsWith(
                   Path.GetFullPath(root)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Нет начального слота в отдельном профиле.");
            OwnerStart11.Export(game,root);
        }
    }
}
