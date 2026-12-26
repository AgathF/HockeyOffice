using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    // Display groups only. Order in the persisted vectors and all scores stay in Skills31.
    internal static class SkillGuideV2
    {
        // One catalogue drives the card, comparison, and training picker.
        internal static readonly Skill31[][] Field=Groups(false), Net=Groups(true);
        static Skill31[][] Groups(bool goalie) =>
            Skills31.For(goalie).GroupBy(d=>d.Group).Select(g=>g.ToArray()).ToArray();

        static readonly Dictionary<string,string> Hints=new Dictionary<string,string>{
            {"dribbling","Контроль шайбы при обводке. Помогает сохранять владение под давлением."},
            {"reception","Первое касание. Влияет на приём передачи и бросок после поперечного паса."},
            {"passing","Точность передачи. Главная составляющая розыгрыша шайбы."},
            {"long_shot","Исполнение броска с дистанции. Учитывается и у защитников в большинстве."},
            {"finishing","Реализация шанса. Влияет на броски с игры и завершение с пятака."},
            {"net_front","Работа вблизи ворот. Входит в оценку броска с пятака вместе с завершением."},
            {"faceoff","Работа на точке. Основной навык при розыгрыше вбрасывания."},
            {"stick_check","Лишение соперника шайбы. Главный компонент давления на владельца."},
            {"shot_block","Перекрытие броска. Входит в оценку игры в меньшинстве."},
            {"shootout","Исполнение индивидуальной попытки. Главный навык бросающего в серии."},
            {"hockey_sense","Предугадывание действий партнёров и соперников, выбор продолжения атаки."},
            {"positioning","Расположение относительно соперника. Помогает при прессинге и в меньшинстве."},
            {"off_puck","Открывание под передачу. Помогает выйти из зоны и принять шайбу."},
            {"creativity","Нестандартные решения. Влияет на передачу и исполнение буллита."},
            {"teamwork","Взаимодействие в звене. Влияет на поддержку партнёра и передачи."},
            {"concentration","Внимание и хладнокровие под давлением, при броске и на вбрасывании."},
            {"discipline","Соблюдение задания. Входит в оценку прессинга и меньшинства."},
            {"speed","Скорость на длинном отрезке после разгона."},
            {"acceleration","Набор скорости на первых метрах при старте или смене темпа."},
            {"agility","Способность быстро сменить направление движения."},
            {"balance","Устойчивость на коньках. Помогает защитить шайбу."},
            {"strength","Физическая мощь. Учитывается при защите шайбы и на точке."},
            {"endurance","Сохранение работоспособности. Влияет на готовность под нагрузкой и меньшинство."},
            {"puck_battle","Работа в единоборстве. Помогает защищать шайбу и поддерживать партнёров."},
            {"g_hands","Общая техника отражения ловушкой и блином. Сторона ловушки указана отдельно."},
            {"g_pads","Работа ногами и закрытие просвета между щитками при бросках низом."},
            {"g_stick","Обработка шайбы клюшкой и точность первого паса."},
            {"g_behind_net","Решение выйти на заброс и подбор шайбы за воротами."},
            {"g_rebound_control","Направление отбитой шайбы. Основной компонент контроля отскока."},
            {"g_puck_freeze","Удержание шайбы после броска. Основной компонент фиксации."},
            {"g_positioning","Выбор позиции относительно шайбы и перекрытие угла броска."},
            {"g_post","Закрытие ближнего угла. Входит в оценку спасения на пятаке."},
            {"g_breakaway","Защита против одиночного выхода. Главный навык в дуэли вне серии."},
            {"g_shootout","Игра против исполнителя в серии. Главная составляющая отражения буллита."},
            {"g_shot_read","Распознавание броска. Учитывается, если ему не предшествовал поперечный пас."},
            {"g_pass_read","Предугадывание передачи. Помогает отразить бросок после поперечного паса."},
            {"g_concentration","Внимание и хладнокровие при фиксации шайбы, в выходах один на один и буллитах."},
            {"g_reaction","Скорость ответа на бросок. Влияет на обычные броски и индивидуальные дуэли."},
            {"g_lateral","Смещение поперёк ворот. Помогает после поперечной передачи."},
            {"g_balance","Устойчивость после броска. Помогает при фиксации шайбы и на добивании."},
            {"g_endurance","Сохранение работоспособности. Основной компонент готовности под нагрузкой."},
        };
        internal static string Hint(Skill31 d) => Hints[d.Key];

        // Display only. The mean is derived from the three visible intervals.
        internal static string Skating(CardInfo card)
        {
            var parts=new[]{"speed","acceleration","agility"}.Select(key=>Band(card.Skills[key])).ToArray();
            if(parts.Any(b=>b==null))return "?";
            int lo=(parts.Sum(b=>b[0])+1)/3, hi=(parts.Sum(b=>b[1])+1)/3;
            return lo==hi?lo.ToString():lo+"–"+hi;
        }
        internal static string Digest(CardInfo card,bool goalie)
        {
            var lines=new List<string>{"Специализации · "+Leaders(card,goalie)};
            string best=BestTactic344(card);
            if(best!=null)lines.Add("Тактическая роль по навыкам · "+best);
            if(!goalie)lines.Add("Катание · среднее "+Skating(card));
            if(card.Traits342!=null)lines.Add("Особенности · "+card.Traits342);
            if(card.Skills.Values.Any(s=>s!="?"))
            {
                lines.Add("Сильные стороны · "+Edge(card,goalie,true));
                lines.Add("Слабые стороны · "+Edge(card,goalie,false));
            }
            return string.Join("\r\n",lines);
        }
        internal static readonly Dictionary<string,string> Uses=new Dictionary<string,string>{
            {"F","Атака и розыгрыш в звене. Ориентир для выбора форвардов."},
            {"D","Оборона и первый пас. Для подбора защитной пары."},
            {"G","Отражение бросков и контроль шайбы. Для выбора стартового вратаря."},
            {"C","Связь линии и работа на точке. Для центра тройки."},
            {"wing","Открывания и атака с фланга. Для выбора крайнего."},
            {"finisher","Завершение моментов у ворот. В пару к распасовщику."},
            {"forecheck","Давление на игрока с шайбой. Для активного отбора."},
            {"PP","Розыгрыш с лишним полевым. Для бригады большинства."},
            {"PK","Перекрытие линий и отбор. Для меньшинства."},
            {"shutdown","Срыв атак и борьба. Против ведущей тройки соперника."},
            {"transition","Вывод шайбы из зоны. Для быстрого перехода в атаку."},
            {"point","Розыгрыш и бросок с дистанции. Для игры на синей линии."},
            {"shootout","Индивидуальные попытки. Для выбора исполнителя буллита."},
            {"G_PK","Перестроения и контроль отскоков. При частых удалениях."},
            {"G_solo","Индивидуальные дуэли. Для выходов один на один и серий буллитов."}
        };
        internal static string Title(Role31 r) { return r.Key=="point"?"Игра на синей линии":r.Name; }
        internal static int[] Band(string text)
        {
            if(string.IsNullOrEmpty(text))return null;
            var parts=text.Split('–');
            int a,b;
            return int.TryParse(parts[0],out a) && int.TryParse(parts.Last(),out b) ? new[]{a,b}:null;
        }
        internal static int Advantage(int[] a,int[] b)
        {
            return a==null || b==null ? 0 : a[0]>b[1]?a[0]-b[1]:b[0]>a[1]?a[1]-b[0]:0;
        }
        internal static string AgeText(int n)
        {
            if(n<=0)return "возраст неизвестен";
            string suffix=n%100>=11 && n%100<=14?"лет":n%10==1?"год":n%10>=2 && n%10<=4?"года":"лет";
            return n+" "+suffix;
        }
        internal static string Positions(CardInfo c)
        {
            var marks=ManagerPositions31.From(c);
            var names=new[]{"ЛН","ЦН","ПН","ЛЗ","ПЗ","ВР"};
            var valid=Enumerable.Range(0,6).Where(i=>marks[i]>PositionFit.Unavailable).ToArray();
            if(valid.Length==0)return "позиции не изучены";
            var top=valid.Max(i=>(int)marks[i]);
            var other=valid.Where(i=>(int)marks[i]!=top).ToArray();
            int count=valid.Length-other.Length;
            return (c.Observed?.Contains("рекомендует")==true?"штаб рекомендует ":count==1?"основная позиция ":"основные позиции ")+
                string.Join("/",valid.Where(i=>(int)marks[i]==top).Select(i=>names[i]))+
                (other.Length==0?"":"  ·  ещё "+string.Join("/",other.Select(i=>names[i])));
        }
        internal static string Leaders(CardInfo c,bool goalie)
        {
            if(c.Observed?.Contains("устарело")==true)return "Оценка устарела";
            var scores=Skills31.Roles.Where(r=>r.Goalie==goalie && (c.Position344==null || r.Applies344(c.Position344))).Select(r=>new{Role=r,B=Visible31.RoleBand(c,r)})
                .Where(x=>x.B!=null && x.B[1]-x.B[0]<=700).OrderByDescending(x=>x.B[0]).Take(2)
                .Select(x=>Title(x.Role)+" "+Visible31.Display(x.B));
            return string.Join("   /   ",scores.DefaultIfEmpty("Нужны наблюдения"));
        }
        internal static string BestTactic344(CardInfo card)
        {
            if(card.Position344==null)return null;
            var defs=Skills31.For(card.Position344=="Вратарь");
            var marks=new byte[defs.Length];
            foreach(var d in defs)
            {
                if(!card.Skills.TryGetValue(d.Key,out var text))return null;
                var band=Band(text);
                if(band==null || band[0]>=band[1])return null;
                marks[d.Index]=(byte)((band[0]+band[1])/2);
            }
            return Tactic42.Leading344(card.Position344,marks).Title;
        }
        // A visible lead requires separated intervals. Tied or unknown ranges
        // never break a tie in favour of the player's true value.
        internal static string Differences344(Skill31[] defs,CardInfo a,CardInfo b)
        {
            var rows=defs.Select(d=>new {d.Name, Delta=Advantage(Band(a.Skills[d.Key]),Band(b.Skills[d.Key]))}).ToArray();
            var leads=rows.Where(x=>x.Delta!=0).GroupBy(x=>x.Delta>0)
                .OrderByDescending(g=>g.Key).Select(g=>g.OrderByDescending(x=>Math.Abs(x.Delta)).First())
                .Select(x=>(x.Delta>0?"А":"Б")+"   "+x.Name+" +"+Math.Abs(x.Delta));
            if(rows.Any(x=>x.Delta!=0))return "Наибольший перевес    "+string.Join("     /     ",leads);
            return defs.All(d=>int.TryParse(a.Skills[d.Key],out _) && a.Skills[d.Key]==b.Skills[d.Key]) ?
                "Все текущие оценки совпадают" : "По видимым оценкам явного перевеса нет";
        }
        internal static string Edge(CardInfo c,bool goalie,bool high,IEnumerable<Skill31> subset=null,int take=3)
        {
            var items=(subset??Skills31.For(goalie)).Select(d=>new{D=d,B=Band(c.Skills[d.Key])}).Where(x=>x.B!=null).ToArray();
            if(items.Length==0)return "Недостаточно данных";
            var best=items.Max(x=>x.B[0]);
            var worst=items.Min(x=>x.B[1]);
            if(best<=worst)return "Диапазоны близки";
            var list=items.Where(x=>high?x.B[0]>worst:x.B[1]<best)
                .OrderBy(x=>high?-x.B[0]:x.B[1]).Take(take);
            return string.Join(", ",list.Select(x=>x.D.Name+" "+c.Skills[x.D.Key]));
        }
        internal static string RoleInfo(CardInfo c,Role31 r)
        {
            var defs=Skills31.For(r.Goalie);
            var factors=r.FactorsV2.Select(pair=>defs[pair.Key]).ToArray();
            return Uses[r.Key]+"\r\nВзвешенная оценка по границам видимых навыков.\r\n"+
                string.Join(", ",r.FactorsV2.Select((x,i)=>(i>0 && i%4==0?"\r\n":"")+defs[x.Key].Name+" "+r.Percent344(x.Value)))+
                "\r\nСильнее всего  ·  "+Edge(c,r.Goalie,true,factors,2)+
                "\r\nСлабее всего  ·  "+Edge(c,r.Goalie,false,factors,2);
        }
    }
}
