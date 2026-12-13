// Standalone read-only audit of a fresh state. No Advance, save/load, matches or UI.
using System;
using System.IO;
using System.Reflection;
using System.Linq;
using System.Text;
using System.Globalization;
using HockeyOffice;
class AuditG4 {
 static BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Static;
 static object Call(Career g,string name,params object[] args) {
    var m=typeof(Career).GetMethods(flags).Single(x=>x.Name==name&&x.GetParameters().Length==args.Length);
    return m.Invoke(g,args);
 }
 static object Val(object v,string name) {var f=v.GetType().GetField(name,flags); return f!=null?f.GetValue(v):v.GetType().GetProperty(name,flags).GetValue(v,null);}
 static string T(params object[] a){return String.Join("\t",a.Select(x=>Convert.ToString(x).Replace("\t"," ").Replace("\n"," ").Replace("\r"," "))); }
 static StreamWriter FileT(string name,string header){var f=new StreamWriter("inputs/"+name+".tsv",false,new UTF8Encoding(false));f.WriteLine(header.Replace(' ','\t'));return f;}
 static Career Init(int club){return (Career)Call(null,"New",club,(int?)42191);}
 static void Main(){
  System.Threading.Thread.CurrentThread.CurrentCulture=CultureInfo.InvariantCulture;
  var c=Init(4);
  using(var f=FileT("day0","id name pool team aff mhl birth pos ovr face wage ad cap exempt years end twoWay junior signed bonus source")){
    foreach(var pool in new[]{"Players","Farm","Independent41","Youth41"})
    foreach(var p in (System.Collections.Generic.List<Player>)Val(c,pool))
     f.WriteLine(T(p.Id,p.Name,pool,p.Team,p.AffiliateId,p.JuniorClub41,p.BirthYear,p.Position,p.Overall,p.FaceoffRating,p.Wage,p.OpeningCommercial,Call(c,"CapCharge",p),p.OpeningExempt,p.Years,p.ContractEnd41,p.TwoWay,p.JuniorRights,p.Signed,p.TopThreeBonus41,p.Source));
  }
  using(var f=FileT("teams","team other game_cap game_wages_rub ad_excess farm signing")){
   for(int i=0;i<22;i++)f.WriteLine(T(i,c.OtherPayroll[i],c.Payroll(i),Call(c,"AnnualWages",i),Call(c,"ExtraCap41",i,null,null),Call(c,"FarmPayroll",i),Call(c,"SigningCharge",i)));
  }
  using(var f=FileT("quotes","buyer seller wanted offered same valid gap factor premium required rival bandAccept cashAccept credit finalAccept bid bidReason")){
   foreach(int b in new int[]{2,7,17}){
    var g=Init(b);
    var all=g.Players.Where(x=>x.Team>=0&&!x.Retired&&!x.Relief&&!x.InSystem).ToArray();
    foreach(var w in all.Where(x=>x.Team!=b)){
     int s=w.Team;double a=(double)Call(g,"TradeValue",w,s);
     int m=s==0?4:3,r=(int)Call(g,"RivalPremium",w,b),prem=(int)Call(g,"ReplacementPremium",w);
     int buy=(int)Val(Call(g,"Quote",w,b,true,2,1,0),"Accept");
     object bid=Call(g,"BuyingPrice",w,b);
     foreach(var o in all.Where(x=>x.Team==b)){
      bool same=w.Position==o.Position;
      double gap=a-(double)Call(g,"TradeValue",o,s);
      int req=(int)Math.Ceiling(m*Math.Max(0,gap))+(same?0:prem);
      int raw=r+(int)Val(Call(g,"PriceBand",req,w.Id+"/"+o.Id,b,true,2),"Accept");
      int credit=Math.Min(Math.Max(1,(int)Math.Round(.35*(int)Call(g,"MarketWage",o)*(same?1:.6))),Math.Max(0,buy-r-1));
      int accept=(int)Val(Call(g,"SwapQuote",w,o,req,2),"Accept");
      bool ok=(bool)Call(g,"CanSwap",w,o)&&(same||all.Count(x=>x.Team==s&&x.Position==w.Position)>1);
      f.WriteLine(T(b,s,w.Id,o.Id,same,ok,gap,m,prem,req,r,raw,buy,credit,accept,Val(bid,"Value"),Val(bid,"Reason")));
     }
    }
    if(g.Day!=0)throw new Exception("unexpected day");
   }
  }
 }
}
