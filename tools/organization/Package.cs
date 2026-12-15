using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using System.Linq;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
using System.Web.Script.Serialization;

namespace HockeyOffice.Launcher
{
    // Local ZIP only. A digest verifies bytes, not who produced the package.
    internal static class Package
    {
        public static readonly StringComparer CI = StringComparer.OrdinalIgnoreCase;
        public static void Check(bool ok, string why) { if (!ok) throw new InvalidDataException(why); }
        public static void Plain(string path)
        {
            string p = Path.GetFullPath(path);
            Check(Regex.IsMatch(p, @"^[A-Za-z]:\\") && new DriveInfo(p.Substring(0,3)).DriveType != DriveType.Network,
                  "Нужен файл на локальном диске.");
            for (; p != null; p = Path.GetDirectoryName(p))
            {
                try { Check((File.GetAttributes(p) & FileAttributes.ReparsePoint) == 0, "Ссылка в пути: " + p); }
                catch (FileNotFoundException) {}
                catch (DirectoryNotFoundException) {}
            }
        }
        public static string Digest(Stream s)
        {
            using (var h = SHA256.Create()) return BitConverter.ToString(h.ComputeHash(s)).Replace("-", "");
        }
        public static string Hash(string path)
        {
            Plain(path);
            using (var s = File.OpenRead(path)) return Digest(s);
        }
        public static bool ValidHash(string h) { return Regex.IsMatch(h ?? "", @"\A[A-Fa-f0-9]{64}\z"); }

        public static string ReadSmall(string file)
        {
            Plain(file);
            Check(new FileInfo(file).Length <= 1024*1024, "Слишком большой файл метаданных.");
            return File.ReadAllText(file);
        }

        public static Manifest ReadManifest(string file, string zip)
        {
            string text = ReadSmall(file), name = Path.GetFileName(zip);
            if (file.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            {
                var m = new JavaScriptSerializer().Deserialize<Manifest>(text);
                Check(m != null && CI.Equals(m.file, name) && ValidHash(m.zipSha256), "В JSON нет точного имени ZIP или SHA-256.");
                return m;
            }
            var found = new HashSet<string>(CI);
            foreach (string line in text.Split('\n'))
            {
                var match = Regex.Match(line.Trim(), @"^(?:(?:SHA256\s+)?(?<h>[a-f0-9]{64})\s+\*?(?<f>.+)|SHA256\s*\((?<f>.+)\)\s*=\s*(?<h>[a-f0-9]{64})|(?<f>.+?)[\s:=]+(?<h>[a-f0-9]{64}))$", RegexOptions.IgnoreCase);
                if (match.Success && CI.Equals(Path.GetFileName(match.Groups["f"].Value.Trim().Trim('"')), name))
                    found.Add(match.Groups["h"].Value);
                if (CI.Equals(file,zip+".sha256") && ValidHash(line.Trim())) found.Add(line.Trim());
            }
            Check(found.Count == 1, "Нужна однозначная строка SHA-256 для " + name);
            return new Manifest { file=name, zipSha256=found.Single() };
        }

        static string Normal(string raw)
        {
            string n = raw.Replace('\\','/');
            Check(n.Length > 0 && !n.StartsWith("/") && !n.Contains("//"), "Недопустимый путь ZIP.");
            n = n.TrimEnd('/');
            foreach (var part in n.Split('/'))
                Check(part.Length > 0 && !part.EndsWith(".") && !part.EndsWith(" ") && !part.Contains("~") &&
                      part.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 &&
                      !Regex.IsMatch(part, @"^(?:CON|AUX|PRN|NUL|CONIN\$|CONOUT\$|(?:COM|LPT)[0-9¹²³]) *(?:\.|$)", RegexOptions.IgnoreCase),
                      "Недопустимое имя в ZIP: " + part);
            return n;
        }

        public static void Unpack(Stream snapshot, string dir)
        {
            var names = new HashSet<string>(CI);
            var files = new Dictionary<string,ZipArchiveEntry>(CI);
            long total = 0;
            using (var z = new ZipArchive(snapshot,ZipArchiveMode.Read,true))
            {
                Check(z.Entries.Count >= 2 && z.Entries.Count <= 20000, "Недопустимое число файлов.");
                foreach (var e in z.Entries)
                {
                    string n = Normal(e.FullName);
                    int mode = (e.ExternalAttributes >> 16) & 0xf000;
                    bool folder = e.FullName.EndsWith("/") || e.FullName.EndsWith("\\");
                    Check(names.Add(n) && (e.ExternalAttributes & 0x400)==0 &&
                          (mode==0 || mode==(folder ? 0x4000 : 0x8000)), "Повтор или ссылка в ZIP: " + n);
                    Check(e.Length >= 0 && e.Length <= (folder ? 0 : 512L*1024*1024) &&
                          (total += e.Length) <= 2147483648L, "Превышен размер распаковки.");
                    if (!folder) files.Add(n,e);
                }
                var exes = files.Keys.Where(k=>CI.Equals(Path.GetFileName(k),"HockeyOffice.exe")).ToArray();
                Check(exes.Length==1 && exes[0].Count(c=>c=='/')<=1, "Ожидается один HockeyOffice.exe в корне или одной подпапке.");
                string prefix = exes[0].Substring(0,exes[0].Length-"HockeyOffice.exe".Length);
                Check(files.ContainsKey(prefix+"VERSION"), "В архиве отсутствует VERSION.");
                foreach (var name in names)
                {
                    Check(name.StartsWith(prefix,StringComparison.OrdinalIgnoreCase) || CI.Equals(name+"/",prefix),
                          "Смешаны разные каталоги ZIP.");
                    for (int i=name.IndexOf('/'); i>=0; i=name.IndexOf('/',i+1))
                        Check(!files.ContainsKey(name.Substring(0,i)), "Конфликт имён ZIP.");
                }
                byte[] buf = new byte[65536];
                string root = Path.GetFullPath(dir).TrimEnd('\\')+"\\";
                foreach (var pair in files)
                {
                    string rel = pair.Key.Substring(prefix.Length);
                    Check(!Regex.IsMatch(rel, @"(^|/)(\.git|\.env[^/]*|saves|HockeyOfficePrototype|club-\d+-careers)(/|$)|(^|/)club-\d+\.xml|\.exe\.config$|\.(dll|com|lnk|url|scr|reg|pfx|bak|hcoop|hreturn|vbs|js|msi|psm1)$", RegexOptions.IgnoreCase)
                          && (!rel.EndsWith(".exe",StringComparison.OrdinalIgnoreCase) || CI.Equals(rel,"HockeyOffice.exe")),
                          "Посторонний файл или профиль в ZIP: "+rel);
                    string target = Path.GetFullPath(Path.Combine(root,rel));
                    Check(target.StartsWith(root,StringComparison.OrdinalIgnoreCase), "Выход за границу каталога.");
                    Plain(target);
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    using (var input = pair.Value.Open())
                    using (var output = new FileStream(target,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                    {
                        int n;
                        while ((n=input.Read(buf,0,buf.Length))>0)
                        {
                            Check(output.Length+n<=pair.Value.Length, "Превышен указанный размер файла.");
                            output.Write(buf,0,n);
                        }
                        Check(output.Length==pair.Value.Length, "Неполная распаковка: "+rel);
                    }
                }
            }
        }
        // Derived from the accepted project file when building the launcher.
        public static string Resources(string dir)
        {
            var items = new List<string>();
            using (var r = new StreamReader(typeof(Package).Assembly.GetManifestResourceStream("required.txt")))
                while (!r.EndOfStream) items.Add(r.ReadLine());
            var stamp = new StringBuilder();
            foreach (var name in items)
            {
                string file = Path.Combine(dir,name);
                Check(File.Exists(file) && new FileInfo(file).Length>0, "Нет ресурса: " + name);
                stamp.AppendLine(Hash(file));
            }
            using (var s = new MemoryStream(Encoding.ASCII.GetBytes(stamp.ToString()))) return Digest(s);
        }
        public static string Product(string dir)
        {
            string version = ReadSmall(Path.Combine(dir,"VERSION")).Trim();
            var info = FileVersionInfo.GetVersionInfo(Path.Combine(dir,"HockeyOffice.exe"));
            string numeric = String.Format("{0}.{1}.{2}", info.FileMajorPart,info.FileMinorPart,info.FileBuildPart);
            Check(Regex.IsMatch(version,@"^\d+\.\d+(?:\.\d+)?(?:[-+ ][a-zA-Z0-9.-]+)?$") &&
                  (version==info.ProductVersion) && (version.Split('-','+',' ')[0]==numeric ||
                  version.Split('-','+',' ')[0]+".0"==numeric) && CI.Equals(info.OriginalFilename,"HockeyOffice.exe"),
                  "Версии HockeyOffice.exe и VERSION не согласованы.");
            return version;
        }
    }

    public class Manifest
    {
        public string file, zipSha256, exeSha256, version, branch, sha, description;
    }
}
