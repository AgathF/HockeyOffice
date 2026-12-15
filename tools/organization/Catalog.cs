using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace HockeyOffice.Launcher
{
    public sealed class Build : Manifest
    {
        public string id, status, path, installedUtc, productVersion, resourcesSha256, profile, entry;
        public override string ToString()
        {
            return version + (status=="accepted" ? "   ·   Принятая" : "   ·   Тестовая") + "   /   " + zipSha256.Substring(0,8);
        }
    }
    public sealed class Registry
    {
        public int schema=2;
        public string current, previous, accepted;
        public List<Build> versions=new List<Build>();
        public Build Get(string id)
        {
            var b=versions.SingleOrDefault(x=>x.id==id);
            if (b==null) throw new InvalidDataException("Сборка не назначена. Откройте лаунчер.");
            return b;
        }
    }

    internal sealed class Catalog
    {
        public const string Stable="8A8EE77C46EC66569BF7421CE28E6A409C74AF754588E17F340C96E5ED999F91";
        public const string Preview="0D5ABF2241BECF737DF929662FF4EBAFFDFE287CB33583721B64C6A34232AE5F";
        public readonly string Game;
        readonly string registry;
        public Catalog(string game)
        {
            Game=Path.GetFullPath(game);
            Package.Plain(Game);
            registry=Path.Combine(Game,"versions.json");
        }
        public string Folder(Build b) { return Path.Combine(Game,"Versions",b.id); }
        public static string Home(Build b, string appData)
        {
            return Path.Combine(appData,b.profile);
        }
        public static string Saves(Build b)
        {
            return Path.Combine(Home(b,Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)),"HockeyOfficePrototype","v0.10");
        }
        static string Id(string hash)
        {
            return hash==Stable ? "0.41.9" : hash==Preview ? "0.41.9-G5-Preview" : "test-"+hash.Substring(0,20);
        }
        static string Profile(string hash)
        {
            return hash==Stable ? "HockeyOffice-0419" : hash==Preview ? "HockeyOffice-419-G5-Preview" : @"HockeyOffice-Tests\"+Id(hash);
        }
        static string Entry(string hash)
        {
            return hash==Stable ? "Start-G41.cmd" : hash==Preview ? "Start-Preview.cmd" : "HockeyOffice.exe";
        }
        static void Validate(Registry s)
        {
            Package.Check(s!=null && s.schema==2 && s.versions!=null, "Неподдерживаемый реестр версий.");
            var ids=new HashSet<string>(Package.CI);
            foreach (var b in s.versions)
            {
                Package.Check(Package.ValidHash(b.zipSha256) && b.zipSha256==b.zipSha256.ToUpperInvariant() &&
                    Package.ValidHash(b.exeSha256) && Package.ValidHash(b.resourcesSha256) && b.id==Id(b.zipSha256) &&
                    ids.Add(b.id) && b.path=="Versions/"+b.id && b.profile==Profile(b.zipSha256) &&
                    b.entry==Entry(b.zipSha256) && b.status==(b.zipSha256==Stable ? "accepted":"candidate") &&
                    !String.IsNullOrWhiteSpace(b.version) && b.version.Length<=90 &&
                    (String.IsNullOrEmpty(b.sha) || Regex.IsMatch(b.sha,@"\A[a-fA-F0-9]{40}\z")) &&
                    (String.IsNullOrEmpty(b.branch) || Regex.IsMatch(b.branch,@"\A[a-zA-Z0-9._/-]{1,160}\z")),
                    "Некорректная запись версии или профиля.");
            }
            if (s.versions.Count>0)
            {
                Package.Check(s.Get(s.accepted).zipSha256==Stable && s.current!=s.previous,"Повреждены указатели версий.");
                s.Get(s.current);
                if (s.previous!=null) s.Get(s.previous);
            }
        }
        public Registry Read()
        {
            Package.Plain(registry);
            if (!File.Exists(registry)) return new Registry();
            var s=new JavaScriptSerializer().Deserialize<Registry>(Package.ReadSmall(registry));
            Validate(s);
            return s;
        }
        string Ensure(string name)
        {
            string d=Path.Combine(Game,name);
            Package.Plain(d);
            Directory.CreateDirectory(d);
            return d;
        }
        FileStream Lock()
        {
            Ensure("Versions");
            string f=Path.Combine(Game,"registry.lock");
            Package.Plain(f);
            return File.Open(f,FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
        }
        void Write(Registry s)
        {
            Validate(s);
            string tmp=Path.Combine(Game,Guid.NewGuid().ToString("N")+".tmp");
            string json=new JavaScriptSerializer().Serialize(s);
            Package.Check(Encoding.UTF8.GetByteCount(json)<=1048576,"Превышен размер реестра.");
            using (var stream=File.Open(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            {
                byte[] bytes=Encoding.UTF8.GetBytes(json);
                stream.Write(bytes,0,bytes.Length);
                stream.Flush(true);
            }
            if (File.Exists(registry))
                File.Replace(tmp,registry,Path.Combine(Ensure("RegistryBackups"),Guid.NewGuid().ToString("N")+".json"));
            else File.Move(tmp,registry);
        }

        static void Pinned(Build b, string dir)
        {
            if (b.zipSha256!=Stable && b.zipSha256!=Preview) return;
            bool first=b.zipSha256==Stable;
            string exe=first ? "8D8DE5DC35373CC7FA041D4298E2A1DD263DE0B607134F57674FE1231995AAD3" :
                               "0857C8E50C98EF279B397303CBF2279A08F757FDCA3A16D1CC9E5EB2AB279714";
            string cmd=first ? "352C10BAE2E2523E0CC11C1CC3197A198AEDE5DB6B5D2EAE8ED46393AC25B285" :
                               "B5595F2E5006358DAB909C80B6E7A9934989587480474794FFF36CDEDE21B019";
            Package.Check(b.exeSha256==exe && Package.Hash(Path.Combine(dir,b.entry))==cmd,
                          "Изменён EXE или сценарий запуска " + b.entry);
        }
        public void Verify(Build b)
        {
            string dir=Folder(b);
            Package.Plain(dir);
            Package.Check(Package.Hash(Path.Combine(dir,"HockeyOffice.exe"))==b.exeSha256 &&
                          Package.Product(dir)==b.productVersion && Package.Resources(dir)==b.resourcesSha256,
                          "Изменён EXE, VERSION или ресурсы. Выберите другую версию.");
            Pinned(b,dir);
        }

        public Build Install(string zip, Manifest m)
        {
            zip=Path.GetFullPath(zip);
            Package.Plain(zip);
            Package.Check(Package.CI.Equals(Path.GetExtension(zip),".zip") && Package.ValidHash(m.zipSha256)
                && Package.CI.Equals(m.file,Path.GetFileName(zip)), "Проверьте имя Windows ZIP и SHA-256.");
            string hash=m.zipSha256.ToUpperInvariant();
            using (Lock())
            using (var source=File.Open(zip,FileMode.Open,FileAccess.Read,FileShare.Read))
            {
                Package.Check(source.Length<=2147483648L && Package.Digest(source)==hash,"SHA-256 архива не совпадает.");
                source.Position=0; // keep the same read-only handle locked until extraction completes
                var s=Read();
                var known=s.versions.FirstOrDefault(b=>b.zipSha256==hash);
                if (known!=null) { Verify(known); return known; }
                var item=new Build { id=Id(hash), zipSha256=hash, entry=Entry(hash), profile=Profile(hash),
                    status=hash==Stable?"accepted":"candidate", file=m.file, installedUtc=DateTime.UtcNow.ToString("o"),
                    version=m.version, branch=m.branch, sha=m.sha, description=m.description };
                item.path="Versions/"+item.id;
                string stage=Path.Combine(Ensure("Staging"),Guid.NewGuid().ToString("N"));
                Package.Check(!Directory.Exists(stage) && !Directory.Exists(Folder(item)), "Папка сборки уже существует. Данные не заменены.");
                Directory.CreateDirectory(stage);
                try
                {
                    Package.Unpack(source,stage);
                    item.productVersion=Package.Product(stage);
                    item.exeSha256=Package.Hash(Path.Combine(stage,"HockeyOffice.exe"));
                    Package.Check(String.IsNullOrEmpty(m.exeSha256) || Package.CI.Equals(item.exeSha256,m.exeSha256),
                                  "EXE не совпадает с манифестом.");
                    item.resourcesSha256=Package.Resources(stage);
                    Pinned(item,stage);
                    if (hash==Stable || hash==Preview)
                    {
                        bool first=hash==Stable;
                        item.version=first?"0.41.9":"0.41.9 + G5 Preview";
                        item.branch=first?"archive/v0.41.9":"experiment/v0.41.9-rc1-preview";
                        item.sha=first?"d8a445d7dfbeb2824df85d6c80cfd2566918f1cd":"97d63c1b3a7800eba5f2aadb8d85164b50c813cd";
                        item.description=first?"Обновлены контракты, бюджет клуба и решения менеджеров по составу и обменам.":
                            "Добавлены история сделок, итоги сезонов, награды и рекорды. Для тестов выделена отдельная карьера.";
                    }
                    if (String.IsNullOrWhiteSpace(item.version)) item.version=item.productVersion;
                    if (String.IsNullOrWhiteSpace(item.description)) item.description="Локальная тестовая сборка. Список изменений не указан.";
                    if (hash==Stable) s.current=s.accepted=item.id;
                    s.versions.Add(item);
                    Validate(s);
                    Directory.Move(stage,Folder(item));
                    try { Write(s); }
                    catch
                    {
                        // Retain a completed package if the registry could not be committed.
                        if (Directory.Exists(Folder(item)) && !Directory.Exists(stage))
                            Directory.Move(Folder(item),Path.Combine(Ensure("RegistryBackups"),"unregistered-"+Guid.NewGuid().ToString("N")));
                        throw;
                    }
                    return item;
                }
                finally
                {
                    // Only the fresh, private staging directory can be removed.
                    if (Directory.Exists(stage) && Path.GetDirectoryName(Path.GetFullPath(stage))==Path.Combine(Game,"Staging"))
                    {
                        Package.Plain(stage);
                        Directory.Delete(stage,true);
                    }
                }
            }
        }
        public Build Switch(string id)
        {
            using (Lock())
            {
                var s=Read();
                var chosen=s.Get(id??s.previous);
                Verify(chosen);
                if (chosen.id!=s.current)
                {
                    s.previous=s.current;
                    s.current=chosen.id;
                    Write(s);
                }
                return chosen;
            }
        }
        public void Start(string id, string isolatedLocal=null)
        {
            var b=Read().Get(id);
            Verify(b);
            var appData=isolatedLocal??Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            Package.Plain(Home(b,appData));
            var psi=new ProcessStartInfo { UseShellExecute=false, WorkingDirectory=Folder(b), CreateNoWindow=true };
            psi.EnvironmentVariables["LOCALAPPDATA"]=appData;
            psi.EnvironmentVariables["HOCKEY_HOME"]=Home(b,appData);
            psi.EnvironmentVariables.Remove("HOCKEY_OPENING31");
            psi.EnvironmentVariables.Remove("HOCKEY_G21_LOG");
            if (b.entry=="HockeyOffice.exe") psi.FileName=Path.Combine(Folder(b),b.entry);
            else
            {
                // Both command names and their bytes are pinned. No imported script is run.
                psi.FileName=Path.Combine(Environment.SystemDirectory,"cmd.exe");
                psi.Arguments="/d /v:off /c .\\"+b.entry;
            }
            using (var child=Process.Start(psi))
                if (b.entry!="HockeyOffice.exe" && child.WaitForExit(4000))
                    Package.Check(child.ExitCode==0,"Не удалось запустить "+b.entry);
        }
    }
}
