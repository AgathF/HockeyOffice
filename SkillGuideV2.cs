using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    // Display groups only. Order in the persisted vectors and all scores stay in Skills31.
    internal static class SkillGuideV2
    {
        internal static readonly string[] Field={
            "Катание|skating speed acceleration agility",
            "Владение шайбой|dribbling reception dexterity puck_battle",
            "Броски и завершение|long_shot finishing net_front shootout",
            "Передачи и создание моментов|passing creativity off_puck faceoff",
            "Оборона|stick_check shot_block positioning aggression",
            "Физические качества|strength balance endurance recovery coordination natural_fitness",
            "Хоккейный интеллект|hockey_sense anticipation decisiveness",
            "Психология и командная игра|teamwork concentration leadership composure discipline"
        };
        internal static readonly string[] Net={
            "Отражение бросков|g_glove g_blocker g_pads g_five_hole",
            "Позиция в воротах|g_angle g_post g_positioning g_lateral",
            "Контроль шайбы|g_stick g_rebound_control g_puck_freeze g_behind_net",
            "Чтение игры|g_shot_read g_pass_read g_concentration g_communication",
            "Игра один на один|g_breakaway g_shootout g_composure",
            "Физические качества|g_reaction g_flexibility g_balance g_endurance g_recovery"
        };

        // See EpisodeSkills32, including the neutral fallback for unmeasured inputs.
        static readonly string[] Hints={
            "Контроль шайбы при обводке. Помогает сохранять владение под давлением.",
            "Техника движения на коньках. Помогает при выходе из зоны.",
            "Первое касание. Влияет на приём передачи и бросок после поперечного паса.",
            "Точность передачи. Главная составляющая розыгрыша шайбы.",
            "Исполнение броска с дистанции. Учитывается и у защитников в большинстве.",
            "Реализация шанса. Влияет на броски с игры и завершение с пятака.",
            "Работа вблизи ворот. Входит в оценку броска с пятака вместе с завершением.",
            "Работа на точке. Основной навык при розыгрыше вбрасывания.",
            "Лишение соперника шайбы. Главный компонент давления на владельца.",
            "Перекрытие броска. Входит в оценку игры в меньшинстве.",
            "Исполнение индивидуальной попытки. Главный навык бросающего в серии.",
            "Активность в борьбе. Учитывается в оценке давления на соперника.",
            "Выбор решения. Усиливает розыгрыш передач и игру в большинстве.",
            "Расположение относительно соперника. Помогает при прессинге и в меньшинстве.",
            "Открывание под передачу. Помогает выйти из зоны и принять шайбу.",
            "Нестандартные решения. Влияет на передачу и исполнение буллита.",
            "Предугадывание действий. Влияет на давление, поддержку и меньшинство.",
            "Взаимодействие в звене. Влияет на поддержку партнёра и передачи.",
            "Удержание внимания. Учитывается при давлении и завершении атаки.",
            "Организация партнёров. Даёт небольшой вклад в поддержку звена.",
            "Быстрый выбор действия. Учитывается при пасе и обычном броске.",
            "Устойчивость под давлением. Учитывается на точке, при броске и в серии буллитов.",
            "Соблюдение задания. Входит в оценку прессинга и меньшинства.",
            "Темп движения. Помогает при выходе из своей зоны.",
            "Набор скорости. Влияет на выход из зоны и поддержку партнёров.",
            "Смена направления движения. Учитывается при выходе из зоны.",
            "Устойчивость на коньках. Помогает защитить шайбу.",
            "Физическая мощь. Учитывается при защите шайбы и на точке.",
            "Сохранение работоспособности. Влияет на готовность под нагрузкой и меньшинство.",
            "Способность восстанавливать силы. Помогает сохранять готовность под нагрузкой.",
            "Быстрая работа с шайбой. Участвует в приёме и защите шайбы.",
            "Согласование движений. Влияет на приём, вбрасывания и бросок после поперечного паса.",
            "Работа в единоборстве. Помогает защищать шайбу и поддерживать партнёров.",
            "Физический ресурс. Влияет на сохранение готовности по мере роста нагрузки."
        };
        static readonly string[] GoalieHints={
            "Работа ловушкой. Влияет на отражение бросков с учётом стороны атаки.",
            "Работа блином. Влияет на отражение бросков с учётом стороны атаки.",
            "Работа ногами. Учитывается на пятаке и при направлении отскока.",
            "Обработка шайбы клюшкой. Влияет на отскок и подбор за воротами.",
            "Защита просвета между щитками. Помогает на пятаке и против броска между ног.",
            "Направление отбитой шайбы. Основной компонент контроля отскока.",
            "Удержание шайбы после броска. Основной компонент фиксации.",
            "Сокращение видимой площади ворот. Помогает против бросков вне пятака.",
            "Закрытие ближнего угла. Входит в оценку спасения на пятаке.",
            "Защита против одиночного выхода. Главный навык в дуэли вне серии.",
            "Подбор шайбы за воротами. Основной навык при этом действии.",
            "Игра против исполнителя в серии. Главная составляющая отражения буллита.",
            "Распознавание броска. Учитывается, если ему не предшествовал поперечный пас.",
            "Предугадывание передачи. Помогает отразить бросок после поперечного паса.",
            "Исходная стойка и место. Учитывается при первом броске.",
            "Удержание внимания. Влияет на первую попытку и фиксацию шайбы.",
            "Действия под давлением. Учитывается при выходах один на один и буллитах.",
            "Связь с защитниками. Помогает направлять отскок и подбирать шайбу за воротами.",
            "Скорость ответа на бросок. Влияет на обычные броски и индивидуальные дуэли.",
            "Смещение поперёк ворот. Помогает после поперечной передачи.",
            "Работа в растяжке. Учитывается при броске с пятака.",
            "Сохранение равновесия. Помогает на добивании и при фиксации шайбы.",
            "Сохранение работоспособности. Основной компонент готовности под нагрузкой.",
            "Возврат в готовность. Влияет на повторный бросок и работу под нагрузкой."
        };
        internal static string Hint(Skill31 d)
        {
            return (d.Key.StartsWith("g_")?GoalieHints:Hints)[d.Index];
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
            {"captain","Влияние на партнёров. Ориентир для выбора капитана."},
            {"load","Работа при плотном календаре. Для распределения минут."},
            {"G_load","Устойчивость при частых стартах. Для ротации вратарей."},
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
            var scores=Skills31.Roles.Where(r=>r.Goalie==goalie).Select(r=>new{Role=r,B=Visible31.RoleBand(c,r)})
                .Where(x=>x.B!=null && x.B[1]-x.B[0]<=700).OrderByDescending(x=>(x.B[0]+50)/100).Take(2)
                .Select(x=>Title(x.Role)+" "+Visible31.Display(x.B));
            return string.Join("   /   ",scores.DefaultIfEmpty("Нужны наблюдения"));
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
                string.Join(", ",r.FactorsV2.Select((x,i)=>(i>0 && i%4==0?"\r\n":"")+defs[x.Key].Name+" "+x.Value+"%"))+
                "\r\nСильнее всего  ·  "+Edge(c,r.Goalie,true,factors,2)+
                "\r\nСлабее всего  ·  "+Edge(c,r.Goalie,false,factors,2);
        }
    }
}
