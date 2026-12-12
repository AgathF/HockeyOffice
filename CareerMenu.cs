using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Xml;

namespace HockeyOffice
{
    partial class Office
    {
        string activeSave;
        string SlotDirectory(int team)
        {
            string file=savePath(team);
            return Path.Combine(Path.GetDirectoryName(file),Path.GetFileNameWithoutExtension(file)+"-careers");
        }
        string NewSlot(int team,bool snapshot)
        {
            return Path.Combine(SlotDirectory(team),(snapshot?"save-":"auto-")+Guid.NewGuid().ToString("N")+".xml");
        }
        IEnumerable<string> Slots(int team,bool includeSnapshots)
        {
            string path=savePath(team);
            if(File.Exists(path))yield return path;
            string dir=SlotDirectory(team);
            if(Directory.Exists(dir))
                foreach(string f in Directory.GetFiles(dir,includeSnapshots?"*.xml":"auto-*.xml"))
                    yield return f;
        }
        string Latest(int team)
        {
            return Slots(team,false).OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
        }
        static string SlotName(Career c)
        {
            return string.IsNullOrWhiteSpace(c.CareerName)?Hockey.Clubs[c.Club]+" · сезон "+Career.SeasonName(c.SeasonYear):c.CareerName;
        }
        void Activate(Career next,string path)
        {
            CloseDesks();game=next;activeSave=path;refreshing=true;club.SelectedIndex=game.Club;
            lastClub=lastDay=-1;refreshing=false;
            homeClub.SelectedIndex=game.Club;awayClub.SelectedIndex=Hockey.DefaultOpponent(game.Club);ResetVisits();ScaleWorkspace();RefreshAll(null);Defaults();Details();
            Text="Клубный офис 0.39.1 · "+SlotName(game);
        }
        internal void StartCareer(int team,string name)
        {
            var next=Career.New(team);
            next.CareerName=string.IsNullOrWhiteSpace(name)?Hockey.Clubs[team]+" · новая карьера":name.Trim();
            Saves.Write(game,activeSave);
            string path=NewSlot(team,false);
            Saves.Write(next,path);Activate(next,path);
        }
        internal string SaveSnapshot(string label)
        {
            string path=NewSlot(game.Club,true);
            game.SaveLabel=string.IsNullOrWhiteSpace(label)?SlotName(game)+" · "+game.DateOf(game.Day):label.Trim();
            try{Saves.Write(game,path);}finally{game.SaveLabel=null;}
            return path;
        }
        internal void ResumeSlot(string source,bool isAuto)
        {
            if(string.Equals(source,activeSave,StringComparison.OrdinalIgnoreCase))return;
            var next=Saves.Read(source);
            if(next.Club<0 || next.Club>=Hockey.Clubs.Length)throw new InvalidDataException("Неизвестный клуб в сохранении.");
            if(!isAuto && !string.IsNullOrWhiteSpace(next.SaveLabel))next.CareerName=next.SaveLabel;
            next.SaveLabel=null;
            string path=isAuto?source:NewSlot(next.Club,false);
            Saves.Write(game,activeSave);Saves.Write(next,path);Activate(next,path);
        }
        bool IsSaveFile(string path)
        {
            if(string.IsNullOrEmpty(path)||!File.Exists(path))return false;
            Func<string,bool> same=f=>f!=null&&string.Equals(Path.GetFullPath(f),Path.GetFullPath(path),StringComparison.OrdinalIgnoreCase);
            if(Hockey.Teams.Any(t=>same(savePath(t)))||previousSave!=null&&Enumerable.Range(0,2).Any(t=>same(previousSave(t))))return true;
            string name=Path.GetFileNameWithoutExtension(path);
            Guid id;
            return Path.GetExtension(path).Equals(".xml",StringComparison.OrdinalIgnoreCase) &&
                (name.StartsWith("auto-",StringComparison.Ordinal)||name.StartsWith("save-",StringComparison.Ordinal)) &&
                Guid.TryParseExact(name.Substring(5),"N",out id) &&
                Hockey.Teams.Any(t=>same(Path.Combine(SlotDirectory(t),Path.GetFileName(path))) &&
                    (File.GetAttributes(SlotDirectory(t))&FileAttributes.ReparsePoint)==0);
        }
        internal bool DeleteSlot(string path,DateTime listed,Func<string,bool> confirm)
        {
            if(busyDesk!=null)throw new InvalidOperationException("Сначала завершите текущую игровую операцию.");
            if(!IsSaveFile(path)||File.GetLastWriteTimeUtc(path)!=listed)throw new IOException("Сохранение изменилось или недоступно. Обновите список.");
            bool active=string.Equals(Path.GetFullPath(path),Path.GetFullPath(activeSave),StringComparison.OrdinalIgnoreCase);
            string nextPath=null;
            Career next=null;
            string consequence="Остальные сохранения останутся на месте.";
            if(active){
                // Never overwrite a manual snapshot or resume a different club without asking.
                foreach(var f in Slots(game.Club,false).Where(f=>!string.Equals(f,path,StringComparison.OrdinalIgnoreCase)&&IsSaveFile(f)).OrderByDescending(File.GetLastWriteTimeUtc)){
                    try{
                        var candidate=Saves.Read(f);
                        if(candidate.Club==game.Club){next=candidate;nextPath=f;break;}
                    }catch(InvalidOperationException){}catch(IOException){}catch(UnauthorizedAccessException){}
                }
                consequence="Открытая карьера закроется. "+(next==null?"Начнётся новая игра за тот же клуб.":"Откроется «"+SlotName(next)+"» от "+next.DateOf(next.Day)+".");
            }
            if(!confirm(consequence))return false;
            if(active&&next==null){next=Career.New(game.Club);nextPath=NewSlot(game.Club,false);}
            if(!IsSaveFile(path)||File.GetLastWriteTimeUtc(path)!=listed)throw new IOException("Файл изменился. Удаление отменено.");
            File.Delete(path);
            if(active)Activate(next,nextPath);
            return true;
        }
        void OpenCareerMenu()
        {
            if(FocusDesk("Карьеры и сохранения"))return;
            {
                var dialog=new Form{Text="Карьеры и сохранения",ClientSize=new Size(885,500),MinimumSize=new Size(610,390),
                StartPosition=FormStartPosition.CenterParent,Font=new Font("Segoe UI",10)};
                var list=new SortableTable{Dock=DockStyle.Fill};SetupTable(list);
                list.Columns.Add("Название",260);list.Columns.Add("Клуб",130);list.Columns.Add("Игровая дата",115);list.Columns.Add("Тип",135);list.Columns.Add("Записано",114);
                var current=new Label{Dock=DockStyle.Top,Height=40,Padding=new Padding(9)};
                var bottom=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=148,AutoScroll=true,Padding=new Padding(6)};
                var title=new TextBox{Width=215,MaxLength=70};
                var team=Choice(Hockey.Clubs);team.SelectedIndex=game.Club;
                var load=new Button{Text="Загрузить выбранное",AutoSize=true};
                var save=new Button{Text="Сохранить игру",AutoSize=true};
                var copy=new Button{Text="Создать копию",AutoSize=true};
                var start=new Button{Text="Новая карьера",AutoSize=true};
                bottom.Controls.Add(new Label{Text="Название",AutoSize=true,Margin=new Padding(3,7,3,3)});
                bottom.Controls.Add(title);bottom.Controls.Add(save);bottom.Controls.Add(copy);bottom.Controls.Add(load);bottom.SetFlowBreak(load,true);
                bottom.Controls.Add(new Label{Text="Клуб новой карьеры",AutoSize=true,Margin=new Padding(3,7,3,3)});
                bottom.Controls.Add(team);bottom.Controls.Add(start);
                var settings=new Button{Text="Настройки страницы",AutoSize=true};bottom.Controls.Add(settings);bottom.SetFlowBreak(settings,true);
                var trophies=new Button{Text="Достижения",AutoSize=true};
                var audio=new Button{Text="Звук и голы",AutoSize=true};
                var remove=new Button{Text="Удалить выбранное",AutoSize=true,ForeColor=Color.Firebrick,Enabled=false};
                bottom.Controls.Add(trophies);bottom.Controls.Add(audio);bottom.Controls.Add(remove);
                var stamps=new Dictionary<string,DateTime>(StringComparer.OrdinalIgnoreCase);
                Action selection=()=>{
                    var row=list.SelectedItems.Count==1?list.SelectedItems[0]:null;
                    remove.Enabled=row!=null&&IsSaveFile(row.Tag as string);
                    load.Enabled=copy.Enabled=row!=null&&row.Tag!=null&&row.Name!="bad";
                };
                trophies.Click+=(s,e)=>ShowTrophies(dialog);
                audio.Click+=(s,e)=>{if(!FocusDesk("Звук и голы"))ArenaAudio.Configure(this);};
                settings.Click+=(s,e)=>{var tab=pages.SelectedTab;dialog.Close();ConfigurePage(this,TabKey(tab),PageButtons(tab),()=>{ScaleWorkspace();ApplyOfficeTools();},false);};
                Action<string> render=select=>{
                    current.Text="Открыта: "+SlotName(game)+" · "+game.DateOf(game.Day);
                    var previous=previousSave==null?new string[0]:Enumerable.Range(0,2).Select(previousSave).Where(File.Exists).ToArray();
                    var files=Hockey.Teams.SelectMany(t=>Slots(t,true)).Concat(previous).Distinct(StringComparer.OrdinalIgnoreCase).OrderByDescending(File.GetLastWriteTimeUtc);
                    list.Items.Clear();stamps.Clear();
                    foreach(string f in files){
                        stamps[f]=File.GetLastWriteTimeUtc(f);
                        bool snapshot=Path.GetFileName(f).StartsWith("save-",StringComparison.Ordinal);
                        try{
                            var xml=new XmlDocument();xml.XmlResolver=null;xml.Load(f);
                            var root=xml.DocumentElement;
                            var teamId=int.Parse(root["Club"].InnerText);int day=int.Parse(root["Day"].InnerText);
                            string nameNode=snapshot?"SaveLabel":"CareerName";
                            string label=root[nameNode]==null?null:root[nameNode].InnerText;
                            if(string.IsNullOrWhiteSpace(label)){
                                var date=Fixture.Start.AddDays(day);label=Hockey.Clubs[teamId]+" · сезон "+Career.SeasonName(date.Month>=8?date.Year:date.Year-1);
                            }
                            var row=new ListViewItem(new[]{label,Hockey.Clubs[teamId],game.DateOf(day),
                                snapshot?"Ручная копия":previous.Contains(f)?"Версия 0.9 или раньше":f==activeSave?"Открыта · авто":"Автосохранение",File.GetLastWriteTime(f).ToString("dd.MM HH:mm:ss")}){Tag=f};
                            list.Items.Add(row);if(f==select)row.Selected=true;
                        }catch(Exception ex){
                            list.Items.Add(new ListViewItem(new[]{Path.GetFileName(f),"—","—","Ошибка чтения"}){Name="bad",Tag=f,ToolTipText=ex.Message});
                        }
                    }
                    if(list.SelectedItems.Count==0 && list.Items.Count>0)list.Items[0].Selected=true;
                    selection();
                };
                Action<Action> attempt=action=>{try{action();}catch(Exception ex){MessageBox.Show(dialog,ex.Message,"Операция с сохранением");}};
                save.Click+=(s,e)=>attempt(()=>{
                    if(!string.IsNullOrWhiteSpace(title.Text))game.CareerName=title.Text.Trim();
                    Saves.Write(game,activeSave);Text="Клубный офис 0.39.1 · "+SlotName(game);render(activeSave);
                });
                copy.Click+=(s,e)=>attempt(()=>{
                    if(list.SelectedItems.Count==0)return;
                    string source=list.SelectedItems[0].Tag as string;if(source==null)return;
                    if(source==activeSave){render(SaveSnapshot(title.Text));return;}
                    var data=Saves.Read(source);string path=NewSlot(data.Club,true);
                    data.SaveLabel=string.IsNullOrWhiteSpace(title.Text)?(data.SaveLabel??SlotName(data))+" · копия":title.Text.Trim();
                    Saves.Write(data,path);render(path);
                });
                dialog.KeyPreview=true;dialog.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape)dialog.Close();};
                start.Click+=(s,e)=>attempt(()=>{StartCareer(team.SelectedIndex,title.Text);dialog.Close();});
                load.Click+=(s,e)=>attempt(()=>{
                    if(list.SelectedItems.Count==0)return;
                    string f=list.SelectedItems[0].Tag as string;if(f==null)return;
                    bool old=previousSave!=null && Enumerable.Range(0,2).Select(previousSave).Contains(f,StringComparer.OrdinalIgnoreCase);
                    ResumeSlot(f,!old && !Path.GetFileName(f).StartsWith("save-",StringComparison.Ordinal));dialog.Close();
                });
                list.SelectedIndexChanged+=(s,e)=>selection();
                remove.Click+=(s,e)=>attempt(()=>{
                    if(list.SelectedItems.Count!=1)return;
                    var row=list.SelectedItems[0];
                    string path=(string)row.Tag;
                    string description=string.Join(" · ",row.SubItems.Cast<ListViewItem.ListViewSubItem>().Select(v=>v.Text));
                    try{
                        if(DeleteSlot(path,stamps[path],notice=>MessageBox.Show(dialog,
                            "Удалить без возможности восстановления?\r\n\r\n"+description+"\r\n\r\n"+notice,
                            "Удаление сохранения",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)==DialogResult.Yes)){
                            if(dialog.IsDisposed)OpenCareerMenu();else render(activeSave);
                        }
                    }catch{if(!dialog.IsDisposed)render(activeSave);throw;}
                });
                list.DoubleClick+=(s,e)=>load.PerformClick();
                dialog.Controls.Add(list);dialog.Controls.Add(current);dialog.Controls.Add(bottom);
                dialog.Shown+=(s,e)=>render(activeSave);ShowDesk(dialog,()=>render(activeSave));
            }
        }
    }
}
