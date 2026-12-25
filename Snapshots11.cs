using System;
using System.IO;
using System.Security.Cryptography;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // One embedded, public receipt per build. Neither the wire nor the Guest contains a player table.
    internal static class Snapshots11
    {
        internal const string Full = "8cb6c3bf599259d86b3b09e03a40045d0b72dcb91490e31eb219515e4b30df23";
        internal const string Packed = "77c67f7aee6d1fd23746f98c490c7f5f2b9d69fff3f2e5909cb578f12b45b62f";
        internal const string Delta = "0c1a02179cc71cdf41bbd606b404f840c0efc9fe611f192d9b284e805088a0ac";
        internal const string Rc8 = "97e93f81ec975f1a090456d26fc9d4f9ce234f48c358c95a47e2c5b54944b21b";
        internal const string FullSchema = "PlayerSkills-v6.1-full/24-17/1";
        internal const string Version = "0.42.0-rc16-integration";
        const string Both = "f937a3a536ec78c2136f00b6e5877f972d64f0f630f127e6f4d1f5de40ea7eb2";
        const string Skills = "115faafdf47000ca919ae1c4ccdf5efea89a5d6bc11c38cb8cf3ab61abc99df8";
        const string Moves = "d19dfe1a79799989ccc3c69a80d62f0dc1081a0a13a4e04582f859b161061ad6";
        const string Base = "037bef3c51a8afe3b5104f6c9fc6b40369de6038602c49b2bb09c1af8eada4b3";
        static readonly Lazy<string> receipt = new Lazy<string>(Read);
        internal static string Client => receipt.Value;
        internal static bool UseFull => Client==Both || Client==Skills;
        internal static bool UseMoves => Client==Both || Client==Moves;
        internal static string Stamp(bool full,bool moves) => full ? (moves?Both:Skills) : (moves?Moves:Base);

        internal static string Hash(byte[] bytes)
        {
            using(var sha=SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();
        }
        internal static byte[] FileBytes(string file,int limit)
        {
            var f=new FileInfo(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,file));
            if(!f.Exists || f.Length>limit)throw Broken(file);
            return File.ReadAllBytes(f.FullName);
        }
        internal static InvalidDataException Broken(string file) => new InvalidDataException(
            "Не найден или повреждён "+file+". Распакуйте полный Windows ZIP RC16 Integration в новую папку.");
        static string Read()
        {
            using(var stream=typeof(Snapshots11).Assembly.GetManifestResourceStream("Snapshots11.json"))
            using(var output=new MemoryStream())
            {
                if(stream==null || stream.Length>2048)throw Broken("Snapshots11.json");
                stream.CopyTo(output);
                var hash=Hash(output.ToArray());
                if(hash!=Both && hash!=Skills && hash!=Moves && hash!=Base)throw Broken("Snapshots11.json");
                return hash;
            }
        }
        internal static void Require()
        {
            if(Hash(FileBytes("Snapshots11.json",2048))!=Client)throw Broken("Snapshots11.json");
            Opening11.Require();
        }

        // RC7–10 never recorded an opening layer. Never infer one from a current roster.
        internal static bool Valid(string skill,string opening,string stamp)
        {
            if(stamp==null)return skill==OpeningSkills341.Digest && opening==null;
            return (skill==Full || skill==OpeningSkills341.Digest) && (opening==Rc8 || opening==Delta)
                && stamp==Stamp(skill==Full,opening==Delta);
        }
        internal static string Label(string skill,string opening) =>
            "PlayerSkills "+(skill==Full?"v6.1 full":"v6")+" · 24/17   /   ВХЛ "+
            (opening==Delta?"RC8 + v2":opening==Rc8?"RC8":"архив RC7–11");
        internal static string NewLabel => Label(UseFull?Full:OpeningSkills341.Digest,UseMoves?Delta:Rc8);
        internal static bool FinanceStart => Environment.GetEnvironmentVariable("HOCKEY_FINANCE_RC10")!="1";
        internal static string Economy(bool active) => active?"ClubFinance v1":"Бюджет RC10";
        internal static string Title => "HockeyOffice "+Version+"   /   "+NewLabel+"   /   "+Economy(FinanceStart)+"   /   01.08.2026";
    }

    public partial class Career
    {
        [XmlAttribute] public string OpeningHash11, DataStamp11;
        internal bool ValidData11 => SkillsVersion341==OpeningSkills341.Schema &&
            Snapshots11.Valid(SkillsHash341,OpeningHash11,DataStamp11);
        internal string DataLabel11 => Snapshots11.Label(SkillsHash341,OpeningHash11);
        internal string OfficeTitle11 => "HockeyOffice "+Snapshots11.Version+"   /   "+DataLabel11+"   /   "+Snapshots11.Economy(Active65)+"   /   "+Date.ToString("dd.MM.yyyy");
    }
}
