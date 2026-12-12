using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    public partial class Career
    {
        internal int[] FilterBand(Player p,string skill)
        {
            bool keeper=p.Position=="Вратарь";
            int span=SkillSpan(p);
            if(skill=="Отбор" && !keeper){
                return new[]{(int)Math.Round(Takeaway(Low(p.Attributes[4],span),Low(p.Attributes[5],span))),
                    (int)Math.Round(Takeaway(High(p.Attributes[4],span),High(p.Attributes[5],span)))};
            }
            int i=Array.IndexOf(keeper?Hockey.GoalieSkills:Hockey.Skills,skill);
            return i<0?null:new[]{Low(p.Attributes[i],span),High(p.Attributes[i],span)};
        }
        internal bool MeetsStyle(Player p,int system,int minimum){
            int span=SkillSpan(p);
            return Hockey.Fit(p,system,v=>Low(v,span))>=minimum;
        }
    }

    partial class Office
    {
        readonly ComboBox marketPosition=Choice(new[]{"Все амплуа","Защитник","Нападающий","Вратарь"});
        readonly ComboBox marketStyle=Choice(new[]{"Любой стиль"}.Concat(Hockey.Styles).ToArray());
        readonly ComboBox marketSkill=Choice(new[]{"Любая характеристика"});
        readonly NumericUpDown minFit=Number(1,100),minSkill=Number(1,100),maxSkill=Number(1,100);
        readonly Label filterSummary=new Label();
        bool settingFilters;
        void SetSkillChoices(){
            string previous=marketSkill.Text;
            var skater=Hockey.Skills.Concat(new[]{"Отбор"});
            var skills=marketPosition.Text=="Вратарь"?Hockey.GoalieSkills:marketPosition.SelectedIndex==0?skater.Concat(Hockey.GoalieSkills):skater;
            marketSkill.Items.Clear();marketSkill.Items.Add("Любая характеристика");
            marketSkill.Items.AddRange(skills.Concat(new[]{"Рост, см","Вес, кг"}).ToArray());
            marketSkill.SelectedIndex=Math.Max(0,marketSkill.Items.IndexOf(previous));
        }
        void ResetMarket(){
            settingFilters=true;
            try{
                marketQuery.Clear();marketPosition.SelectedIndex=marketStyle.SelectedIndex=0;
                SetSkillChoices();marketSkill.SelectedIndex=0;SetMarketRange();minSkill.Value=1;maxSkill.Value=100;minFit.Value=65;
            }finally{settingFilters=false;}
            ApplyMarket();
        }
        bool MeasureFilter {get{return marketSkill.Text=="Рост, см"||marketSkill.Text=="Вес, кг";}}
        void SetMarketRange(){
            int limit=marketSkill.Text=="Рост, см"?230:marketSkill.Text=="Вес, кг"?160:100;
            if(maxSkill.Maximum==limit)return;
            bool setting=settingFilters;settingFilters=true;
            try{
                minSkill.Value=1;minSkill.Maximum=maxSkill.Maximum=limit;
                maxSkill.Value=limit;
                if(limit!=100)minSkill.Value=limit==230?150:50;
            }finally{settingFilters=setting;}
        }
        void ApplyMarket(){
            minFit.Enabled=marketStyle.SelectedIndex>0;
            minSkill.Enabled=maxSkill.Enabled=marketSkill.SelectedIndex>0;
            if(settingFilters||refreshing||game==null)return;
            var p=Selected;
            ((SortableTable)players).ClearSort();refreshing=true;
            try{FillMarket(p==null?null:p.Id);}finally{refreshing=false;}
            if(Selected!=p)Defaults();Details();if(Selected==null)reply.Clear();
        }
        void BuildMarket(TabPage market,TabControl tabs){
            string[] columns={"Хоккеист","Клуб","Амплуа","Ур.","Стиль","Оценка"};
            int[] widths={150,110,137,42,66,79};
            for(int i=0;i<columns.Length;i++)players.Columns.Add(columns[i],widths[i]);
            LabelAt(market,"Имя или фамилия",12,5,183,22);Place(market,marketQuery,12,28,186,29);
            LabelAt(market,"Амплуа",207,5,129,22);Place(market,marketPosition,207,28,131,29);
            LabelAt(market,"Стиль",347,5,163,22);Place(market,marketStyle,347,28,159,29);
            LabelAt(market,"Стиль от",513,5,63,22);Place(market,minFit,513,28,61,29);
            LabelAt(market,"Характеристика",584,5,171,22);Place(market,marketSkill,584,28,169,29);
            LabelAt(market,"От",760,5,53,22);Place(market,minSkill,760,28,54,29);
            LabelAt(market,"До",820,5,53,22);Place(market,maxSkill,820,28,54,29);
            ActionAt(market,"Сбросить",882,25,95,(s,e)=>ResetMarket());
            SetSkillChoices();minFit.Value=65;maxSkill.Value=100;ApplyMarket();
            marketQuery.TextChanged+=(s,e)=>ApplyMarket();
            marketPosition.SelectedIndexChanged+=(s,e)=>{
                if(settingFilters)return;
                settingFilters=true;try{SetSkillChoices();SetMarketRange();}finally{settingFilters=false;}ApplyMarket();
            };
            marketSkill.SelectedIndexChanged+=(s,e)=>{if(!settingFilters)SetMarketRange();ApplyMarket();};marketStyle.SelectedIndexChanged+=(s,e)=>ApplyMarket();
            minFit.ValueChanged+=(s,e)=>ApplyMarket();
            minSkill.ValueChanged+=(s,e)=>{if(minSkill.Value>maxSkill.Value)maxSkill.Value=minSkill.Value;ApplyMarket();};
            maxSkill.ValueChanged+=(s,e)=>{if(maxSkill.Value<minSkill.Value)minSkill.Value=maxSkill.Value;ApplyMarket();};
            Place(market,players,12,70,562,358);Place(market,filterSummary,12,432,562,41);
            interest=ActionAt(market,"В список интересов",12,479,170,(s,e)=>Mark(Selected));
            ActionAt(market,"Выбрать скаута",186,479,134,(s,e)=>OpenScouts(tabs,Selected));
            var more=ActionAt(market,"Действия ▾",324,479,100,(s,e)=>{});
            ActionAt(market,"Совет финансиста",428,479,146,(s,e)=>FinancialOpinion());
            var menu=new ContextMenuStrip();
            menu.Items.Add("Карточка игрока",null,(s,e)=>OpenProfile(Selected));
            menu.Items.Add("Совет тренера",null,(s,e)=>{if(Selected!=null)reply.Text=game.CoachOpinion(Selected);});
            menu.Items.Add("Запросить условия",null,(s,e)=>{if(Selected!=null)reply.Text=game.AskingTerms(Selected,(int)years.Value,role.SelectedIndex);});
            menu.Items.Add("Предложить обмен",null,(s,e)=>OpenSwap(Selected));
            menu.Items.Add("Отозвать предложение",null,(s,e)=>{if(Selected!=null)Change(()=>game.Withdraw(Selected));});
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Список отказов",null,(s,e)=>OpenFarm(2));
            var trial=menu.Items.Add("Пригласить Марка Вербу на просмотр",null,(s,e)=>{
                if(MessageBox.Show(this,"Добавить Марка Вербу на рынок в этой карьере? Это дополнительный игровой сценарий. Статус свободного агента на старте не подтверждён. За контракт смогут бороться и другие клубы.","Просмотр",MessageBoxButtons.YesNo,MessageBoxIcon.Question)==DialogResult.Yes)
                    reply.Text=Change(()=>game.InviteVerba());
            });
            more.Click+=(s,e)=>{for(int i=0;i<5;i++)menu.Items[i].Enabled=Selected!=null;
                trial.Visible=game.SeasonYear==2026&&!game.ReturnRequested;
                menu.Items[3].Enabled=Selected!=null&&Selected.Team>=0;menu.Show(more,0,more.Height);};
            more.Disposed+=(s,e)=>menu.Dispose();
            var scroll=new Panel{AutoScroll=true};Place(market,scroll,586,70,393,173);
            card.AutoSize=true;card.MaximumSize=new Size(360,0);card.ForeColor=ink;scroll.Controls.Add(card);
            scroll.SizeChanged+=(s,e)=>card.MaximumSize=new Size(Math.Max(100,scroll.ClientSize.Width-SystemInformation.VerticalScrollBarWidth-3),0);
            LabelAt(market,"Оклад, млн ₽",586,251,109,23);LabelAt(market,"Лет",699,251,45,23);
            LabelAt(market,"Роль",751,251,129,23);LabelAt(market,"Клубу, млн ₽",885,251,99,23);
            Place(market,wage,586,277,100,29);Place(market,years,699,277,45,29);
            Place(market,role,751,277,126,29);Place(market,fee,885,277,90,29);
            LabelAt(market,"Подписной бонус в потолке, млн ₽",586,310,292,24);
            Place(market,signing,885,308,90,25);
            var termScroll=new Panel{AutoScroll=true};Place(market,termScroll,586,336,393,59);
            terms.AutoSize=true;terms.MaximumSize=new Size(360,0);termScroll.Controls.Add(terms);
            termScroll.SizeChanged+=(s,e)=>terms.MaximumSize=new Size(Math.Max(100,termScroll.ClientSize.Width-SystemInformation.VerticalScrollBarWidth-3),0);
            send.Text="Сделать предложение";send.BackColor=blue;send.ForeColor=Color.White;send.FlatStyle=FlatStyle.Flat;
            Place(market,send,586,398,389,34);send.Click+=(s,e)=>{var p=Selected;if(p!=null)Change(()=>game.Offer(p,(int)wage.Value,(int)years.Value,role.SelectedIndex,(int)fee.Value,(int)signing.Value));};
            reply.Multiline=true;reply.ReadOnly=true;reply.ScrollBars=ScrollBars.Vertical;Place(market,reply,586,441,389,72);
        }
    }
}
