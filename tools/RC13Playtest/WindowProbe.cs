// Compile as a separate desktop executable next to an unpacked copy of RC12.
// The script accepts only UI actions against this process. No desktop input.
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Drawing;
using System.Windows.Forms;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Collections.Generic;
[assembly:AssemblyInformationalVersion("0.42.0-rc12-integration")]

internal static class WindowProbe {
    delegate bool Visitor(IntPtr w,IntPtr data);
    [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] static extern bool EnumThreadWindows(uint id,Visitor callback,IntPtr data);
    [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr w,Visitor callback,IntPtr data);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr w,StringBuilder s,int n);
    [DllImport("user32.dll")] static extern int GetClassName(IntPtr w,StringBuilder s,int n);
    [DllImport("user32.dll")] static extern IntPtr GetDlgItem(IntPtr w,int id);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr w);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr w,int msg,IntPtr a,IntPtr b);
    [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr w,IntPtr dc,int flags);
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr w,int msg,IntPtr a,IntPtr b);
    static string root;
    static Form focus;

    static Queue<string> queue=new Queue<string>();
    static System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer();
    static BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    static List<Control> controls;
    static void Log(object value) {
        File.AppendAllText(Path.Combine(root,"ui.log"),value+Environment.NewLine,new UTF8Encoding(false));
    }
    static string TextOf(IntPtr w) {var s=new StringBuilder(2048); GetWindowText(w,s,2048);return s.ToString();}
    static IntPtr Dialog() {
        var found=IntPtr.Zero;
        EnumThreadWindows(GetCurrentThreadId(),(w,d)=>{
            var s=new StringBuilder(100);GetClassName(w,s,100);
            if(s.ToString()=="#32770" && IsWindowVisible(w)) {found=w;return false;}
            return true;
        },IntPtr.Zero);
        return found;
    }
    static IEnumerable<Control> Walk(Control c){
        if(!c.Visible)return new Control[0];
        return new[]{c}.Concat(c.Controls.Cast<Control>().SelectMany(Walk));
    }
    static string Join(IEnumerable<string> a){return String.Join(" | ",a);}
    static string Short(string s,int n=160){s=s.Replace("\r","").Replace("\n","⁄");return s.Length>n?s.Substring(0,n)+"…":s;}
    static string Row(Control c,int i){
        var l=c as ListView;
        if(l!=null)return Join(l.Items[i].SubItems.Cast<ListViewItem.ListViewSubItem>().Select(s=>s.Text));
        var g=c as DataGridView;
        if(g!=null)return Join(g.Rows[i].Cells.Cast<DataGridViewCell>().Where(a=>a.Visible).Select(a=>Convert.ToString(a.FormattedValue)));
        var b=c as ComboBox;if(b!=null)return b.GetItemText(b.Items[i]);
        var t=(ListBox)c;return t.GetItemText(t.Items[i]);
    }
    static int Count(Control c){
        if(c is ListView)return ((ListView)c).Items.Count;
        if(c is DataGridView)return ((DataGridView)c).Rows.Count;
        if(c is ComboBox)return ((ComboBox)c).Items.Count;
        if(c is ListBox)return ((ListBox)c).Items.Count;
        return -1;
    }
    static void Dump(){
        foreach(var c in controls){
            if(c is Panel && c.Text=="" && c.GetType().Namespace=="System.Windows.Forms")continue;
            string info=Short(c.Text);
            var t=c as TabControl;
            if(t!=null)info=t.SelectedIndex+"="+Join(t.TabPages.Cast<TabPage>().Select(x=>x.Text));
            var l=c as ListView;
            if(l!=null)info=String.Join(",",l.SelectedIndices.Cast<int>())+"="+Join(l.Columns.Cast<ColumnHeader>().Select(x=>x.Text));
            var g=c as DataGridView;
            if(g!=null)info=(g.CurrentCell==null?"-":g.CurrentCell.RowIndex.ToString())+"="+Join(g.Columns.Cast<DataGridViewColumn>().Where(x=>x.Visible).Select(x=>x.HeaderText));
            if(c is CheckBox)info=((CheckBox)c).Checked+" "+info;
            int n=Count(c);
            if(n>=0)info+=" ["+n+"]";
            Log(controls.IndexOf(c)+(c.Enabled?":":"!")+c.GetType().Name+" "+info+(c.Focused?" *":""));
        }
    }
    static void Capture(string name){
        if(name.Any(x=>!char.IsLetterOrDigit(x) && x!='-' && x!='_'))throw new Exception("Name");
        using(var b=new Bitmap(focus.Width,focus.Height)){
            using(var g=Graphics.FromImage(b)){
                var h=g.GetHdc();bool ok=PrintWindow(focus.Handle,h,2);g.ReleaseHdc(h);
                if(!ok)throw new Exception("PrintWindow");
            }
            b.Save(Path.Combine(root,"shots",name+".png"),System.Drawing.Imaging.ImageFormat.Png);
        }
    }
    static void Select(Control c,int i){
        if(i<0||i>=Count(c))throw new Exception("Missing row");
        Log("Row "+i+" "+Short(Row(c,i),300)); c.Focus();
        if(c is ComboBox)((ComboBox)c).SelectedIndex=i;
        if(c is ListBox)((ListBox)c).SelectedIndex=i;
        var l=c as ListView;
        if(l!=null){l.SelectedIndices.Clear();l.Items[i].Selected=true;l.Items[i].Focused=true;l.EnsureVisible(i);}
        var g=c as DataGridView;
        if(g!=null){g.ClearSelection();g.CurrentCell=g.Rows[i].Cells.Cast<DataGridViewCell>().First(x=>x.Visible);g.Rows[i].Selected=true;}
    }
    static void Run(string action){
        var v=action.Split(new[]{' '},3);
        Log("> "+action);
        var popup=Dialog();
        if(popup!=IntPtr.Zero){
            Log("Dialog "+TextOf(popup));
            EnumChildWindows(popup,(w,d)=>{Log(TextOf(w));return true;},IntPtr.Zero);
            if(v[0]=="answer"){
                var button=GetDlgItem(popup,int.Parse(v[1]));
                if(button==IntPtr.Zero)throw new Exception("No button");
                PostMessage(button,0xf5,IntPtr.Zero,IntPtr.Zero);
            }else queue.Clear();
            return;
        }
        var forms=Application.OpenForms.Cast<Form>().Where(f=>f.Visible).ToList();
        if(v[0]=="forms"){
            foreach(var f in forms)Log(forms.IndexOf(f)+" "+f.GetType().Name+" "+f.Text+" "+f.Size+" "+f.Enabled);
            return;
        }
        if(v[0]=="use"){focus=forms[int.Parse(v[1])];return;}
        if(focus==null||!forms.Contains(focus)||!focus.Enabled)focus=forms.LastOrDefault(x=>x.Enabled)??forms.Last();
        if(v[0]=="last")focus=forms.Last();
        controls=Walk(focus).ToList();
        switch(v[0]){
            case "last":case "dump":Dump();return;
            case "shot":Capture(v[1]);return;
            case "close":focus.Close();focus=null;return;
            case "size":focus.WindowState=FormWindowState.Normal;focus.Size=new Size(int.Parse(v[1]),int.Parse(v[2]));Log(focus.Size);return;
            case "wait": timer.Interval=int.Parse(v[1]);return;
            case "menu":case "choose":
                var menu=Application.OpenForms.Cast<Form>().SelectMany(Walk).Select(c=>c.ContextMenuStrip).FirstOrDefault(m=>m!=null&&m.Visible);
                if(menu==null)menu=activeMenu;
                if(menu==null||!menu.Visible)throw new Exception("No menu");
                foreach(ToolStripItem item in menu.Items){Log(menu.Items.IndexOf(item)+" "+item.Enabled+" "+item.Text+" "+item.ToolTipText);var parent=item as ToolStripMenuItem;if(parent!=null)foreach(ToolStripItem entry in parent.DropDownItems)Log("  "+entry.Enabled+" "+entry.Text+" "+entry.ToolTipText);}
                if(v[0]=="choose"){var item=menu.Items[int.Parse(v[1])];menu.Close();if(item.Enabled)item.PerformClick();}
                return;
        }
        Control c=controls[int.Parse(v[1])];
        if(!c.Enabled && v[0]!="text")throw new Exception("Disabled "+c.Text);
        string arg=v.Length==3?v[2]:"";
        switch(v[0]){
            case "click":
                Log(c.Text);
                if(c is Button)((Button)c).PerformClick();
                else c.GetType().GetMethod("OnClick",flags).Invoke(c,new object[]{EventArgs.Empty});
                break;
            case "tab":((TabControl)c).SelectedIndex=int.Parse(arg);break;
            case "row":Select(c,int.Parse(arg));break;
            case "find":Select(c,Enumerable.Range(0,Count(c)).First(i=>Row(c,i).IndexOf(arg,StringComparison.OrdinalIgnoreCase)>=0));break;
            case "rows":
                for(int i=0;i<Count(c);i++)if(arg==""||Row(c,i).IndexOf(arg,StringComparison.OrdinalIgnoreCase)>=0)Log(i+" "+Short(Row(c,i),500));
                break;
            case "text":Log(c.Text);break;
            case "horizontal":SendMessage(((ListView)c).Handle,0x1014,(IntPtr)int.Parse(arg),IntPtr.Zero);break;
            case "links":case "link":
                var label=(LinkLabel)c;
                foreach(LinkLabel.Link link in label.Links)Log("link "+label.Links.IndexOf(link)+" "+label.Text.Substring(link.Start,link.Length));
                if(v[0]=="link")typeof(LinkLabel).GetMethod("OnLinkClicked",flags).Invoke(c,new object[]{new LinkLabelLinkClickedEventArgs(label.Links[int.Parse(arg)])});break;
            case "mouse":
                var grid=(DataGridView)c;var box=grid.GetCellDisplayRectangle(0,int.Parse(arg),false);
                if(box.Y<0||box.Height==0)throw new Exception("Offscreen");
                var point=(IntPtr)(((box.Top+box.Height/2)<<16)+box.Left+15);
                SendMessage(grid.Handle,0x201,(IntPtr)1,point);
                SendMessage(grid.Handle,0x202,IntPtr.Zero,point);break;
            case "tips":foreach(ListViewItem item in ((ListView)c).SelectedItems)Log("tip "+item.ToolTipText);break;

            case "scroll":var panel=(ScrollableControl)c;panel.AutoScrollPosition=new Point(0,int.Parse(arg));Log(panel.AutoScrollPosition);break;
            case "column":var lw=(ListView)c;Log(Join(lw.Items.Cast<ListViewItem>().Take(30).Select(i=>i.SubItems[int.Parse(arg)].Text)));break;
            case "key":typeof(Control).GetMethod("OnKeyDown",flags).Invoke(c,new object[]{new KeyEventArgs((Keys)Enum.Parse(typeof(Keys),arg))});break;
            case "input":if(c is NumericUpDown)((NumericUpDown)c).Value=decimal.Parse(arg);else ((TextBoxBase)c).Text=arg;break;
            case "open":c.GetType().GetMethod("OnDoubleClick",flags).Invoke(c,new object[]{EventArgs.Empty});break;
            case "sort":typeof(ListView).GetMethod("OnColumnClick",flags).Invoke(c,new object[]{new ColumnClickEventArgs(int.Parse(arg))});break;
            case "left":case "right":
                var list=(ListView)c;
                var r=list.SelectedItems[0].Bounds;var xy=new Point(110,r.Y+r.Height/2);
                var evt=new MouseEventArgs(v[0]=="left"?MouseButtons.Left:MouseButtons.Right,1,xy.X,xy.Y,0);
                foreach(var op in new[]{"OnMouseUp"})
                    typeof(ListView).GetMethod(op,flags).Invoke(list,new object[]{evt});
                var o=Application.OpenForms.Cast<Form>().First(f=>f.GetType().Name=="Office"); activeMenu=(ContextMenuStrip)o.GetType().GetField("currentActions42",flags).GetValue(o);
                if(activeMenu!=null)Log("Menu "+activeMenu.Visible);
                break;
            default:throw new Exception("Unknown action");
        }
    }
    static ContextMenuStrip activeMenu;
    static void Tick(object sender,EventArgs e){
        timer.Interval=150;
        try{
            if(queue.Count==0){
                string file=Path.Combine(root,"actions.txt");
                if(!File.Exists(file))return;
                var lines=File.ReadAllLines(file);File.Delete(file);
                foreach(var s in lines)if(s.Length>0)queue.Enqueue(s);
            }
            if(queue.Count>0)Run(queue.Dequeue());
        }catch(Exception ex){queue.Clear();Log(ex.ToString());}
    }
    [STAThread] static void Main(string[] args){
        root=Path.GetFullPath(args[0]);
        if(!File.Exists(Path.Combine(root,"RC13-TEST-ONLY")))throw new InvalidOperationException("Missing RC13-TEST-ONLY marker");
        Directory.CreateDirectory(Path.Combine(root,"shots"));
        string profile=Path.Combine(root,"profile");
        Directory.CreateDirectory(profile);
        Environment.SetEnvironmentVariable("HOCKEY_HOME",profile);
        Environment.SetEnvironmentVariable("HOCKEY_FINANCE_RC10",null);
        Environment.SetEnvironmentVariable("HOCKEY_OPENING31",null);
        Environment.SetEnvironmentVariable("LOCALAPPDATA",profile);
        Application.ThreadException+=(s,e)=>Log(e.Exception);
        var path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"HockeyOffice.exe");
        using(var hash=System.Security.Cryptography.SHA256.Create())
            if(BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(path))).Replace("-","").ToLowerInvariant()!="12be492605e47d6ce5d8fbffed88ba377c5997d7bc0cf07efd81cbf1b1783ccd")throw new InvalidDataException("Expected RC12");
        var asm=Assembly.LoadFrom(path);
        timer.Interval=300;timer.Tick+=Tick;Application.Idle+=(s,e)=>{if(!timer.Enabled)timer.Start();};
        try{asm.EntryPoint.Invoke(null,new object[]{new string[0]});}catch(Exception e){Log(e);}
        Log("Closed");
    }
}
