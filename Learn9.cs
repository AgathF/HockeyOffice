using System;
using System.ComponentModel;
using System.Web.Script.Serialization;
using System.Xml.Serialization;

namespace HockeyOffice
{
    public partial class Player
    {
        // Authority-only attributes. Quantization makes XML round trips exact.
        [XmlAttribute,DefaultValue(0),ScriptIgnore] public int Mature9,PeakSpan9;
        [XmlAttribute,DefaultValue(0d),ScriptIgnore] public double Pace9,Decline9;

        internal void Learn9(int seed)
        {
            if(PeakSpan9>0 || string.IsNullOrEmpty(Id))return;
            double Draw(string key)=>Development33.Sample(Id,seed,key);
            double z=Draw("learn/a")+Draw("learn/b")+Draw("learn/c")+Draw("learn/d")-2;
            double tail=Draw("learn/tail");
            if(Pace9==0)Pace9=Math.Round(tail<.004?1.72+.28*Draw("learn/fast"):
                Math.Max(.60,Math.Exp(.31*z)),3);
            int position=Position=="Вратарь"?2:Position=="Защитник"?1:0;
            if(Mature9<17 || Mature9>23)
                Mature9=17+(int)(3.5*(Draw("learn/start")+Draw("learn/finish")));
            // Retain the peak supplied with an opening profile. Prospects have
            // their own window, including a possible early plateau or late peak.
            if(PeakAge<=0 || Profile31?.Model=="generated-3" && Profile31.Day>0)
                PeakAge=22+position+(Mature9-17)/2+(int)(4*Draw("learn/peak"));
            PeakSpan9=1+(int)(4*Draw("learn/span"));
            Decline9=Math.Round(.73+.59*Draw("learn/decline"),3);
        }
    }
}
