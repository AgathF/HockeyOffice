using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HockeyOffice
{
    internal partial class Office
    {
        void CheckPlayers424(Action<Form,string> shot,Action<bool,string> check)
        {
            bool Closed()=>Desks.All(f=>f.Name!="PlayerProfile36");
            void Profile(string id,string test)
            {
                Application.DoEvents();
                var forms=Desks.Where(f=>f.Name=="PlayerProfile36").ToArray();
                check(forms.Length==1 && (string)forms[0].Tag==id,test+" · one correct profile");
                var pic=Descendants14(forms[0]).OfType<PlayerPortrait>().Single();
                check((string)pic.Tag==id && (pic.Image!=null)==System.IO.File.Exists(Mammoth9.Portrait(id)),test+" · portrait");
                if(test=="nhl")shot(forms[0],"nhl-player");
                forms[0].Close();Application.DoEvents();
            }
            void Pick(ListView list,ListViewItem row,string label)
            {
                row.EnsureVisible();Application.DoEvents();
                ListClick(list,new Point(45,row.Bounds.Top+row.Bounds.Height/2));
                check(row.Selected && Closed(),label+" · first click selects");
                DoubleClickRow(list);
                Profile(RowId42(row.Tag),label);
            }
            var pupil=game.Players.First(p=>p.Team==game.Club && game.Date.Year-p.BirthYear<=23 &&
                !game.Mentoring.Any(x=>x.Student==p.Id) && game.MentorOptions344(p).Count()>1);
            MentorWindow42(pupil);Application.DoEvents();
            var mentors=Desks.Single(f=>f.Name=="Mentors42");
            var candidates=Descendants14(mentors).OfType<ListView>().Single();
            Pick(candidates,candidates.Items[1],"mentor");
            check(candidates.Items[1].Selected && !game.Mentoring.Any(x=>x.Student==pupil.Id),"mentor stays selected, no assignment");
            mentors.Close();
            pages.SelectedTab=squad28;Application.DoEvents();
            Pick(roster,roster.Items[1],"squad");
            pages.SelectedTab=market28;Application.DoEvents();
            var jet=players.Items.Cast<ListViewItem>().First(r=>((Player)r.Tag).Id=="nhl:8482982");
            Pick(players,jet,"market");
            shot(this,"market-player");
            var marketPhoto=marketCard.Controls.OfType<PlayerPortrait>().Single();
            MouseAt(marketPhoto,0x201,new Point(8,8));MouseAt(marketPhoto,0x202,new Point(8,8));
            check(Closed(),"portrait · first click");
            MouseAt(marketPhoto,0x203,new Point(8,8));MouseAt(marketPhoto,0x202,new Point(8,8));
            Profile("nhl:8482982","portrait");
            MarketDesk73();
            Application.DoEvents();
            var leagueMarket=Desks.Last();
            var grid=Descendants14(leagueMarket).OfType<DataGridView>().Single();
            var cell=grid.GetCellDisplayRectangle(0,1,true);
            var point=new Point(cell.Left+12,cell.Top+7);
            MouseAt(grid,0x201,point);MouseAt(grid,0x202,point);
            check(Closed() && grid.CurrentRow.Index==1,"league market · first click");
            MouseAt(grid,0x203,point);MouseAt(grid,0x202,point);
            Profile(RowId42(grid.Rows[1].Tag),"league market");
            leagueMarket.Close();
            var anchor=new LinkLabel{Text=pupil.Name,AutoSize=true};
            BindEntityLinks424(anchor,pupil);
            using(var message=new Form())
            {
                message.Controls.Add(anchor);
                message.Show();Application.DoEvents();
                var pt=new Point(8,anchor.Height/2);
                MouseAt(anchor,0x200,pt);MouseAt(anchor,0x201,pt);MouseAt(anchor,0x202,pt);
                check(Closed(),"name link · first click");
                MouseAt(anchor,0x203,pt);MouseAt(anchor,0x202,pt);
                Profile(pupil.Id,"name link");
            }
            using(var names=new LinkLabel{Text=pupil.Name+" "+((Player)jet.Tag).Name})
            {
                var target=(Player)jet.Tag;
                names.Links.Add(0,pupil.Name.Length,pupil);
                var link=names.Links.Add(pupil.Name.Length+1,target.Name.Length,target);
                BindEntityLinks424(names);
                typeof(LinkLabel).GetMethod("OnLinkClicked",System.Reflection.BindingFlags.Instance|
                    System.Reflection.BindingFlags.NonPublic).Invoke(names,new object[]{new LinkLabelLinkClickedEventArgs(link)});
                check(Closed(),"mixed feed · first click");
                typeof(Control).GetMethod("OnMouseDoubleClick",System.Reflection.BindingFlags.Instance|
                    System.Reflection.BindingFlags.NonPublic).Invoke(names,new object[]{new MouseEventArgs(MouseButtons.Left,2,2,2,0)});
                Profile(target.Id,"mixed feed");
            }
            void Sort(TradeTable424 table)
            {
                var before=table.Picks.Select(i=>RowId42(i.Tag)).ToArray();
                var selected=table.SelectedItems.Cast<ListViewItem>().FirstOrDefault();
                foreach(int col in new[]{1,2,3,4,5,6,0})
                {
                    for(int turn=0;turn<2;turn++)
                    {
                        table.SortColumn(col);Application.DoEvents();
                        var rows=table.Items.Cast<ListViewItem>().ToArray();
                        bool ordered=rows.Skip(1).Select((r,i)=>table.Compare(rows[i],r)<=0).All(x=>x);
                        if(!ordered || table.Descending14!=(turn==1))throw new Exception("column "+col);
                        if(col==1 || col==2)
                        {
                            decimal Amount(ListViewItem r)
                            {
                                string text=r.SubItems[col].Text;
                                if(col==1)return decimal.Parse(text);
                                MarketBand422.Read(text,out var low,out var high);return low;
                            }
                            var values=rows.Select(Amount).ToArray();
                            if(turn==1)Array.Reverse(values);
                            if(col==2 && values.All(v=>v<0) || !values.SequenceEqual(values.OrderBy(v=>v)))
                                throw new Exception("numeric column "+col+" · "+string.Join(",",rows.Select(r=>r.SubItems[col].Text)));
                        }
                    }
                }
                check((selected==null || selected.Selected) && before.SequenceEqual(table.Picks.Select(i=>RowId42(i.Tag))),
                    table.Name+" · both directions, checked IDs, selection and order");
            }
            var rival=game.Players.First(p=>p.Team==1 && !p.InSystem && !p.Relief);
            OpenSwap(rival);Application.DoEvents();
            var package=Desks.Last();
            var give=(TradeTable424)package.Controls.Find("Give42",true).Single();
            var take=(TradeTable424)package.Controls.Find("Take42",true).Single();
            give.Items[1].Checked=true;
            take.Items[1].Checked=true;
            Pick(take,take.Items[0],"trade");
            check(take.Picks.Count()==2 && take.Picks.First().Tag==rival,"open profile without changing package");
            Sort(take);Sort(give);
            give.SortColumn(2);take.SortColumn(1);take.SortColumn(1);
            shot(package,"trade");
            package.Close();
            var lower=game.Players.First(p=>p.Team>=0 && game.Lower7(p.Team) && game.Block73(p,p.Team)==null);
            OfferDesk73(lower);Application.DoEvents();
            var offer=Desks.Last();
            var choices=Descendants14(offer).OfType<ComboBox>().ToArray();
            var swap=choices.Single(cb=>cb.Items[0].ToString()=="Без обмена");
            var sort=choices.Single(cb=>cb.Items[0].ToString()=="По имени");
            swap.SelectedIndex=2;
            string who=swap.Text;
            var fee=Descendants14(offer).OfType<NumericUpDown>().First(n=>n.Maximum==10000);
            fee.Value=121;
            sort.SelectedIndex=1;sort.SelectedIndex=4;
            check(swap.Text==who && fee.Value==121 && Closed(),"VHL quick sort preserves chosen contract and fee");
            Descendants14(offer).OfType<Button>().Single(b=>b.Text=="Обмен пакетом").PerformClick();
            Application.DoEvents();
            var multi=Desks.Last();
            var sides=Descendants14(multi).OfType<TradeTable424>().ToArray();
            check(sides.Length==2,"VHL package");
            foreach(var side in sides){side.Items[1].Checked=true;Sort(side);}
            check(sides.SelectMany(t=>t.Picks).Any(x=>RowId42(x.Tag)==lower.Id),"VHL target retained");
            check(Descendants14(multi).OfType<Label>().Any(l=>l.Text.StartsWith(lower.Name)),"terms show original player after sorting");
            shot(multi,"trade-leagues");
            multi.Close();offer.Close();
            var previous=game;
            try
            {
                game=Career.NewOffice31(NhlRules82.Team("COL"),4204,true);
                OpenTrade82("nhl:8482982");Application.DoEvents();
                var nhl=Desks.Last();
                var home=(TradeTable424)nhl.Controls.Find("Give82",true).Single();
                var away=(TradeTable424)nhl.Controls.Find("Take82",true).Single();
                var chosen=away.SelectedItems.Cast<ListViewItem>().Single();
                check(RowId42(chosen.Tag)=="nhl:8482982","NHL focus");
                Pick(away,chosen,"nhl");
                Sort(away);Sort(home);
                away.SortColumn(1);away.SortColumn(1);home.SortColumn(2);
                shot(nhl,"trade-nhl");
                nhl.Close();
            }
            finally{game=previous;}
        }
    }
}
