using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace HockeyOffice
{
    // One immutable baseline per player. Transfers carry it to the new team.
    public sealed class SeasonStart
    {
        [XmlAttribute] public int Year;
        [XmlAttribute] public int Day;
        [XmlAttribute] public int Team;
        [XmlAttribute] public int Rating;
        [XmlAttribute] public int Wage;
        [XmlAttribute] public int MarketWage;
        [XmlAttribute] public int Fee;
        [XmlAttribute] public string Source;
        [XmlAttribute] public int[] Skills;
    }
    public partial class Player
    {
        public SeasonStart Opening;
    }
    internal sealed class ProgressRow
    {
        internal Player P;
        internal SeasonStart Start;
        internal int Fee,Market;
        internal int RatingDelta {get{return P.Overall-Start.Rating;}}
        internal int? FeeDelta {get{return Start.Team<0?(int?)null:Fee-Start.Fee;}}
        internal int MarketDelta {get{return Market-Start.MarketWage;}}
        internal int Gain {get{return P.Attributes.Sum()-Start.Skills.Sum();}}
        internal int Change(int index){return P.Attributes[index]-Start.Skills[index];}
        internal string[] Labels {get{return P.Position=="Вратарь"?Hockey.GoalieSkills:Hockey.Skills;}}
        internal static string Signed(int value){return value.ToString("+0;−0;0");}
        internal string KeyChange {
            get {
                int i=Enumerable.Range(0,6).OrderByDescending(k=>Math.Abs(Change(k))).ThenByDescending(k=>Change(k)).First();
                return Change(i)==0?"—":Labels[i]+" "+Signed(Change(i));
            }
        }
        internal string Detail(Career c){
            string club=Start.Team<0?"Свободный агент":Hockey.Clubs[Start.Team];
            var pairs=Enumerable.Range(0,6).Select(i=>Labels[i]+" "+Start.Skills[i]+" → "+P.Attributes[i]+(Change(i)==0?"":" ("+Signed(Change(i))+")")).ToArray();
            return P.Name+"  ·  "+P.Position+"  ·  "+Start.Source+" "+c.DateOf(Start.Day)+"  ·  "+club+
                "\r\n"+string.Join("    ·    ",pairs.Take(3))+"\r\n"+string.Join("    ·    ",pairs.Skip(3))+
                "\r\nРыночный оклад "+Start.MarketWage+" → "+Market+" ("+Signed(MarketDelta)+") млн ₽/год    ·    По контракту "+
                (Start.Team<0?"—":Start.Wage.ToString())+" → "+P.Wage+" млн ₽/год"+
                "\r\nЦена перехода "+(Start.Team<0?"свободный агент":Start.Fee.ToString())+" → "+Fee+" млн ₽. Влияют форма, рейтинг и дефицит замены в клубе.";
        }
    }
    public partial class Career
    {
        internal void CaptureOpening(Player p,string source){
            p.Opening=new SeasonStart{Year=SeasonYear,Day=Day,Team=p.Team,Source=source,Rating=p.Overall,Wage=p.Wage,
                MarketWage=MarketWage(p),Fee=ClubFee(p),Skills=(int[])p.Attributes.Clone()};
        }
        internal void CaptureSeason(){
            foreach(var p in Players.Where(p=>!p.Retired))CaptureOpening(p,"Старт сезона");
        }
        internal void RestoreProgress(){
            Dictionary<string,Player> opening=null;
            foreach(var p in Players.Where(p=>!p.Retired)){
                var start=p.Opening;
                if(start!=null && start.Year==SeasonYear && start.Skills!=null && start.Skills.Length==6 && start.Day<=Day)continue;
                if(SeasonYear==2026 && Day>0){
                    if(opening==null)opening=New(Club).Players.ToDictionary(x=>x.Id);
                    Player old;
                    if(opening.TryGetValue(p.Id,out old)){
                        p.Opening=old.Opening;p.Opening.Source="По стартовой базе";continue;
                    }
                }
                CaptureOpening(p,Day==August(SeasonYear)?"Старт сезона":"С обновления");
            }
        }
        internal ProgressRow Progress(Player p){
            if(p==null||p.Team!=Club||p.Retired)return null;
            if(p.Opening==null||p.Opening.Year!=SeasonYear)CaptureOpening(p,"С первого наблюдения");
            return new ProgressRow{P=p,Start=p.Opening,Fee=ClubFee(p),Market=MarketWage(p)};
        }
        internal ProgressRow[] ClubProgress(){
            return Players.Where(p=>!p.Retired&&p.Team==Club).Select(Progress).ToArray();
        }
    }
}
