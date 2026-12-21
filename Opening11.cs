using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace HockeyOffice
{
    internal static class Opening11
    {
        internal sealed class Row
        {
            internal readonly string Source,Rating,Position;
            internal readonly int Club,Owner,Loan,Wage,Term,Age,To,Payer,Assignment,End;
            internal bool Changed => Club!=To || Owner!=Payer || Loan!=Assignment;
            internal Row(string line)
            {
                var f=line.Split('|');
                int N(int col)=>int.Parse(f[col],CultureInfo.InvariantCulture);
                Source=f[0]; Rating=f[1]; Club=N(2); Owner=N(3); Loan=N(4); Position=f[5];
                Wage=N(6); Term=N(7); Age=N(8); To=N(9); Payer=N(10); Assignment=N(11); End=N(12);
            }
            internal bool Matches(Player p,bool after)
            {
                int team=after?To:Club, owner=after?Payer:Owner, loan=after?Assignment:Loan;
                var origin=p.Profile31.Origin341;
                return p.Id==Source && origin.RatingId==Rating && origin.Role==Position &&
                    p.Team==owner && p.AffiliateId==team && p.TwoWay==(loan!=0) &&
                    p.Wage==Wage && p.ContractEnd41==Term && p.AgeIn(2026)==Age &&
                    (loan==0 ? owner==Registry7.VSlot(team) :
                        loan==team && Affiliate.All.Single(a=>a.Id==team).Parent==owner);
            }
        }

        static readonly Lazy<Dictionary<string,Row>> ledger=new Lazy<Dictionary<string,Row>>(Read);
        internal static Dictionary<string,Row> Rows=>ledger.Value;
        internal static IEnumerable<Row> Changes=>Rows.Values.Where(r=>r.Changed);
        internal static void Require(){var validated=Rows;}
        static Dictionary<string,Row> Read()
        {
            var bytes=Snapshots11.FileBytes("Opening11.dat",150000);
            if(Snapshots11.Hash(bytes)!=Snapshots11.Delta) throw Snapshots11.Broken("Opening11.dat");
            var lines=Encoding.UTF8.GetString(bytes).TrimEnd().Split('\n');
            var rows=lines.Skip(1).Select(line=>new Row(line)).ToDictionary(r=>r.Source,StringComparer.Ordinal);
            if(lines[0]!="RC11|VHL-v2|2026-08-01|878|8" || rows.Count!=878 ||
                rows.Values.Count(r=>r.Changed)!=8 || rows.Values.Select(r=>r.Rating).Distinct().Count()!=878)
                throw Snapshots11.Broken("Opening11.dat");
            return rows;
        }
        internal static IEnumerable<int> Preview(int team) =>
            Rows.Values.Where(r=>r.To==team).Select(r=>OpeningSkills341.OpeningRating("VHL",r.Source));
    }

    public partial class Career
    {
        // Called once after all 82 RC8 decisions, before offices, schools or a save exist.
        // On any mismatch the entire unpublished world is discarded.
        void ApplyOpening11(Dictionary<string,Player> players)
        {
            if(!ValidData11 || DataStamp11!=Snapshots11.Client || Day!=0 || Opening8.Moves.Count()!=82 ||
               players.Count!=878)throw new InvalidDataException("Состав ВХЛ не соответствует основе RC8.");
            void Verify(bool after)
            {
                foreach(var r in Opening11.Rows.Values)
                {
                    if(!players.TryGetValue(r.Source,out var p) || !r.Matches(p,after) ||
                       Farm.Contains(p)!=p.TwoWay || Independent41.Contains(p)==p.TwoWay)
                        throw new InvalidDataException("ВХЛ · несовпадение "+(after?"v2":"RC8")+" у "+r.Source);
                }
            }
            Verify(false);
            if(OpeningHash11!=Snapshots11.Delta)return;
            foreach(var r in Opening11.Changes)
            {
                var p=players[r.Source];
                p.Team=r.Payer;
                p.AffiliateId=r.To;
                p.TwoWay=r.Assignment!=0;
                if(p.TwoWay)
                {
                    if(Independent41.Remove(p))Farm.Add(p);
                }
                else if(Farm.Remove(p))Independent41.Add(p);
            }
            Verify(true);
            // The reversible projection deliberately preserves RC8 terms. Apply separately
            // confirmed ends only to these eight new-world contracts, after the second check.
            foreach(var r in Opening11.Changes)
            {
                var p=players[r.Source];
                p.EstimatedEnd41=r.End==0;
                if(r.End!=0)
                {
                    p.ContractEnd41=r.End;
                    p.Years=r.End-p.ContractStartSeason;
                }
                p.Source="ВХЛ · 01.08.2026 · "+Hockey.Clubs[Registry7.VSlot(r.To)]+
                    (p.TwoWay?" · командировка, договор с клубом «"+Hockey.Clubs[p.Team]+"»":" · прямой договор")+
                    ". Плательщик и оклад расчётные. "+(p.EstimatedEnd41?"Срок расчётный.":"Срок подтверждён.");
            }
        }
    }
}
