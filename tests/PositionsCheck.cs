using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal static class PositionChecks
    {
        internal static string output;
        private static int checks;
        internal static void Expect(bool condition,string message)
        {
            checks++;
            if (!condition) throw new Exception("Position check failed: "+message);
        }

        internal static void Capture(Form f,string name)
        {
            Application.DoEvents();
            using (var b=new Bitmap(f.Width,f.Height))
            {
                f.DrawToBitmap(b,new Rectangle(Point.Empty,f.Size));
                b.Save(Path.Combine(output,name+".png"),ImageFormat.Png);
            }
            Console.WriteLine("PNG {0} {1}x{2}",name,f.Width,f.Height);
        }

        // This detached career exists solely for the CSV contract test.
        private static void Data(string tmp)
        {
            string path=Path.Combine(tmp,"position-fit.csv");
            var career=new Career {Club=0, Day=0, SeasonYear=2026};
            var p=new Player {Id="Example-1",Name="Тест",Team=0,Position="Нападающий",Known=true};
            career.Players.Add(p);
            career.Players.Add(new Player {Id="example-1",Team=0});
            Expect(LocalPositionView.Load(career,path)==null,"file not provided");
            string header=LocalPositionView.Header+"\r\n";
            string first="Example-1,2026/27,2026-08-01,3,1,2,,0,,L,";
            string last="Example-1,2026-2027,2026-08-05,1,2,3,,0,,R,";
            string wrongCase="example-1,2026/2027,2026-07-30,0,0,0,0,0,3,,L";
            string otherYear="Example-1,2027,2027-08-01,2,2,2,2,2,2,,";
            File.WriteAllText(path,header+last+"\n"+first+"\n"+wrongCase+"\n"+otherYear+"\r\n",new UTF8Encoding(true));
            var source=LocalPositionView.Load(career,path);
            Expect(source!=null,"UTF-8 BOM and ISO dates");
            Expect(source.For(p.Id).SequenceEqual(PositionExamples.Profile("312-0-")),"blank, zero, order and as_of");
            Expect(source.For("example-1").SequenceEqual(PositionExamples.Profile("000003")),"ID case");
            Expect(source.For("EXAMPLE-1")==null,"unknown ID");
            var a=source.For(p.Id); a[0]=PositionFit.Unknown;
            Expect(source.For(p.Id)[0]==PositionFit.Natural,"mutable copy");
            career.Day=-1;
            Expect(source.For(p.Id)==null,"future evaluations hidden");
            career.Day=4;
            Expect(source.For(p.Id).SequenceEqual(PositionExamples.Profile("123-0-")),"newest eligible record");
            p.Team=1;
            career.Reports.Add(new Report{PlayerId=p.Id,ReadyDay=0,Span=2});
            Expect(source.For(p.Id)==null,"opponent with generic report");
            career.Club=1;
            Expect(source.For(p.Id)==null,"retired viewer context");
            career.Club=0;p.Team=-1;
            Expect(source.For(p.Id)==null,"free agent with report");
            p.Team=0;
            career.SeasonYear=2027;
            Expect(source.For(p.Id)==null,"season and future gate");
            career.Day=365;
            Expect(source.For(p.Id).SequenceEqual(PositionExamples.Profile("222222")),"new season");
            career.SeasonYear=2026;career.Day=0;
            foreach(string bad in new [] {first+"\n"+first.Replace("2026/27","2026"),first.Replace(",3,",",4,"),
                first.Replace("08-01","02-30"),first.Replace("2026/27","2026/29"),first.Replace("L,","X,"),
                first+",",first.Replace("3,1","3.0,1"),first.Replace("3,1","-1,1")})
            {
                File.WriteAllText(path,header+bad);
                Expect(LocalPositionView.Load(career,path)==null,"malformed record "+bad);
            }
            File.WriteAllText(path,header.Replace("LD,RD","RD,LD")+first);
            Expect(LocalPositionView.Load(career,path)==null,"header order");
            File.WriteAllBytes(path,Encoding.UTF8.GetBytes(header+first).Concat(new byte[] {0xff}).ToArray());
            Expect(LocalPositionView.Load(career,path)==null,"bad UTF-8");
            File.WriteAllText(path,header+"\"Example-1\",2026,2026-08-01,,,,,,,L,R");
            Expect(LocalPositionView.Load(career,path).For(p.Id).All(x=>x==PositionFit.Unknown),
                "handedness cannot fill a position");
            Console.WriteLine("PASS CSV / isolation / case / duplicates / dates / season / privacy");
        }

        [STAThread] public static void Main(string[] args)
        {
            output=Path.GetFullPath(args.Length>0?args[0]:"screens-positions");
            Directory.CreateDirectory(output);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            string tmp=Path.Combine(Path.GetTempPath(),"ho-positions-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tmp);
            try
            {
                Data(tmp);
                using (var examples=PositionExamples.Create())
                {
                    examples.Show();
                    Capture(examples,"00-examples");
                    examples.Close();
                }
                Func<int,string> slot=i=>Path.Combine(tmp,"club-"+i+".xml");
                if(args.Length>1) File.Copy(args[1],slot(0));
                using (var f=new Office(slot))
                {
                    f.Show(); Application.DoEvents();
                    using(var g=f.CreateGraphics()) Console.WriteLine("{0} dpi, {1}, baseline slot={2}",g.DpiX,Screen.PrimaryScreen.Bounds,args.Length>1);
                    f.ExercisePositions(tmp);
                    f.Close();
                }
                using (var f=new Office(slot))
                {
                    f.Show(); Application.DoEvents();
                    f.CheckReload(tmp);
                    f.Close();
                }
                Console.WriteLine("PASS {0} assertions. Isolated slots.",checks);
            }
            finally { Directory.Delete(tmp,true); }
        }
    }

    internal partial class Office
    {
        private sealed class SampleView : IPositionView
        {
            internal string Report="------";
            internal bool Blocked;
            public PositionFit[] For(string id)
            {
                if(Blocked) return null;
                if(id=="TEST-PARTIAL") return PositionExamples.Profile(Report);
                for(int i=0;i<4;i++) if(id=="TEST-"+i) return PositionExamples.Profile(PositionExamples.Cases[i]);
                return null;
            }
        }

        private static Player SamplePlayer(int number,int team)
        {
            var p=new Player {
                Id=number==4?"TEST-PARTIAL":"TEST-"+number,
                Name=new []{"Тест • Артём Ледов","Тест • Егор Барсов","Тест • Мирон Волков","Тест • Иван Снежный","Тест • Роман Северин"}[number],
                Jersey=new[]{91,42,71,30,18}[number], Position=number==1?"Защитник":number==3?"Вратарь":"Нападающий",
                Team=team,BirthYear=2000, HeightCm=184, BaseWeightKg=86, ClubEntryDay=0,
                Overall=80,Ceiling=85,Wage=18,Years=1,ContractEnd41=2027,StartingMarketWage=18,StartingMarketRating=80,
                Leadership=62, Discipline=71, Teamwork=78, Contact=58, Roughness=47, FightTendency=33, InjuryRisk=32,
                Source="Учебный пример", Familiarity=new double[] {65,65,65,65},
                Attributes=new[]{82,80,81,76,80,80}
            };
            p.PrepareDevelopment();p.PreparePhysique();return p;
        }

        private static void AssertIce(bool ok,string detail) { PositionChecks.Expect(ok,detail); }

        private static void AssertProfile(PositionMap map,string code)
        {
            var names=new [] {"Левый нападающий","Центральный нападающий","Правый нападающий",
                               "Левый защитник","Правый защитник","Вратарь"};
            string[] levels={"Нет данных","Не играет","Хорошо","Уверенно","Природная позиция"};
            string wanted=code==null?PositionMap.NoPlayer:string.Join(". ",Enumerable.Range(0,6)
                .Select(i=>names[i]+" — "+levels[code[i]=='-'?0:1+code[i]-'0']))+".";
            AssertIce(map.AccessibleDescription==wanted,"accessible description "+code+" vs "+map.AccessibleDescription);
            AssertIce(map.AccessibilityObject.Description==wanted,"screen reader text");
            AssertIce(map.AccessibleRole==AccessibleRole.Graphic && map.Tag==null,"accessible role, no raw Tag");
            if(code==null) return;
            Color[] colors={Color.White,Color.FromArgb(230,236,241),Color.FromArgb(208,242,216),
                                         Color.FromArgb(91,197,135),Color.FromArgb(28,244,99)};
            using (var b=new Bitmap(map.Width,map.Height))
            {
                map.DrawToBitmap(b,map.ClientRectangle);
                for (int i=0;i<6;i++)
                {
                    var p=map.SpotCenter(i);
                    int expected=colors[code[i]=='-'?0:1+code[i]-'0'].ToArgb();
                    int matches=0;
                    for(int y=p.Y-10;y<=p.Y+10;y++) for(int x=p.X-10;x<=p.X+10;x++)
                        if (b.GetPixel(x,y).ToArgb()==expected) matches++;
                    AssertIce(matches>120,"rendered badge "+i+" "+code+" at "+p);
                }
            }
        }

        [DllImport("user32.dll",CharSet=CharSet.Auto)]
        private static extern IntPtr SendMessage(IntPtr handle,int message,IntPtr wp,IntPtr lp);

        [DllImport("user32.dll",CharSet=CharSet.Auto)]
        private static extern bool PostMessage(IntPtr handle,int message,IntPtr wp,IntPtr lp);

        private static void ListClick(ListView list, Point p)
        {
            // Deliver the matching button-up to the ListView's own drag-detection loop.
            var point=(IntPtr)(p.X|(p.Y<<16));
            AssertIce(PostMessage(list.Handle,0x201,(IntPtr)1,point),"button down");
            AssertIce(PostMessage(list.Handle,0x202,IntPtr.Zero,point),"button up");
            Application.DoEvents();
        }

        private static void MouseAt(Control c,int msg,Point p)
        {
            SendMessage(c.Handle,msg,(IntPtr)(msg==0x201?1:0),(IntPtr)(p.X|(p.Y<<16)));
            // A synthetic move does not reposition the OS cursor. Pumping the loop here
            // would also dispatch the real pointer's WM_MOUSELEAVE before checking the hint.
            if(msg!=0x200) Application.DoEvents();
        }

        private static string Hint(PositionMap map)
        {
            return map.HoverDescription21;
        }

        private static void HoverAll(PositionMap map)
        {
            var lines=map.AccessibleDescription.TrimEnd('.').Split(new[]{". "},StringSplitOptions.None);
            for (int i=0;i<6;i++)
            {
                MouseAt(map,0x200,map.SpotCenter(i));
                AssertIce(Hint(map)==lines[i],"tooltip "+i+" "+Hint(map));
            }
        }

        private static void DoubleClickRow(ListView table)
        {
            var row=table.SelectedItems[0];
            row.EnsureVisible();
            var pt=(IntPtr)(45|((row.Bounds.Top+row.Bounds.Height/2)<<16));
            PostMessage(table.Handle,0x203,(IntPtr)1,pt);
            PostMessage(table.Handle,0x202,IntPtr.Zero,pt);
            Application.DoEvents();
        }

        private static IEnumerable<Control> Descend(Control parent)
        {
            foreach(Control c in parent.Controls)
            {
                yield return c;
                foreach(var child in Descend(c)) yield return child;
            }
        }

        private static PositionMap ProfileIce(Form f)
        {
            return Descend(f).OfType<PositionMap>().Single();
        }

        private static Button FindAction(Form f,string text)
        {
            return Descend(f).OfType<Button>().Single(b=>b.Text.StartsWith(text,StringComparison.Ordinal));
        }

        private static void CheckProfileBounds(Form f)
        {
            Application.DoEvents();
            var map=ProfileIce(f);
            Rectangle ice=map.RectangleToScreen(map.ClientRectangle);
            AssertIce(map.Visible && ice.Width>=153 && ice.Height>=118,"profile readable "+ice);
            AssertIce(f.RectangleToScreen(f.ClientRectangle).Contains(ice),"profile bounds");
            foreach (var c in Descend(f).Where(c=>c.Visible&&(c is TextBox || c is Button || c is Label)))
            {
                Rectangle rect=c.RectangleToScreen(c.ClientRectangle);
                AssertIce(!rect.IntersectsWith(ice),"map covers "+c.GetType().Name);
                AssertIce(f.RectangleToScreen(f.ClientRectangle).Contains(rect),"control clipped "+c.GetType().Name+" "+rect);
            }
            var body=Descend(f).OfType<TextBox>().Single();
            AssertIce(body.Height>body.Font.Height*3 && body.Text.Contains("Финансовые условия"),"body and contract");
            AssertIce(FindAction(f,"Карьера, награды и переходы").Visible && FindAction(f,"Статистика по сезонам").Visible && FindAction(f,"Характеристики").Visible,"footer");
            foreach (var b in Descend(f).OfType<Button>().Where(x=>x.Visible))
            {
                var fit=TextRenderer.MeasureText(b.Text,b.Font,new Size(b.ClientSize.Width-8,1000),TextFormatFlags.WordBreak);
                AssertIce(fit.Height<=b.ClientSize.Height-3,"clipped caption '"+b.Text+"' "+fit+" in "+b.Size);
            }
        }

        private void CheckRosterBounds()
        {
            Application.DoEvents();
            var ice=rosterMap.Bounds;
            AssertIce(rosterMap.Visible && ice.Width>=286 && ice.Height>=132,"roster readable "+ice);
            AssertIce(roster.Parent.ClientRectangle.Contains(ice),"roster layout");
            foreach(Control c in roster.Parent.Controls)
                if(c!=rosterMap && c.Visible) AssertIce(!ice.IntersectsWith(c.Bounds),"overlap with "+c.Text+" "+c.Bounds);
            AssertIce(!ice.IntersectsWith(portrait.Bounds) && rosterCard.Parent.Height>100,"portrait and facts");
        }

        private void RealEntries()
        {
            // Exercise the real event handlers with the unmodified player database.
            AssertIce(game.Day==0 && game.Club==0,"baseline 0.41.5");
            UsePositionSource(LocalPositionView.Open);
            pages.SelectedTab=squad28;
            team28.Overview.PerformClick();
            ClientSize=new Size(1040,690);
            Application.DoEvents();
            AssertProfile(rosterMap,"------");
            CheckRosterBounds();
            AssertIce(portrait.Image!=null,"real portrait visible");
            PositionChecks.Capture(this,"01-roster-no-csv");
            DoubleClickRow(roster);
            var own=Desks.Last();
            CheckProfileBounds(own);
            AssertProfile(ProfileIce(own),"------");
            PositionChecks.Capture(own,"02-profile-no-csv");
            FindAction(own,"Цена и контракт").PerformClick();
            var body=Descend(own).OfType<TextBox>().Single();
            AssertIce(body.SelectionStart==body.Text.LastIndexOf("Финансовые условия",StringComparison.Ordinal),"price jump");
            FindAction(own,"К профилю").PerformClick();
            AssertIce(body.SelectionStart==0,"return from price");
            foreach(string caption in new[]{"Статистика по сезонам","Карьера, награды и переходы","Характеристики","Продлить контракт"})
            {
                int count=Desks.Count;
                FindAction(own,caption).PerformClick();
                Application.DoEvents();
                AssertIce(Desks.Count>count,"action "+caption);
                Desks.Last().Close();
            }
            own.Close();
            foreach(int filter in new[]{3,2,1,0})
            {
                positionFilter.SelectedIndex=filter;
                Application.DoEvents();
                var current=SelectedFrom(roster);
                AssertIce(current!=null && (filter==0 || current.Position==positionFilter.Text),"position filter");
                AssertIce(rosterCard.Text.Contains(current.Name) && (string)portrait.Tag==current.Id,"same selection for portrait, card and map");
                AssertProfile(rosterMap,"------");
            }
            pages.SelectedTab=market28; Application.DoEvents();
            var other=game.Players.First(x=>x.Team==1 && !x.Retired);
            marketQuery.Text=other.Name;
            Application.DoEvents();
            AssertIce(Selected==other,"search by name");
            DoubleClickRow(players);
            Form market=Desks.Last();
            AssertIce(market.Text.Contains(other.Name),"market profile");
            AssertProfile(ProfileIce(market),"------");
            PositionChecks.Capture(market,"03-market-search");
            FindAction(market,"Карточка клуба").PerformClick();
            Application.DoEvents();
            var clubView=Desks.Last();
            var list=clubView.Controls.OfType<ListView>().Single();
            list.Items.Cast<ListViewItem>().First(r=>r.Tag==other).Selected=true;
            FindAction(clubView,"Карточка выбранного").PerformClick();
            Application.DoEvents();
            AssertIce(Desks.Last().Text==market.Text,"club re-open");
            AssertProfile(ProfileIce(Desks.Last()),"------");
            PositionChecks.Capture(Desks.Last(),"04-club");
            CloseDesks();marketQuery.Clear();
            // The synthetic report only lives in RAM in this test and is removed before saving.
            var report=new Report {PlayerId=other.Id,ReadyDay=0,Author="Тест",Span=4};
            game.Reports.Add(report);
            pages.SelectedTab=recruiting;shortlistMode.SelectedIndex=1;nameFilter.Text=other.Name;
            RefreshShortlist();Application.DoEvents();
            AssertIce(ShortlistPlayer==other,"selected scout report");
            shortlistProfile.PerformClick();Application.DoEvents();
            AssertIce(Desks.Last().Text.Contains(other.Name),"report entry");
            AssertProfile(ProfileIce(Desks.Last()),"------");
            game.Reports.Remove(report);nameFilter.Clear();CloseDesks();
            pages.SelectedTab=squad28;Application.DoEvents();
            Console.WriteLine("PASS unmodified roster / history / attributes / contract / renewal / market search / club / scouting");
        }

        // Test objects are connected to UI rows only. Never append to game.Players.
        private void Samples(string tmp)
        {
            var samples=new SampleView();
            UsePositionSource(g=>samples);
            ClearRosterRows();
            rosterNote.Text="Вымышленные профили для проверки позиций";
            for(int i=0;i<4;i++)
            {
                var demo=SamplePlayer(i,game.Club);
                var row=new ListViewItem(new[]{demo.Name,"","Готов","—",demo.Jersey.ToString(),demo.Position,
                    "80","65","18","Готов"}) { Tag=demo };
                AddPlayerInfo41(row,demo);
                roster.Items.Add(row);
            }
            Application.DoEvents();
            AssertProfile(rosterMap,null);
            AssertIce(portrait.Tag==null && rosterCard.Text=="Выберите хоккеиста.","blank portrait and name");
            PositionChecks.Capture(this,"05-empty");
            roster.Focus();
            Rectangle b=roster.Items[0].Bounds;
            Point point=new Point(28,b.Top+b.Height/2);
            ListClick(roster,point);
            AssertProfile(rosterMap,"312000");
            PositionChecks.Capture(this,"06-forward-100");
            HoverAll(rosterMap);
            SendMessage(roster.Handle,0x100,(IntPtr)Keys.Down,IntPtr.Zero);
            SendMessage(roster.Handle,0x101,(IntPtr)Keys.Down,IntPtr.Zero);
            Application.DoEvents();
            AssertProfile(rosterMap,"000230");
            AssertIce(string.IsNullOrEmpty(Hint(rosterMap)),"stale tooltip after keyboard selection");
            PositionChecks.Capture(this,"07-defence-100");
            ((SortableTable)roster).SortColumn(0);
            Application.DoEvents();
            AssertIce(SelectedFrom(roster).Id=="TEST-1","sort retained selection");
            AssertProfile(rosterMap,"000230");
            ((SortableTable)roster).ClearSort();
            ListClick(roster,new Point(20,roster.ClientSize.Height-18));
            AssertProfile(rosterMap,null);
            AssertIce(portrait.Tag==null && string.IsNullOrEmpty(Hint(rosterMap)),"mouse deselection");

            for(int i=0;i<3;i++)
            {
                int index=new[]{0,2,3}[i];
                int zoomPct=new[]{100,125,150}[i];
                zoom.SelectedIndex=i+1;
                ClientSize=new Size(1040*zoomPct/100,690*zoomPct/100);
                viewport.AutoScrollPosition=Point.Empty;
                roster.SelectedItems.Clear();
                var row=roster.Items.Cast<ListViewItem>().Single(r=>((Player)r.Tag).Id=="TEST-"+index);
                row.Selected=row.Focused=true;
                Application.DoEvents();
                CheckRosterBounds();
                string code=PositionExamples.Cases[index];
                AssertProfile(rosterMap,code);
                PositionChecks.Capture(this,"roster-"+zoomPct);
                HoverAll(rosterMap);
                MouseAt(rosterMap,0x200,Point.Empty);
                DoubleClickRow(roster);
                var f=Desks.Last();
                var map=ProfileIce(f);
                CheckProfileBounds(f);
                AssertProfile(map,code);
                PositionChecks.Capture(f,"profile-"+zoomPct);
                HoverAll(map);
                f.Size=new Size(440,330);
                CheckProfileBounds(f);
                AssertProfile(map,code);
                PositionChecks.Capture(f,"small-profile-"+zoomPct);
                HoverAll(map);
                f.Size=new Size(640,440);
                CheckProfileBounds(f);
                AssertProfile(map,code);
                f.Close();
                Size=new Size(640,440);
                viewport.AutoScrollPosition=new Point(0,Math.Max(0,pages.Top-8));
                viewport.ScrollControlIntoView(rosterMap);
                Application.DoEvents();
                CheckRosterBounds(); AssertProfile(rosterMap,code);
                var view=viewport.RectangleToScreen(viewport.ClientRectangle);
                AssertIce(view.Contains(rosterMap.RectangleToScreen(rosterMap.ClientRectangle)),"ice within viewport");
                AssertIce(view.Contains(roster.PointToScreen(new Point(18,roster.Font.Height*2))),"roster names within viewport");
                AssertIce(view.Contains(roster.PointToScreen(new Point(18,row.Bounds.Top+row.Bounds.Height/2))),"selected row visible");
                PositionChecks.Capture(this,"small-roster-"+zoomPct);
                ClientSize=new Size(640,440);
                CheckRosterBounds(); AssertProfile(rosterMap,code);
            }
            Console.WriteLine("PASS mouse / keyboard / sorting / symbols / tooltips / 100-125-150 / narrow windows");
            ClientSize=new Size(1040,690);zoom.SelectedIndex=1;viewport.AutoScrollPosition=Point.Empty;
            roster.SelectedItems.Clear();
            Application.DoEvents();
            AssertProfile(rosterMap,null);
            AssertIce(portrait.Tag==null && string.IsNullOrEmpty(Hint(rosterMap)),"empty state");
            var user=roster.Items.Cast<ListViewItem>().Single(r=>((Player)r.Tag).Id=="TEST-2");
            user.Selected=true;Application.DoEvents();
            AssertProfile(rosterMap,"213120");
            var rival=SamplePlayer(4,1);
            OpenEntity(this,rival);
            var profile=Desks.Last();
            var ice=ProfileIce(profile);
            AssertProfile(ice,"------");
            HoverAll(ice);
            samples.Report=PositionExamples.Cases[4];
            RefreshDesks();
            AssertProfile(ice,"-2-0--");
            AssertIce(string.IsNullOrEmpty(Hint(ice)),"old report tooltip");
            PositionChecks.Capture(profile,"08-partial-report");
            HoverAll(ice);
            samples.Report="1230--";RefreshDesks();
            AssertProfile(ice,"1230--");
            zoom.SelectedIndex=2;Application.DoEvents();
            AssertProfile(ice,"1230--");
            CheckProfileBounds(profile);
            profile.Close();
            OpenProfile(rival);profile=Desks.Last();
            AssertProfile(ProfileIce(profile),"1230--");
            profile.Hide();
            UsePositionSource(g=>new SampleView {Blocked=true});
            AssertProfile(ProfileIce(profile),"------");
            profile.Show();Application.DoEvents();
            AssertProfile(ProfileIce(profile),"------");
            AssertProfile(rosterMap,"------");
            AssertIce(!game.Players.Any(p=>p.Id.StartsWith("TEST-")),"fixture isolation");
            CloseDesks();
            zoom.SelectedIndex=1;
            var db=new Career {Club=game.Club,Day=0,SeasonYear=2026};
            db.Players.Add((Player)user.Tag);
            string csv=Path.Combine(tmp,"position-fit.csv");
            File.WriteAllText(csv,LocalPositionView.Header+
                "\nTEST-2,2026/27,2026-08-01,2,,3,1,2,,L,"+
                "\nTEST-2,2026/27,2026-08-02,2,1,3,1,2,0,L,\n");
            UsePositionSource(g=>LocalPositionView.Load(db,csv));
            AssertProfile(rosterMap,"2-312-");
            DoubleClickRow(roster);
            profile=Desks.Last();
            AssertProfile(ProfileIce(profile),"2-312-");
            db.Day++;
            ShowRosterCard();RefreshDesks();
            AssertProfile(rosterMap,"213120");
            AssertProfile(ProfileIce(profile),"213120");
            db.Players[0].Team=1;
            ShowRosterCard();RefreshDesks();
            AssertProfile(rosterMap,"------");
            AssertProfile(ProfileIce(profile),"------");
            CloseDesks();
            Console.WriteLine("PASS detached CSV -> both live forms / newer assessment / ownership change");
            pages.SelectedTab=squad28;RefreshAll(null);
            Console.WriteLine("PASS partial / refreshed same ID / live zoom / repeated profile / manager revocation");
        }

        internal void ExercisePositions(string tmp)
        {
            AssertIce(Path.GetDirectoryName(activeSave)==tmp,"private save root");
            RealEntries();
            Samples(tmp);
            int viewers=0;
            UsePositionSource(g=> { viewers++;return LocalPositionView.Open(g); });
            var snapshot=SaveSnapshot("UI test");
            AssertIce(File.Exists(snapshot),"snapshot");
            OpenProfile(SelectedFrom(roster));
            club.SelectedIndex=1;Application.DoEvents();
            AssertIce(game.Club==1 && Desks.Count==0 && viewers==2,"club switch and old profile disposal");
            AssertProfile(rosterMap,"------");
            ResumeSlot(snapshot,false);Application.DoEvents();
            AssertIce(game.Club==0 && game.Day==0 && viewers==3,"restored snapshot and viewer");
            AssertProfile(rosterMap,"------");
            ManualDay(this);Application.DoEvents();
            AssertIce(game.Day==1 && Saves.Read(activeSave).Day==1,"day autosave");
            Console.WriteLine("PASS club switch / snapshot resume / day advance");
        }

        internal void CheckReload(string tmp)
        {
            AssertIce(game.Club==0 && game.Day==1 && activeSave.StartsWith(tmp,StringComparison.Ordinal),"restart");
            AssertIce(!game.Players.Any(p=>p.Id.StartsWith("TEST-")),"no sample in save");
            var selected=SelectedFrom(roster);
            AssertIce(selected!=null && selected.Team==game.Club,"owner after restart");
            var card=game.View31(selected);
            string allowed=String.Concat(Skills31.Slots.Select(k=>card.Positions[k]));
            AssertIce(PublicPositions32.Rated(allowed),"owner retains role after restart");
            AssertProfile(rosterMap,allowed.Replace('?','-'));
            Console.WriteLine("PASS restart, owner position and role privacy");
        }
    }
}
