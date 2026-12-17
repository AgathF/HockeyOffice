using System;
using System.IO;

namespace HockeyOffice
{
    // An opt-in, isolated example with prepared dates. No simulated full season.
    internal static class Demo7
    {
        internal const int Down=1;
        internal static readonly int Up=Registry7.Slot(105);
        internal static Career Prepare(bool fall=true,bool replace=true)
        {
            var c=Career.NewOffice31(Down,72341);
            c.Enable7(true);
            foreach(int t in c.Vhl7()) c.File7(t).Wants=replace && t==Up;
            c.Accounts[Down].Condition=fall?43:79;
            c.Cash[Down]=650;c.Accounts[Down].LastCash=650;c.Accounts[Down].OpeningMillions=650;
            c.Accounts[Down].Debt=55*1000000L;
            c.Accounts[2].Trust=41;
            c.File7(Registry7.Slot(96)).Wants=true;
            return c;
        }
        internal static void At(Career c,int month,int day)
        {
            c.Day=(new DateTime(c.SeasonYear+1,month,day)-Fixture.Start).Days;
            c.Commission7();
        }

        internal static void Install()
        {
            string root=Environment.GetEnvironmentVariable("HOCKEY_HOME");
            if(string.IsNullOrEmpty(root))root=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            Environment.SetEnvironmentVariable("HOCKEY_HOME",Path.Combine(root,"HockeyOffice-G7-Demo"));
            string active=Saves.FileFor(Down);
            if(File.Exists(active))return;
            string folder=Path.Combine(Path.GetDirectoryName(active),"club-1-careers");
            var c=Prepare();
            c.CareerName="G7 · Демо · Исправить замечание";
            At(c,1,15);At(c,3,1);
            string march=Path.Combine(folder,"save-g7-march.xml");
            if(!File.Exists(march))Saves.Write(c,march);
            At(c,3,15);At(c,4,15);
            c.Day=Career.August(c.SeasonYear+1)-1;
            c.Settled41=c.SeasonYear;
            c.CareerName="G7 · Демо · Накануне перехода";
            c.Receive("HockeyOffice","Демонстрационная карьера G7","Сезон подготовлен без розыгрыша регулярки. Это вымышленная ситуация. Нажмите «Следующий день», затем откройте «Карьера → Лицензирование → Состав лиг». Для проверки оздоровления загрузите ручную копию от 1 марта.",c.Day);
            string july=Path.Combine(folder,"save-g7-july.xml");
            if(!File.Exists(july))Saves.Write(c,july);
            c.CareerName="G7 · Демо · Северсталь";
            Saves.Write(c,active);
        }
    }
}
