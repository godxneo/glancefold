using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;

namespace GlanceFold;

internal sealed class OpenGate
{
    readonly Stopwatch clock=Stopwatch.StartNew();
    readonly Dictionary<string,long> seen=new(Paths.Compare);
    internal bool Begin(string path, Preferences p)
    {
        if(seen.TryGetValue(path,out long time) && (time<0 || (p.Guard && clock.ElapsedMilliseconds-time<p.Seconds*1000))) return false;
        seen[path]=-1;
        return true;
    }
    internal void End(string path,bool sent)
    {
        if(sent) seen[path]=clock.ElapsedMilliseconds;
        else seen.Remove(path);
    }
    internal string Hint(string path)
    {
        if(!seen.TryGetValue(path,out long time))return null;
        return time<0 ? W.Get("opening") : clock.ElapsedMilliseconds-time<1100?W.Get("sent"):null;
    }
    internal bool Tick()
    {
        if(seen.Count==0)return false;
        bool paint=false;
        foreach(var pair in seen.ToArray())
        {
            long age=clock.ElapsedMilliseconds-pair.Value;
            if(pair.Value<0 || age<1500)paint=true;
            else if(age>11000)seen.Remove(pair.Key);
        }
        return paint;
    }
}

internal sealed partial class MainForm
{
    internal Preferences prefs;
    readonly BarButton options=new BarButton("settings");
    readonly OpenGate gate=new OpenGate();
    readonly Timer pulse=new Timer{Interval=100};
    readonly ToolStrip actions=new ToolStrip{GripStyle=ToolStripGripStyle.Hidden,Dock=DockStyle.Right,
        BackColor=Color.White,RenderMode=ToolStripRenderMode.System};
    readonly Dictionary<string,ToolStripButton> buttons=new();
    string normal="",notice="",progress="";
    int noticeTick;
    internal Action<Entry> Launch=entry=>{
        if(!File.Exists(entry.Path) && !Directory.Exists(entry.Path))throw new FileNotFoundException(entry.Path);
        using var process=Process.Start(new ProcessStartInfo(entry.Path){UseShellExecute=true});
    };

    void InitTools()
    {
        prefs=store.ReadPreferences();
        Grid.Quick=prefs.Quick;
        Grid.SetBudget(prefs.CacheMB);
        Grid.Opening=x=>prefs.Feedback ? gate.Hint(x.Path):null;
        Grid.SelectionChanged+=UpdateStatus;
        Grid.Open+=item=>{
            if(Grid.SelectedCount>1)OpenSelected();
            else if(item.Folder)EnterFolder(item);
            else OpenFile(item);
        };
        Grid.DragSelection+=StartDrag;
        InitDrop();
        options.Click+=(_,_)=>{
            // Preview only repaints with the candidate colour; Ui (and
            // ui-prefs.txt) change solely on OK below, and Cancel replays
            // the original colour through the same callback.
            var next=Dialogs.Edit(this,prefs,Ui,out var nextUi,argb=>ApplyBackground(argb),
                packed=>TryApplyHotkey(packed));
            if(next==null)return;
            prefs=next;
            if(nextUi!=null)
            {
                Ui.BookmarkBar=nextUi.BookmarkBar;Ui.LastVisible=nextUi.LastVisible;Ui.Compact=nextUi.Compact;
                Ui.RestoreSession=nextUi.RestoreSession;Ui.BgArgb=nextUi.BgArgb;
                Ui.CloseToTray=nextUi.CloseToTray;Ui.TrayHintShown=nextUi.TrayHintShown;Ui.Hotkey=nextUi.Hotkey;
                ApplyBackground();
                Save("ui-prefs.txt",()=>store.SaveUi(Ui));
                ApplyUi();
            }
            Grid.Quick=next.Quick;
            Grid.SetBudget(next.CacheMB);
            Save("options.txt",()=>store.SavePreferences(next));
            SaveSession();
            Render(Grid.Offset,false,Grid.CapturePosition(),true);
            Grid.Focus();Grid.Invalidate();
        };
        foreach(string key in new[]{"cut","copy","paste","delete","rename","cancel"})
        {
            string cmd=key;
            var b=new ToolStripButton{DisplayStyle=ToolStripItemDisplayStyle.Text,ForeColor=key=="delete"?UI.Accent:UI.Ink,
                Padding=new Padding(UI.Px(5),0,UI.Px(5),0)};
            b.Click+=(_,_)=>{Grid.Focus();Command(cmd);};
            buttons.Add(key,b);actions.Items.Add(b);
        }
        actions.AutoSize=false;
        actions.LayoutStyle=ToolStripLayoutStyle.HorizontalStackWithOverflow;
        actions.Font=headerFont;
        actions.Parent.SizeChanged+=(_,_)=>SizeActions();
        pulse.Tick+=(_,_)=>{
            if(stopped||!Visible)return;
            bool slowChanged=false;
            foreach(var tab in Tabs)
                if((tab.Scanning||tab.Calculating) && !tab.Slow
                    && (uint)(Environment.TickCount-tab.ScanStart)>5000)
                {tab.Slow=true;slowChanged=true;}
            if(slowChanged)Render(Grid.Offset,true,Grid.CapturePosition(),true);
            if(gate.Tick() && prefs.Feedback)Grid.Invalidate();
            if(notice.Length>0 && (uint)(Environment.TickCount-noticeTick)>2200){notice="";UpdateStatus();}
            if(Grid.Cut.Count!=0 && ClipboardVersion()!=cutVersion){Grid.Cut.Clear();Grid.Invalidate();}
        };
        pulse.Start();
        FormClosing+=(_,e)=>{
            if(busy && e.CloseReason==CloseReason.UserClosing)
            {e.Cancel=true;exitRequested=false;Tell(W.Get("busy"));return;}
            SaveSession();
            // Persist interface prefs on the way out too, so a colour or
            // toggle changed this session survives even if an earlier
            // save was missed or overwritten by another copy.
            Save("ui-prefs.txt",()=>store.SaveUi(Ui));
            if(Ui.CloseToTray && !exitRequested && e.CloseReason==CloseReason.UserClosing)
            {e.Cancel=true;HideToTray();}
        };
    }

    void Tell(string message)
    {
        if(stopped)return;
        notice=message;noticeTick=Environment.TickCount;UpdateStatus();
    }
    void SizeActions()
    {
        if(stopped || actions.Parent==null)return;
        int wanted=buttons.Values.Where(b=>b.Available).Sum(b=>b.GetPreferredSize(Size.Empty).Width+b.Margin.Horizontal)+UI.Px(25);
        int w=Math.Max(1,Math.Min(actions.Parent.ClientSize.Width-UI.Px(146),wanted));
        if(actions.Width!=w)actions.Width=w;
    }
    void UpdateStatus()
    {
        if(stopped)return;
        int count=Grid.SelectedCount;
        foreach(var kv in buttons)
        {
            bool available=kv.Key=="cancel" ? busy && job!=null : !busy && count>0;
            if(kv.Value.Available!=available) kv.Value.Available=available;
            kv.Value.Enabled=kv.Key!="rename" || count==1;
        }
        SizeActions();
        actions.Visible=busy ? job!=null : count>0;
        if(busy) Status.Text=progress;
        else if(notice.Length>0) Status.Text=notice;
        else if(count==0)Status.Text=normal;
        else
        {
            var selected=Grid.Chosen;
            string size=selected.All(x=>x.Info!=null && !x.Info.Partial) ?
                "   ·   "+Stats.Format((long)Math.Min((decimal)long.MaxValue,selected.Sum(x=>(decimal)x.Info.Bytes))) : "";
            Status.Text=string.Format(W.Get("picked"),count)+size;
        }
    }

    bool Confirm(string message)=>MessageBox.Show(this,message,Text,MessageBoxButtons.YesNo,
        MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes;
    void Warn(string message)
    {
        if(!stopped) MessageBox.Show(this,message,Text,MessageBoxButtons.OK,MessageBoxIcon.Warning);
    }
    internal async void OpenFile(Entry item)=>await LaunchOne(item);
    async System.Threading.Tasks.Task LaunchOne(Entry item)
    {
        if(stopped || item.Lifetime.IsCancellationRequested)return;
        if(!gate.Begin(item.Path,prefs)){Tell(W.Get("sent"));return;}
        bool sent=false;
        try
        {
            if(item.Kind=="程序" && !Confirm(L10n.S("ConfirmOpen")+Environment.NewLine+item.Path))return;
            if(prefs.Feedback){Grid.Invalidate();Tell(W.Get("opening")+"  "+item.Name);}
            await Desktop.Run(()=>{Launch(item);return true;});
            sent=true;
            if(prefs.Feedback)Tell(W.Get("sent")+"  "+item.Name);
        }
        catch(Exception ex){notice="";UpdateStatus();Warn(L10n.S("OpenFailed")+ex.Message);}
        finally {gate.End(item.Path,sent);if(!stopped)Grid.Invalidate();}
    }

    bool openingGroup;
    async void OpenSelected()
    {
        var set=Grid.Chosen;
        if(set.Length==0)return;
        if(set.Length==1 && set[0].Folder){EnterFolder(set[0]);return;}
        if(set.Any(x=>x.Folder)){Tell(W.Get("one"));return;}
        if(set.Length==1){OpenFile(set[0]);return;}
        if(openingGroup || !Confirm(string.Format(W.Get("many"),set.Length)))return;
        openingGroup=true;
        try
        {
            foreach(var x in set)
            {
                if(stopped || x.Lifetime.IsCancellationRequested || !Grid.IsMarked(x))break;
                await LaunchOne(x);
                await System.Threading.Tasks.Task.Delay(160);
            }
        }
        finally{openingGroup=false;}
    }
    void Preview()
    {
        var entry=Grid.Current;
        if(!prefs.Preview || entry==null || entry.Kind!="图片")return;
        var files=Grid.Items.Where(x=>x.Kind=="图片" && !x.Lifetime.IsCancellationRequested).ToArray();
        if(!files.Contains(entry))return;
        using var viewer=new ImagePreview(files,entry);
        viewer.ShowDialog(this);
        if(!stopped)Grid.Focus();
    }

    // Ctrl+Shift+C / context menu: full path(s), one per line for multi-select.
    internal Action<string> WritePathText = Clipboard.SetText;
    internal void CopyPaths()
    {
        var set=Grid.Chosen;
        if(set.Length==0)return;
        try{WritePathText(string.Join(Environment.NewLine,set.Select(x=>x.Path)));}
        catch(System.Runtime.InteropServices.ExternalException){Tell(L10n.S("CopyPath"));}
    }

    // Right-click on an item shows the native Explorer menu (real shell
    // verbs, extensions and "Open with"); the app's own commands that the
    // shell cannot know about are appended at the bottom. The custom menu
    // remains for empty-area clicks, cross-folder selections (the shell
    // menu needs one parent folder), while a file job is busy, and as a
    // fallback if the shell menu cannot be built.
    void ShowMenu(Entry item,Point point)
    {
        if(busy){Tell(W.Get("busy"));return;}
        if(item==null){ShowCustomMenu(item,point);return;}
        var set=Grid.Chosen;
        if(set.Length==0 || set.Any(x=>x.Lifetime.IsCancellationRequested))return;
        var titles=new List<string>();
        var actions=new List<Action>();
        void Custom(string title,Action run){titles.Add(title);actions.Add(run);}
        if(set.Length==1 && item.Folder)
        {
            Custom(L10n.S("OpenInTab"),OpenSelected);
            Custom(W.Get("into"),()=>Paste(item.Path));
        }
        if(set.Length==1 && item.Kind=="图片" && prefs.Preview)Custom(W.Get("preview"),Preview);
        if(set.Length==1)Custom(W.Get("rename"),()=>Command("rename"));
        Custom(L10n.S("CopyPath"),CopyPaths);
        bool extended=(Control.ModifierKeys&Keys.Shift)!=0;
        var result=ShellMenu.Show(Handle,Grid.PointToScreen(point),
            set.Select(x=>x.Path).ToArray(),titles.ToArray(),extended,
            verb=>{
                // Native verbs must honour the app's own guards: program
                // launch confirmation (open/runas) and delete confirmation.
                if(string.Equals(verb,"delete",StringComparison.OrdinalIgnoreCase))
                    return !prefs.Confirm || Confirm(W.Get("delete")+"   ·   "+set.Length+" ?\n\n"
                        +string.Join("\n",set.Take(5).Select(x=>x.Path))+(set.Length>5?"\n…":""));
                if((string.Equals(verb,"open",StringComparison.OrdinalIgnoreCase)
                    || string.Equals(verb,"runas",StringComparison.OrdinalIgnoreCase))
                    && set.Length==1 && item.Kind=="程序")
                    return Confirm(L10n.S("ConfirmOpen")+Environment.NewLine+item.Path);
                return true;
            });
        if(!result.Shown){ShowCustomMenu(item,point);return;}
        if(stopped)return;
        if(result.Custom>=0)
        {
            if(item.Lifetime.IsCancellationRequested || !set.SequenceEqual(Grid.Chosen))return;
            try{actions[result.Custom]();}catch(Exception ex){Warn(ex.Message);}
            return;
        }
        string verb=result.Verb?.ToLowerInvariant();
        if(verb==null){if(result.Invoked)RefreshAfterShell();return;}
        if(verb=="cut")
        {
            Grid.Cut.Clear();Grid.Cut.UnionWith(set.Select(x=>x.Path));
            cutVersion=ClipboardVersion();Grid.Invalidate();
        }
        else if(verb is not ("open" or "openas" or "openwith" or "edit" or "print"
            or "printto" or "properties" or "explore" or "runas" or "copy"))
            RefreshAfterShell(); // delete/paste/third-party may change the folder
    }

    // Some shell commands finish asynchronously after InvokeCommand
    // returns, so refresh now and once more shortly after.
    void RefreshAfterShell()
    {
        Reload();
        var timer=new Timer{Interval=900};
        timer.Tick+=(_,_)=>{timer.Stop();timer.Dispose();
            if(!stopped && !busy && !trayHidden)Reload();};
        timer.Start();
    }

    void ShowCustomMenu(Entry item,Point point)
    {
        foreach(var old in menu.Items.Cast<ToolStripItem>().ToArray())old.Dispose();
        var set=Grid.Chosen;
        void Add(string title,Action run,string shortcut="",bool enabled=true,bool check=false)
        {
            var entry=new ToolStripMenuItem(title.Replace("&","&&")) {ShortcutKeyDisplayString=shortcut,Enabled=enabled,Checked=check};
            entry.Click+=(_,_)=>{
                if(item!=null && (item.Lifetime.IsCancellationRequested || !set.SequenceEqual(Grid.Chosen)))return;
                try{run();}catch(Exception ex){Warn(ex.Message);}
            };
            menu.Items.Add(entry);
        }
        void Cmd(string key,string keys,bool enable=true)=>Add(W.Get(key),()=>Command(key),keys,enable);
        if(item!=null)
        {
            Add(L10n.S(item.Folder?"OpenInTab":"Open"),OpenSelected,"Enter");
            if(set.Length==1)
            {
                if(item.Folder)Add(L10n.S("OpenExplorer"),()=>OpenFile(item));
                if(item.Kind=="图片" && prefs.Preview)Add(W.Get("preview"),Preview,"Space");
                Add(L10n.S("OpenLocation"),()=>Process.Start(new ProcessStartInfo("explorer.exe","/select,\""+item.Path+"\""){UseShellExecute=true}));
            }
            menu.Items.Add(new ToolStripSeparator());
            Cmd("cut","Ctrl+X");Cmd("copy","Ctrl+C");
            if(item.Folder && set.Length==1)Add(W.Get("into"),()=>Paste(item.Path));
            Cmd("rename","F2",set.Length==1);
            Cmd("delete","Del");
            menu.Items.Add(new ToolStripSeparator());
            Add(L10n.S("CopyPath"),CopyPaths,"Ctrl+Shift+C");
            Cmd("props","Alt+Enter",set.Length==1);
        }
        else
        {
            Cmd("paste","Ctrl+V"); Cmd("new","Ctrl+Shift+N");Cmd("select","Ctrl+A");
            var sort=new ToolStripMenuItem(L10n.S("Sort"));
            for(int i=0;i<Sort.Items.Count;i++)
            {
                int n=i;
                var option=new ToolStripMenuItem(Sort.Items[n].ToString()){Checked=Sort.SelectedIndex==n};
                option.Click+=(_,_)=>Sort.SelectedIndex=n;
                sort.DropDownItems.Add(option);
            }
            menu.Items.Add(sort);Add(L10n.S("Refresh"),Reload,"F5");
        }
        menu.Show(Grid,point);
    }

    internal bool ManageKey(Keys keys, bool repeat)
    {
        if(Search.ContainsFocus || addressEdit.Visible || Sort.DroppedDown || Language.DroppedDown || ViewSize.DroppedDown)return false;
        if(keys==Keys.Enter && Grid.ContainsFocus){if(!repeat)Grid.ActivateSelection();return true;}
        if(keys==Keys.Escape && Grid.Cut.Count!=0 && !busy)
        {
            if(ClipboardVersion()==cutVersion)try{Clipboard.Clear();}catch(System.Runtime.InteropServices.ExternalException){ }
            Grid.Cut.Clear();Grid.Invalidate();return true;
        }
        if(keys==Keys.Escape && Grid.SelectedCount>0)
        {Grid.ClearSelection();return true;}
        string action=keys switch{
            Keys.Control|Keys.C=>"copy",Keys.Control|Keys.X=>"cut",Keys.Control|Keys.V=>"paste",
            Keys.Control|Keys.A=>"select",Keys.Control|Keys.Shift|Keys.N=>"new",Keys.F2=>"rename",
            Keys.Delete=>"delete",Keys.Alt|Keys.Enter=>"props",Keys.Space when Grid.ContainsFocus=>"preview",
            _=>null};
        if(action==null)return false;
        if(!repeat)Command(action);
        return true;
    }
}
