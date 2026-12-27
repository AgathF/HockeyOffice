using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace HockeyOffice
{
    // Both sorting and filtering use only the numbers printed in the manager's
    // table. A narrower search must never reveal an undisclosed contract or skill.
    internal static class MarketBand422
    {
        internal const int RubPerUsd=100;
        internal static bool Read(string text,out decimal low,out decimal high)
        {
            low=high=-1;
            if(string.IsNullOrEmpty(text) || text=="—")return false;
            string value=text.TrimStart('≈',' ','$');
            int space=value.IndexOf(' ');
            if(space>=0)value=value.Substring(0,space);
            int dash=value.IndexOf('–');
            bool number(string s,out decimal n)=>decimal.TryParse(s.Replace(',','.'),NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture,out n);
            if(!number(dash<0?value:value.Substring(0,dash),out var a))return false;
            decimal b=a;
            if(dash>=0 && !number(value.Substring(dash+1),out b))return false;
            int scale=text.EndsWith("USD",StringComparison.Ordinal) || text.StartsWith("$",StringComparison.Ordinal)?RubPerUsd:1;
            low=a*scale;high=b*scale;
            return true;
        }
    }

    internal sealed class MarketFilters422 : UserControl
    {
        sealed class Range
        {
            internal readonly Label Title=new Label{TextAlign=ContentAlignment.MiddleLeft,AutoSize=false};
            internal readonly TextBox Min=new TextBox(),Max=new TextBox();
            internal readonly Label To=new Label{Text="до",TextAlign=ContentAlignment.MiddleCenter};
            internal string Caption;
            internal bool Valid=true;
            readonly int maximum;
            decimal? lower,upper;

            internal Range(string title,string key,int maximum)
            {
                this.maximum=maximum;
                Min.Name=key+"Min422";Max.Name=key+"Max422";
                Min.MaxLength=Max.MaxLength=maximum==100?3:9;
                SetTitle(title);
            }
            internal void SetTitle(string title)
            {
                Caption=title;
                Title.Text=Min.AccessibleName=title+" от";
                Max.AccessibleName=title+" до";
            }
            internal void Read(int scale)
            {
                Valid=true;
                decimal? parse(string text)
                {
                    if(string.IsNullOrWhiteSpace(text))return null;
                    if(decimal.TryParse(text.Trim().Replace(',','.'),maximum==100?NumberStyles.None:NumberStyles.AllowDecimalPoint,
                        CultureInfo.InvariantCulture,out decimal n) && n<=maximum)return n*scale;
                    Valid=false;return null;
                }
                lower=parse(Min.Text);upper=parse(Max.Text);
                if(lower>upper)Valid=false;
                Min.BackColor=Max.BackColor=Valid?Color.White:Color.MistyRose;
            }
            internal bool Active=>lower.HasValue || upper.HasValue;
            internal bool Includes(decimal n)=>!(n<lower || n>upper);
            internal bool Match(string visible,int mode)
            {
                if(!Active)return true;
                if(!MarketBand422.Read(visible,out var low,out var high))return false;
                if(mode==1)return Includes(low) && Includes(high);
                if(mode==2)return !(high<lower || low>upper);
                return Includes((low+high)/2);
            }
        }

        readonly Range age=new Range("Возраст","Age",100),rating=new Range("Рейтинг","Rating",100),
            pay=new Range("Оклад, млн ₽","Salary",100000);
        readonly ComboBox mode=ClubUi.Choice(new[]{"Середина оценки","Весь диапазон","Пересечение"});
        readonly Timer delay=new Timer{Interval=175};
        readonly Range[] ranges;
        bool setting,usd;
        internal event Action Changed;
        internal bool Valid=>age.Valid && rating.Valid && pay.Valid;
        internal bool Active=>age.Active || rating.Active || pay.Active;
        internal const string Invalid="Проверьте выделенные границы. Введите числа от меньшего к большему.";
        internal MarketFilters422()
        {
            Name="MarketFilters422";
            AutoScaleMode=AutoScaleMode.None;
            BackColor=ClubUi.Paper;
            ForeColor=ClubUi.Ink;
            mode.Name="RangeMode422";mode.AccessibleName="Как сравнивать диапазоны рейтинга и оклада";
            mode.DropDownWidth=205;
            ranges=new[]{age,rating,pay};
            SuspendLayout();
            foreach(var r in ranges)
            {
                Controls.AddRange(new Control[]{r.Title,r.Min,r.To,r.Max});
                r.Min.TextChanged+=Edited;r.Max.TextChanged+=Edited;
            }
            Controls.Add(mode);
            TermHelp21.Mark(age.Title,"Возраст в полных годах на текущую дату карьеры. Любую границу можно оставить пустой.");
            TermHelp21.Mark(rating.Title,"По умолчанию сравнивается середина видимой оценки. Можно потребовать попадания всего диапазона или хотя бы пересечения с ним.");
            TermHelp21.Mark(pay.Title,"За сезон. У свободного агента ≈ означает ориентир запроса, у игрока НХЛ под договором указана нагрузка под потолком. Игровой курс — 100 ₽ за 1 USD. При заданной сумме строки без оценки скрыты.");
            mode.SelectedIndexChanged+=Edited;
            delay.Tick+=(s,e)=>{delay.Stop();Changed?.Invoke();};
            ResumeLayout();
        }

        void Edited(object sender,EventArgs e)
        {
            if(setting)return;
            delay.Stop();
            age.Read(1);rating.Read(1);pay.Read(usd?MarketBand422.RubPerUsd:1);
            if(Valid && sender is TextBox box && box.Focused && box.TextLength>0)delay.Start();
            else Changed?.Invoke();
        }
        internal void Reset(bool dollars)
        {
            setting=true;
            try
            {
                delay.Stop();usd=dollars;
                pay.SetTitle(dollars?"Оклад, млн $":"Оклад, млн ₽");
                foreach(var r in ranges){r.Min.Clear();r.Max.Clear();r.Read(1);}
                mode.SelectedIndex=0;
            }
            finally{setting=false;}
            PerformLayout();
        }

        internal bool Matches(int years,string level,string amount)=>Valid && age.Includes(years) &&
            rating.Match(level,mode.SelectedIndex) && pay.Match(amount,mode.SelectedIndex);

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            if(ranges==null || mode.Parent==null)return;
            int width=ClientSize.Width,height=ClientSize.Height;
            int measure(string text)=>TextRenderer.MeasureText(text,Font).Width;
            int gap=Math.Max(4,Math.Min(18,width/95));
            int menu=measure("Середина оценки")+30;
            int budget=width-menu-4*gap-4;
            int normal=3*(measure("до")+4);
            foreach(var r in ranges)normal+=measure(r.Min.AccessibleName)+4;
            bool compact=budget-normal<8*measure("100");
            int sep=compact?measure("–"):measure("до")+4;
            budget-=3*sep;
            foreach(var r in ranges)
            {
                r.Title.Text=compact?r.Caption:r.Min.AccessibleName;
                r.To.Text=compact?"–":"до";
                budget-=measure(r.Title.Text)+4;
            }
            int field=Math.Max(25,budget/8);
            int x=gap;
            foreach(var r in ranges)
            {
                int label=measure(r.Title.Text)+4;
                int input=r==pay?field*2:field;
                int h=r.Min.PreferredHeight;
                r.Title.SetBounds(x,0,label,height);x+=label;
                r.Min.SetBounds(x,(height-h)/2,input,h);x+=input;
                r.To.SetBounds(x,0,sep,height);x+=sep;
                r.Max.SetBounds(x,(height-h)/2,input,h);x+=input+gap;
            }
            mode.SetBounds(x,(height-mode.PreferredHeight)/2,Math.Max(40,width-x-4),mode.PreferredHeight);
        }
        protected override void Dispose(bool disposing)
        {
            if(disposing)delay.Dispose();
            base.Dispose(disposing);
        }
    }
}
