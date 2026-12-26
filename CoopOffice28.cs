using System;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal sealed partial class CoopDesk
    {
        ClubHome28 desk28;
        Squad28 team28;
        readonly Label note28=new Label();

        void BuildOffice28()
        {
            var home=Page("Офис");
            var squad=Page("Мой состав");
            void Calendar()
            {
                if(Busy || offline || State==null)return;
                division24.SelectedIndex=Nhl82.Is(State.Club)?3:State.Leagues24?.Lower.Contains(State.Club)==true?1:0;
                season.SelectedIndex=State.League.Year-Archive22.First;
                Fetch28(new Query{Kind="season",Year=State.League.Year},true);
            }
            void Tasks()
            {
                var state=State;
                if(state!=null && ValidDesk26(state))
                    ManagerUi26.All(this,()=>state.Sport.Agenda26??Array.Empty<AgendaItem26>(),t=>Jump26(state,t));
            }
            desk28=new ClubHome28(Calendar,()=>Tabs.SelectedTab=squad,()=>Tabs.SelectedTab=lines23.FindPage26(),
                Tasks,()=>Tabs.SelectedTab=inbox.FindPage26(),t=>Jump26(State,t),
                i=>Jump26(State,new AgendaItem26{Route="mail",Mail=i}));
            home.Controls.Add(desk28);

            var grid=new SortableTable();
            var position=ClubUi.Choice(new[]{"Все амплуа","Нападающий","Защитник","Вратарь"},170);
            team28=new Squad28(grid,position,new CheckBox(),note28,()=>ForSelected23(grid,p=>Inspect23(p)),
                ()=>OpenMenu23(grid),()=>Tabs.SelectedTab=clubTab23);
            team28.Club.Text="Мой клуб";
            squad.Controls.Add(team28);
            Bind23(grid);
            Tabs.SelectedIndexChanged+=(s,e)=>{if(Tabs.SelectedTab==squad)team28.Reveal();};
        }

        void RenderOffice28(Overview state,bool first)
        {
            var sport=state.Sport;
            var own=sport.Own;
            var rows=state.League.Players.Where(p=>own.ContainsKey(p.Id))
                .Select(p=>(tag:(object)p,line:own[p.Id].Squad28)).Where(pair=>pair.line!=null).ToArray();
            team28.Populate(rows,Nhl82.Is(state.Club),first);
            string ready="Без травм  "+rows.Count(pair=>pair.line.Available)+" из "+rows.Length;
            note28.Text=ready+"     ·     Двойной щелчок открывает карточку. Правая кнопка мыши открывает действия.";
            desk28.Schedule(state.NextGame,"Ближайший матч",ready+"     ·     Заявки  "+state.Offers.Length);
            desk28.Brief=sport.Brief28??Array.Empty<AgendaItem26>();
            desk28.Agenda(sport.Agenda26??Array.Empty<AgendaItem26>());
            desk28.Messages(state.Mail.Count(m=>!m.Read),state.Mail.OrderBy(m=>m.Read).Take(3).ToArray());
        }
    }
}
