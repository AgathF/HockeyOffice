using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyOffice
{
    // Instructions describe choices. Grade is used by the staff only, never by ResolveShot.
    internal sealed class Tactic42
    {
        internal readonly string Key, Position, Title, Name, Task, Cost, Link;
        internal readonly Role31 Grade;
        internal readonly int Shoot, Make, Battle, Press, Cover, Net, Join, Risk, Work;
        internal string LoadText => Work>=7?"высокая":Work>=3?"повышенная":Work<0?"пониженная":"обычная";
        const string F="Нападающий", D="Защитник", G="Вратарь";

        Tactic42(string position,string key,string title,string name,string skills,string task,string cost,string link,
            int shoot=0,int make=0,int battle=0,int press=0,int cover=0,int net=0,int join=0,int risk=0,int work=0)
        {
            Position=position; Key=key; Title=title; Name=name??title;
            Task=task; Cost=cost; Link=link;
            Shoot=shoot; Make=make; Battle=battle; Press=press; Cover=cover; Net=net; Join=join; Risk=risk; Work=work;
            // Weights6 fixes 26/21/17/12/10/8/6 before pooling or omitting components.
            Grade=new Role31("t_"+key,Title,skills,position==G?"G":position==D?"D":"F",
                key=="both" || key=="challenge" ? 94 : 100);
        }

        static readonly Tactic42[] Forwards={
            new Tactic42(F,"sniper","Снайпер",null,
                "finishing=26 off_puck=21 reception=21 long_shot=12 hockey_sense=10 agility=4 concentration=6",
                "Открывается под бросок и чаще завершает атаку сам.",
                "Реже продолжает розыгрыш. Без передач может остаться вдали от шайбы.",
                "Ищите распасовщика и партнёра, который подберёт отскок.",
                shoot:3,make:-1,net:1,risk:1,work:1),
            new Tactic42(F,"creator","Плеймейкер",null,
                "passing=26 hockey_sense=21 creativity=17 reception=12 teamwork=10 dribbling=8 concentration=6",
                "Ищет передачу в свободную зону или поперёк площадки.",
                "Рискованную передачу могут перехватить. Иногда отказывается от своего броска.",
                "Особенно полезен с открывающимся снайпером или игроком пятака.",
                shoot:-2,make:3,cover:1,risk:2),
            new Tactic42(F,"power","Силовой форвард","Силовой нападающий",
                "strength=26 puck_battle=21 balance=17 net_front=12 dribbling=10 acceleration=8 endurance=6",
                "Ведёт борьбу у борта, смещается к воротам и освобождает фланг.",
                "Глубокий заход усложняет возврат. Контакт расходует силы.",
                "Нужен партнёр, который подхватит шайбу после единоборства.",
                shoot:1,battle:3,press:1,net:2,risk:1,work:7),
            new Tactic42(F,"twoWay","Двусторонний","Двусторонний нападающий",
                "teamwork=26 positioning=21 passing=17 stick_check=12 speed=10 off_puck=8 endurance=6",
                "Поддерживает атаку вторым темпом и возвращается через центр.",
                "Реже первым идёт на добивание.",
                "Прикрывает активный край, оставляет вариант для обратного паса.",
                make:1,battle:1,press:1,cover:2,work:4),
            new Tactic42(F,"check","Оборонительный","Оборонительный нападающий",
                "positioning=26 stick_check=21 hockey_sense=17 shot_block=12 discipline=10 teamwork=8 concentration=6",
                "Остаётся выше шайбы и закрывает центр при потере.",
                "Осторожный выход ограничивает число острых передач.",
                "Страхует подключающегося защитника или двух атакующих партнёров.",
                shoot:-1,battle:1,press:-1,cover:3,risk:-2,work:-2),
            new Tactic42(F,"hunt","Прессингующий","Прессингующий нападающий",
                "acceleration=26 stick_check=21 endurance=17 puck_battle=12 speed=10 agility=8 discipline=6",
                "Сближается с соперником на выходе из зоны и идёт на подбор.",
                "Первую волну давления можно обойти передачей. Быстро устаёт.",
                "Партнёр глубже должен закрывать передачу через середину.",
                battle:2,press:3,net:1,risk:1,work:10),
            new Tactic42(F,"screen","Игрок пятака",null,
                "net_front=26 puck_battle=21 finishing=17 balance=12 strength=10 off_puck=8 agility=3 reception=3",
                "Идёт к воротам под передачу и на добивание.",
                "Оставляет фланг и дольше возвращается. Отдельной модели заслона нет.",
                "Полезны пас из-за ворот и броски от синей с возможным отскоком.",
                shoot:2,battle:2,net:3,risk:1,work:5),
            new Tactic42(F,"flex","Универсал",null,
                "agility=26 hockey_sense=21 teamwork=17 passing=12 positioning=10 balance=8 reception=6",
                "Сохраняет рисунок командной схемы без уклона в бросок или пас.",
                "Сам по себе не решает дефицит завершения или силовой борьбы.",
                "Подходит для смены партнёров и равномерного распределения работы.")
        };
        static readonly Tactic42[] Backs={
            new Tactic42(D,"attack","Атакующий","Атакующий защитник",
                "long_shot=26 speed=21 off_puck=17 passing=12 acceleration=10 reception=8 creativity=6",
                "Подключается с фланга, входит глубже синей линии и ищет бросок.",
                "После потери за спиной остаётся свободный лёд.",
                "Нужна страховка второго защитника или вернувшегося форварда.",
                shoot:2,make:1,press:1,join:3,risk:2,work:8),
            new Tactic42(D,"home","Домосед","Защитник-домосед",
                "positioning=26 shot_block=21 stick_check=17 hockey_sense=12 discipline=10 concentration=8 strength=6",
                "Держит глубину, прикрывает партнёра и выбирает безопасный пас.",
                "Реже поддерживает атаку за синей линией.",
                "Позволяет партнёру подключаться и вести розыгрыш.",
                shoot:-2,press:-1,cover:3,join:-2,risk:-2,work:-3),
            new Tactic42(D,"both","Двусторонний","Двусторонний защитник",
                "speed=26 positioning=21 passing=17 stick_check=12 hockey_sense=10 teamwork=8",
                "Поддерживает атаку у синей и смещается в центр при подключении партнёра.",
                "Совмещает возврат с поддержкой атаки, расходует больше сил.",
                "Может чередовать подключения с активным партнёром.",
                make:1,battle:1,cover:2,join:1,work:4),
            new Tactic42(D,"physical","Силовой","Силовой защитник",
                "strength=26 balance=21 puck_battle=17 stick_check=12 acceleration=10 discipline=8 positioning=6",
                "Плотнее встречает у борта, чаще идёт в контакт и борется за подбор.",
                "При выходе на силовой приём оставляет пространство за спиной.",
                "Второй защитник должен сохранить позицию и помочь с первым пасом.",
                shoot:-1,battle:3,press:2,cover:1,join:-1,risk:-1,work:7),
            new Tactic42(D,"outlet","Первый пас","Защитник, начинающий атаки",
                "passing=26 hockey_sense=21 reception=17 agility=12 concentration=10 creativity=8 dribbling=6",
                "Открывается под выход из зоны, ищет первый пас вперёд вместо выноса.",
                "При закрытом коридоре возможен перехват на выходе.",
                "Нужен адресат, набирающий скорость на дальнем фланге.",
                shoot:-2,make:3,cover:1,risk:1,work:2),
            new Tactic42(D,"general","Универсальный","Универсальный защитник",
                "positioning=26 agility=24 teamwork=17 passing=12 stick_check=10 balance=8 reception=3",
                "Держит линию по командной схеме и поддерживает ближний вариант.",
                "Нет дополнительного акцента на подключениях или силовой борьбе.",
                "Удобен при ротации пар и смене схемы.")
        };
        static readonly Tactic42[] Keepers={
            new Tactic42(G,"challenge","Выход навстречу","Активный выход навстречу броску",
                "g_positioning=26 g_shot_read=21 g_concentration=17 g_reaction=12 g_balance=10 g_lateral=8",
                "Выходит навстречу прямой угрозе и следует за углом атаки.",
                "Резкий перевод может застать в движении.",
                "Защитникам важно закрыть поперечный пас.",work:4),
            new Tactic42(G,"deep","Глубокая позиция",null,
                "g_reaction=26 g_lateral=21 g_post=17 g_pass_read=12 g_balance=10 g_pads=8 g_rebound_control=6",
                "Держится ближе к линии ворот и меньше смещается за шайбой поперёк зоны.",
                "Меньше выходит навстречу открытому броску.",
                "Нужны блоки дальних бросков и контроль пятака.",work:-2),
            new Tactic42(G,"stick","Игра клюшкой","Активная игра клюшкой",
                "g_stick=26 g_behind_net=21 g_concentration=25 g_pass_read=12 g_balance=10 g_reaction=6",
                "Чаще выходит на дальний заброс и помогает с подбором за воротами.",
                "Отмена проброса оставляет шайбу в игре. Ошибка при подборе опасна.",
                "Открывайтесь для быстрого выхода из своей зоны.",work:4),
            new Tactic42(G,"safe","Консервативный","Консервативная игра",
                "g_puck_freeze=26 g_rebound_control=21 g_concentration=25 g_hands=22 g_balance=6",
                "Предпочитает фиксировать шайбу и реже покидает ворота при забросе.",
                "Приходится чаще вбрасывать в своей зоне.",
                "Полезен надёжный центр для вбрасываний.",work:-1),
            new Tactic42(G,"balanced","Сбалансированный","Сбалансированный стиль",
                "g_positioning=26 g_reaction=21 g_shot_read=17 g_rebound_control=12 g_lateral=10 g_pass_read=8 g_endurance=6",
                "Следует за шайбой на обычной глубине, сохраняет штатный выбор при отскоках.",
                "Не делает акцент на выходах или помощи за воротами.",
                "Стабильный вариант при ротации защитников.")
        };
        internal static Tactic42[] For(string position) => position==G?Keepers:position==D?Backs:Forwards;
        // A tie retains the Weights6 order within this position.
        internal static Tactic42 Leading344(string position,byte[] points) =>
            For(position).OrderByDescending(t=>t.Grade.Rank344(points)).First();
        internal static Tactic42 Find(string position,string key) =>
            key==null?null:Array.Find(For(position),r=>r.Key==key && r.Position==position);
    }
}
