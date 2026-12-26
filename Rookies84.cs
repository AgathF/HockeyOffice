using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace HockeyOffice
{
    internal static partial class OpeningSkills341
    {
        // Host only, at world creation. No private rating row escapes the factory.
        internal static Player Prospect84(NhlPerson82 a,string name)
        {
            if(a==null || a.State!="unsigned_prospect" || a.ExistingId!=null ||
                a.Employer!=null || a.External || a.Loan!=null || string.IsNullOrWhiteSpace(name))return null;
            Require();
            MatchIdentity82(a);
            var row=Find("NHL",a.CanonicalId);
            if(row.Birth<=0 || row.Birth>2026)return null;
            var p=Rookies84.Unsigned(a.PersonId,name,row.Position,row.Birth);
            if(!TryApply(p,"NHL",a.CanonicalId))throw Invalid();
            p.NhlId82=a.NhlId;
            p.NhlModel82=Schema;
            p.Source="НХЛ · неподписанный игрок на 1 августа 2026 года";
            p.PreparePhysique();
            return p;
        }
    }

    internal static class Rookies84
    {
        internal static Player Real(NhlPerson82 a,string name)=>OpeningSkills341.Prospect84(a,name);

        internal static Player Unsigned(string id,string name,string position,int birthYear)
        {
            return new Player { Id=id, Name=name, Position=position, BirthYear=birthYear,
                Team=-1, LocationClub=-1, ClubEntryDay=-1, Role=Hockey.Roles[0],
                InjuryRisk=Health.Risk(id), Familiarity=new[]{35.0,35.0,35.0,35.0} };
        }

        static int Pick(Random random,int[] counts)
        {
            int ticket=random.Next(counts.Sum());
            for(int i=0;i<counts.Length;i++)if((ticket-=counts[i])<0)return i;
            throw new InvalidOperationException("Пустая выборка драфта.");
        }

        // Birth windows are inclusive. September 16 belongs to the next cohort.
        static DateTime Birthday(int year,int role,string country,Random random,out int age)
        {
            bool north=country=="CAN" || country=="USA";
            do age=17+Pick(random,DraftWeights84.Age[role]); while(age<18 || north && age>20);
            var first=age==(north?20:21)?new DateTime(year-age,1,1):new DateTime(year-age-1,9,16);
            var last=new DateTime(year-age,9,15);
            return first.AddDays(random.Next((last-first).Days+1));
        }

        internal static string StyleLabel(string code)
        {
            foreach(var pos in new[]{"Нападающий","Защитник","Вратарь"})
            {
                var tactic=Tactic42.Find(pos,code);
                if(tactic!=null)return tactic.Title;
            }
            return "—";
        }

        // A projected band is fixed before the draft. Actual pick number never
        // changes a player. Allow weak prospects in early bands and late standouts.
        static double Level(int band,int quality,Random rng)
        {
            var counts=DraftWeights84.Quality[band-1];
            var marks=DraftWeights84.Scale100[band-1];
            double q=rng.NextDouble();
            // Both branches marginally sample a uniform percentile. Only the
            // second one links present ability to the sampled career group.
            if(rng.NextDouble()<.4)q=(counts.Take(quality).Sum()+q*counts[quality])/counts.Sum();
            double width=q<.5?marks[1]-marks[0]:marks[2]-marks[1];
            double value=marks[1]+(q-.5)*width/.4;
            if(q<.1)value-=300*Math.Pow(1-10*q,2);
            if(q>.9)value+=500*Math.Pow(10*q-9,2);
            return value/100;
        }

        static string Fit(int slot,string hand,Random rng)
        {
            switch(slot)
            {
                case 0:return rng.Next(2)==0?"231000":"132000";
                case 1:return rng.Next(4)==0?"321000":"312000";
                case 2:return rng.Next(4)==0?"123000":"213000";
                case 3:
                    bool left=hand=="L";
                    if(rng.Next(5)==0)left=!left;
                    return left?"000320":"000230";
                default:return "000003";
            }
        }

        static void Profile(Player p,int year,int slot,int age,string style,string hand,
            double target,int quality,Random rng)
        {
            bool goalie=slot==4,defender=slot==3;
            GeneratedSkills342.Create(p,Career.August(year-1),target,rng);
            var v=p.Profile31;
            v.Map=Fit(slot,hand,rng);
            v.PositionSource="Драфт НХЛ · игровая модель";
            if(goalie)v.Catches=hand;else v.Shoots=hand;

            // Preserve the shared movement, puck, reading and strength factors.
            // Specialisation uses the same weighted skills as the coach's role.
            var tactic=Tactic42.Find(p.Position,style);
            double focus=4+9*rng.NextDouble();
            foreach(var skill in tactic.Grade.FactorsV2)
                v.Points[skill.Key]=(byte)Skills341.Round(v.Points[skill.Key]+focus*skill.Value/(.26*tactic.Grade.Total344));
            if(!goalie && !defender)
            {
                int draws=v.Find("faceoff").Index;
                v.Points[draws]=(byte)Skills341.Round(v.Points[draws]+(slot==0?6:-9));
            }
            if(style=="physical" || style=="power" || style=="hunt")
                v.Aggression342=Skills341.Round(v.Aggression342+14);
            double shift=target-Skills341.Level(p);
            for(int i=0;i<v.Points.Length;i++)v.Points[i]=(byte)Skills341.Round(v.Points[i]+shift);
            v.Recovery344=Skills341.Round(v.Recovery344+shift);
            Skills341.Refresh(p);
            for(int i=0;i<6;i++)v.Original[i]=(byte)p.Attributes[i];
            p.StartingMarketRating=p.Overall;

            // Overlapping ranges, including early plateaus. This writes a limit
            // only. No credit, minutes or guaranteed NHL appearances are granted.
            double maturity=age-18;
            double room=3+4.4*quality+8*(rng.NextDouble()+rng.NextDouble()-1)-1.2*maturity;
            p.Ceiling=Math.Min(96,p.Overall+Math.Max(0,(int)Math.Round(room)));
            double frame=rng.NextDouble()+rng.NextDouble()-1;
            double strength=goalie?v.Mark("g_balance")-target:v.Mark("strength")-target;
            p.HeightCm=(int)Math.Round((goalie?190:defender?187:184)+14*frame+.15*strength);
            p.BaseWeightKg=(int)Math.Round(80+.76*(p.HeightCm-184)+.48*strength+1.6*maturity);
            p.BaseWeightKg=Math.Max(63,Math.Min(111,p.BaseWeightKg));
        }

        internal static Player Create(int year,int index,int band,int seed,HashSet<string> names,
            out string country,out string style,out DateTime birth)
        {
            if(year<2027 || year>9999)throw new ArgumentOutOfRangeException(nameof(year));
            if(index<0)throw new ArgumentOutOfRangeException(nameof(index));
            if(band<1 || band>7)throw new ArgumentOutOfRangeException(nameof(band));
            if(names==null)throw new ArgumentNullException(nameof(names));
            int key=unchecked((year*1000003+seed)*7919+index*15485863);
            var rng=new Random(key);
            country=DraftWeights84.Countries[Pick(rng,DraftWeights84.Country)];
            int slot=Pick(rng,DraftWeights84.Position);
            int role=slot==4?2:slot==3?1:0;
            birth=Birthday(year,role,country,rng,out int age);
            string hand=rng.Next(10000)<DraftWeights84.Right[role]?"R":"L";
            style=DraftWeights84.Styles[role][Pick(rng,DraftWeights84.Style[role])];
            int quality=Pick(rng,DraftWeights84.Quality[band-1]);
            double target=Level(band,quality,rng);
            var tail=Candidate9.Draw(key^0x7eaa,age,.67,0);
            if(tail.Max>=93)target=Math.Max(target,tail.Ready);
            // Multiplication by an odd number permutes the 32-bit indices. Sorting
            // public IDs should not sort the class by its pre-draft quality band.
            uint serial=unchecked((uint)index*2654435761u+(uint)year*7919u);
            string id="rook84-"+year.ToString(CultureInfo.InvariantCulture)+"-"+serial.ToString("x8",CultureInfo.InvariantCulture);
            string name=Name(country,names,new Random(key^0x4ab21c13));
            var p=Unsigned(id,name,role==2?"Вратарь":role==1?"Защитник":"Нападающий",birth.Year);
            p.BirthMD9=birth.Month*100+birth.Day;p.ModelBirth9=true;
            p.NhlCountry82=country;
            p.Source="Драфт НХЛ "+year+" · игровой воспитанник";
            Profile(p,year,slot,age,style,hand,Math.Min(84,target),quality,rng);
            p.Ceiling=Math.Max(p.Ceiling,tail.Max>=93?tail.Max:0);
            p.Learn9(key);
            p.Body9(year-1,true);
            return p;
        }

        sealed class Names
        {
            internal readonly string[] Given,Family;
            internal Names(string given,string family)
            {
                Given=given.Split(' ');
                Family=family.Split(' ');
            }
        }

        // Original combinations of given names and family names. No selection
        // from the player database and no link between name and skill marks.
        static readonly Dictionary<string,Names> Local=new Dictionary<string,Names>{
            {"CAN",new Names(
                "Эван Логан Тайлер Калеб Нолан Саймон Лиам Райан Джейден Кэмерон Девин Брэйди Итан Лукас Томас Оуэн Эйдан Коул Тревор Мэттью Джек Тайсон Зак Блейк Макс Картер Лэндон Тристан Кайл Дилан Коннор Гаррет Брэндон Грэм Ноа Джош Эрик Майлз Рассел Хантер Оливер",
                "Кэмпбелл Маккей Тейлор Брукс Кеннеди Хадсон Фишер Кларк Мёрфи Коллинз Стюарт Хилл Хьюз Маклин Паркер Найт Уолш Райли Гибсон Фрейзер Мюррей Хэйз Белл Кук Харт Шоу Форд Андерсон Пирс Макдональд Уилсон Джонстон Синклер Скотт Мартин Макдугалл Маккензи Маклауд Грант Харрис Хендерсон Лоусон Митчелл Прайс Рид Ховард Бернс Уайт Миллер Стоун Уотсон Беннетт Паттерсон Блейр Браун Макгрегор Берри Дэвидсон Грин Дуглас Дэвис Росс Уэст Бишоп Ричардсон")},
            {"QC",new Names(
                "Луи Феликс Пьер Рафаэль Шарль Ксавье Антуан Гийом Максим Оливье Алексис Себастьен Матье Эмиль Самюэль Винсент Закари Габриэль Ноэль Этьен Николя Лоран Александр Жереми Тома Жан-Филипп",
                "Больё Готье Лавуа Трамбле Руа Мартель Карон Дюшен Ганьон Бержерон Дюбо Перро Леклер Пуарье Жирар Дежарден Бушар Дион Жерве Бельмар Дюфур Робитай Тибо Ламбер Гренон Бурк Ландри Пеллетье Мерсье Фонтен Вайанкур Кутюр Лапуэнт Верретт Гренье Морен")},
            {"USA",new Names(
                "Джек Коди Нэйтан Чарли Коул Сэм Дрю Майкл Бен Элай Остин Райан Ник Тайлер Брэндон Райли Люк Логан Трой Джейк Дэнни Зак Мэтт Коннор Патрик Кайл Кевин Дилан Грант Джеймс Алекс Джош Дин Сет Брэйден Карсон Джоуи Тай Дастин Шон Брайан",
                "Уилсон Райан Эдвардс Фостер Митчелл Холл Мур Браун Олсон Филлипс Стюарт Росс Оуэнс Янг Бейкер Харпер Грей Брукс Уокер Келли Сандерс Ли Гудвин Уолкер Моррис Блэк Гарсия Салливан Рид Маккарти Картер Хилл Томас Брэди Робинсон Кинг Хокинс Стил Уэбб Нельсон Кук Уорд Адамс Харрисон Коулман Круз Миллер Мартин Паулсен Мейер Уайт Гриффин Ларсон Коннелли Портер Бёрк Дэвис Грант Уэст Джонсон Уилер")},
            {"RUS",new Names(
                "Матвей Михаил Егор Даниил Алексей Денис Тимофей Павел Кирилл Артём Иван Дмитрий Никита Максим Захар Фёдор Семён Илья Роман Глеб Андрей Лев Александр Марк Степан Игорь Георгий Тимур Савелий Антон Константин Вадим",
                "Миронов Кузнецов Комаров Кудрявцев Лебедев Соколов Антонов Гущин Лапин Беляев Зуев Костин Руднев Громов Дорохов Бобров Морозов Лукин Щербаков Серов Фомин Кузьмин Логинов Зайцев Журавлёв Быков Исаев Буров Белоусов Крылов Круглов Селезнёв Савельев Калинин Столяров Данилов Шаров Жданов Тихонов Королёв Котов Игнатьев Быстров Волков Смирнов")},
            {"SWE",new Names(
                "Эмиль Антон Эрик Маттиас Элиас Виктор Хуго Филип Карл Симон Нильс Юхан Вильям Аксель Албин Андерс Ноэль Эдвин Расмус Теодор Оскар Исак Альфред Йеспер Никлас Лукас Арвид",
                "Бергелунд Линдберг Карлссон Линдгрен Эрикссон Бергстрём Эклунд Сандберг Лундквист Хольм Линдстрём Форсберг Бьёрк Нильссон Фальк Даль Сёдерберг Хедман Сундквист Холмберг Вестман Олссон Лундгрен Янгстедт Сёдерстрём Юханссон Нюберг Нюстрём Экман Ларссон Сундберг Фредрикссон Свенссон Энгстрём Викстрём")},
            {"FIN",new Names(
                "Ээро Олли Матти Антти Саму Эмиль Юхо Валттери Вилле Каспер Микко Туомас Алекси Юусо Пекка Элиас Роопе Рику Оскари Артту Хенри Йоэль",
                "Лехтонен Рантала Лахти Кивинен Мякинен Сало Салонен Хейккинен Ярвинен Раутио Мяки Хейно Ранта Койвисто Ниеми Коскела Лайне Сааринен Карьялайнен Корхонен Хямяляйнен Кеттунен Кайнулайнен Мянтюля Миккола")},
            {"CZE",new Names("Ян Петр Мартин Томаш Матей Давид Адам Ондржей Вацлав Якуб Иржи Радек Лукаш Даниэль Филип Патрик Доминик Войтех","Свобода Новак Немец Горак Прохазка Кратохвил Дворжак Черны Новотны Грубы Крал Фиала Блажек Кучера Шимек Веселы Котек Елинек Бенеш Шевчик Ружичка Бартош")},
            {"SVK",new Names("Мартин Адам Давид Михал Павол Оливер Шимон Якуб Марек Самуэль Юрай Петер Томаш","Гудачек Горак Микуш Шимко Влах Бартош Шевчик Голуб Шульц Ковач Орсаг Черны Полак Немец Гривик")},
            {"BLR",new Names("Алексей Артём Матвей Роман Иван Никита Илья Максим Кирилл Ярослав Степан Михаил","Ковалевич Сидоренко Савицкий Карпович Руденко Барановский Мельник Чернович Ковалёв Шевченко Антонович Новик Левченко Якубович")},
            {"CHE",new Names("Ноа Лука Нико Симон Леон Сандро Лукас Ларс Ян Маттео","Келлер Мюллер Вебер Майер Бруннер Леманн Шмид Штайнер Фишер Циммерманн")},
            {"DEU",new Names("Леон Лукас Мориц Макс Луис Том Йонас Феликс Пауль Никлас","Шульц Бауэр Хофман Шмидт Шнайдер Мюллер Кох Кляйн Вагнер Беккер")},
            {"LVA",new Names("Янис Рудольфс Артурс Эмилс Томс Ралфс Кристапс Робертс","Озолс Калниньш Озолиньш Берзиньш Янсонс Витолс Крастиньш Лиепиньш")},
            {"NOR",new Names("Уле Хокон Хенрик Магнус Эмиль Йонас Ларс Матс","Хансен Ларсен Нильсен Хаген Хауге Даль Ольсен Йохансен")},
            {"DNK",new Names("Миккель Йеспер Лукас Никлас Эмиль Каспер Фредерик","Йенсен Андерсен Хансен Кристенсен Нильсен Расмуссен Педерсен")},
            {"KAZ",new Names("Дамир Арман Тимур Алихан Даниил Егор Нурлан","Жумабаев Омаров Нуриев Ибраев Ким Волков Садыков")},
            {"AUT",new Names("Лукас Феликс Лоренц Маркус Леон Беньямин","Хубер Бауэр Грубер Хофер Майер Вагнер")},
            {"CHN",new Names("Чжан Лю Ван Сунь Ли Чэнь","Цзюнь Хао Мин Хуэй Вэй Лун")},
            {"FRA",new Names("Луи Тео Антуан Юго Матьё","Мартен Руссо Дюпон Гарнье Бернар")},
            {"HRV",new Names("Лука Иван Анте Филип Марко","Хорват Марич Ковач Бабич Павич")},
            {"HUN",new Names("Мате Бенце Адам Левенте Даниэль","Ковач Фаркаш Надь Варга Сабо")},
            {"ITA",new Names("Лука Маттео Лоренцо Давиде Паоло","Росси Рицци Романо Марини Морети")},
            {"LTU",new Names("Йонас Мантас Довидас Лукас Томас","Петраускас Казлаускас Вайткус Юшкаускас Йонайтис")},
            {"SVN",new Names("Лука Ян Мартин Жига Матей","Новак Ковач Краньц Видмар Хорват")}
        };

        static string Name(string country,HashSet<string> names,Random rng)
        {
            var pool=Local[country=="CAN" && rng.Next(4)==0?"QC":country];
            int count=pool.Given.Length*pool.Family.Length;
            int first=rng.Next(count);
            for(int i=0;i<count;i++)
            {
                int n=(first+i)%count;
                string candidate=pool.Given[n/pool.Family.Length]+" "+pool.Family[n%pool.Family.Length];
                if(names.Add(candidate))return candidate;
            }
            // In a long save a small country can use all single surnames.
            for(int i=0;i<count;i++)
            {
                int n=(first+i)%count;
                foreach(string second in pool.Family)
                {
                    string surname=pool.Family[n%pool.Family.Length];
                    if(second==surname)continue;
                    string candidate=pool.Given[n/pool.Family.Length]+" "+surname+"-"+second;
                    if(names.Add(candidate))return candidate;
                }
            }
            throw new InvalidOperationException("Исчерпан список имён новичков · "+country);
        }
    }
}
