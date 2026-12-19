namespace HockeyOffice
{
    // Market order and the first four names are persisted by old orders and contracts.
    // Price is one season of work, in the same whole office units as other staff.
    public class ScoutProfile
    {
        public const int Term36 = 365;
        public const int Limit36 = 5;
        public const int QueueLimit36 = 5;

        public readonly string Name, Region, League, Position;
        public readonly int Days, Span, Price, Experience, Accuracy, Youth, Potential;
        public string Specialty36 => Region+" · "+League+" · "+Position;

        public static readonly ScoutProfile[] Market =
        {
            // Name, days, legacy grade, annual fee, years in profession, ability, youth, upside, area, competition, role.
            new ScoutProfile("Иван Круглов",    2,8,1, 3,62,69,60, "Запад","ВХЛ","Нападающий"),
            new ScoutProfile("Анна Денисова",   5,4,2, 8,76,88,84, "Восток","МХЛ","Защитник"),
            new ScoutProfile("Олег Нестеров",   3,2,4,19,92,73,83, "Восток","КХЛ","Нападающий"),
            new ScoutProfile("Сергей Рябинин",  3,4,3,11,79,72,77, "Запад","КХЛ","Защитник"),
            new ScoutProfile("Мария Кольцова",  4,2,4,15,90,90,94, "Запад","МХЛ","Вратарь"),
            new ScoutProfile("Фёдор Чижов",     3,4,2, 7,72,75,68, "Восток","ВХЛ","Вратарь"),
            new ScoutProfile("Лев Панов",       5,8,1, 4,64,70,71, "Запад","МХЛ","Нападающий"),
            new ScoutProfile("Тимур Беляев",    2,4,3,10,81,75,78, "Восток","КХЛ","Вратарь"),
            new ScoutProfile("Кирилл Озеров",   4,4,2, 9,74,79,73, "Запад","ВХЛ","Защитник"),
            new ScoutProfile("Никита Жданов",   3,8,1, 2,59,64,61, "Восток","ВХЛ","Нападающий"),
            new ScoutProfile("Алексей Зотов",   3,4,2, 6,73,68,71, "Запад","КХЛ","Нападающий"),
            new ScoutProfile("Ярослав Костин",  5,2,4,17,89,80,85, "Восток","КХЛ","Защитник"),
            new ScoutProfile("Ирина Бардина",   2,4,3,12,82,83,80, "Запад","КХЛ","Вратарь"),
            new ScoutProfile("Вадим Горин",     4,4,2, 9,74,86,79, "Восток","МХЛ","Нападающий"),
            new ScoutProfile("Степан Туманов",  3,8,1, 4,65,68,63, "Восток","ВХЛ","Защитник"),
            new ScoutProfile("Егор Шубин",      4,4,2, 8,72,81,80, "Запад","ВХЛ","Вратарь"),
            new ScoutProfile("Луи Моро",        4,2,4,16,91,89,92, "Сев. Америка","НХЛ","Вратарь"),
            new ScoutProfile("Кевин Бёрк",      2,4,3,12,81,75,76, "Сев. Америка","НХЛ","Нападающий"),
            new ScoutProfile("Джон Миллер",     3,8,1, 3,61,68,62, "Сев. Америка","НХЛ","Защитник"),
            new ScoutProfile("Эмма Рид",        5,4,2, 8,74,90,85, "Сев. Америка","НХЛ","Нападающий"),
            new ScoutProfile("Томас Фокс",      4,4,2, 6,71,72,75, "Сев. Америка","НХЛ","Вратарь"),
            new ScoutProfile("Адам Келлер",     4,2,4,18,89,76,82, "Сев. Америка","НХЛ","Защитник"),
            new ScoutProfile("Райан Вуд",       2,8,1, 3,63,62,64, "Сев. Америка","НХЛ","Нападающий"),
            new ScoutProfile("Павел Власов",    3,4,3,11,80,86,81, "Сев. Америка","НХЛ","Защитник")
        };

        public ScoutProfile(string name,int days,int span,int price) :
            this(name,days,span,price,0,60,60,60,"","","") {}

        ScoutProfile(string name,int days,int span,int price,int experience,int accuracy,int youth,
            int potential,string region,string league,string position)
        {
            Name=name; Days=days; Span=span; Price=price;
            Experience=experience; Accuracy=accuracy; Youth=youth; Potential=potential;
            Region=region; League=league; Position=position;
        }

        public override string ToString() => Name;
    }
}
