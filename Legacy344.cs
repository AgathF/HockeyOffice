using System;
using System.IO;
using System.Security.Cryptography;

namespace HockeyOffice
{
    // Do not load RC6 into the RC11 assembly context. The frozen engine keeps
    // its original serializer, math, match snapshots and cooperative protocol.
    internal static class Legacy344
    {
        internal static string VerifiedFile()
        {
            string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"LegacyRC6.bin");
            using(var sha=SHA256.Create())
            using(var stream=File.OpenRead(path))
                if(BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","")!="1B108E1462F005715BE2139365F8749E68013DAAAB9847F1FE5D03F324217117")
                    throw new InvalidDataException("Проверьте файл сравнения RC6 из комплекта Windows.");
            return path;
        }

        internal static void Run(bool coop)
        {
            string path=VerifiedFile();
            var home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "HockeyOffice-042-RC11-Data-Comparison");
            Directory.CreateDirectory(home);
            Environment.SetEnvironmentVariable("HOCKEY_HOME",home);
            var domain=AppDomain.CreateDomain("RC6 comparison",null,new AppDomainSetup {
                ApplicationBase=AppDomain.CurrentDomain.BaseDirectory });
            try { domain.ExecuteAssembly(path,coop?new[]{"--coop"}:new string[0]); }
            finally { AppDomain.Unload(domain); }
        }
    }
}
