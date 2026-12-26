using System;
using System.IO;
using System.IO.Compression;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Windows.Forms;

namespace HockeyOffice
{
    public static partial class Saves
    {
        internal static Career Original21(string file)
        {
            using(var src=File.OpenRead(file))return Read41(src);
        }
    }

    public partial class Career
    {
        internal static void SameLedger21(Career a,Career b)=>SameJournal19(a,b);
    }

    internal partial class Office
    {
        internal void CheckDesk21()
        {
            void Expect(bool ok,string detail) { if(!ok)throw new InvalidDataException(detail); }
            Expect(game.Room==null && pendingMarket21 && players.Items.Count==0,"hidden market");
            var tabsHandle=pages.Handle;
            var handle=players.Handle;
            pages.SelectedTab=market28;
            pool73.SelectedIndex=3;
            var expected=game.Players.Where(p=>p.Team<0 && !p.Retired &&
                (game.Domestic82(game.Club,p) || game.OnInternationalMarket85(p,game.Club))).ToArray();
            Expect(expected.Length>1 && expected.Length==players.Items.Count,"row count");
            var chosen=(Player)players.Items[1].Tag;
            players.Items[1].Selected=true;
            ApplyMarket();
            Expect(Selected==chosen,"selection");
            marketQuery.Text=chosen.Name;
            Expect(Selected==chosen,"search");
            marketQuery.Clear();
            Expect(Selected==chosen && players.Items.Count==expected.Length,"reset");
            pages.SelectedTab=squad28;
            RefreshAll(chosen.Id);
            pages.SelectedTab=market28;
            Expect(Selected==chosen,"deferred selection, pending="+pendingMarket21+" rows="+players.Items.Count+" index="+pages.SelectedIndex);
            using(var board=new ClubWindow232(game,"monthly",action=>action()))
            {
                var p=board.Panel232.Current;
                Expect(p.Section=="monthly" && p.Rows[0].Key!=null && p.Rows.Count>0 && p.Columns.Length==9,"monthly form");
                using(var editor=new ClubEdit23(p.Rows[0]))Expect(editor.Values().Length>=4,"monthly editor");
            }
            string primary=activeSave;
            string auto=NewSlot(game.Club,false);
            Directory.CreateDirectory(Path.GetDirectoryName(auto));
            File.Copy(primary,auto);
            game.CareerName="changed before switch";
            using(var open=new FileStream(auto,FileMode.Open,FileAccess.Read,FileShare.ReadWrite))
                ResumeSlot(auto,true); // A second File.Replace would fail with this handle.
            Expect(activeSave==auto && Latest(game.Club)==auto && Saves.Read(primary).CareerName=="changed before switch","automatic slot");
            Expect(rows21.Keys.All(p=>game.Players.Contains(p)),"market invalidation");
            string snapshot=SaveSnapshot("Test 21");
            var write=File.GetLastWriteTimeUtc(snapshot);
            ResumeSlot(snapshot,false);
            Expect(game.SaveLabel==null && game.CareerName=="Test 21" && activeSave!=snapshot && activeSave!=auto &&
                File.Exists(activeSave) && Saves.Read(snapshot).SaveLabel=="Test 21" && File.GetLastWriteTimeUtc(snapshot)==write,"manual fork");
            Console.WriteLine("PASS market selection, slot change, automatic timestamp, outgoing edits, manual fork and monthly form");
        }
    }

    // Only local, disposable solo files. No live sessions or transport.
    internal static partial class PerfStudy1
    {
        static void Assert21(bool ok,string what)
        {
            if(!ok)throw new InvalidDataException(what);
        }

        static readonly Dictionary<Type,FieldInfo[]> publicFields=new Dictionary<Type,FieldInfo[]>();
        static void Same21(object a,object b)
        {
            if(ReferenceEquals(a,b))return;
            Assert21(a!=null && b!=null && a.GetType()==b.GetType(),"presence/type");
            if(a is string || a.GetType().IsValueType)
            {
                Assert21(a.Equals(b),"value "+a.GetType().Name);
                return;
            }
            if(a is IList list)
            {
                var other=(IList)b;
                Assert21(list.Count==other.Count,"list length");
                for(int i=0;i<list.Count;i++)Same21(list[i],other[i]);
                return;
            }
            var type=a.GetType();
            if(!publicFields.TryGetValue(type,out var fields))
                publicFields.Add(type,fields=type.GetFields(BindingFlags.Instance|BindingFlags.Public));
            Assert21(fields.Length!=0,"empty schema");
            foreach(var field in fields)Same21(field.GetValue(a),field.GetValue(b));
        }

        static void Compare21(string input,string output)
        {
            var a=Saves.Original21(input);
            var b=Saves.Read(output);
            Assert21(a.Storage21==0 && b.Storage21==1 && a.Room==null && b.Room==null && a.Day==b.Day,"input");
            a.Validate65(); b.Validate65();
            Assert21(Snapshot2(a).SequenceEqual(Snapshot2(b)),"season, stock, inventory, monthly totals");
            Assert21(Reports2(a).SequenceEqual(Reports2(b)),"rolling windows");
            int checks=0;
            using(var first=a.SpendProbe2().GetEnumerator())
            using(var last=b.SpendProbe2().GetEnumerator())
            {
                while(first.MoveNext())
                {
                    Assert21(last.MoveNext() && first.Current==last.Current,"spent");
                    checks++;
                }
                Assert21(!last.MoveNext(),"control count");
            }
            int stock=0,web=0,total=0,routes=0;
            foreach(int t in a.Offices7)
            {
                var left=a.Accounts[t];
                var right=b.Accounts[t];
                Assert21(left.Trips21().Select(e=>Tuple.Create(e.Day,e.Route,e.Travel,e.Lodging)).SequenceEqual(
                    right.Trips21().Select(e=>Tuple.Create(e.Day,e.Route,e.Travel,e.Lodging))),"trips "+t);
                routes+=right.Routes21.Count;
                var old=a.Months21(t);var now=b.Months21(t);
                for(int i=0;i<13;i++)
                {
                    Assert21((old[i]==null)==(now[i]==null),"available month");
                    if(old[i]==null)continue;
                    Assert21(old[i].Paid.SequenceEqual(now[i].Paid) && now[i].Paid.Sum()==now[i].All.Out &&
                        old[i].Sales==now[i].Sales,"12 months and comparison");
                }
                stock+=right.Journal.Count(e=>e.Detail6?.StockPaid>0);
                web+=right.Journal.Count(e=>e.Detail6?.Web==true);
                total+=right.Journal.Count;
            }
            Console.WriteLine("PASS day {0} checks {1} entries {2} stock {3} web {4} routes {5} products {6}",
                b.Day,checks,total,stock,web,routes,Items2(b).Sum(x=>x.Months.Count));
            a.CompactCommerce21();a.CompactCommerce21();
            Career.SameLedger21(a,b);
            Same21(a.Transactions41,b.Transactions41);
            Same21(a.News,b.News);
            Same21(a.Inbox,b.Inbox);
            var people=a.People84().ToArray();
            var restored=b.People84().ToArray();
            Assert21(people.Length==restored.Length,"players");
            for(int i=0;i<people.Length;i++)
            {
                Assert21(people[i].Id==restored[i].Id,"player id");
                Same21(people[i].Sights9??new List<Sight9>(),restored[i].Sights9??new List<Sight9>());
            }
            Same21(a.OfficialSheets,b.OfficialSheets);
            int rows=0,matches=0;
            var oldBoxes=a.VhlGames.Select(g=>g.Box).Concat(a.JuniorGames41.Select(g=>g.Box)).ToArray();
            var boxes=b.VhlGames.Select(g=>g.Box).Concat(b.JuniorGames41.Select(g=>g.Box)).ToArray();
            Assert21(oldBoxes.Length==boxes.Length,"matches");
            for(int i=0;i<boxes.Length;i++)
            {
                var x=oldBoxes[i].Read();
                Same21(x,boxes[i].Read());
                rows+=x.Length;
                if(x.Length>0)matches++;
                else Assert21(oldBoxes[i].Legacy==boxes[i].Legacy,"missing or empty");
            }
            Console.WriteLine("PASS fields, {0} transactions, {1} sightings, {2} box scores, {3} rows, {4} official sheets",
                b.Transactions41.Count,people.Sum(p=>p.Sights9?.Count??0),matches,rows,b.OfficialSheets.Count);
        }

        static string Hash21(string path)
        {
            using(var data=File.OpenRead(path))
            using(var sha=SHA256.Create())return Convert.ToBase64String(sha.ComputeHash(data));
        }

        static void Bad21(string path,string entry,int mode)
        {
            var file=Path.Combine(home,"bad.xml");
            File.Copy(path,file,true);
            using(var z=ZipFile.Open(file,ZipArchiveMode.Update))
            {
                var part=z.GetEntry(entry);
                if(mode==0)part.Delete();
                else if(mode==1)z.CreateEntry(entry);
                else using(var data=part.Open())
                {
                    if(mode==2)data.SetLength(data.Length-1);
                    if(mode==3){data.Position=data.Length/2;int v=data.ReadByte();data.Position--;data.WriteByte((byte)(v^8));}
                    if(mode==4){data.Position=data.Length;data.WriteByte(0);}
                    if(mode==5){data.Position=data.Length;data.WriteByte(32);} // Still valid XML.
                }
            }
            bool bad=false;
            try { Saves.Read(file); }
            catch(InvalidDataException){bad=true;}
            catch(EndOfStreamException){bad=true;}
            Assert21(bad,"undetected "+entry+" "+mode);
        }

        static void Controls21(string old,string current)
        {
            string path=Path.Combine(home,"migrated.xml");
            File.Copy(old,path);
            var game=Saves.Read(path);
            Assert21(Hash21(old)==Hash21(path),"read rewrote file");
            Saves.Write(game,path);
            var backup=path+".pre-perf21.bak";
            Assert21(File.Exists(backup) && Hash21(old)==Hash21(backup),"backup");
            string migrated=Hash21(path);
            var repeat=Saves.Read(backup);
            var copy=Path.Combine(home,"again.xml");
            Saves.Write(repeat,copy);
            Assert21(Hash21(copy)==migrated,"repeat migration");
            Saves.Write(game,path);
            Assert21(game.Reused21==game.Pages21.Count && migrated==Hash21(path),"page reuse");
            var log=game.Accounts[game.Club].Journal;
            log[0].Description+=" test";
            Saves.Write(game,path);
            Assert21(game.Reused21<game.Pages21.Count && Hash21(path)!=migrated && Hash21(old)==Hash21(backup),"changed page");
            Career.SameLedger21(game,Saves.Read(path));
            string before=Hash21(path);
            bool blocked=false;
            using(var locked=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read))
            {
                try { Saves.Write(game,path); }
                catch(IOException){blocked=true;}
                catch(UnauthorizedAccessException){blocked=true;}
            }
            Assert21(blocked && Hash21(path)==before && !Directory.EnumerateFiles(home,"*.tmp").Any(),"replace failed");
            Console.WriteLine("PASS migration, rollback, repeat, cache, mutable page, locked file");
            foreach(string part in new[]{"ledger.bin","history.bin","lower.bin"})
                for(int mode=0;mode<=4;mode++)Bad21(current,part,mode);
            Bad21(current,"career.xml",5);
            Console.WriteLine("PASS 15 deleted, duplicated, short, damaged or oversized parts and different valid XML");
        }

        static void Budget21(string source)
        {
            var c=Saves.Read(source);
            int t=c.Club;
            var a=c.Accounts[t];
            ClubRow23 Row()=>ClubBoard23.Read232(c.Local232(),"monthly",c.SeasonYear,"Закупка",0).Rows[0];
            var first=Row();
            Assert21(first.Cells[2]=="План не задан" && first.Key!=null,"missing budget");
            Assert21(ClubBoard23.Read232(c.Computer232(t),"monthly",c.SeasonYear,"",0)==null &&
                ClubBoard23.Public232(c,"monthly",c.SeasonYear,"",0)==null,"access");
            long cash=c.Money(t);
            var product=a.Retail6.Items.First(x=>x.Active && x.Kind!=1);
            int stocks=product.Stock;
            var old=c.Months21(t)[12].Paid[0];
            int bills=a.Journal.Count;
            c.Order6(t,product,2);c.Order6(t,product,3);
            long pay=5L*product.Unit;
            Assert21(product.Stock==stocks+5 && cash-c.Money(t)==pay && a.Journal.Count<=bills+1 &&
                c.Months21(t)[12].Paid[0]==old+pay,"immediate merged purchases");
            var zero=Order.ClubLocal231(c,first.Key,0,0,0,0);
            var result=Decision231.Local(c,zero);
            Assert21(result.Ok && Row().Cells[5]=="Вне плана","zero "+result.Text);
            Assert21(!Decision231.Local(c,Order.ClubLocal231(c,first.Key,0,1,0,0)).Ok,"stale revision");
            Assert21(!Decision231.Local(c,Order.ClubLocal231(c,Row().Key,1,1,0,10001)).Ok,"invalid share");
            Assert21(Decision231.Local(c,Order.ClubLocal231(c,Row().Key,1,2,0,1250)).Ok &&
                a.Spending21.Single().Amount==250000 && c.Money(t)==cash-pay,"fixed percentage");
            var file=Path.Combine(home,"plan.xml");
            Saves.Write(c,file);
            var after=Saves.Read(file);
            Assert21(after.Accounts[t].Spending21.Single().Amount==250000 &&
                after.Accounts[t].Retail6.Items.Single(x=>x.Kind==product.Kind && x.PlayerId==product.PlayerId).Stock==product.Stock,"plan reload");
            var plan=after.Accounts[t].Spending21.Single();
            Assert21(plan.Rate==1250 && plan.Basis==2000000,"original decision");
            Console.WriteLine("PASS plan, zero, percent, permissions, stale revision, 2 purchases, cash, inventory");
            c.Day=Career.August(2027)-1;
            c.RollMonth21();
            Assert21(a.Spending21.Count==1,"12th month");
            c.Day++;
            c.SeasonYear++;
            c.RollMonth21();
            Assert21(a.Spending21.Count==0,"13th month");
        }

        static void Pending21(string source)
        {
            var c=Saves.Read(source);
            c.DelegateDepth=true;
            for(int i=0;i<10 && !c.PendingFixtures;i++)c.AdvanceAsync(null,true).GetAwaiter().GetResult();
            Assert21(c.PendingFixtures,"expected scheduled fixtures");
            var slot=Path.Combine(home,"pending.xml");
            Saves.Write(c,slot);
            var loaded=Saves.Read(slot);
            Check(c,loaded);
            Assert21(loaded.PendingFixtures,"midday");
            loaded.Advance();
            Assert21(!loaded.PendingFixtures && c.Day==loaded.Day && loaded.Games.Count>c.Games.Count,"finished same day");
            loaded.Validate65();
            Saves.Write(loaded,slot);
            Check(loaded,Saves.Read(slot));
            Console.WriteLine("PASS before fixtures, finish day once, reload");
        }

        internal static void Verify21(string[] args)
        {
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            home=Directory.CreateDirectory("artifacts/verify21-"+Guid.NewGuid().ToString("N")).FullName;
            Environment.SetEnvironmentVariable("HOCKEY_HOME",home);
            Environment.SetEnvironmentVariable("HOCKEY_FINANCE_RC10",null);
            if(args[0]=="compare")Compare21(args[1],args[2]);
            else if(args[0]=="storage")Controls21(args[1],args[2]);
            else if(args[0]=="plan")Budget21(args[1]);
            else if(args[0]=="pending")Pending21(args[1]);
            else if(args[0]=="office")
            {
                Application.EnableVisualStyles();
                var seed=Path.Combine(home,"primary.xml");
                File.Copy(args[1],seed);
                using(var office=new Office(t=>t==0?seed:Path.Combine(home,t+".xml")))office.CheckDesk21();
            }
            else throw new ArgumentException("compare/storage/plan/pending/office");
        }
    }

    internal static class Performance21
    {
        [STAThread] static int Main(string[] args)
        {
            try { PerfStudy1.Verify21(args);return 0; }
            catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }
}
