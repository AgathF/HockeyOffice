using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // Optional, host-only *positions* from the two frozen offline pairs.
    // Generic skills-start packages remain in preflight until a separate review.
    public partial class Career
    {
        [XmlAttribute] public string OpeningHash31;
        internal const string Dated31="F3793C8BD573C5B5004CD2B46FC3F064257CD1C4D1C5D53BB118882D7237677A";
        internal const string Archive31="08D991AE70D79C978F15C042C45886E47B905C03289017959D5B4A801D12F70E";
        // The v2 writer is compiled only in the isolated study. A saved trial
        // is self-contained and cannot fall back to P1 or to a different cut.
        internal const string StrictV2="397E6F74D3D5D7DC559AA3539079C00D4DAD2BDDDDB40CAC7CA5F17643605213";
        internal const string ArchiveV2="8467C295C1F8EF327FD37BE32D8F2CB8C7B7E943A9C78A82BF229CCF3413451B";
        internal bool TrialV2 { get { return OpeningHash31==StrictV2 || OpeningHash31==ArchiveV2; } }

        internal static Career NewOffice31(int club,int? seed=null,bool solo73=false,bool forming23=false)
        {
            OpeningSkills341.Require();
            if(!NhlData82.Available || !File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"History51.gz")))
                throw new InvalidDataException("Для новой карьеры распакуйте весь архив Windows хоста, включая Nhl82.dat и History51.gz.");
            return New(club,seed,solo73 || club>=Registry7.First,forming23);
        }
        // Retained for the isolated historical position study only.
        private void SeedOpening31(byte[] bytes)
        {
            string digest;
            using(var h=SHA256.Create()) digest=BitConverter.ToString(h.ComputeHash(bytes)).Replace("-","");
            var mode=digest==Dated31 ? "strict" : digest==Archive31 ? "archive" : null;
            if(mode==null || Day!=0 || OpeningHash31!=null)
                throw new InvalidDataException("Срез позиций не прошёл проверку. Выберите исходный файл от 1 августа.");
            string[] lines=Encoding.UTF8.GetString(bytes).Split(new[]{'\n'},StringSplitOptions.RemoveEmptyEntries);
            var byId=Everyone31().ToDictionary(p=>p.Id,StringComparer.Ordinal);
            var staged=lines.Skip(1).Select(line=>line.Split('|')).ToDictionary(row=>row[0],row=>row[1],StringComparer.Ordinal);
            // The legacy academy can omit an MHL row when a generated reserve
            // has the same name and birth year. Never attach it to the namesake.
            // Filter only absent youth keys in these exact, pinned snapshots.
            foreach(var id in staged.Keys.Where(k=>k.StartsWith("mhl",StringComparison.Ordinal) && !byId.ContainsKey(k)).ToArray())
                staged.Remove(id);
            foreach(var pair in staged)
            {
                Player p;
                var row=pair.Value;
                if(!byId.TryGetValue(pair.Key,out p) || p.Profile31==null || row.Length!=8 ||
                    !Skills31.ValidMap(row.Substring(0,6)) || row[p.Profile31.Goalie?6:7]!='?')
                    throw new InvalidDataException("Расхождение начальных составов для "+pair.Key);
            }
            foreach(var pair in staged)
            {
                var v=byId[pair.Key].Profile31;
                v.Map=pair.Value.Substring(0,6);
                v.Shoots=pair.Value[6]=='?' ? null : pair.Value[6].ToString();
                v.Catches=pair.Value[7]=='?' ? null : pair.Value[7].ToString();
                v.PositionSource=mode;
            }
            OpeningHash31=digest;
        }
    }

    // Only the authorised CardInfo reaches the renderer. The viewer cannot be
    // reused after a manager switch, even for an identical player id.
    internal sealed class ManagerPositions31 : IPositionView
    {
        readonly Career c;
        readonly int club;
        internal ManagerPositions31(Career c) { this.c=c;club=c.Club; }
        internal CardInfo CardFor(Player p,out string sideNote)
        {
            sideNote=null;
            if(p==null || c.Club!=club) return null;
            var card=new CardInfo {Id=p.Id};
            sideNote=c.Fill31(p,card);
            return card;
        }
        public PositionFit[] For(string id)
        {
            if(c.Club!=club || string.IsNullOrEmpty(id)) return null;
            var p=c.FindPro(id) ?? c.Youth41.Find(x=>x.Id==id);
            return p==null ? null : From(c.View31(p));
        }
        internal static PositionFit[] From(CardInfo x)
        {
            return Skills31.Slots.Select(k=>{
                string v;
                if(x==null || !x.Positions.TryGetValue(k,out v) || v==null || v.Length!=1 || v[0]<'0' || v[0]>'3')
                    return PositionFit.Unknown;
                return (PositionFit)(v[0]-'0');
            }).ToArray();
        }
    }
}
