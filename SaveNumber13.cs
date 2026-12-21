using System;
using System.Globalization;
using System.IO;
using System.Xml;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // On .NET Framework XmlConvert.ToString(double) can lose the last bit.
    // Keep existing XML names and ordinary numbers, checking the actual reader.
    internal static class SaveNumber13
    {
        internal static string Encode(double value)
        {
            if(double.IsNaN(value) || double.IsInfinity(value))throw new InvalidDataException("Неверное значение развития.");
            long bits=BitConverter.DoubleToInt64Bits(value);
            string text=value.ToString("G17",CultureInfo.InvariantCulture);
            if(BitConverter.DoubleToInt64Bits(XmlConvert.ToDouble(text))==bits)return text;
            // Rare CLR decimal-parser edge cases, including signed zero.
            return "#"+bits.ToString("X16",CultureInfo.InvariantCulture);
        }

        internal static double Decode(string text)
        {
            double value=text!=null && text.Length==17 && text[0]=='#'
                ? BitConverter.Int64BitsToDouble(long.Parse(text.Substring(1),NumberStyles.AllowHexSpecifier,CultureInfo.InvariantCulture))
                : XmlConvert.ToDouble(text);
            if(double.IsNaN(value) || double.IsInfinity(value))throw new InvalidDataException("Неверное значение развития.");
            return value;
        }
    }

    public partial class Player
    {
        [XmlElement("Morale")] public string MoraleXml13
        {
            get=>SaveNumber13.Encode(Morale);
            set=>Morale=SaveNumber13.Decode(value);
        }
        [XmlElement("PracticeProgress")] public string PracticeProgressXml13
        {
            get=>SaveNumber13.Encode(PracticeProgress);
            set=>PracticeProgress=SaveNumber13.Decode(value);
        }
        [XmlElement("Fatigue")] public string FatigueXml13
        {
            get=>SaveNumber13.Encode(Fatigue);
            set=>Fatigue=SaveNumber13.Decode(value);
        }
        [XmlElement("Rhythm")] public string RhythmXml13
        {
            get=>SaveNumber13.Encode(Rhythm);
            set=>Rhythm=SaveNumber13.Decode(value);
        }
        [XmlElement("MinutesCredit")] public string MinutesCreditXml13
        {
            get=>SaveNumber13.Encode(MinutesCredit);
            set=>MinutesCredit=SaveNumber13.Decode(value);
        }
    }
}
