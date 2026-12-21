using System;
using System.IO;
using System.Xml.Serialization;
using System.Globalization;
using System.Linq;

namespace HockeyOffice
{
    internal static class SaveNumber13Checks
    {
        static void Same(double x,double y)
        {
            if(BitConverter.DoubleToInt64Bits(x)!=BitConverter.DoubleToInt64Bits(y))
                throw new InvalidDataException("Binary64 progress differs");
        }
        static int Main(string[] args)
        {
            try
            {
                CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo("ru-RU");
                var bits=4631907034387293542L;
                double n=BitConverter.Int64BitsToDouble(bits);
                var ser=new XmlSerializer(typeof(Player));
                var input=new Player{Id="test",Morale=n,PracticeProgress=n,Fatigue=n,Rhythm=n,MinutesCredit=n,
                    Progress33=new DevelopmentLog33{Rust=n/4,Acute=n/16}};
                var sw=new StringWriter();
                ser.Serialize(sw,input);
                var result=(Player)ser.Deserialize(new StringReader(sw.ToString()));
                foreach(double v in new[]{result.Morale,result.PracticeProgress,result.Fatigue,result.Rhythm,result.MinutesCredit,
                    result.Progress33.Rust*4,result.Progress33.Acute*16})Same(n,v);
                var old=(Player)ser.Deserialize(new StringReader("<Player><Fatigue>0.5</Fatigue><Morale>47.67896</Morale></Player>"));
                Same(0.5,old.Fatigue);Same(50,old.Rhythm);Same(47.67896,old.Morale);
                for(int i=-10000;i<=10000;i++)
                {
                    double v=BitConverter.Int64BitsToDouble(bits+i);
                    Same(v,SaveNumber13.Decode(SaveNumber13.Encode(v)));
                }
                foreach(long raw in new[]{0L,long.MinValue,1L,-9223372036854775807L})
                {
                    double v=BitConverter.Int64BitsToDouble(raw);
                    Same(v,SaveNumber13.Decode(SaveNumber13.Encode(v)));
                }
                bool rejected=false;
                try{SaveNumber13.Decode("#7FF0000000000000");}catch(InvalidDataException){rejected=true;}
                if(!rejected)throw new InvalidDataException("Nonfinite input");
                Console.WriteLine("PASS 7 progress fields, RC13 decimals, 20001 neighbours, signed zero, subnormals, invalid value");
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }
}
