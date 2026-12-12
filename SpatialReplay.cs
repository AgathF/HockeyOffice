using System;
using System.Collections.Generic;
using System.Xml.Serialization;

namespace HockeyOffice
{
    public partial class PeriodGame
    {
        // Per frame: puck XY, owner, pass result, from/to/interceptor, origin and target XY,
        // probability (percent), then twelve (squad index, X, Y) triples. 255 = empty slot.
        internal const int FrameSize=48,EmptySlot=255;
        readonly List<byte> frames=new List<byte>();
        internal byte[] ArchivedSheet;
        int parkedFrameCount;
        internal bool FramesParked {get{return parkedFrameCount>0;}}
        internal void ParkReplay(){
            if(ArchivedSheet==null || frames.Count==0)return;
            parkedFrameCount=frames.Count/FrameSize;
            frames.Clear();frames.TrimExcess();
        }
        void RestoreFrames(){
            if(parkedFrameCount==0)return;
            var sheet=Career.ReadOfficial(ArchivedSheet);
            frames.AddRange(sheet.frames);parkedFrameCount=0;
        }
        [XmlElement(DataType="base64Binary")]
        public byte[] PositionFrames {
            get{RestoreFrames();return frames.ToArray();}
            set{parkedFrameCount=0;frames.Clear();if(value!=null){if(value.Length%FrameSize!=0)throw new FormatException("Повреждён повтор матча.");frames.AddRange(value);}}
        }
        public bool ShouldSerializePositionFrames(){return Spatial && FrameCount>0;}
        internal int FrameCount {get{return parkedFrameCount>0?parkedFrameCount:frames.Count/FrameSize;}}
        internal byte FrameValue(int frame,int offset){RestoreFrames();return frames[frame*FrameSize+offset];}
        static byte QuarterMetre(double metres){return (byte)Math.Round(Limit(metres,0,60)*4);}
        byte SquadSlot(MatchPlayer p){return p==null?(byte)EmptySlot:(byte)Squad.IndexOf(p);}
        void RecordPositions(MatchPlayer[][] units,MatchPlayer[] keepers){
            if(!Spatial)return;
            frames.Add(QuarterMetre(PuckX));frames.Add(QuarterMetre(PuckY));frames.Add(SquadSlot(Squad.Find(p=>p.Id==Carrier)));
            frames.Add((byte)(passResult+bankWall*16));frames.Add(SquadSlot(passFrom));frames.Add(SquadSlot(passTo));frames.Add(SquadSlot(passCut));
            frames.Add(QuarterMetre(passResult==0?0:fromX));frames.Add(QuarterMetre(passResult==0?0:fromY));
            frames.Add(QuarterMetre(passResult==0?0:aimX));frames.Add(QuarterMetre(passResult==0?0:aimY));
            frames.Add((byte)(passResult==0?0:Math.Round(passChance*100)));
            for(int side=0;side<2;side++)for(int slot=0;slot<6;slot++){
                var p=slot==5&&!EmptyNet[side]?keepers[side]:slot<units[side].Length?units[side][slot]:null;
                frames.Add(SquadSlot(p));frames.Add(QuarterMetre(p==null?0:p.X));frames.Add(QuarterMetre(p==null?0:p.Y));
            }
        }
        internal int PassOutcome(int i){return FrameValue(i,3)%16;}
        internal int PassWall(int i){return FrameValue(i,3)/16;}
        internal string PassCaption(int i){
            int result=PassOutcome(i);
            if(result==0){int id=FrameValue(i,2);return id==EmptySlot?"Шайба свободна":"С шайбой · "+Squad[id].Name;}
            return Squad[FrameValue(i,4)].Name+(PassWall(i)>0?" → борт → ":" → ")+Squad[FrameValue(i,5)].Name+"   ·   "+
                (result==1?"точно":result==2?"перехват · "+Squad[FrameValue(i,6)].Name:"шайба свободна")+"   ·   шанс паса "+FrameValue(i,11)+"%";
        }
    }
}
