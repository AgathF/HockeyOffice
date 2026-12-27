using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // One draw per world, independent of the order in which the managers open a screen.
    internal sealed class Mammoth9
    {
        internal const string Id = "intake-076", PublicName = "Варламов И.Т.";
        internal const int Award = 76;
        internal static string Surname(string name) =>
            name==PublicName ? name.Split(' ')[0] : name.Split(' ').Last();
        internal readonly int LegacyYear, School, Weight, Aggression, Discipline;
        internal readonly string Role, Hand;
        internal readonly Candidate9 Candidate;

        internal Mammoth9(int seed)
        {
            var rng = new Random(seed ^ 0x4d484c);
            // Older saves still need this draw. Preserve the sequence for the
            // school, role and attributes in every world.
            LegacyYear = rng.Next(2027,2030);
            School = rng.Next(2)==0 ? 24 : 30;
            Weight = rng.Next(90,106);
            int position = rng.Next(100);
            Role = position<45 ? "Защитник" : position<85 ? "Нападающий" : "Вратарь";
            Hand = rng.Next(2)==0 ? "L" : "R";
            int tier = rng.Next(100);
            Candidate = new Candidate9 {
                Age = rng.Next(16,19), Seed = rng.Next(), Ready = rng.Next(59,70),
                Max = tier<10 ? rng.Next(82,85) : tier<90 ? rng.Next(85,91) :
                    tier<95 ? 91 : rng.Next(92,97)
            };
            // Draw last to preserve the school, position and potential in existing worlds.
            Aggression = rng.Next(1,21);
            // Even at aggression 20, discipline 88 yields at most 20 via Player.FoulRisk.
            Discipline = rng.Next(88,100);
        }

        // Only a complete, portable tester profile can override the public identity.
        // Never import a profile from another installation or the user's AppData.
        internal static string Folder(string installation)
        {
            string portable = Path.Combine(installation,"LocalPlayers");
            return File.Exists(Path.Combine(portable,Id+".txt")) && File.Exists(Path.Combine(portable,Id+".jpg"))
                ? portable : null;
        }

        internal static readonly string LocalFolder = Folder(AppDomain.CurrentDomain.BaseDirectory);

        internal static string Name(bool shared) => shared ? PublicName : ReadName(LocalFolder);

        internal static string ReadName(string folder)
        {
            try
            {
                if (folder == null) return PublicName;
                var file = new FileInfo(Path.Combine(folder,Id+".txt"));
                if(file.Exists && file.Length<=512)
                {
                    string name = File.ReadAllText(file.FullName).Trim();
                    if(name.Length>0 && name.Length<=80 && name.All(c=>char.IsLetter(c) ||
                        c==' ' || c=='-' || c=='.'))return name;
                }
            }
            catch(IOException) { }
            catch(UnauthorizedAccessException) { }
            return PublicName;
        }

        internal static string Portrait(string id)
        {
            if(string.IsNullOrWhiteSpace(id))return null;
            if(string.Equals(id,Id,StringComparison.OrdinalIgnoreCase))
            {
                return LocalFolder==null ? null : Path.Combine(LocalFolder,Id+".jpg");
            }
            string dir=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Portraits");
            // A colon in an NHL player key cannot be part of a Windows file name.
            if(id.StartsWith("nhl:",StringComparison.Ordinal) && id.Length>4 &&
                id.Skip(4).All(c=>c>='0' && c<='9'))
            {
                id="nhl-"+id.Substring(4);
            }
            if(id.IndexOfAny(Path.GetInvalidFileNameChars())>=0)return null;
            string png=Path.Combine(dir,id+".png");
            if(File.Exists(png))return png;
            string jpg=Path.Combine(dir,id+".jpg");
            return File.Exists(jpg)?jpg:Path.Combine(dir,id+".webp");
        }

        internal static Bitmap Headshot()=>LoadHeadshot(Id);

        internal static Bitmap LoadHeadshot(string id)
        {
            try
            {
                string path=Portrait(id);
                if(!File.Exists(path))return null;
                if(Path.GetExtension(path)==".webp")return WebPortrait424(path);
                using(var image=Image.FromFile(path))return new Bitmap(image);
            }
            catch(IOException) { }
            catch(UnauthorizedAccessException) { }
            catch(ArgumentException) { }
            catch(OutOfMemoryException) { }
            return null;
        }

        // A few club sites publish only WebP. Use the Windows image codec where
        // available, and leave the normal empty portrait on older installations.
        static Bitmap WebPortrait424(string path)
        {
            try
            {
                using(var input=File.OpenRead(path))
                {
                    var frame=System.Windows.Media.Imaging.BitmapFrame.Create(input,
                        System.Windows.Media.Imaging.BitmapCreateOptions.None,System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);
                    var pixels=new System.Windows.Media.Imaging.FormatConvertedBitmap(frame,
                        System.Windows.Media.PixelFormats.Pbgra32,null,0);
                    var output=new Bitmap(pixels.PixelWidth,pixels.PixelHeight,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                    var data=output.LockBits(new Rectangle(Point.Empty,output.Size),System.Drawing.Imaging.ImageLockMode.WriteOnly,output.PixelFormat);
                    try{pixels.CopyPixels(System.Windows.Int32Rect.Empty,data.Scan0,data.Stride*output.Height,data.Stride);}
                    finally{output.UnlockBits(data);}
                    return output;
                }
            }
            catch(NotSupportedException){return null;}
            catch(FormatException){return null;}
            catch(System.Runtime.InteropServices.COMException){return null;}
        }

        internal void Prepare(Player p)
        {
            p.BirthMD9 = 322;
            p.ModelBirth9 = true;
            p.HeightCm = 192;
            p.BaseWeightKg = Weight;
            var v = p.Profile31;
            v.Aggression342 = Aggression;
            int disciplineIndex = v.Goalie ? -1 : v.Find("discipline").Index;
            if(v.Goalie)
            {
                v.Catches = Hand;
                p.Discipline = Discipline;
                p.Contact = Aggression;
            }
            else
            {
                v.Shoots = Hand;
                v.Points[disciplineIndex] = (byte)Discipline;
            }
            // Keep the generated style. A larger frame favours contact or post play
            // but still leaves room for a quick skater or a mobile goaltender.
            int build = 1+(Weight-90)/5;
            foreach(var skill in v.Keys)
            {
                int change;
                switch(skill.Key)
                {
                    case "strength": case "puck_battle": case "g_post": change=build; break;
                    case "net_front": case "balance": case "g_balance": change=2; break;
                    case "acceleration": case "g_lateral": change=-(build/2); break;
                    default: continue;
                }
                v.Points[skill.Index]=(byte)Skills341.Round(v.Points[skill.Index]+change);
            }
            Skills341.Refresh(p);
            // Discipline contributes to the skater rating. Keep it intact when rounding
            // the rest of the profile back into the starting range.
            while(p.Overall<59 || p.Overall>69)
            {
                int shift = (int)Measurements.Bound(p.Overall,59,69)-p.Overall;
                for(int i=0;i<v.Points.Length;i++)
                    if(i!=disciplineIndex)v.Points[i]=(byte)Skills341.Round(v.Points[i]+shift);
                Skills341.Refresh(p);
            }
            v.Original=p.Attributes.Select(x=>(byte)x).ToArray();
            p.StartingMarketRating=p.Overall;
            p.Ceiling=Candidate.Max;
        }
    }

    public partial class Career
    {
        // Survives graduation, retirement, clearing the trophy book and pruning old seasons.
        [XmlAttribute,DefaultValue(false),ScriptIgnore] public bool SpecialIntake9;

        void RestoreMammoth9()
        {
            if(!SpecialIntake9 && SeasonYear<2027)return;
            var p=Everyone31().Concat(Reserve82).Concat(DeferredAgents84)
                .Concat(Draft84?.Unsigned ?? Enumerable.Empty<Player>()).FirstOrDefault(q=>q.Id==Mammoth9.Id);
            if(p!=null)p.Name=Mammoth9.Name(Forming23 || Room!=null);
            if(p!=null || Exits9.Any(x=>x.Id==Mammoth9.Id))SpecialIntake9=true;
        }

        // The shared world is still being formed before Room is attached.
        // Only a local career may persist a private display name.
        void AddMammoth9(Mammoth9 draw)
        {
            var c=draw.Candidate;
            NewJunior41(Mammoth9.Id,Mammoth9.Name(Forming23 || Room!=null),draw.School,draw.Role,
                SeasonYear-c.Age,c.Ready,0,0,true,c,draw);
            SpecialIntake9=true;
        }

        void EnrolOpeningMammoth9()
        {
            if(!SpecialIntake9)AddMammoth9(new Mammoth9(BargainingSeed));
        }

        // A pre-0.42.3 career without this player keeps its scheduled intake.
        bool EnrolMammoth9(int club)
        {
            if(SpecialIntake9 || SeasonYear<2027 || (club!=24 && club!=30))return false;
            var draw = new Mammoth9(BargainingSeed);
            if(draw.School!=club || SeasonYear<draw.LegacyYear)return false;
            // Leave an existing full team intact. The next intake retries the same draw.
            if(Youth41.Count(q=>q.JuniorClub41==club && !q.Retired && AgeMhl9(q))>=35)return false;
            AddMammoth9(draw);
            return true;
        }

        // A new contract must have been registered by the receiving manager.
        // A roster scan cannot distinguish rights, a call-up or an automatic signing.
        void HiredMammoth9(Player p)
        {
            if(p?.Id!=Mammoth9.Id || !p.Signed || p.JuniorRights || p.Called9 || p.Relief ||
               p.Retired || p.Team<0 || !Managed(p.Team))return;
            AsManager(p.Team,()=>{
                if(!Badges.Earned.Contains(Mammoth9.Award))Unlock(Mammoth9.Award);
            });
        }

        static readonly string[] Hidden76 = {"76","?","Скрытое достижение","?"};
        internal static string[] AwardText9(int id,bool earned) =>
            id==Mammoth9.Award && !earned ? Hidden76 : Awards[id-1];
    }
}
