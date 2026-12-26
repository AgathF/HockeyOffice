using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace HockeyOffice
{
    public partial class Career
    {
        internal ScoutSlice31 IntelSlice9(int t,Player p)
        {
            bool g=Keeper42(p);
            var obs=KnownTo9(t,p);
            byte[] data=obs?.V??p.Press9;
            int n=Skills31.For(g).Length;
            int pad=AgePad9(p,obs);
            int radius=data==null?20:Radius9(obs)*3/2+pad;
            Band9(t,p,out int lower,out int upper);
            var slice=new ScoutSlice31{Intel9=true,Schema344=3,Club=t,Id=p.Id,Kind=g?"G":"S",
                Day=obs?.D??p.PressDay9,Behavior342=obs?.B??0,Map=obs?.M??"??????",
                Min=new byte[n],Max=new byte[n],RatingLow36=(byte)lower,RatingHigh36=(byte)upper};
            for(int i=0;i<n;i++)
            {
                Bounds9(data==null?Neutral9(p):data[offset9+i],radius,out int a,out int b);
                slice.Min[i]=(byte)a;
                slice.Max[i]=(byte)b;
            }
            if(obs!=null && obs.F>0)
            {
                int aging=Math.Min(8,Math.Max(0,Day-obs.ForecastDay)/60);
                int extra=aging+(p.ReturnDay>Day || p.RehabDays>0?2:0)+(obs.R==RoleCode9(p)?0:2);
                slice.FutureLow=Math.Max(1,obs.F-extra);
                slice.FutureWidth=Math.Min(99,obs.F+obs.W-1+extra)-slice.FutureLow+1;
            }
            return slice;
        }


        internal string IntelNote9(int t,Player p)
        {
            if(t==Club && OwnNow27(p))return "Рейтинг и навыки известны точно";
            var obs=KnownTo9(t,p);
            if(obs==null)return p.Press9==null?"Пока нет данных · ориентир по возрасту":
                "Публичная оценка · "+DateOf(p.PressDay9)+" · низкая уверенность";
            int age=Day-obs.D;
            Band9(t,p,out int lo,out int hi);
            int span=hi-lo;
            string confidence=span<=6 && obs.N>=3?"высокая":span<=10?"средняя":"низкая";
            string trend="пока мало наблюдений для оценки динамики";
            if(obs.D>obs.First)
            {
                bool separated=lo>obs.High || hi<obs.Low;
                int shift=(lo+hi-obs.Low-obs.High)/2;
                trend=obs.D-obs.First>=90 && obs.N>=4 && separated?
                    (shift>0?"возможен прогресс":"возможен спад"):
                    separated || Math.Abs(shift)>=2?"оценка пересмотрена, изменение навыков не подтверждено":
                    "интервалы пересекаются, явной динамики нет";
            }
            return "Наблюдений "+obs.N+" · "+age+" дн. назад · уверенность "+confidence+
                (age>=60?" · обновите данные":"")+" · "+trend;
        }

        // Projection for the next two seasons, based on the observer's current
        // level, age and history. No career potential is read or rounded here.
        int ForwardIntel9(int t,Player p)
        {
            int age=p.AgeIn(SeasonYear);
            double change=age<=19?3.5:age<=22?2.5:age<=25?1.4:age<=29?0:-Math.Min(5,.6*(age-29));
            var obs=KnownTo9(t,p);
            if(obs!=null && obs.N>=4 && obs.D-obs.First>=90)
            {
                double old=(obs.Low+obs.High)*.5;
                double shift=obs.V[0]-old;
                double candidate=Measurements.Bound(shift*365/(obs.D-obs.First),-4,5);
                change=.65*change+.35*candidate*2;
            }
            return LimitIntel9(Estimate9(t,p)+change);
        }

        internal void CheckIntel9()
        {
            if(IntelVersion9<0 || IntelVersion9>1 || IntelDay9>Day || IntelDay9< -1)
                throw new InvalidDataException("Проверьте версию и дату наблюдений.");
            if(IntelVersion9==0)return;
            foreach(var p in IntelPool9())
            {
                if(p==null)continue;
                int length=offset9+Skills31.For(Keeper42(p)).Length;
                bool Valid(byte[] data)=>data!=null && data.Length==length && data.All(x=>x>=1 && x<=99);
                if(p.Press9!=null && (!Valid(p.Press9) || p.PressDay9<0 || p.PressDay9>Day))
                    throw new InvalidDataException("Повреждена открытая оценка игрока.");
                if(p.Sights9==null || p.Sights9.Count==0)continue;
                if(p.Sights9.Any(x=>x==null || x.T<0 || x.T>=Hockey.Clubs.Length || x.First<0 ||
                    x.First>x.D || x.D>Day || x.Low<1 || x.High>99 || x.Low>=x.High || x.N<1 || x.N>999 ||
                    x.Q<1 || x.Q>1200 || x.ForecastDay>x.D || x.ForecastDay<0 ||
                    x.F>0 && (x.W<5 || x.F+x.W>100) || x.B>(Keeper42(p)?3:15) || x.M!=null && !Skills31.ValidMap(x.M) ||
                    !Valid(x.V)) || p.Sights9.Select(x=>x.T).Distinct().Count()!=p.Sights9.Count)
                    throw new InvalidDataException("Повреждено наблюдение клуба или повторился наблюдатель.");
            }
        }
    }
}
