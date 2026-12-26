using System;
using System.IO;
using System.Windows.Forms;

namespace HockeyOffice
{
    // Local presentation preference. It does not grant management or network permissions.
    internal static class TesterView21
    {
        static string Path21=>Path.Combine(Path.GetDirectoryName(Saves.FileFor(0)),"profile.tools");
        internal static bool Read()
        {
            try {return File.Exists(Path21) && File.ReadAllText(Path21).Trim()=="on";}
            catch(Exception e) when(e is IOException || e is UnauthorizedAccessException){return false;}
        }
        internal static bool Enabled {get;set;}=Read();

        internal static CheckBox Setting(Action apply)
        {
            var box=new CheckBox {Name="TesterView21",Text="Режим тестера и разработчика",AutoSize=true,
                Checked=Enabled,AccessibleDescription="Источники данных, прогнозы и матчи без записи в карьеру."};
            box.CheckedChanged+=(s,e)=>{
                if(Enabled==box.Checked)return;
                Enabled=box.Checked;
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(Path21));
                    File.WriteAllText(Path21,Enabled?"on":"off");
                }
                catch(Exception ex) when(ex is IOException || ex is UnauthorizedAccessException)
                {
                    box.Text="Режим тестера (изменение только до выхода)";
                }
                apply();
            };
            return box;
        }

        internal static string Country(string text)
        {
            if(Enabled || text==null)return text;
            return text.Replace("По биографии","Страна").Replace("Страна по справочнику","Страна")
                .Replace("Страна в статистике","Страна").Replace("источники расходятся","статус требует уточнения")
                .Replace("(справочник · ","(также указана ").Replace("по справочнику, статус","статус");
        }

        internal static string Review(string text)
        {
            if(Enabled || text==null)return text;
            int at=text.IndexOf(" Источник:",StringComparison.Ordinal);
            return at<0?text:text.Substring(0,at);
        }
    }
}
