using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal sealed partial class LeagueDesk7
    {
        readonly Label rating=Look73.Title("",14,true), advice=Look73.Title("",10),
            pay=Look73.Title("",10), links=Look73.Title("",12,true), note=Look73.Title("",10);
        readonly DataGridView scores=Look73.Table(new[]{"Направление","Доля","1","2","3","Оценка","Вклад"},
            new[]{236,75,142,142,142,108,105});
        readonly ListView borrowed=Grid();
        readonly FlowLayoutPanel terms=Buttons(),actions=Buttons();
        readonly ComboBox partner=new ComboBox{Width=189,DropDownStyle=ComboBoxStyle.DropDownList};
        readonly NumericUpDown places=new NumericUpDown{Minimum=1,Maximum=40,Value=10,Width=54},
            years=new NumericUpDown{Minimum=1,Maximum=3,Value=1,Width=50};
        int[] parents=new int[0];
        void AddPanels73()
        {
            var a=Look73.Layout(new[]{48,0,85,36,52});
            actions.Dock=terms.Dock=DockStyle.Fill;
            advice.BackColor=note.BackColor=Pale;rating.ForeColor=Teal;
            scores.RowTemplate.Height=31;
            foreach(DataGridViewColumn col in scores.Columns)col.SortMode=DataGridViewColumnSortMode.NotSortable;
            actions.Controls.Add(Button7("Финансовая комиссия",()=>Page(0),true));
            actions.Controls.Add(Button7("Экономика клуба",economy));
            if(c.World73)actions.Controls.Add(Button7("Экстренная поддержка",()=>
            {
                if(c.Active65 && c.Draw65(c.Club)==0){feedback.Text=c.HelpText65(c.Club);return;}
                Confirm(c.Active65?c.HelpText65(c.Club)+" Подать запрос?":"Запросить до 60 млн ₽ на покрытие дефицита и задержек? Комиссия учитывает помощь.",
                    ()=>{feedback.Text=change(()=>Decision231.ClubLocal(c,"budget/rescue"));Reload();});
            }));
            a.Controls.Add(rating,0,0);a.Controls.Add(scores,0,1);a.Controls.Add(advice,0,2);
            a.Controls.Add(pay,0,3);a.Controls.Add(actions,0,4);Tab("Три сезона").Controls.Add(a);
            var b=Look73.Layout(new[]{55,86,80,0});
            Columns(borrowed,"Хоккеист|Амплуа|Контракт|Клуб ВХЛ|Уровень",240,180,216,225,95);
            var enter=Button7("Предложить условия",()=>Agreement(false),true);
            var stop=Button7("Прекратить",()=>Agreement(true));
            terms.Controls.AddRange(new Control[]{partner,new Label{Text="Мест",AutoSize=true},places,
                new Label{Text="Сезонов",AutoSize=true},years,enter,stop});
            b.Controls.Add(links,0,0);b.Controls.Add(note,0,1);b.Controls.Add(terms,0,2);
            b.Controls.Add(borrowed,0,3);Tab("Соглашения").Controls.Add(b);
        }
        void Agreement(bool end)
        {
            int k=partner.SelectedIndex<0?-1:parents[partner.SelectedIndex];
            if(!end && k<0){feedback.Text="Нет свободного партнёра.";return;}
            var order=Order.Local(c,"affiliation").With(k,end);
            order.Amount=(int)places.Value;order.Years=(int)years.Value;
            void Apply(){feedback.Text=change(()=>Decision231.Local(c,order).Text);Reload();}
            if(end)Confirm("Завершить соглашение и вернуть всех командированных владельцу контракта?",Apply);
            else Apply();
        }
        static string Mark73(double x)=>x<0?"—":x.ToString("0.0");
        void Render73()
        {
            int t=c.Club;
            if(tabs.SelectedIndex==5)
            {
                bool lower=c.Lower7(t);
                bool edit=c.World73 && lower && c.Room==null;
                var link=c.LinkFor73(t);
                links.Text=c.Status73(t);
                terms.Visible=edit;borrowed.Items.Clear();
                foreach(var p in c.Farm.Where(p=>!p.JuniorRights && p.AffiliateId>0 &&
                    (lower?p.AffiliateId==Registry7.VId(t):p.Team==t)))
                    Row(borrowed,false,p.Name,p.Position,Hockey.Clubs[p.Team],Affiliate.NameOf(p.AffiliateId),c.Rating36(p));
                note.Text=edit?"Для самостоятельности нужны гарантии 200 млн ₽, бюджет без дефицита, отсутствие просрочек, два своих вратаря и 16 полевых, включая четырёх защитников.\r\n"+
                    (link==null?"Партнёрство отменяет заявку в КХЛ. Выберите клуб и предложите до 10 мест на 1–3 сезона.":
                    "Продление добавит выбранный срок к действующему. Командированные останутся на контрактах головного клуба."):
                    "Условия соглашений меняет менеджер ВХЛ в новой одиночной карьере. Контракт сохраняется у направившего клуба.";
                if(!edit)return;
                parents=link!=null?new[]{link.Parent}:c.Partners73(t);
                partner.Items.Clear();partner.Items.AddRange(parents.Select(k=>Hockey.Clubs[k]).ToArray());
                if(parents.Length>0)partner.SelectedIndex=0;
                places.Maximum=link?.Dependent==true?40:10;
                places.Value=link?.Limit??10;terms.Controls[6].Enabled=link!=null;
                terms.Controls[5].Text=link!=null?"Продлить":"Предложить условия";
                return;
            }
            if(Nhl82.Is(t) || c.Leagues==null){scores.Rows.Clear();rating.Text="Индекс доступен клубам КХЛ и ВХЛ.";advice.Text=pay.Text="";return;}
            var rows=c.Window72(t);
            var live=c.Evaluate7(t);
            var avg=c.Average72(live,rows);
            double total=live.Index72;
            var shares=Career.Shares23(avg);
            var v=c.Dynamic7?(c.Review7Now?.Stage==4?c.Review7Now.Cases.Find(x=>x.Team==t):live):null;
            rating.Text="Индекс сейчас   "+(total<0?"—":Career.IndexText23(total)+" / 100")+"     ·     Сезонов   "+rows.Length+" из 3     ·     "+
                (v==null?"Динамика лиг выключена":(v.Warning72?"Предупреждение   /   ":"")+v.Decision);
            scores.Rows.Clear();
            var span=Enumerable.Range(c.SeasonYear-3,3).Select(y=>rows.FirstOrDefault(x=>x.Year==y)).ToArray();
            for(int j=0;j<3;j++)
            {
                var h=span[j];
                var column=scores.Columns[2+j];
                column.HeaderText=Career.SeasonName(c.SeasonYear-3+j)+" "+(h?.League??"");
                column.ToolTipText=h==null?"Клуб не играл в этом сезоне.":
                    (h.Archive23?"Архив":"Карьера")+" · место "+h.Rank+" из "+h.Teams+", очки "+h.Points+
                    " за "+h.Played+" игр, выиграно серий "+h.SeriesWon;
            }
            for(int i=0;i<7;i++)
            {
                string number(int j)=>span[j]==null?"—":Mark73(span[j].Mark[i]);
                int n=scores.Rows.Add(Career.Names72[i],shares[i]>0?shares[i].ToString("0.#")+"%":"—",number(0),number(1),number(2),
                    Mark73(avg[i]),shares[i]==0?"—":Mark73(avg[i]*shares[i]/100));
                scores.Rows[n].Cells[5].Style.ForeColor=avg[i]<0?Ink:avg[i]<50?Red:Teal;
            }
            string score(int j)=>span[j]==null?"—":Mark73(span[j].Total);
            int last=scores.Rows.Add("Итого",total>=0?"100%":"—",score(0),score(1),score(2),"",Career.IndexText23(total));
            scores.Rows[last].DefaultCellStyle.BackColor=Color.FromArgb(211,240,234);
            scores.Rows[last].DefaultCellStyle.Font=bold;scores.ClearSelection();
            var weak=Enumerable.Range(0,7).Where(i=>avg[i]>=0 && avg[i]<55).OrderBy(i=>avg[i]).Take(2).ToArray();
            advice.Text=Career.Sources23(rows)+"\r\n"+(rows.Length==0?"Заявку с поддержкой можно подать при индексе от 75.":weak.Length==0?"Слабых направлений ниже 55 баллов нет.":
                string.Join("   ·   ",weak.Select(i=>Career.Names72[i]+" — "+Career.Help72[i].ToLowerInvariant())))+
                "\r\n"+(v==null?"Финансовые требования проверяются отдельно при включённой динамике.":c.Review7Now?.Stage==4?
                c.Review7Now.Summary:"Подача до 1 марта, исправления до 15 марта "+(c.SeasonYear+1)+" г., решение 15 апреля.   "+v.Reason);
            pay.Text=c.World73?c.PayInfo73(t):"При наличии результатов доля спорта составляет 20%. Остальные 80% распределены по известным направлениям.";
        }
    }
}
