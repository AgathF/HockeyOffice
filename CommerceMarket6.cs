using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal sealed partial class CommerceDesk6
    {
        void Deals()
        {
            var auto=Switch("Делегировать договоры",book.DelegateDeals);
            Row(Caption(c.Active65?"Платежи по договорам":"Гарантии в месяц   "+Money(c.PartnerMonth6(t)),Teal,true),auto,
                Btn("Сохранить режим",()=>Commit(()=>Decision231.ClubLocal(c,"partners/auto",auto.Checked?1:0))));
            TextLine(c.Active65?"Платежи 28 августа, ноября, февраля и мая. Сумма за первый год пропорциональна дням договора. При подписании после мая расчёт 31 июля.":"Отдел выбирает свободные места с 25 августа и затем в начале месяца. Гарантия поступает в конце каждого месяца, включая месяц подписания. Прежние договоры сохраняют свои условия.",Muted);
            var active=book.Deals.Where(x=>x.Until>=c.SeasonYear).OrderBy(x=>x.Slot).ThenBy(x=>x.From).ToArray();
            if(a.Agreement>=0 && !active.Any(x=>x.Slot==0 && x.Covers(c.SeasonYear)))
                TextLine("Прежний генеральный партнёр   •   "+Career.PartnerOptions[a.Agreement]+" до июля "+(a.ThroughSeason+1)+
                    "   •   "+M(a.Guaranteed)+" "+Million+" в год",Ink,true);
            if(book.LegacyArenaUntil>=c.SeasonYear)
                TextLine("Прежняя реклама на арене до 31.07."+(book.LegacyArenaUntil+1)+"   •   "+Career.SponsorNames[a.Sponsor],Ink);
            if(active.Length>0)
            {
                Title("Действующие и продлённые договоры");
                var signed=Table("Размещение|Бренд|Начало|До июля|Год, "+Million+"|План|Факт",180,170);
                signed.Columns[1].MinimumWidth=172;
                foreach(var d in active)
                {
                    double fill=c.Occupancy6(t,Math.Max(d.Start,Career.August(c.SeasonYear)));
                    int i=signed.Rows.Add(d.Location,d.Name,c.DateOf(d.Start),d.Until+1,M(d.Annual),d.Target+"%",Pct(fill));
                    signed.Rows[i].Cells[6].Style.ForeColor=fill>=0 && fill<d.Target?Red:Teal;
                }
                Fit(signed);
            }
            var offers=c.Offers6(t).ToArray();
            if(offers.Length>0)
            {
                Title("Предложения   /   одно соглашение на каждое место");
                var table=Table("Размещение|Бренд|Сезонов|Год, "+Million+"|План мест|С начала|До июля",235,166,true);
                table.Columns[1].MinimumWidth=185;
                foreach(var d in offers) table.Rows.Add(d.Location,d.Name,d.Term,M(d.Annual),d.Target+"%",c.DateOf(d.Start),d.Until+1);
                Fit(table);
                var sign=Btn("Подписать",delegate{
                    if(table.CurrentRow==null) return;
                    var d=offers[table.CurrentRow.Index];
                    string key="partners/"+ClubBoard23.SponsorKey231(d);
                    Desk14.Ask(this,"Коммерческое соглашение",d.Name+" · "+d.Location+"\r\nС "+c.DateOf(d.Start)+" по июль "+(d.Until+1)+
                        ". Гарантия "+Money(d.Annual)+" в год. Загрузка не менее "+d.Target+"%. Заключить договор?",
                        ()=>Commit(()=>Decision231.ClubLocal(c,key)),
                        ()=>c.Offers6(t).Any(x=>"partners/"+ClubBoard23.SponsorKey231(x)==key && x.Annual==d.Annual && x.Target==d.Target));
                },true);
                var explain=Caption("",Ink,true);
                Row(sign,explain);
                Action update=delegate{
                    if(table.CurrentRow==null || table.Disposing) return;
                    var d=offers[table.CurrentRow.Index];
                    sign.Text=d.From>c.SeasonYear?"На следующий сезон":"Подписать";
                    explain.Text=d.Name+"   •   "+(c.Active65?Money(d.Annual)+" в год":Money(d.Annual/12)+" в месяц")+"   •   возврат до "+Money(d.Annual*22/100)+" за полный год";
                };
                table.CurrentCellChanged+=delegate{update();};
                table.CurrentCell=table.Rows[0].Cells[0];table.Rows[0].Selected=true;update();
            }
            else TextLine("Свободных мест сейчас нет. В июне и июле можно продлить истекающие договоры.",Teal,true);
            TextLine("Проверка 31 июля по общей загрузке трибун на домашних играх с даты подписания за сезон. Если цель не достигнута, клуб возвращает 22% полученного за сезон и теряет часть будущей ставки. Без матчей возврата нет. Названия брендов вымышлены.",Muted);
            foreach(var entry in book.Log.Take(5)) TextLine(entry,Muted);
        }

        void Purchase()
        {
            Title("Окупится ли переход до конца сезона?");
            var pool=c.Players.Where(p=>Career.ImpactCandidate232(p,t))
                .Select(p=>new{Player=p,Fame=c.Fame6(p,t)}).OrderByDescending(x=>x.Fame).ThenBy(x=>x.Player.Name).ToArray();
            if(pool.Length==0) {TextLine("Нет доступных кандидатов для оценки.",Muted);return;}
            var search=new TextBox {Width=178,AccessibleName="Поиск хоккеиста",Margin=new Padding(3,5,8,2)};
            var choice=Pick("Кандидат",new string[0],0,376);
            var wage=Number(NhlMoney82.Caption(t,"Зарплата, млн ₽"),50,0,500,1);
            var fee=Number("Компенсация, млн RUB",0,0,2000,1);
            Row(Caption("Фамилия",Ink),search,choice);
            var filtered=pool;
            var calculate=Btn("Рассчитать",()=>{},true);
            Row(Caption("Зарплата за сезон, млн ₽",Ink),wage,Caption("Компенсация, млн RUB",Ink),fee,calculate);
            var info=TextLine("",Teal,true);
            var g=Table("Сценарий|Зрители|Билеты|Маржа мерча|Зарплата|Выкуп|Эффект¹",184,172);
            var verdict=TextLine("",Ink,true);
            var note=TextLine("",Muted);
            Action evaluate=delegate {
                g.Rows.Clear();verdict.Text=note.Text=info.Text="";
                if(choice.SelectedIndex<0) {info.Text="Совпадений нет.";return;}
                var candidate=filtered[choice.SelectedIndex];
                var p=candidate.Player;
                var cases=c.Impact232(actor,p,(int)wage.Value,(int)fee.Value);
                if(cases==null){info.Text="Проверьте игрока и условия.";return;}
                var first=cases[0];
                info.Text=p.Name+"   •   известность "+candidate.Fame+"/100   •   всплеск +"+
                    Market6.Heat(candidate.Fame,0).ToString("N0")+"   •   суммы в "+Million;
                foreach(var x in cases)
                {
                    int i=g.Rows.Add(x.Name,Num(x.Crowd),M(x.Tickets),M(x.Goods),M(x.Wages),M(x.Fee),M(x.Net-first.Net));
                    g.Rows[i].Cells[6].Style.ForeColor=x.Net>=first.Net?Teal:Red;
                    if(x==cases[2]) g.Rows[i].DefaultCellStyle.BackColor=Soft;
                }
                Fit(g);
                var expected=cases[2];
                verdict.Text="Диапазон эффекта   "+M(cases.Skip(1).Min(x=>x.Net)-first.Net)+" … "+
                    M(cases.Skip(1).Max(x=>x.Net)-first.Net)+" "+Million+"   •   ожидается "+M(expected.Net-first.Net)+
                    " "+Million+(expected.Net>=first.Net?". В базовом сценарии переход окупается.":". Прямых доходов недостаточно.");
                verdict.ForeColor=expected.Net>=first.Net?Teal:Red;
                note.Text="Прирост   •   "+Num(expected.Crowd-first.Crowd)+" посещений   •   билеты "+
                    Money(expected.Tickets-first.Tickets)+"   •   маржа мерча "+Money(expected.Goods-first.Goods);
            };
            calculate.Click+=delegate {evaluate();};
            Action filter=delegate{
                filtered=pool.Where(x=>x.Player.Name.IndexOf(search.Text.Trim(),StringComparison.CurrentCultureIgnoreCase)>=0).ToArray();
                choice.Items.Clear();
                choice.Items.AddRange(filtered.Select(x=>x.Player.Name+" · "+(x.Player.Team<0?"Свободный агент":Hockey.Clubs[x.Player.Team])+
                    " · "+x.Fame).ToArray());
                if(filtered.Length>0) choice.SelectedIndex=0;
                else evaluate();
            };
            search.TextChanged+=delegate{filter();};
            choice.SelectedIndexChanged+=delegate{
                fee.Enabled=choice.SelectedIndex>=0 && (!Nhl82.Is(t) || c.Outside85(filtered[choice.SelectedIndex].Player,t));
                if(!fee.Enabled)fee.Value=0;
                evaluate();
            };
            foreach(var n in new[]{wage,fee}) n.ValueChanged+=delegate{
                g.Rows.Clear();info.Text=note.Text="";verdict.Text="Условия изменены. Нажмите «Рассчитать».";
            };
            filter();
            TextLine("¹ Разница с вариантом без покупки. Билеты и маржа мерча указаны за оставшиеся игры и недели. Оклад учтён до "+c.BudgetDate86(t)+". Компенсация списывается целиком."+
                (Nhl82.Is(t)?" Внутри НХЛ денежного выкупа нет. В международных сделках 1 млн RUB равен 10 000 USD.":""),Muted);
            TextLine("Сценарии меняют интерес с учётом его затухания, конкуренции звёзд и уже занятых мест. Предполагаются одинаковые цены билетов, наличие товара и выпуск именного свитера. Без взносов, спортивного результата и новых рекламных договоров. Расчёт не создаёт заявку.",Muted);
        }
    }
}
