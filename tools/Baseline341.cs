// Build beside a private copy of the exact G4.2 binary. Never open a user's save.
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Globalization;
using HockeyOffice;

static class Baseline341
{
    static void Main()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        string version = System.Diagnostics.FileVersionInfo.GetVersionInfo(typeof(Player).Assembly.Location).ProductVersion;
        if (version != "0.42.0-rc3-g42-balance") throw new InvalidDataException(version);
        var c = Career.New(0);
        using (var file = new StreamWriter("g42.csv", false, new UTF8Encoding(false)))
        {
            file.WriteLine("id;name;team;farm;position;birth;wage;years;through;rights;twoway;overall;rhythm;role;jersey;detail");
            foreach (var p in c.Players.Concat(c.Farm).Concat(c.Independent41))
                file.WriteLine(string.Join(";",p.Id,p.Name,p.Team,p.AffiliateId,p.Position,p.BirthYear,p.Wage,
                    p.Years,p.ContractEnd41,p.JuniorRights,p.TwoWay,p.Overall,p.Rhythm,p.Role,p.Jersey,
                    Convert.ToBase64String(p.Profile31.Points)));
        }
        var factory=typeof(Career).GetMethod("NewOffice31",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
        var world=(Career)factory.Invoke(null,new object[]{22,42191,true,false});
        using(var file=new StreamWriter("g42-office.csv",false,new UTF8Encoding(false)))
        {
            file.WriteLine("id;team;farm;wage;years;through;rights;twoway;role;jersey;birth;position");
            foreach(var p in world.Players.Concat(world.Farm).Concat(world.Independent41).OrderBy(p=>p.Id,StringComparer.Ordinal))
                file.WriteLine(string.Join(";",p.Id,p.Team,p.AffiliateId,p.Wage,p.Years,p.ContractEnd41,p.JuniorRights,p.TwoWay,
                    p.Role,p.Jersey,p.BirthYear,p.Position));
        }
        var first=c.Players.First(p=>p.Id=="aim");
        first.PracticeProgress=12.375;
        first.Profile31.Points[3]=91;
        Saves.Write(c,"previous.xml");
    }
}
