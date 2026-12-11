using System;
using System.Linq;
using System.Drawing;
using System.Collections.Generic;
using System.Windows.Forms;

namespace HockeyOffice
{
    partial class Office
    {
        static string FoldName(string s){return s.ToLowerInvariant().Replace('ё','е');}
        void PlaceLinkedText(Control parent,LinkLabel label,int x,int y,int w,int h){
            var scroll=new Panel{AutoScroll=true};Place(parent,scroll,x,y,w,h);
            label.AutoSize=true;label.UseMnemonic=false;label.LinkColor=blue;
            label.MaximumSize=new Size(w-20,0);scroll.Controls.Add(label);
            scroll.SizeChanged+=(s,e)=>label.MaximumSize=new Size(Math.Max(80,scroll.ClientSize.Width-SystemInformation.VerticalScrollBarWidth-3),0);
            label.LinkClicked+=(s,e)=>OpenEntity(label.FindForm(),e.Link.LinkData);
        }
        void SetLinkedText(LinkLabel label,string value){
            label.Text=value;label.Links.Clear();
            if(game==null)return;
            string text=FoldName(value);
            var hits=new List<Tuple<int,int,object>>();
            Action<string,object> add=(name,target)=>{
                string key=FoldName(name);
                for(int at=0;(at=text.IndexOf(key,at,StringComparison.Ordinal))>=0;at+=key.Length){
                    int end=at+key.Length;
                    if((at==0||!char.IsLetterOrDigit(text[at-1]))&&(end==text.Length||!char.IsLetterOrDigit(text[end])))
                        hits.Add(Tuple.Create(at,key.Length,target));
                }
            };
            foreach(var p in game.Players)add(p.Name,p);
            foreach(int club in Hockey.Teams)add(Hockey.Clubs[club],club);
            add("Северстали",Array.IndexOf(Hockey.Clubs,"Северсталь"));
            int cursor=0;
            foreach(var hit in hits.OrderBy(h=>h.Item1).ThenByDescending(h=>h.Item2)){
                if(hit.Item1<cursor)continue;
                label.Links.Add(hit.Item1,hit.Item2,hit.Item3);cursor=hit.Item1+hit.Item2;
            }
        }
        void OpenEntity(Form owner,object target){
            var p=target as Player;
            if(p!=null)OpenProfile(p,owner);else if(target is int && (int)target>=0)OpenClub((int)target,owner);
        }
        static void LinkCells(ListView table,Func<ListViewItem,int,object> target,Action<object> open){
            Func<Point,object> hit=point=>{
                var cell=table.HitTest(point);
                return cell.Item==null||cell.SubItem==null?null:target(cell.Item,cell.Item.SubItems.IndexOf(cell.SubItem));
            };
            table.MouseMove+=(s,e)=>table.Cursor=hit(e.Location)==null?Cursors.Default:Cursors.Hand;
            table.MouseClick+=(s,e)=>{if(e.Button==MouseButtons.Left){var entity=hit(e.Location);if(entity!=null)open(entity);}};
        }
        void LinkMarketRows(){
            LinkCells(players,(row,col)=>{
                var p=(Player)row.Tag;
                return col==0?(object)p:col==1 && p.Team>=0?(object)p.Team:null;
            },entity=>OpenEntity(this,entity));
        }
        void LinkPlayerTable(ListView list,int column){
            LinkCells(list,(row,col)=>col==column?row.Tag as Player:null,entity=>OpenEntity(this,entity));
        }
        void LinkClubTable(ListView list,Form owner,params int[] columns){
            LinkCells(list,(row,col)=>{
                if(!columns.Contains(col))return null;
                int team=Array.IndexOf(Hockey.Clubs,row.SubItems[col].Text);
                return team<0?null:(object)team;
            },entity=>OpenEntity(owner,entity));
        }
        void LinkSenderRows(){
            LinkCells(letters,(row,col)=>{
                if(col!=1)return null;
                var m=(ClubMessage)row.Tag;
                int team=Array.IndexOf(Hockey.Clubs,m.Sender);
                if(team>=0)return team;
                return game.Players.FirstOrDefault(p=>m.Sender==p.Name || m.Sender=="Агент "+p.Name || m.Sender=="Переговоры · "+p.Name);
            },entity=>OpenEntity(this,entity));
        }
        void OpenClub(int clubId,Form owner){
            using(var f=new Form{Text=Hockey.Clubs[clubId]+" · клуб",ClientSize=new Size(680,460),Font=Font,StartPosition=FormStartPosition.CenterParent}){
                var rosterList=new SortableTable{Dock=DockStyle.Fill};SetupTable(rosterList);
                rosterList.Columns.Add("Хоккеист",215);rosterList.Columns.Add("Амплуа",130);rosterList.Columns.Add("Уровень",80);rosterList.Columns.Add("Оклад, млн ₽",115);
                foreach(var p in game.Players.Where(p=>p.Team==clubId).OrderByDescending(p=>p.Overall))
                    rosterList.Items.Add(new ListViewItem(new[]{p.Name,p.Position,p.Overall.ToString(),p.Wage.ToString()}){Tag=p,ForeColor=blue});
                LinkCells(rosterList,(row,col)=>col==0?row.Tag:null,entity=>OpenEntity(f,entity));
                var table=game.Standings();
                var record=table.Single(r=>r.Club==clubId);
                var header=new Label{Dock=DockStyle.Top,Height=78,Padding=new Padding(8),Text=
                    Hockey.Clubs[clubId]+"   ·   "+game.HeadName(clubId)+"   ·   "+Hockey.Styles[game.SystemFor(clubId)]+"\r\n"+
                    "Матчи "+record.Played+"   ·   очки "+record.Points+"   ·   шайбы "+record.For+"–"+record.Against+"\r\n"+
                    "Платёжная ведомость "+game.Payroll(clubId)+" млн ₽   ·   под потолком "+(950-game.Payroll(clubId))+" млн ₽"};
                f.Controls.Add(rosterList);f.Controls.Add(header);f.ShowDialog(owner);
            }
        }
    }
}
