using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;

namespace HockeyOffice
{
    // Optional biographical dates. No changes to the season year, RNG or saved draft eligibility.
    internal static class Birth21
    {
        const string Digest="7F539ECFF91A2BDBD256B6BCFED7D0CBFAE271C60311EF4B9E58D3459B83FB1B";
        static readonly Lazy<Dictionary<string,DateTime>> Dates=new Lazy<Dictionary<string,DateTime>>(
            ()=>Read(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Birth21.csv")));

        internal static Dictionary<string,DateTime> Read(string path)
        {
            var result=new Dictionary<string,DateTime>(StringComparer.Ordinal);
            if(!File.Exists(path))return result;
            const string error="Справочник дат рождения повреждён. Распакуйте архив игры целиком в новую папку.";
            if(new FileInfo(path).Length>65536)throw new InvalidDataException(error);
            byte[] data=File.ReadAllBytes(path);
            using(var sha=SHA256.Create())
                if(BitConverter.ToString(sha.ComputeHash(data)).Replace("-","")!=Digest)
                    throw new InvalidDataException(error);
            using(var reader=new StringReader(System.Text.Encoding.UTF8.GetString(data)))
            {
                if(reader.ReadLine()!="id;seasonYear;yyyyMMdd")throw new InvalidDataException(error);
                string row;
                while((row=reader.ReadLine())!=null)
                {
                    var r=row.Split(';');
                    result.Add(r[0]+";"+r[1],DateTime.ParseExact(r[2],"yyyyMMdd",CultureInfo.InvariantCulture));
                }
            }
            return result;
        }

        internal static bool Lookup(Player p,out DateTime date) =>
            Dates.Value.TryGetValue(p.Id+";"+p.BirthYear.ToString(CultureInfo.InvariantCulture),out date);
    }

    public partial class Player
    {
        internal bool DisplayBirth21(out DateTime birth)
        {
            if(Opening8.Birthday(this,out birth) || Career.BirthVhl344(this,out birth))return true;
            if(BirthYear<1 || BirthYear>9999)return false;
            if(BirthMD9==0 && Birth21.Lookup(this,out birth))return true;
            int md=BirthMD9>0?BirthMD9:Dates9.Known(this);
            int m=md/100,d=md%100;
            if(m<1 || m>12 || d<1 || d>DateTime.DaysInMonth(BirthYear,m))return false;
            birth=new DateTime(BirthYear,m,d);
            return true;
        }

        internal string BirthOrigin21()
        {
            if(Opening8.Birthday(this,out _))return "Дата рождения · стартовая база лиг";
            if(Career.BirthVhl344(this,out _))return "Дата рождения · анкета ВХЛ";
            if(ModelBirth9)return "Дата рождения · создана игрой";
            if(Birth21.Lookup(this,out _))
            {
                string key=Profile31?.Origin341?.RatingId;
                string source=key!=null && key.StartsWith("nhl",StringComparison.Ordinal)?"НХЛ · "+key.Substring(3):"профиль лиги";
                return "Дата рождения · "+source;
            }
            if(BirthMD9>0)return "Дата рождения · анкета игрока";
            return "Известен только год рождения";
        }

        internal string BirthLabel21(DateTime birth)
        {
            return birth.ToString(Id==Mammoth9.Id?"d MMMM yyyy":"dd.MM.yyyy",CultureInfo.GetCultureInfo("ru-RU"));
        }
    }
}
