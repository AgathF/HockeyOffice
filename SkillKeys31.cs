// PlayerSkills v6, persisted schema 3. Byte offsets are specific to both kind and schema.
namespace HockeyOffice
{
    internal static partial class Skills31
    {
        internal static readonly Skill31[] Skaters = {
            new Skill31(0, "dribbling", "Дриблинг", "Техника", 3, "a3 a3 a0"),
            new Skill31(1, "reception", "Обработка шайбы", "Техника", 3, "a3 a3 a2"),
            new Skill31(2, "passing", "Пас", "Техника", 2, "a2"),
            new Skill31(3, "long_shot", "Дальний бросок", "Техника", 1, "a1"),
            new Skill31(4, "finishing", "Завершение атаки", "Техника", 1, "a1 a1 a3"),
            new Skill31(5, "net_front", "Игра на пятаке", "Техника", 3, "a3 a5 a1"),
            new Skill31(6, "faceoff", "Вбрасывания", "Техника", 3, "faceoff"),
            new Skill31(7, "stick_check", "Отбор", "Техника", 4, "a4 a4 a3"),
            new Skill31(8, "shot_block", "Блокирование бросков", "Техника", 4, "a4 a4 a5"),
            new Skill31(9, "shootout", "Буллиты", "Техника", 1, "a1 a3"),
            new Skill31(10, "hockey_sense", "Чтение игры", "Тактика и психология", 4, "hockey_sense"),
            new Skill31(11, "positioning", "Выбор позиции в обороне", "Тактика и психология", 4, "a4"),
            new Skill31(12, "off_puck", "Открывание в атаке", "Тактика и психология", 0, "a0 a2 a1"),
            new Skill31(13, "creativity", "Импровизация", "Тактика и психология", 2, "a2 a3"),
            new Skill31(14, "teamwork", "Командная игра", "Тактика и психология", 2, "teamwork"),
            new Skill31(15, "concentration", "Концентрация", "Тактика и психология", 4, "a4 a3"),
            new Skill31(16, "discipline", "Дисциплина", "Тактика и психология", 4, "discipline"),
            new Skill31(17, "speed", "Скорость", "Физика", 0, "a0"),
            new Skill31(18, "acceleration", "Ускорение", "Физика", 0, "a0 a0 a5"),
            new Skill31(19, "agility", "Манёвренность", "Физика", 0, "a0 a0 a3"),
            new Skill31(20, "balance", "Баланс", "Физика", 0, "a0 a5"),
            new Skill31(21, "strength", "Сила", "Физика", 5, "a5"),
            new Skill31(22, "endurance", "Выносливость", "Физика", 0, "a0 a5"),
            new Skill31(23, "puck_battle", "Борьба за шайбу", "Физика", 5, "a5 a5 a3"),
        };
        internal static readonly Skill31[] Goalies = {
            new Skill31(0, "g_hands", "Игра руками", "Техника", 1, "a1"),
            new Skill31(1, "g_pads", "Игра щитками", "Техника", 1, "a1 a0"),
            new Skill31(2, "g_stick", "Игра клюшкой", "Техника", 2, "a2"),
            new Skill31(3, "g_behind_net", "Игра за воротами", "Техника", 2, "a2 a0"),
            new Skill31(4, "g_rebound_control", "Контроль отскоков", "Техника", 3, "a3"),
            new Skill31(5, "g_puck_freeze", "Фиксация шайбы", "Техника", 3, "a3 a3 a1"),
            new Skill31(6, "g_positioning", "Позиция и угол", "Техника", 4, "a4"),
            new Skill31(7, "g_post", "Игра у штанги", "Техника", 4, "a4 a5"),
            new Skill31(8, "g_breakaway", "Выходы один на один", "Техника", 5, "a5 a4 a1"),
            new Skill31(9, "g_shootout", "Буллиты", "Техника", 5, "a5 a1"),
            new Skill31(10, "g_shot_read", "Чтение броска", "Чтение игры и психология", 4, "a4 a1"),
            new Skill31(11, "g_pass_read", "Чтение передачи", "Чтение игры и психология", 4, "a4 a0"),
            new Skill31(12, "g_concentration", "Концентрация", "Чтение игры и психология", 4, "a4 a3"),
            new Skill31(13, "g_reaction", "Реакция", "Физика", 1, "a1"),
            new Skill31(14, "g_lateral", "Боковое перемещение", "Физика", 0, "a0"),
            new Skill31(15, "g_balance", "Баланс", "Физика", 0, "a0 a4"),
            new Skill31(16, "g_endurance", "Выносливость", "Физика", 0, "a0 a5"),
        };

        // Weights6. The D numerators and denominator use half-units (9/196 and 5/196).
        // Every key is already merged. No additional recovery or captain weight.
        internal static readonly Role31[] Roles = {
            new Role31("F", "Нападающий", "dribbling=6 reception=6 passing=11 long_shot=4 finishing=12 net_front=5 faceoff=2 stick_check=4 shot_block=1 shootout=1 hockey_sense=8 positioning=3 off_puck=7 creativity=3 teamwork=2 concentration=2 discipline=1 speed=4 acceleration=4 agility=4 balance=1 strength=1 endurance=2 puck_battle=4", "F", 98),
            new Role31("D", "Защитник", "dribbling=4 reception=9 passing=20 long_shot=10 finishing=4 net_front=2 stick_check=20 shot_block=16 hockey_sense=16 positioning=26 off_puck=4 creativity=2 teamwork=6 concentration=10 discipline=4 speed=6 acceleration=6 agility=5 balance=4 strength=6 endurance=4 puck_battle=12", "D", 196),
            new Role31("G", "Вратарь", "g_hands=12 g_pads=9 g_stick=3 g_behind_net=2 g_rebound_control=8 g_puck_freeze=5 g_positioning=14 g_post=4 g_breakaway=5 g_shootout=1 g_shot_read=7 g_pass_read=6 g_concentration=6 g_reaction=8 g_lateral=5 g_balance=2 g_endurance=2", "G", 99),
            new Role31("C", "Центр", "faceoff=12 passing=15 reception=8 hockey_sense=16 teamwork=8 agility=8 off_puck=8 positioning=8 stick_check=7 puck_battle=10", "F", 100),
            new Role31("finisher", "Завершение", "finishing=24 net_front=15 off_puck=15 reception=18 agility=6 concentration=17 long_shot=5", "F", 100),
            new Role31("forecheck", "Прессинг", "acceleration=18 speed=11 stick_check=17 puck_battle=18 positioning=10 agility=10 endurance=8 discipline=8", "F", 100),
            new Role31("G_PK", "Меньшинство", "g_lateral=18 g_pass_read=14 g_positioning=16 g_rebound_control=14 g_shot_read=10 g_puck_freeze=4 g_reaction=8 g_post=6 g_pads=6 g_concentration=4", "G", 100),
            new Role31("G_solo", "Один на один", "g_breakaway=26 g_shootout=20 g_balance=14 g_lateral=8 g_reaction=12 g_pads=12 g_concentration=8", "G", 100),
            new Role31("PK", "Меньшинство", "positioning=19 hockey_sense=15 stick_check=11 shot_block=11 agility=9 acceleration=6 concentration=9 endurance=8 teamwork=7 discipline=5", "FD", 100),
            new Role31("point", "На синей", "long_shot=20 passing=17 hockey_sense=17 reception=15 agility=12 positioning=8 creativity=4 concentration=7", "D", 100),
            new Role31("PP", "Большинство", "passing=16 reception=16 hockey_sense=15 off_puck=10 creativity=8 long_shot=10 finishing=10 net_front=6 agility=3 concentration=6", "FD", 100),
            new Role31("shootout", "Буллиты", "shootout=65 concentration=15 creativity=10 agility=5 reception=5", "FD", 100),
            new Role31("shutdown", "Сдерживание", "positioning=15 stick_check=13 shot_block=8 puck_battle=12 hockey_sense=10 balance=8 strength=7 discipline=8 teamwork=9 endurance=5", "D", 95),
            new Role31("transition", "Переходы", "passing=18 reception=11 hockey_sense=14 speed=13 acceleration=11 agility=10 balance=5 dribbling=7 off_puck=6 teamwork=5", "FD", 100),
            new Role31("wing", "Край", "speed=14 acceleration=10 off_puck=12 finishing=14 dribbling=9 net_front=8 reception=9 agility=6 passing=9 puck_battle=9", "F", 100),
        };

        // Host only. Never include these two internal scores among card roles.
        internal static int Load100344(PlayerProfileV1 v) => v.Goalie
            ? 42*v.Mark("g_endurance")+38*v.Recovery344+20*v.Mark("g_concentration")
            : 45*v.Mark("endurance")+45*v.Recovery344+10*v.Mark("concentration");
    }
}
