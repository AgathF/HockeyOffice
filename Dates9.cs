using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Xml.Serialization;

namespace HockeyOffice
{
    internal static class Dates9
    {
        // This is a separate, optional source of dates. None of the opening resources
        // changes, and the CSV is never a serialization dependency of a player.
        private const string Digest="F811196E5ECE49E30EA046B02B17EC7767A936B947C388247736A4D1AB6F1892";
        private static readonly Lazy<Dictionary<string,int>> Dates =
            new Lazy<Dictionary<string,int>>(()=>Read(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Birth9.csv")));

        // A negative entry indicates a confirmed alias already in a senior roster.
        internal static Dictionary<string,int> Read(string path)
        {
            var result=new Dictionary<string,int>(StringComparer.Ordinal);
            if(!File.Exists(path))return result;
            if(new FileInfo(path).Length>65536)throw new InvalidDataException("Проверьте размер Birth9.csv.");
            byte[] raw=File.ReadAllBytes(path);
            using(var sha=SHA256.Create())
                if(BitConverter.ToString(sha.ComputeHash(raw)).Replace("-","")!=Digest)
                    throw new InvalidDataException("Повреждён справочник Birth9.csv. Повторите импорт из таблицы G3.");
            using(var reader=new StringReader(System.Text.Encoding.UTF8.GetString(raw)))
            {
                if(reader.ReadLine()!="G9.1;MHL;1")throw new InvalidDataException("Версия Birth9.csv.");
                string row;
                while((row=reader.ReadLine())!=null)
                {
                    var r=row.Split(';');
                    int date=int.Parse(r[1],CultureInfo.InvariantCulture);
                    result.Add(r[0],r[2]=="1"?-date:date);
                }
            }
            return result;
        }

        internal static bool Alias(string id) =>
            id!=null && Dates.Value.TryGetValue(id,out var n) && n<0;

        internal static int Known(Player p)
        {
            if((Opening8.Birthday(p,out var birth) || Career.BirthVhl344(p,out birth)) && birth.Year==p.BirthYear)
                return birth.Month*100+birth.Day;
            if(p.Id!=null && p.Id.StartsWith("mhl",StringComparison.Ordinal) &&
                Dates.Value.TryGetValue(p.Id,out var n) && Math.Abs(n)/10000==p.BirthYear)
                return Math.Abs(n)%10000;
            return 0;
        }

        internal static int Generated(string id,int year)
        {
            // Stable per-person draw. Do not consume match, transfer or scouting RNG.
            uint n=2166136261u;
            foreach(char c in "birthday9/"+id)n=unchecked((n^c)*16777619u);
            var d=new DateTime(year,1,1).AddDays(n%(DateTime.IsLeapYear(year)?366u:365u));
            return d.Month*100+d.Day;
        }
    }

    public partial class Player
    {
        [XmlAttribute,DefaultValue(0)] public int BirthMD9;
        [XmlAttribute,DefaultValue(false)] public bool ModelBirth9;

        internal void Birth9(bool generated=false)
        {
            if(BirthMD9!=0 || BirthYear<1 || BirthYear>9999)return;
            int md=Dates9.Known(this);
            if(md>0){BirthMD9=md;ModelBirth9=false;}
            else if(generated && !string.IsNullOrEmpty(Id))
            {
                BirthMD9=Dates9.Generated(Id,BirthYear);
                ModelBirth9=true;
            }
        }

        // Continuous age, with integer boundaries on birthdays including leap years.
        // Unknown month/day is integrated approximately at midyear without storing a date.
        internal double Age9(DateTime date)
        {
            if(BirthYear<1 || BirthYear>9999)return AgeIn(date.Year);
            if(BirthMD9==0)return date.Year-BirthYear+(date.DayOfYear-1)/(DateTime.IsLeapYear(date.Year)?366.0:365.0)-.5;
            var dob=new DateTime(BirthYear,BirthMD9/100,BirthMD9%100);
            int full=date.Year-dob.Year;
            if(date.Date<dob.AddYears(full))full--;
            var last=dob.AddYears(full);
            return full+(date.Date-last).TotalDays/(dob.AddYears(full+1)-last).TotalDays;
        }
    }
}
