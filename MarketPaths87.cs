using System;
using System.Linq;

namespace HockeyOffice
{
    internal sealed partial class PlayerRow
    {
        // Only a reason for the viewing club. No counterparty budget or bids.
        public string Block87;
    }

    public partial class Career
    {
        internal static bool TransferFreeze87(DateTime date)=>date.Month==12 && date.Day>=20 && date.Day<=27;
        internal const string FreezeNote87="В НХЛ действует праздничная пауза. Вернитесь 28 декабря.";

        // Permission to open an editor is independent from approval of the
        // specific terms. Revalidate actual players and amounts on the host.
        internal string ExchangeIssue87(Player p,int buyer)
        {
            if(p==null || p.Team<0 || p.Team==buyer || !Domestic82(buyer,p))
                return "Нужны два договора одной системы лиг.";
            if(p.WaiverUntil>0)return "Идёт процедура отказов. Дождитесь решения.";
            if(Reserved85(p.Id))return "Уже согласовано освобождение. Сначала отмените запрос.";
            if(Nhl82.Is(buyer))
            {
                if(!Players.Contains(p))return "Обмен резервиста доступен после вызова в заявку НХЛ.";
                if(TransferFreeze87(Date))return FreezeNote87;
                if(p.ClaimedYear87==CapYear82)return "Игрок получен с отказов. Обмен станет доступен 1 июля.";
                if(!RegistrationWindow42(buyer,Date))return "Окно обменов НХЛ закрыто до 1 июля.";
                if(p.ReturnDay>Day || p.Relief || p.JuniorRights || p.Retired)return "Игрок сейчас недоступен для обмена.";
                string clause=Rate82(p,CapYear82).Clause??"";
                if(clause.Contains("NTC") || clause.Contains("NMC"))
                    return "Нужно согласие игрока по NTC/NMC. Дождитесь окончания ограничения.";
                return null;
            }
            if(!Window73(p.Team,buyer))return "Окно обменов закрыто до 1 июня.";
            if(Desk73(p.Team,buyer))return Rights73(p)?"Доступна передача прав без смены договора.":Block73(p,p.Team);
            return Available42(p,p.Team)?null:"Для обмена нужен действующий договор вне командировки и паузы после перехода.";
        }

        internal string DirectIssue87(Player p,int buyer)
        {
            if(p==null || p.Team==buyer || p.Relief || p.Retired)return "Выберите доступного игрока другого клуба.";
            if(p.Team>=0 && Nhl82.Is(buyer) && Nhl82.Is(p.Team))
                return "Прямой денежный выкуп в НХЛ закрыт. Обсудите обмен действующими договорами.";
            if(p.WaiverUntil>0)return "Идёт процедура отказов. Подайте заявку или дождитесь решения.";
            if(!Domestic82(buyer,p))return "Проверьте освобождение и права на международном рынке.";
            if(p.Team>=0 && World73)
            {
                var block=Block73(p,p.Team);
                if(block!=null)return block;
                bool rights=Rights73(p);
                if(!Window73(p.Team,buyer) && (!rights || Cross73(p.Team,buyer)))
                    return "Окно переходов закрыто до 1 июня.";
                if(rights || Desk73(p.Team,buyer))return null;
            }
            if(!Players.Contains(p) || p.JuniorRights || p.InSystem)return "Сначала урегулируйте права и регистрацию.";
            if(p.Team>=0 && p.NextWage41>0)return "Игрок уже продлил договор.";
            if(!RegistrationWindow42(buyer,Date) || p.Team<0 && !RegistrationWindow42(buyer,Fixture.Start.AddDays(BidDeadline231(p,buyer))))
                return Nhl82.Is(buyer)?"К моменту решения окно будет закрыто. Вернитесь 1 июля.":
                    "К моменту решения окно будет закрыто. Вернитесь 1 июня.";
            var talk=Talks.FirstOrDefault(x=>x.PlayerId==p.Id && x.BlockedUntil>Day);
            if(talk!=null)return "Агент взял паузу до "+DateOf(talk.BlockedUntil)+".";
            if(p.Team>=0 && Cooling41(p))return "Пауза 28 дней после перехода.";
            if(Reserved85(p.Id))return "Уже согласовано международное освобождение.";
            if(!CanRegister(buyer,p))return Registration73(buyer,p)??"Проверьте ограничения заявки и свободные места.";
            return null;
        }

        internal string Block87(Player p,int buyer)
        {
            if(p.Team==buyer || !Domestic82(buyer,p))return null;
            if(Nhl82.Is(p.Team))return ExchangeIssue87(p,buyer);
            var reason=DirectIssue87(p,buyer);
            if(reason==null || p.Team<0)return reason;
            var swap=ExchangeIssue87(p,buyer);
            return reason+(swap==null?" Доступен обмен. Условия и лимиты проверяются по всему пакету.":
                swap==reason?"":" Обмен · "+swap);
        }
    }
}
