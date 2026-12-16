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
        static readonly int[] Weights={26,21,17,12,10,8,6};

        Tactic42(string position,string key,string title,string name,string skills,string task,string cost,string link,
            int shoot=0,int make=0,int battle=0,int press=0,int cover=0,int net=0,int join=0,int risk=0,int work=0)
        {
            Position=position; Key=key; Title=title; Name=name??title;
            Task=task; Cost=cost; Link=link;
            Shoot=shoot; Make=make; Battle=battle; Press=press; Cover=cover; Net=net; Join=join; Risk=risk; Work=work;
            Grade=new Role31((position==G?"G_":"T_")+key,Name,
                string.Join(" ",skills.Split(' ').Select((x,i)=>x+"="+Weights[i])));
        }

        static readonly Tactic42[] Forwards={
            new Tactic42(F,"sniper","Снайпер",null,
                "finishing off_puck reception long_shot decisiveness coordination composure",
                "Открывается под бросок и чаще завершает атаку сам.",
                "Реже продолжает розыгрыш. Без передач может остаться вдали от шайбы.",
                "Ищите распасовщика и партнёра, который подберёт отскок.",
                shoot:3,make:-1,net:1,risk:1,work:1),
            new Tactic42(F,"creator","Плеймейкер",null,
                "passing hockey_sense creativity reception teamwork dribbling anticipation",
                "Ищет передачу в свободную зону или поперёк площадки.",
                "Рискованную передачу могут перехватить. Иногда отказывается от своего броска.",
                "Особенно полезен с открывающимся снайпером или игроком пятака.",
                shoot:-2,make:3,cover:1,risk:2),
            new Tactic42(F,"power","Силовой форвард","Силовой нападающий",
                "strength puck_battle balance net_front dribbling aggression endurance",
                "Ведёт борьбу у борта, смещается к воротам и освобождает фланг.",
                "Глубокий заход усложняет возврат. Контакт расходует силы.",
                "Нужен партнёр, который подхватит шайбу после единоборства.",
                shoot:1,battle:3,press:1,net:2,risk:1,work:7),
            new Tactic42(F,"twoWay","Двусторонний","Двусторонний нападающий",
                "teamwork positioning passing stick_check skating off_puck endurance",
                "Поддерживает атаку вторым темпом и возвращается через центр.",
                "Реже первым идёт на добивание.",
                "Прикрывает активный край, оставляет вариант для обратного паса.",
                make:1,battle:1,press:1,cover:2,work:4),
            new Tactic42(F,"check","Оборонительный","Оборонительный нападающий",
                "positioning stick_check anticipation shot_block discipline teamwork concentration",
                "Остаётся выше шайбы и закрывает центр при потере.",
                "Осторожный выход ограничивает число острых передач.",
                "Страхует подключающегося защитника или двух атакующих партнёров.",
                shoot:-1,battle:1,press:-1,cover:3,risk:-2,work:-2),
            new Tactic42(F,"hunt","Прессингующий","Прессингующий нападающий",
                "acceleration stick_check endurance aggression speed agility discipline",
                "Сближается с соперником на выходе из зоны и идёт на подбор.",
                "Первую волну давления можно обойти передачей. Быстро устаёт.",
                "Партнёр глубже должен закрывать передачу через середину.",
                battle:2,press:3,net:1,risk:1,work:10),
            new Tactic42(F,"screen","Игрок пятака",null,
                "net_front puck_battle finishing balance strength anticipation dexterity",
                "Идёт к воротам под передачу и на добивание.",
                "Оставляет фланг и дольше возвращается. Отдельной модели заслона нет.",
                "Полезны пас из-за ворот и броски от синей с возможным отскоком.",
                shoot:2,battle:2,net:3,risk:1,work:5),
            new Tactic42(F,"flex","Универсал",null,
                "skating hockey_sense teamwork passing positioning balance reception",
                "Сохраняет рисунок командной схемы без уклона в бросок или пас.",
                "Сам по себе не решает дефицит завершения или силовой борьбы.",
                "Подходит для смены партнёров и равномерного распределения работы.")
        };
        static readonly Tactic42[] Backs={
            new Tactic42(D,"attack","Атакующий","Атакующий защитник",
                "long_shot skating off_puck passing acceleration reception creativity",
                "Подключается с фланга, входит глубже синей линии и ищет бросок.",
                "После потери за спиной остаётся свободный лёд.",
                "Нужна страховка второго защитника или вернувшегося форварда.",
                shoot:2,make:1,press:1,join:3,risk:2,work:8),
            new Tactic42(D,"home","Домосед","Защитник-домосед",
                "positioning shot_block stick_check anticipation discipline concentration strength",
                "Держит глубину, прикрывает партнёра и выбирает безопасный пас.",
                "Реже поддерживает атаку за синей линией.",
                "Позволяет партнёру подключаться и вести розыгрыш.",
                shoot:-2,press:-1,cover:3,join:-2,risk:-2,work:-3),
            new Tactic42(D,"both","Двусторонний","Двусторонний защитник",
                "skating positioning passing stick_check anticipation teamwork recovery",
                "Поддерживает атаку у синей и смещается в центр при подключении партнёра.",
                "Совмещает возврат с поддержкой атаки, расходует больше сил.",
                "Может чередовать подключения с активным партнёром.",
                make:1,battle:1,cover:2,join:1,work:4),
            new Tactic42(D,"physical","Силовой","Силовой защитник",
                "strength balance puck_battle stick_check aggression discipline positioning",
                "Плотнее встречает у борта, чаще идёт в контакт и борется за подбор.",
                "При выходе на силовой приём оставляет пространство за спиной.",
                "Второй защитник должен сохранить позицию и помочь с первым пасом.",
                shoot:-1,battle:3,press:2,cover:1,join:-1,risk:-1,work:7),
            new Tactic42(D,"outlet","Первый пас","Защитник, начинающий атаки",
                "passing hockey_sense reception skating composure anticipation dribbling",
                "Открывается под выход из зоны, ищет первый пас вперёд вместо выноса.",
                "При закрытом коридоре возможен перехват на выходе.",
                "Нужен адресат, набирающий скорость на дальнем фланге.",
                shoot:-2,make:3,cover:1,risk:1,work:2),
            new Tactic42(D,"general","Универсальный","Универсальный защитник",
                "positioning skating teamwork passing stick_check balance coordination",
                "Держит линию по командной схеме и поддерживает ближний вариант.",
                "Нет дополнительного акцента на подключениях или силовой борьбе.",
                "Удобен при ротации пар и смене схемы.")
        };
        static readonly Tactic42[] Keepers={
            new Tactic42(G,"challenge","Выход навстречу","Активный выход навстречу броску",
                "g_angle g_shot_read g_positioning g_reaction g_balance g_lateral g_recovery",
                "Выходит навстречу прямой угрозе и следует за углом атаки.",
                "Резкий перевод может застать в движении.",
                "Защитникам важно закрыть поперечный пас.",work:4),
            new Tactic42(G,"deep","Глубокая позиция",null,
                "g_reaction g_lateral g_post g_pass_read g_flexibility g_pads g_five_hole",
                "Держится ближе к линии ворот и меньше смещается за шайбой поперёк зоны.",
                "Меньше выходит навстречу открытому броску.",
                "Нужны блоки дальних бросков и контроль пятака.",work:-2),
            new Tactic42(G,"stick","Игра клюшкой","Активная игра клюшкой",
                "g_stick g_behind_net g_communication g_pass_read g_balance g_composure g_reaction",
                "Чаще выходит на дальний заброс и помогает с подбором за воротами.",
                "Отмена проброса оставляет шайбу в игре. Ошибка при подборе опасна.",
                "Открывайтесь для быстрого выхода из своей зоны.",work:4),
            new Tactic42(G,"safe","Консервативный","Консервативная игра",
                "g_puck_freeze g_rebound_control g_concentration g_glove g_blocker g_composure g_balance",
                "Предпочитает фиксировать шайбу и реже покидает ворота при забросе.",
                "Приходится чаще вбрасывать в своей зоне.",
                "Полезен надёжный центр для вбрасываний.",work:-1),
            new Tactic42(G,"balanced","Сбалансированный","Сбалансированный стиль",
                "g_positioning g_reaction g_shot_read g_rebound_control g_lateral g_communication g_endurance",
                "Следует за шайбой на обычной глубине, сохраняет штатный выбор при отскоках.",
                "Не делает акцент на выходах или помощи за воротами.",
                "Стабильный вариант при ротации защитников.")
        };
        internal static Tactic42[] For(string position) => position==G?Keepers:position==D?Backs:Forwards;
        internal static Tactic42 Find(string position,string key) =>
            key==null?null:Array.Find(For(position),r=>r.Key==key && r.Position==position);
    }
}
