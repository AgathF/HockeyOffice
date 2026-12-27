using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    // Owner-only, explicit offline smoke mode. An existing save can never be exported.
    internal static partial class OwnerStart11
    {
        static void Check(bool ok,string detail)
        {
            if(!ok)throw new InvalidDataException("RC18 · "+detail);
        }

        internal static void Run()
        {
            var root=Environment.GetEnvironmentVariable("HOCKEY_HOME");
            Check(!string.IsNullOrEmpty(root) && !Directory.Exists(root),"Требуется новый каталог проверки.");
            Directory.CreateDirectory(root);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            bool picked=false, finished=false;
            using(var timer=new Timer{Interval=140})
            {
                timer.Tick+=delegate {
                    var pick=Application.OpenForms.OfType<ChooseLeague73>().FirstOrDefault();
                    if(pick==null || !pick.Visible)return;
                    timer.Stop();
                    picked=true;
                    using(var image=new Bitmap(pick.Width,pick.Height))
                    {
                        pick.DrawToBitmap(image,new Rectangle(Point.Empty,pick.Size));
                        image.Save(Path.Combine(root,"Version.png"),System.Drawing.Imaging.ImageFormat.Png);
                    }
                    pick.AcceptButton.PerformClick();
                };
                timer.Start();
                using(var office=new Office(Saves.FileFor,Saves.PreviousFileFor,4204))
                {
                    office.Opened14=delegate {
                        Check(picked,"Ожидался выбор клуба в пустом профиле.");
                        office.CheckOpening9(root);
                        finished=true;
                        office.BeginInvoke(new Action(office.Exit14));
                    };
                    Application.Run(office);
                }
            }
            Check(finished,"Не удалось проверить новую карьеру.");
            File.WriteAllText(Path.Combine(root,"PASS.txt"),Snapshots11.Title);
        }

    }

    internal partial class Office
    {
        internal void CheckOpening9(string root)
        {
            if(game.Day!=0 || game.Club!=0 || game.Active65!=Snapshots11.FinanceStart || !game.ValidData11 || game.DataStamp11!=Snapshots11.Client ||
               !File.Exists(activeSave) || !Path.GetFullPath(activeSave).StartsWith(
                   Path.GetFullPath(root)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Нет начального слота в отдельном профиле.");
            game.Validate65();game.CheckOffice9();game.CheckIntel9();
            if(game.Offices7.Distinct().Count()!=84 || game.Youth41.Select(p=>p.JuniorClub41).Distinct().Count()!=34)
                throw new InvalidDataException("Состав лиг.");
            T Get<T>(Form f,string name) where T:Control=>(T)f.Controls.Find(name,true).Single();
            void Open(Form f)
            {
                f.ShowInTaskbar=false;
                f.Show(this);
                Application.DoEvents();
            }
            int market,keepers,coaches;
            using(var f=YouthMarketWindow9(null,out var refreshMarket))
            {
                Open(f);refreshMarket();
                var grid=Get<DataGridView>(f,"YouthGrid9");
                market=grid.Rows.Count;
                var search=Get<TextBox>(f,"YouthSearch9");
                search.Text=Mammoth9.Surname(Mammoth9.PublicName);
                var row=grid.Rows.Cast<DataGridViewRow>().Single(r=>((YouthRow9)r.Tag).Player.Id==Mammoth9.Id);
                var junior=((YouthRow9)row.Tag).Player;
                if(!game.SpecialIntake9 || !game.YouthAllowed9(junior) || junior.BirthMD9!=322 ||
                    (string)row.Cells[0].Value!=Mammoth9.Name(false) || game.Badges.Earned.Contains(Mammoth9.Award))
                    throw new InvalidDataException("Профиль воспитанника на старте.");
                search.Clear();
                Get<ComboBox>(f,"YouthRole9").SelectedIndex=3;
                keepers=grid.Rows.Count;
                if(keepers==0 || market<=keepers || string.IsNullOrWhiteSpace(Get<TextBox>(f,"YouthTerms9").Text) ||
                    grid.Rows.Cast<DataGridViewRow>().Any(x=>x.Cells[2].Value.ToString()!="Вратарь"))
                    throw new InvalidDataException("Отбор на рынке молодёжи.");
            }
            using(var f=CoachWindow9(null,0,out var refreshCoach))
            {
                Open(f);refreshCoach();
                var grid=Get<DataGridView>(f,"CoachList9");
                coaches=grid.Rows.Count;
                var search=Get<TextBox>(f,"CoachSearch9");
                search.Text="____no_such_name____";
                if(coaches<84 || grid.Rows.Count!=0)throw new InvalidDataException("Поиск по штабу.");
                search.Clear();
            }
            var own=game.Players.First(x=>x.Team==game.Club && !x.Relief && !x.Retired);
            var rival=game.Players.First(x=>x.Team>=0 && x.Team!=game.Club && !x.Relief && !x.Retired && x.Profile31!=null);
            if(game.Rating36(own)!=own.Overall.ToString() ||
                !game.View31(own).Skills.All(s=>s.Value==own.Profile31.Points[own.Profile31.Find(s.Key).Index].ToString()) ||
                !game.Rating36(rival).Contains("–") || !game.View31(rival).Skills.All(s=>s.Value.Contains("–")))
                throw new InvalidDataException("Карточка.");
            long opening=game.Money(game.Club);
            using(var f=LocalDepartment9(out var refreshDesk))
            {
                Open(f);refreshDesk();
                var grid=Get<DataGridView>(f,"Options9");
                if(grid.Rows.Count!=11)throw new InvalidDataException("Набор команд.");
                foreach(string kind in new[]{"department9","delegate9"})
                {
                    var row=grid.Rows.Cast<DataGridViewRow>().First(r=>((DepartmentOption9)r.Tag).Kind==kind);
                    grid.CurrentCell=row.Cells[0];
                    var plan=(DepartmentOption9)row.Tag;
                    if(plan.Block!=null || !Get<Button>(f,"ApplyIntel9").Enabled)
                        throw new InvalidDataException("Решение недоступно · "+plan.Block);
                    Decide231(NewOrder231(plan.Kind,option:plan.Option));
                    refreshDesk();
                }
            }
            var loaded=Saves.Read(activeSave);
            if(!loaded.SpecialIntake9 || loaded.Youth41.Single(q=>q.Id==Mammoth9.Id).Name!=Mammoth9.Name(false))
                throw new InvalidDataException("Воспитанник после загрузки.");
            if(loaded.Department9(0)!=1 || loaded.OfficeIntel9(0).Mode!=1 || opening-loaded.Money(0)!=3000000)
                throw new InvalidDataException("Бюджет и поручения.");
            File.WriteAllText(Path.Combine(root,"Windows9.txt"),"market="+market+" keepers="+keepers+" coaches="+coaches+
                " own exact=OK, rival ranges=OK, budget=3000000, delegated=1, opening junior=OK, reload=OK");
        }
    }
}
