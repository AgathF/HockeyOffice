using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal static class Mammoth9Test
    {
        internal static void Require(bool ok,string message)
        {
            if(!ok)throw new InvalidDataException(message);
        }

        static int Seed(int club) => Enumerable.Range(1,10000).First(seed=>{
            var m=new Mammoth9(seed);
            return m.School==club && m.LegacyYear==2027 && m.Role=="Защитник" && m.Candidate.Age==18;
        });

        static void Distribution()
        {
            var draws=Enumerable.Range(1,20000).Select(x=>new Mammoth9(x)).ToArray();
            int rare=draws.Count(d=>d.Candidate.Max>=92);
            int core=draws.Count(d=>d.Candidate.Max>=85 && d.Candidate.Max<=90);
            int fox=draws.Count(d=>d.School==24);
            Require(draws.All(d=>d.School==30 || d.School==24) && fox>9600 && fox<10400,"schools");
            Require(draws.Select(d=>d.LegacyYear).Distinct().OrderBy(i=>i).SequenceEqual(new[]{2027,2028,2029}),"legacy dates");
            Require(draws.Select(d=>d.Weight).Distinct().OrderBy(i=>i).SequenceEqual(Enumerable.Range(90,16)),"weight");
            Require(draws.Select(d=>d.Candidate.Max).Distinct().OrderBy(i=>i).SequenceEqual(Enumerable.Range(82,15)) &&
                rare>850 && rare<1150 && core>15600 && core<16400,"potential");
            Require(draws.Select(d=>d.Role).Distinct().Count()==3 && draws.Select(d=>d.Hand).Distinct().Count()==2,"roles");
            var cases=draws.GroupBy(d=>new {d.Role,d.Aggression,d.Discipline}).Select(g=>g.First()).ToArray();
            Require(cases.Length==3*20*12,"all role, aggression and discipline combinations");
            int low=100, high=0;
            foreach(var d in cases)
            {
                var p=new Player{Id=Mammoth9.Id,Position=d.Role};
                GeneratedSkills342.Create(p,0,d.Candidate.Ready,new Random(d.Candidate.Seed));
                d.Prepare(p);
                Skills341.Refresh(p);
                Require(p.Contact==d.Aggression && p.Contact>=1 && p.Contact<=20 &&
                    p.Discipline==d.Discipline && p.Discipline>=88 && p.Discipline<=99 &&
                    p.FightTendency<=8 && p.Roughness<=22 && p.FoulRisk>=5 && p.FoulRisk<=20 &&
                    p.Overall>=59 && p.Overall<=69,"derived tendencies for "+d.Role);
                low=Math.Min(low,p.FoulRisk);
                high=Math.Max(high,p.FoulRisk);
                if(p.Profile31.Goalie)
                {
                    p.Id="ordinary-goalie";
                    Skills341.Refresh(p);
                    Require(p.Discipline==65 && p.Contact==9,"ordinary goalie defaults");
                }
            }
            Console.WriteLine("PASS {0} combinations, aggression 1-20, derived foul risk {1}-{2}",cases.Length,low,high);
            Console.WriteLine("20,000 draws: Foxes {0}, Mammoths {1}, 85-90 {2}, 92+ {3}",fox,draws.Length-fox,core,rare);
        }

        static void Gallery(string root)
        {
            var empty=Mammoth9.Folder(root);
            Require(empty==null && Mammoth9.ReadName(empty)==Mammoth9.PublicName && Mammoth9.Name(true)==Mammoth9.PublicName,"public alias");
            var local=Directory.CreateDirectory(Path.Combine(root,"LocalPlayers")).FullName;
            File.WriteAllText(Path.Combine(local,Mammoth9.Id+".txt"),"Тест Игрок");
            Require(Mammoth9.Folder(root)==empty,"incomplete pair");
            using(var b=new Bitmap(160,160))b.Save(Path.Combine(local,Mammoth9.Id+".jpg"),System.Drawing.Imaging.ImageFormat.Jpeg);
            Require(Mammoth9.ReadName(Mammoth9.Folder(root))=="Тест Игрок","portable pair");
            Require(Career.Awards.Length==76 && Career.Awards.Select((row,i)=>row.Length==4 && int.Parse(row[0])==i+1).All(x=>x),"award order");
            Require(Career.AwardText9(76,false).SequenceEqual(new[]{"76","?","Скрытое достижение","?"}) &&
                Career.AwardText9(76,true)[1]=="Сургутский мамонтенок" &&
                Career.AwardText9(75,false)==Career.Awards[74],"mask");
            var sheets=MedalArt.Sheets();
            try
            {
                Require(sheets.Take(4).All(s=>s!=null),"source sheets");
                using(var fallback=MedalArt.Icon(30,"30",true,sheets.Take(4).ToArray()))
                    Require(fallback.Width==84,"photo-free award fallback");
                foreach(int size in new[]{62,84,320})
                using(var closed=MedalArt.Icon(76,"М",false,sheets,size))
                using(var open=MedalArt.Icon(76,"М",true,sheets,size))
                {
                    Require(closed.Width==size && open.Width==size && closed.GetPixel(0,0).A==0 &&
                        open.GetPixel(0,0).A==0 && open.GetPixel(size/2,size/2).A==255 &&
                        closed.GetPixel(size/2,size/2)!=open.GetPixel(size/2,size/2),"distinct images");
                }
            }
            finally{foreach(var sheet in sheets)sheet?.Dispose();}
            Console.WriteLine("PASS public fallback, portable profile, collection, locked and earned icons at 62/84/320");
        }

        static void CheckLegacy(string root,string source,int age)
        {
            string input=Path.Combine(root,"july"+age+".xml"),output=Path.Combine(root,"august"+age+".xml");
            File.Copy(source,input);
            int goalie=Enumerable.Range(1,100000).First(n=>{
                var d=new Mammoth9(n);
                return d.School==30 && d.LegacyYear==2027 && d.Role=="Вратарь" && d.Candidate.Age==age &&
                    d.Aggression==20 && d.Discipline==88;
            });
            var c=Career.LoadIntakeBoundary9(input,goalie);
            var p=c.Youth41.Single(q=>q.Id==Mammoth9.Id);
            Require(p.JuniorClub41==30 && p.Registered9 && !c.Badges.Earned.Contains(76),"first August");
            Saves.Write(c,output);
            var loaded=Saves.Read(output);
            var copy=loaded.Youth41.Single(q=>q.Id==Mammoth9.Id);
            Require(loaded.SpecialIntake9 && copy.BirthMD9==322 && p.Profile31.Points.SequenceEqual(copy.Profile31.Points) &&
                p.Ceiling==copy.Ceiling && p.BaseWeightKg==copy.BaseWeightKg && copy.Name==p.Name,"August save");
            var record=loaded.Draft84.Find(copy.Id);
            Require(age==16 ? record==null : record?.Born==copy.BirthYear*10000+322,"draft eligibility and birth");
            Skills341.Refresh(copy);
            Require(copy.Contact==20 && copy.Profile31.Aggression342==20 && copy.Discipline==88 &&
                copy.FoulRisk==p.FoulRisk && copy.FoulRisk<=20,"goalie tendencies after reload");
            Console.WriteLine("PASS prior save day 364 -> 365, goalie age {0}, tendencies after reload and NHL eligibility",age);
        }

        [STAThread] static int Main(string[] args)
        {
            string root=Directory.CreateDirectory(Path.Combine("artifacts","qa76-"+Guid.NewGuid().ToString("N"))).FullName;
            Environment.SetEnvironmentVariable("HOCKEY_HOME",root);
            try
            {
                if(args.Length==2 && args[0]=="opening")
                {
                    string copy=Path.Combine(root,"older-opening.xml");
                    File.Copy(args[1],copy);
                    Career.AuditOlderOpening423(copy);
                    return 0;
                }
                if(args.Length==2 && args[0]=="legacy")
                {
                    CheckLegacy(root,args[1],16);
                    CheckLegacy(root,args[1],18);
                    return 0;
                }
                if(args.Contains("ui"))
                {
                    Application.EnableVisualStyles();
                    Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                    if(args.Contains("cards"))Rc7Cards.Run(Career.New(12,4204,true),root);
                    using(var form=new Office(i=>Path.Combine(root,i+".xml")))form.AuditMammothUI9(Seed(24));
                    return 0;
                }
                Distribution();
                Gallery(root);
                Career.AuditMammothDraws9();
                Career.AuditOpeningTeams423();
                foreach(int school in new[]{24,30})Career.AuditMammothCareer9(root,school,Seed(school));
                Career.AuditMammothMarket9(Seed(24));
                return 0;
            }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }

    public partial class Career
    {
        internal static void AuditOlderOpening423(string path)
        {
            var old=Saves.Read(path);
            var draw=new Mammoth9(old.BargainingSeed);
            bool absent()=>!old.SpecialIntake9 && !old.Everyone31().Any(x=>x.Id==Mammoth9.Id);
            Mammoth9Test.Require(old.Day==0 && absent(),"older opening unchanged");
            Saves.Write(old,path);
            old=Saves.Read(path);
            Mammoth9Test.Require(absent(),"old slot round trip");
            while(old.SeasonYear<draw.LegacyYear)
            {
                Mammoth9Test.Require(absent(),"no early intake in old slot");
                old.Day=August(++old.SeasonYear);
                old.FarmYear();old.AcademyYear41();
            }
            var p=old.Youth41.Single(q=>q.Id==Mammoth9.Id);
            Mammoth9Test.Require(p.Registered9 && p.JuniorClub41==draw.School && old.SpecialIntake9,
                "old slot keeps original draw");
            Console.WriteLine("PASS older opening unchanged, scheduled intake in "+draw.LegacyYear);
        }

        internal static void AuditOpeningTeams423()
        {
            foreach(int age in new[]{16,17,18})
            {
                int seed=Enumerable.Range(1,10000).First(n=>{
                    var d=new Mammoth9(n);
                    return d.LegacyYear==2027+age-16 && d.Candidate.Age==age && d.Role=="Вратарь";
                });
                bool shared=age==17;
                var world=NewOffice31(age==16?Registry7.First:age==17?0:NhlRules82.Team("LAK"),seed,true,shared);
                var p=world.Everyone31().Single(x=>x.Id==Mammoth9.Id);
                var r=world.Draft84.Find(p.Id);
                Mammoth9Test.Require(world.Day==0 && world.YouthAllowed9(p) && p.AgeIn(2026)==age && p.BirthMD9==322 &&
                    p.Name==(shared?Mammoth9.PublicName:Mammoth9.Name(false)) &&
                    (age==16?r==null:r!=null && r.Born==p.BirthYear*10000+322 && r.Name==p.Name),"opening ages, rights, privacy");
                Console.WriteLine("PASS day one · "+world.LeagueName7(world.Club)+" · age "+age+" · shared="+shared);
            }
        }

        internal static Career LoadIntakeBoundary9(string input,int seed)
        {
            var c=Saves.Read(input);
            Mammoth9Test.Require(c.Day==364 && !c.SpecialIntake9 && !c.Everyone31().Any(x=>x.Id==Mammoth9.Id),"legacy slot");
            c.BargainingSeed=seed;
            c.Advance();
            Mammoth9Test.Require(c.Day==365 && c.SeasonYear==2027,"August boundary");
            return c;
        }

        internal static void AuditMammothDraws9()
        {
            for(int seed=1;seed<=200;seed++)
            {
                var draw=new Mammoth9(seed);
                var c=new Career{BargainingSeed=seed,SeasonYear=draw.LegacyYear-1,Day=August(draw.LegacyYear)};
                Mammoth9Test.Require(!c.EnrolMammoth9(draw.School),"early");
                c.SeasonYear++;
                Mammoth9Test.Require(!c.EnrolMammoth9(54-draw.School) && c.EnrolMammoth9(draw.School),"school");
                c.RegisterYouth9();
                var p=c.Youth41.Single();
                var v=p.Profile31;
                v.Check(p,c.Day);
                Skills341.Refresh(p);
                Mammoth9Test.Require(p.Contact==draw.Aggression && v.Aggression342==draw.Aggression &&
                    p.Discipline==draw.Discipline && p.FoulRisk>=5 && p.FoulRisk<=20 && p.Contact>=1 && p.Contact<=20 &&
                    (v.Goalie || (Visible31.Behavior(v)&3)==1),"low aggression and foul risk after refresh");
                Mammoth9Test.Require(p.BirthMD9==322 && p.Registered9 && p.ModelBirth9 &&
                    p.AgeIn(c.SeasonYear)==draw.Candidate.Age && p.Age9(new DateTime(c.SeasonYear,3,22))==draw.Candidate.Age &&
                    p.AgeText344(new DateTime(c.SeasonYear,8,1)).Contains("22 марта") &&
                    p.HeightCm==192 && p.WeightKg==draw.Weight && !p.VerifiedSize41 &&
                    p.Overall>=59 && p.Overall<=69 && p.Overall==Skills341.Round(Skills341.Level(p)) &&
                    p.Ceiling==draw.Candidate.Max && p.Position==draw.Role && (v.Goalie?v.Catches:v.Shoots)==draw.Hand,"actual profile");
                p.Body9(c.SeasonYear+8);
                for(int day=0;day<600;day++)
                {
                    p.ConditionBody(day>200,day<=200,2);
                    Mammoth9Test.Require(p.HeightCm==192 && p.WeightKg>=89.9999 && p.WeightKg<=105.0001,"body changes");
                }
                c.Youth41.Clear();
                c.SeasonYear+=30;
                Mammoth9Test.Require(!c.EnrolMammoth9(draw.School),"retirement");
            }
            Console.WriteLine("PASS 200 actual profiles, low aggression and foul risk, age, physical limits, hand, skill vectors, no replacement");
        }

        internal static void AuditMammothMarket9(int seed)
        {
            foreach(bool staff in new[]{true,false})
            {
                var c=New(12,seed,true);
                var p=c.Youth41.Single(q=>q.Id==Mammoth9.Id);
                c.Youth41.Remove(p);
                p.BirthYear=2004;
                c.Free9(p,12,"Школа",History5.M);
                int wage=Math.Max(c.MinimumOffer41(p,12,2,0),c.Quote(p,12,false,2,0,2).Accept);
                string Offer()=>c.SubmitFreeAgentOffer(p,12,wage,2,0,automatic:staff);
                string answer=Offer();
                Mammoth9Test.Require(c.AgentOffers.Any(o=>o.PlayerId==p.Id) && !c.Badges.Earned.Contains(76),answer);
                c.Withdraw(p);
                c.Day+=2;c.ResolveAgents();
                Mammoth9Test.Require(!p.Signed && !c.Badges.Earned.Contains(76),"withdrawn");
                answer=Offer();
                c.Day+=2;c.ResolveAgents();
                Mammoth9Test.Require(p.Team==12 && p.Signed && c.Badges.Earned.Contains(76)==!staff,"staff vs manual "+answer);
            }
            Console.WriteLine("PASS withdrawn bid, delegated signing excluded, personal free-agent contract");
        }

        internal static void AuditMammothCareer9(string root,int school,int seed)
        {
            void Test(bool ok,string reason)=>Mammoth9Test.Require(ok,reason);
            var c=New(12,seed,true);
            Test(c.SpecialIntake9 && c.Offices7.Count()==84 && c.Date==new DateTime(2026,8,1),"opening cohort");
            var slot=Path.Combine(root,"school"+school+".xml");
            Saves.Write(c,slot);
            var replay=Saves.Read(slot);
            Player Intake(Career world)
            {
                var kid=world.Everyone31().Single(x=>x.Id==Mammoth9.Id);
                Test(kid.JuniorClub41==school && world.YouthAllowed9(kid) && world.SpecialIntake9 &&
                    world.YouthMarket9().Single(x=>x.Id==Mammoth9.Id)==kid && kid.BirthMD9==322 &&
                    kid.AgeIn(2026)==18 && kid.Name==Mammoth9.Name(false) &&
                    kid.Team==(school==24?12:-1) && kid.JuniorRights && !kid.Signed &&
                    world.Youth41.Count(q=>q.Registered9 && q.JuniorClub41==school)<=35,"intake");
                Test(world.Draft84.Find(kid.Id)?.Born==kid.BirthYear*10000+322,"opening draft");
                return kid;
            }
            var p=Intake(c);
            var twin=Intake(replay);
            Test(p.Profile31.Points.SequenceEqual(twin.Profile31.Points) && p.Ceiling==twin.Ceiling && p.BaseWeightKg==twin.BaseWeightKg &&
                p.Contact==twin.Contact && p.FoulRisk==twin.FoulRisk,"replay");
            Test(!c.Badges.Earned.Contains(76),"spawn did not unlock");
            replay.SeasonYear=2027;replay.Day=August(2027);
            replay.FarmYear();replay.AcademyYear41();replay.Replenish41();
            Test(replay.Everyone31().Single(x=>x.Id==Mammoth9.Id)==twin,"no duplicate after next intake");
            Console.WriteLine("PASS day one, school {0}, reload, draft, next intake",school);
            if(school==30)
            {
                // Two competing managers, one world. No transport is needed to exercise the authority.
                c.Room=new RoomData();
                c.Room.Members.Add(new Manager{Club=12});
                c.Room.Members.Add(new Manager{Club=0,Private=new ManagerDesk()});
                p.Name=Mammoth9.Name(true);
                var primary=c.Badges;
                int team=0;
                for(int i=1;i<200 && !c.ConsentYouth9(team,p);i++)c.BargainingSeed=i;
                var bid=c.YDecision9(team,p.Id,"youthBid");
                Test(bid.Ok,bid.Text);
                c.Day++;c.YouthDayMarket9();
                Test(p.Owner9==team && !p.Signed && !c.Desk(team).Badges.Earned.Contains(76),"rights alone");
                Test(!c.YDecision9(team,p.Id,"youthSign").Ok && !c.Desk(team).Badges.Earned.Contains(76),"same day");
                c.Day++;
                var win=c.YDecision9(team,p.Id,"youthSign");
                Test(win.Ok,win.Text);
                Test(!c.YDecision9(team,p.Id,"youthSign").Ok && c.Desk(team).Badges.Earned.Count(n=>n==76)==1 &&
                    c.Badges==primary && !primary.Earned.Contains(76) && c.DatedBadges5.Single(x=>x.Number==76).Team==team &&
                    !c.News.Any(x=>x.Text.Contains(Awards[75][1])) && c.Desk(team).Mail.Any(x=>x.Subject==Awards[75][1]),"private receiver");
                foreach(var m in c.Room.Members)c.AsManager(m.Club,()=>{
                    var actor=c.Owner232(m);
                    var page=ClubBoard23.Read232(actor,"career",c.SeasonYear,"",0);
                    var search=ClubBoard23.Read232(actor,"career",c.SeasonYear,Awards[75][1],0);
                    Test(page.Rows.Any(x=>x.Cells[1]==(m.Club==team?Awards[75][1]:"?")) &&
                        search.Total==(m.Club==team?1:0),"history and search scoped to owner");
                });
                Console.WriteLine("PASS Mammoths, independent rights bid, rejected same-day signing, receiving manager alone");
                return;
            }
            p.JuniorDeal9=JuniorDeal9.ThreeWay;
            int notices=0;
            c.NewAward=n=>{if(n==76)notices++;};
            var up=Decision231.Local(c,Order.Local(c,"callMhl",p.Id));
            Test(up.Ok,up.Text);
            Test(!c.Badges.Earned.Contains(76) && notices==0,"temporary call");
            c.Day++;
            var down=Decision231.Local(c,Order.Local(c,"returnMhl",p.Id));
            Test(down.Ok,down.Text);
            c.Day++;
            for(int i=1;i<200 && !c.ConsentYouth9(c.Club,p);i++)c.BargainingSeed=i;
            var sign=Order.Local(c,"youthSign",p.Id);
            var result=Decision231.Local(c,sign);
            Test(result.Ok,result.Text);
            Test(!Decision231.Local(c,sign).Ok && notices==1 && c.Badges.Earned.Count(n=>n==76)==1 &&
                c.DatedBadges5.Count(x=>x.Number==76)==1 && c.Players.Contains(p),"one notification");
            Saves.Write(c,slot);
            c=Saves.Read(slot);
            var loaded=c.Players.Single(x=>x.Id==Mammoth9.Id);
            Test(c.Badges.Earned.Contains(76) && c.SpecialIntake9 && loaded.Profile31.Points.SequenceEqual(p.Profile31.Points) &&
                loaded.Contact==p.Contact && loaded.FoulRisk==p.FoulRisk &&
                loaded.Ceiling==p.Ceiling && loaded.BirthMD9==322 && loaded.Name==Mammoth9.Name(false),"round trip");
            c.ResetAwards();
            c.HiredMammoth9(new Player{Id="unrelated",Name=p.Name,Signed=true,Team=c.Club});
            c.SeasonYear+=25;
            Test(!c.EnrolMammoth9(school) && !c.Badges.Earned.Contains(76),"namesake, reset");
            Console.WriteLine("PASS Foxes, real orders, temporary call, contract, notification, duplicate, save, reset");
        }
    }

    internal partial class Office
    {
        internal void AuditMammothUI9(int seed)
        {
            void Test(bool ok,string reason)=>Mammoth9Test.Require(ok,reason);
            game=Career.New(12,seed,true);
            var p=game.Youth41.Single(x=>x.Id==Mammoth9.Id);
            LinkAwards();
            Location=new Point(-3200,0);StartPosition=FormStartPosition.Manual;ShowInTaskbar=false;
            ShowTrophies(this);Application.DoEvents();
            var gallery=Desks.Single();
            var grid=gallery.Controls.OfType<ListView>().Single();
            var filter=gallery.Controls.OfType<FlowLayoutPanel>().Single().Controls.OfType<ComboBox>().Single();
            void Inspect(int mode,bool earned)
            {
                filter.SelectedIndex=mode;Application.DoEvents();
                var item=grid.Items.Cast<ListViewItem>().Single(x=>(int)x.Tag==76);
                Test(item.Text==(earned?Career.Awards[75][1]:"?") && item.ToolTipText==item.SubItems[1].Text &&
                    (item.ImageIndex>=76)==earned,"gallery");
                item.Selected=true;item.EnsureVisible();Application.DoEvents();
                typeof(Control).GetMethod("OnDoubleClick",BindingFlags.NonPublic|BindingFlags.Instance)
                    .Invoke(grid,new object[]{EventArgs.Empty});
                Application.DoEvents();
                var preview=Desks.Single(x=>x!=gallery);
                Test(preview.Text=="№76 · "+item.Text && preview.Controls.OfType<Label>().Single().Text==item.ToolTipText,"preview");
                var image=(Bitmap)preview.Controls.OfType<PictureBox>().Single().Image;
                image.Save(Path.Combine("artifacts",earned?"76-open.png":"76-closed.png"));
                preview.Close();Application.DoEvents();
            }
            Inspect(0,false);Inspect(1,false);Inspect(3,false);
            game.Badges.Earned.Add(76);Inspect(0,true);
            medals.Add(game,76);Inspect(1,true);
            gallery.Close();
            OpenProfile(p);Application.DoEvents();
            var card=Desks.Single();
            var view=card.Controls.OfType<ProfilePositions>().Single();
            foreach(var width in new[]{800,460})
            {
                card.Size=new Size(width,width==800?550:340);Application.DoEvents();
                var photo=view.Controls.OfType<PictureBox>().SingleOrDefault();
                if(File.Exists(Mammoth9.Portrait(p.Id)))
                    Test(photo!=null && photo.Visible && photo.Image!=null && !photo.Bounds.IntersectsWith(view.Map.Bounds),"profile photo");
                using(var b=new Bitmap(card.Width,card.Height))
                {
                    card.DrawToBitmap(b,new Rectangle(Point.Empty,card.Size));
                    b.Save(Path.Combine("artifacts","profile-"+width+".png"));
                }
            }
            card.Close();
            Console.WriteLine("PASS career + profile + category, double click, hockey headshot, two sizes");
        }
    }
}
