using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal sealed class CoachCard
    {
        internal readonly string Name, Record, CareerNote, Decision;
        internal readonly string[] Sources;
        internal readonly int[] Styles;
        internal readonly int Flex, Communication, Dialogue, Youth, Veterans, Stars;
        internal const int Baseline=75;
        internal const string SeasonSource="https://www.sport-express.net/hockey/L/khl/2025-2026/trainers/";
        static readonly Dictionary<string,CoachCard> Cards=LeagueData.ReadRows("CoachEvidence.csv")
            .Concat(OutsideMarket.Rows.Select(OutsideMarket.CardRow)).Select(r=>new CoachCard(r)).ToDictionary(c=>c.Name,StringComparer.Ordinal);

        CoachCard(string[] r)
        {
            Name=r[0];Styles=r.Skip(1).Take(4).Select(int.Parse).ToArray();
            Flex=int.Parse(r[5]);Communication=int.Parse(r[6]);Dialogue=int.Parse(r[7]);
            Youth=int.Parse(r[8]);Veterans=int.Parse(r[9]);Stars=int.Parse(r[10]);
            Record=r[11];CareerNote=r[12];Decision=r[13];Sources=r[14].Split('|');
        }
        internal static CoachCard Find(string name)
        {
            CoachCard c;
            return name!=null && Cards.TryGetValue(name,out c)?c:null;
        }
        internal int Preferred{get{return Array.IndexOf(Styles,Styles.Max());}}
        internal int Overall{get{return (int)Math.Round(.45*Styles.Max()+.25*Styles.Average()+.15*Communication+.15*(Youth+Veterans+Stars)/3.0);}}
        internal string Groups{get{return "Молодые "+Youth+"   ·   Ветераны "+Veterans+"   ·   Звёзды "+Stars+"   ·   Диалог с менеджером "+Dialogue;}}
        internal int GroupSkill(Player p,int year)
        {
            int age=year-p.BirthYear;
            int ageSkill=age>=16 && age<=22?Youth:p.BirthYear>0 && age>=32?Veterans:Baseline;
            if(p.Overall<86)return ageSkill;
            bool ageGroup=p.BirthYear>0 && ((age>=16 && age<=22)||age>=32);
            return !ageGroup?Stars:(int)Math.Round((ageSkill+Stars)/2.0);
        }
        internal string Dossier()
        {
            var lines=new List<string>{"Оценка на 1 августа 2026 года", "",
                "Сильнейшая система в игре — "+Hockey.Styles[Preferred]+".",
                string.Join("   ·   ",Hockey.Styles.Select((s,i)=>s+" "+Styles[i])),
                "Общая оценка "+Overall+"   ·   Тактическая гибкость "+Flex+"   ·   Общение с командой "+Communication,
                Groups,""};
            if(Record.Length>0){
                string[] r=Record.Split('/');
                lines.Add("Сезон КХЛ 2025/26 по сводке СЭ, включая плей-офф: "+r[0]+" побед в "+r[1]+" матчах тренера.");
            }
            lines.AddRange(new[]{CareerNote,"",Decision,"",
                "Как читать оценки","75 — базовое значение. Выше 85 — выраженная игровая специализация. Баллы отражают интерпретацию источников. Процент побед зависит и от состава, поэтому не переводится напрямую в мастерство.",
                "В игре молодые — до 22 лет включительно, ветераны — с 32 лет, звёзды — от 86 общего рейтинга. Профиль влияет на отбор в состав, темп тренировочного прогресса и реакцию на поражения. Совпадающие специализации не складываются.",
                "Гибкость влияет на смену системы, диалог с менеджером — на обсуждение звеньев. При нехватке сведений об отношениях используется базовая оценка.","","Материалы"});
            lines.AddRange(Sources);
            if(Record.Length>0)lines.Add(SeasonSource);
            return string.Join(Environment.NewLine,lines);
        }
    }

    public partial class Career
    {
        internal CoachCard HeadCard(int team){var head=Head(team);return head==null?null:CoachCard.Find(head.Name);}
        internal int HeadDialogue(int team){var c=HeadCard(team);return c==null?HeadFlex(team):c.Dialogue;}
        internal static double GroupEffect(CoachCard c,Player p,int year)
        {return c==null?0:c.GroupSkill(p,year)-CoachCard.Baseline;}
    }

    partial class Office
    {
        void OpenCoachCard(CoachCard card)
        {
            if(card==null){MessageBox.Show(this,"Для этого специалиста пока нет исторического досье.","Тренерский штаб");return;}
            {
                var form=new Form{Text="Досье · "+card.Name,Font=Font,ClientSize=new Size(780,520),StartPosition=FormStartPosition.CenterParent};
                var p=game.PeopleMarket.FirstOrDefault(x=>x.Name==card.Name);
                string now=p==null?"":"Оценка в карьере   "+game.Grade(p)+"/100    ·    "+Career.SeasonName(game.SeasonYear)+"\r\n"+game.Evaluation(p)+"\r\n\r\n";
                var text=new RichTextBox{Dock=DockStyle.Fill,ReadOnly=true,BackColor=Color.White,BorderStyle=BorderStyle.None,Font=Font,Text=now+card.Dossier()};
                text.LinkClicked+=(s,e)=>{Uri url;if(Uri.TryCreate(e.LinkText,UriKind.Absolute,out url)&&url.Scheme==Uri.UriSchemeHttps)
                    try{Process.Start(new ProcessStartInfo(url.AbsoluteUri){UseShellExecute=true});}catch(System.ComponentModel.Win32Exception){MessageBox.Show(form,url.AbsoluteUri);}};
                form.Padding=new Padding(14);form.Controls.Add(text);ShowDesk(form);
            }
        }
    }
}
