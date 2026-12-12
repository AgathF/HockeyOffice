using System;
using System.IO;
using System.Linq;

namespace HockeyOffice
{
    static partial class Check
    {
        static void CheckCoachBook()
        {
            var c=Career.New(0);
            foreach(int team in Hockey.Teams){
                var card=c.HeadCard(team);
                Expect(card.Name==Hockey.Coaches[team] && c.SystemFor(team)==card.Preferred,"opening coach and system");
                Expect(card.Sources.All(s=>new Uri(s).Scheme=="https") && card.Decision.Length>25,"documented opening coach");
            }
            var mentor=c.HeadCard(0);
            var young=new Player{Overall=80,BirthYear=2004};
            var prime=new Player{Overall=80,BirthYear=2003};
            Expect(mentor.GroupSkill(young,2026)==mentor.Youth && mentor.GroupSkill(prime,2026)==75,"age boundary");
            var veteran=c.HeadCard(Array.IndexOf(Hockey.Coaches,"Игорь Никитин"));
            prime.BirthYear=1994;prime.Overall=86;
            Expect(veteran.GroupSkill(prime,2026)==(int)Math.Round((veteran.Veterans+veteran.Stars)/2.0),"veteran star combined once");
            prime.BirthYear=0;Expect(veteran.GroupSkill(prime,2026)==veteran.Stars,"unknown age preserves star status");

            var baseClub=Career.New(0);
            var signing=Career.Candidates.Single(p=>p.Name=="Леонид Тамбиев");
            var contract=baseClub.StaffDeals.Single(d=>d.Name==signing.Name);
            baseClub.TransferStaff(signing,contract.Club,baseClub.AskFee(signing,contract),signing.Price);
            Expect(baseClub.HeadCard(0).Name==signing.Name && baseClub.HeadCard(contract.Club)==null,"head moves with dossier");
            c.PracticePlan[0]=baseClub.PracticePlan[0]=2;
            var first=c.Players.First(x=>x.Team==0);
            var second=baseClub.Players.Single(p=>p.Id==first.Id);
            first.BirthYear=second.BirthYear=2005;first.Overall=second.Overall=79;
            c.Advance();baseClub.Advance();
            Expect(first.PracticeProgress>second.PracticeProgress && second.PracticeProgress>0,"same rookie benefits from youth coach on normal training day");
            var path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".xml");
            try{Saves.Write(baseClub,path);var restored=Saves.Read(path);
                Expect(restored.HeadCard(0).Name==signing.Name && restored.HeadName(contract.Club)==baseClub.HeadName(contract.Club)&&restored.HeadName(contract.Club)!=signing.Name,"staff moves survive reload");}
            finally{if(File.Exists(path))File.Delete(path);}
            Console.WriteLine("22 coach dossiers, opening systems, age and star overlap, training and coach transfer/reload verified.");
        }
    }
}
