using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Timer = System.Windows.Forms.Timer;

namespace GlanceFold;

internal sealed partial class MainForm : Form
{
    readonly Settings store;
    readonly string start;
    internal readonly List<Tab> Tabs = new();
    internal readonly Tab All = new Tab(null);
    internal Tab Active { get; private set; }
    internal readonly GalleryGrid Grid;
    internal readonly TabStrip Strip;
    internal readonly SearchField searchBar = new SearchField();
    internal HintBox Search => searchBar.Input;
    internal readonly BarCombo Sort = new BarCombo(), Language = new BarCombo(), ViewSize = new BarCombo();
    internal readonly Label Status = new Label(), LocationLabel = new Label { UseMnemonic=false };
    readonly BarButton manage=new BarButton(), add=new BarButton(), back=new BarButton("back"),
        forward=new BarButton("forward"), up=new BarButton("up"), refresh=new BarButton("refresh");
    internal readonly BreadcrumbField addressBar = new BreadcrumbField();
    TextBox addressEdit => addressBar.Input;
    internal readonly CheckBox showHidden = new CheckBox { AutoSize=false, UseMnemonic=false };
    readonly Label sortLabel = Caption(), viewSizeLabel = Caption();
    internal readonly Label languageLabel = Caption();
    internal readonly Panel header = new Panel { BackColor=BarArt.Background, Dock=DockStyle.Fill, Margin=Padding.Empty };
    readonly Label separator = new Label { BackColor=BarArt.Line };
    readonly TableLayoutPanel layout;
    readonly Font headerFont;
    bool arranging;
    static Label Caption() => new Label { ForeColor=UI.Ink,TextAlign=ContentAlignment.MiddleLeft,UseMnemonic=false };
    readonly ToolTip tip = new ToolTip();
    readonly ContextMenuStrip menu = new ContextMenuStrip();
    readonly Timer searchTimer = new Timer { Interval = 180 };
    readonly Timer renderTimer = new Timer { Interval = 120 };
    // Independent limits keep recursive statistics from blocking directory listings.
    readonly SemaphoreSlim readers = new SemaphoreSlim(3), counters = new SemaphoreSlim(2);
    bool syncing, stopped, started, saveBlocked;
    readonly HashSet<string> warnings = new HashSet<string>();
    bool allVisible => Active == All;

    public MainForm(Settings settings, string startFolder, float? testScale = null)
    {
        store = settings;
        start = startFolder;
        Active = All;
        L10n.Load(store.Language);
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
        catch (Exception ex) when (Scanner.IsFileError(ex) || ex is ArgumentException || ex is System.ComponentModel.Win32Exception) { }
        AutoScaleMode = AutoScaleMode.None;
        using (var g = Graphics.FromHwnd(IntPtr.Zero)) UI.Scale = testScale ?? g.DpiX / 96f;
        Font = new Font("Microsoft YaHei UI", 10f);
        ForeColor = UI.Ink;
        BackColor = Color.White;
        StartPosition = FormStartPosition.CenterScreen;
        var screen = Screen.FromPoint(Cursor.Position).WorkingArea;
        MinimumSize = new Size(Math.Min(screen.Width, UI.Px(650)), Math.Min(screen.Height, UI.Px(455)));
        Size = new Size(Math.Min(screen.Width, UI.Px(1280)), Math.Min(screen.Height, UI.Px(820)));
        layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 6, Margin = Padding.Empty, BackColor = Color.White };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, UI.Px(100)));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute,UI.Px(42)));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute,0));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, UI.Px(32)));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, UI.Px(44)));
        headerFont = new Font("Microsoft YaHei UI",UI.Px(14),FontStyle.Bold,GraphicsUnit.Pixel);
        header.Font=headerFont;
        header.ForeColor=UI.Ink;
        header.Controls.AddRange(new Control[]{manage,add,addressBar,Star,languageLabel,Language,back,forward,
            up,refresh,separator,sortLabel,Sort,viewSizeLabel,ViewSize,showHidden,searchBar,options});
        foreach(var combo in new[]{Language,Sort,ViewSize}) combo.ItemHeight=UI.Px(36)-6;
        Scanner.ShowHidden=store.ShowHidden;
        showHidden.Checked=Scanner.ShowHidden;
        addressBar.Edit+=EditAddress;
        addressBar.Navigate+=path=>Visit(Active,path);
        addressEdit.KeyDown+=(_,e)=>
        {
            if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true; GoAddress();}
            else if(e.KeyCode==Keys.Escape){e.SuppressKeyPress=true; EndEditAddress();}
        };
        addressEdit.Leave+=(_,_)=>EndEditAddress();
        foreach (var label in new[] { Status })
        {
            label.UseMnemonic = false;
            label.Margin = new Padding(UI.Px(14), 0, UI.Px(12), 0);
            label.Dock = DockStyle.Fill;
            label.AutoEllipsis = true;
            label.TextAlign = ContentAlignment.MiddleLeft;
            label.ForeColor = UI.Muted;
        }
        Strip = new TabStrip { Dock = DockStyle.Fill, Margin = Padding.Empty };
        Grid = new GalleryGrid { Dock = DockStyle.Fill, Margin = Padding.Empty };
        Grid.SetCardSize(store.CardSize);
        layout.Controls.Add(header,0,0);
        layout.Controls.Add(Library,0,1);
        layout.Controls.Add(Columns,0,2);
        layout.Controls.Add(Grid,0,3);
        var bottom=new Panel {Dock=DockStyle.Fill,Margin=Padding.Empty,BackColor=Color.White,Padding=new Padding(UI.Px(10),0,UI.Px(10),0)};
        bottom.Controls.Add(Status);bottom.Controls.Add(actions);
        layout.Controls.Add(bottom,0,4);
        layout.Controls.Add(Strip,0,5);
        Controls.Add(layout);
        InitLibrary();
        InitTools();
        ApplyLanguage();
        layout.SizeChanged+=(_,_)=>LayoutBars();

        manage.Click += (_, _) => Manage();
        add.Click += (_, _) => AddOne();
        back.Click += (_, _) => Back();
        forward.Click += (_, _) => Forward();
        up.Click += (_, _) => Up();
        refresh.Click += (_, _) => Reload();
        showHidden.CheckedChanged += (_, _) =>
        {
            if (syncing) return;
            Scanner.ShowHidden = showHidden.Checked;
            Save("show-hidden.txt", () => store.SaveShowHidden(showHidden.Checked));
            Active.Position = Grid.CapturePosition();
            foreach (var tab in Tabs) Scan(tab);
            Render(0, true, Active.Position);
        };
        Strip.Add += AddOne;
        Strip.SelectTab += t => Switch(t ?? All);
        Strip.CloseTab += CloseTab;
        Grid.Menu += ShowMenu;
        Search.TextChanged += (_, _) =>
        {
            if (syncing) return;
            Active.Query = Search.Text;
            searchTimer.Stop();
            searchTimer.Start();
        };
        Sort.SelectedIndexChanged += (_, _) =>
        {
            if (syncing || Sort.SelectedIndex < 0) return;
            Active.Sort = Sort.SelectedIndex;
            Render(0);
        };
        ViewSize.SelectedIndexChanged += (_, _) =>
        {
            if (syncing || ViewSize.SelectedIndex < 0) return;
            Grid.SetCardSize(ViewSize.SelectedIndex);
            Save("card-size.txt", () => store.SaveCardSize(Grid.CardSizeIndex));
        };
        Grid.CardSizeChanged += index =>
        {
            syncing = true;
            try { ViewSize.SelectedIndex = index; }
            finally { syncing = false; }
            Save("card-size.txt", () => store.SaveCardSize(index));
        };
        Language.SelectedIndexChanged += (_, _) =>
        {
            if (syncing || Language.SelectedIndex < 0) return;
            bool system = Language.SelectedIndex == 0;
            L10n.Load(system ? null : L10n.Codes[Language.SelectedIndex - 1]);
            ApplyLanguage();
            Save("language.txt", () => store.SaveLanguage(system ? "" : L10n.Lang));
            Render(Grid.Offset, true, Grid.CapturePosition(), true);
        };
        Search.KeyDown+=(_,e)=>{
            if(e.KeyCode==Keys.Enter){searchTimer.Stop();Render(0);e.SuppressKeyPress=true;}
        };
        searchTimer.Tick += (_, _) => { searchTimer.Stop(); Render(0); };
        renderTimer.Tick += (_, _) => { renderTimer.Stop(); Render(Grid.Offset, false, Grid.CapturePosition(), true); };
        AllowDrop = true;
        DragEnter += (_, e) => { if (dragging==null && e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy; };
        DragDrop += (_, e) =>
        {
            if (dragging==null && e.Data.GetData(DataFormats.FileDrop) is string[] files)
                AddPaths(files.Select(p => File.Exists(p) ? Path.GetDirectoryName(p) : p).Where(Directory.Exists));
        };
        Shown += (_, _) => { LayoutBars(); StartSession(); LayoutBars(); };
    }

    // One header and one shared right column. Only width and language changes
    // can request a different row count, never a nested child's layout pass.
    void LayoutBars()
    {
        if(arranging || stopped || layout.ClientSize.Width<UI.Px(480)) return;
        arranging=true;
        header.SuspendLayout();
        try
        {
            int P(int x)=>UI.Px(x);
            int pad=P(12), gap=P(8), start=pad, end=layout.ClientSize.Width-pad;
            int h=Sort.Height, step=h+P(14), margin=P(7);
            int rightW=P(282), split=end-rightW, leftEnd=split-gap;
            int WidthOf(string s)=>BarArt.Width(s,headerFont);
            int ButtonW(BarButton b,int min)=>Math.Max(P(min),WidthOf(b.Text)+P(b.Symbol==""?22:35));
            int Place(Control c,int x,int row,int w)
            {
                c.SetBounds(x,margin+row*step,Math.Max(1,w),h);
                return x+w+gap;
            }
            int languageW=WidthOf(languageLabel.Text)+P(2);
            Place(languageLabel,split,0,languageW);
            Place(Language,split+languageW+gap,0,rightW-languageW-2*gap-h);
            Place(options,end-h,0,h);
            int mw=ButtonW(manage,110),aw=ButtonW(add,110);
            int avail=leftEnd-start-gap;
            if(mw+aw>avail){mw=(int)((long)mw*avail/(mw+aw));aw=avail-mw;}
            int x=Place(manage,start,0,mw);
            x=Place(add,x,0,aw);
            int row=1;
            bool separateAddress=leftEnd-x<P(115)+h;
            int addressX=separateAddress?start:x;
            int addressRow=separateAddress?row++:0;
            Place(addressBar,addressX,addressRow,leftEnd-addressX-h+BarArt.Edge);
            Place(Star,leftEnd-h+BarArt.Edge,addressRow,h-BarArt.Edge);

            var buttons=new[]{back,forward,up,refresh};
            int[] widths=buttons.Select(b=>ButtonW(b,82)).ToArray();
            int navW=widths.Sum()+gap*3;
            int hiddenW=WidthOf(showHidden.Text)+P(34);
            int sl=WidthOf(sortLabel.Text)+P(4),vl=WidthOf(viewSizeLabel.Text)+P(4);
            int sw=Math.Max(P(148),L10n.SortOptions.Max(o=>WidthOf(o.ToString()))+P(36));
            int vw=Math.Max(P(108),L10n.CardSizeOptions.Max(o=>WidthOf(o.ToString()))+P(36));
            int fieldsW=sl+vl+sw+vw+gap*3;
            bool together=navW+P(22)+fieldsW+gap+hiddenW<=leftEnd-start;
            bool hiddenByNav=!together && navW+gap+hiddenW<=end-start;
            int navRow=row;
            x=start;
            for(int i=0;i<buttons.Length;i++) x=Place(buttons[i],x,navRow,widths[i]);
            separator.Visible=together;
            if(together)
            {
                separator.SetBounds(x+P(2),margin+navRow*step+P(4),BarArt.Edge,h-P(8));
                x+=P(14);
            }
            else
            {
                if(hiddenByNav) Place(showHidden,x,row,hiddenW);
                row++; x=start;
            }
            bool extraRow=!together && (separateAddress
                ? !hiddenByNav && fieldsW+gap+hiddenW>end-start
                : !hiddenByNav || leftEnd-x < fieldsW);
            int maxFields=(extraRow||separateAddress)?end:leftEnd;
            if(separateAddress && !hiddenByNav && !extraRow) maxFields-=hiddenW+gap;
            if(together) maxFields-=hiddenW+gap;
            int space=maxFields-x-sl-vl-gap*3;
            if(sw+vw>space){sw=space*55/100;vw=space-sw;}
            x=Place(sortLabel,x,row,sl);
            x=Place(Sort,x,row,sw);
            x=Place(viewSizeLabel,x,row,vl);
            x=Place(ViewSize,x,row,vw);
            if(together || (separateAddress && !hiddenByNav && !extraRow)) Place(showHidden,x,row,hiddenW);
            if(extraRow)
            {
                row++;
                if(!hiddenByNav) Place(showHidden,start,row,hiddenW);
            }
            Place(searchBar,split,separateAddress ? 1 : row,rightW);
            foreach(var c in new[]{Language,Sort,ViewSize})
                c.DropDownWidth=Math.Max(c.Width,c.Items.Cast<object>().Select(v=>WidthOf(v.ToString())+P(40)).DefaultIfEmpty(1).Max());
            int needed=(row+1)*step;
            if(layout.RowStyles[0].Height!=needed)
            {
                layout.RowStyles[0].Height=needed;
                layout.PerformLayout();
            }
        }
        finally { header.ResumeLayout(false);arranging=false; }
    }


    void ApplyLanguage()
    {
        syncing = true;
        Text = L10n.S("Title") + "   ·   1.10.0";
        options.AccessibleName=W.Get("settings");tip.SetToolTip(options,W.Get("settings"));
        foreach(var kv in buttons)kv.Value.Text=kv.Key=="cancel"?L10n.S("Cancel"):W.Get(kv.Key);
        manage.Text = L10n.S("PickFolders"); add.Text = L10n.S("AddFolder");
        back.Text = L10n.S("Back").TrimStart('←',' ');
        forward.Text = L10n.S("Forward");
        up.Text = L10n.S("Up").TrimStart('↑',' ');
        refresh.Text = L10n.S("Refresh");
        tip.SetToolTip(back, L10n.S("Back") + "  (Alt + ←)");
        tip.SetToolTip(forward, L10n.S("Forward") + "  (Alt + →)");
        tip.SetToolTip(up, L10n.S("Up") + "  (Alt + ↑)");
        tip.SetToolTip(refresh, L10n.S("Refresh") + "  (F5)");
        Search.AccessibleName = L10n.S("Search");
        searchBar.ClearButton.AccessibleName = L10n.S("ClearSearch");
        tip.SetToolTip(searchBar.ClearButton, L10n.S("ClearSearch") + "  (Esc)");
        Search.Hint=L10n.S("SearchHint"); Search.Invalidate();
        addressEdit.AccessibleName=L10n.S("Address");
        sortLabel.Text = Sort.AccessibleName = L10n.S("Sort");
        viewSizeLabel.Text = ViewSize.AccessibleName = L10n.S("ViewSize");
        showHidden.Text = showHidden.AccessibleName = L10n.S("ShowHidden");
        tip.SetToolTip(ViewSize, viewSizeLabel.Text + "  (Ctrl + wheel)");
        languageLabel.Text = L10n.S("Language");
        Language.AccessibleName = L10n.S("Language");
        Language.Items.Clear();
        Language.Items.Add(L10n.S("SystemDefault") + " (" + L10n.Names[Array.IndexOf(L10n.Codes, L10n.SystemLang)] + ")");
        Language.Items.AddRange(L10n.Names);
        tip.SetToolTip(Search, "Ctrl + F   /   Esc");
        Sort.Items.Clear(); Sort.Items.AddRange(L10n.SortOptions);
        Sort.Items.Add(W.Get("colType")+" ↓");
        Sort.SelectedIndex = Active.Sort;
        ViewSize.Items.Clear();
        ViewSize.Items.AddRange(L10n.CardSizeOptions);
        ViewSize.SelectedIndex = Grid.CardSizeIndex;
        Language.SelectedIndex = L10n.FollowSystem ? 0 : L10n.Index + 1;
        syncing = false;
        BindLibrary();
        LayoutBars();
    }

    internal void StartSession()
    {
        if (started) return;
        started = true;
        try { Tabs.AddRange(store.ReadFolders().Select(path => new Tab(path))); }
        catch (Exception ex) when (Scanner.IsFileError(ex))
        {
            saveBlocked = true;
            warnings.Add("folders.txt");
            MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        var preferred = Tabs.FirstOrDefault();
        if (start != null)
        {
            preferred = Tabs.FirstOrDefault(t => Paths.Compare.Equals(t.Origin, start));
            if (preferred == null)
            {
                preferred = new Tab(start) { Temporary = true };
                Tabs.Insert(0, preferred);
            }
        }
        Switch(preferred ?? All);
        foreach (var t in Tabs.OrderByDescending(x => x == Active)) Scan(t);
        Render(0, true);
        if (Tabs.Count == 0 && Bookmarks.Count == 0 && !saveBlocked) Manage();
    }

    void Save(string key, Action action)
    {
        try { action(); warnings.Remove(key); }
        catch (Exception ex) when (Scanner.IsFileError(ex))
        {
            warnings.Add(key);
            MessageBox.Show(this, L10n.S("WriteError") + Environment.NewLine + ex.Message, Text,
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    void SaveTabs()
    {
        if (!saveBlocked) Save("folders.txt", () => store.SaveFolders(Tabs));
    }

    void Manage()
    {
        using var dialog = new ManageFoldersDialog(Tabs.Select(t => t.Origin));
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        var result = dialog.Result;
        var ordered = result.Select(p => Tabs.FirstOrDefault(t => Paths.Compare.Equals(p, t.Origin)) ?? new Tab(p)).ToList();
        foreach (var t in Tabs.Except(ordered).ToArray()) Stop(t);
        Tabs.Clear(); Tabs.AddRange(ordered);
        foreach (var t in Tabs) t.Temporary = false;
        SaveTabs();
        Switch(Tabs.Contains(Active) ? Active : Tabs[0]);
        foreach (var tab in Tabs.Where(t => t.Job == null || t.Error != null)) Scan(tab);
        Render(Grid.Offset, true, Grid.CapturePosition(), true);
    }

    void AddOne()
    {
        using var dialog = new FolderBrowserDialog { Description = L10n.S("AddDesc"), ShowNewFolderButton = false };
        if (dialog.ShowDialog(this) == DialogResult.OK) AddPaths(new[]{ dialog.SelectedPath });
    }

    internal void AddPaths(IEnumerable<string> values)
    {
        Tab first = null;
        bool changed = false;
        foreach (var p in values.Select(Paths.Normalize).Where(p => p != null).Distinct(Paths.Compare))
        {
            var t = Tabs.FirstOrDefault(tab => Paths.Compare.Equals(tab.Origin, p));
            if (t == null) { Tabs.Add(t = new Tab(p)); changed = true; }
            if (t.Temporary) { t.Temporary = false; changed = true; }
            if (t.Job == null || t.Error != null) Scan(t);
            first ??= t;
        }
        if (changed) SaveTabs();
        if (first != null) Switch(first);
    }

    internal void Switch(Tab tab, bool restore = false)
    {
        if (tab != All && !Tabs.Contains(tab)) return;
        if(addressEdit.Visible) EndEditAddress();
        searchTimer.Stop();
        bool same = Active == tab;
        if(!same || restore){Grid.ClearSelection();notice="";}
        if (!same && !restore) Active.Position = Grid.CapturePosition();
        Active = tab;
        syncing = true;
        Search.Text = tab.Query;
        Sort.SelectedIndex = tab.Sort;
        syncing = false;
        if (same && !restore)
            Render(Grid.Offset, true, Grid.CapturePosition(), true);
        else
            Render(0, true, tab.Position);
    }

    internal void CloseTab(Tab tab)
    {
        int i = Tabs.IndexOf(tab);
        if (i < 0) return;
        Tabs.RemoveAt(i);
        Stop(tab);
        if (!tab.Temporary) SaveTabs();
        Switch(Active != tab ? Active : Tabs.Count == 0 ? All : Tabs[Math.Min(i, Tabs.Count - 1)]);
    }

    internal void EnterFolder(Entry item)
    {
        if (!item.Folder || item.Lifetime.IsCancellationRequested || !Tabs.Contains(item.Owner)) return;
        Visit(item.Owner, item.Path);
    }

    void Visit(Tab tab, string path)
    {
        // An All search visits the owning tab, so save both views separately.
        Active.Position = Grid.CapturePosition();
        tab.History.Push((new TabState(tab), allVisible ? new TabState(All) : null));
        tab.Forward.Clear();
        tab.Current = path;
        tab.Query = "";
        tab.Position = null;
        Scan(tab);
        Switch(tab, restore: true);
    }

    internal void Back()
    {
        if (!string.IsNullOrEmpty(Search.Text))
        {
            Search.Clear();
            searchTimer.Stop();
            Active.Query = "";
            Render(0, true, Grid.CapturePosition(), true);
            return;
        }
        if (Active.History.Count == 0 && !allVisible) return;
        var owner = Active == All ? Tabs.Where(x => x.History.Count > 0).OrderByDescending(x => x.History.Peek().Owner.Order).FirstOrDefault() : Active;
        if (owner == null) return;
        Active.Position=Grid.CapturePosition();
        owner.Forward.Push((new TabState(owner), allVisible ? new TabState(All) : null));
        var previous = owner.History.Pop();
        previous.Owner.Restore(owner);
        previous.All?.Restore(All);
        Scan(owner);
        Switch(previous.All == null ? owner : All, restore: true);
    }

    internal void Forward()
    {
        var owner = Active == All ? Tabs.Where(x => x.Forward.Count > 0).OrderByDescending(x => x.Forward.Peek().Owner.Order).FirstOrDefault() : Active;
        if (owner == null || owner.Forward.Count == 0) return;
        Active.Position=Grid.CapturePosition();
        owner.History.Push((new TabState(owner), allVisible ? new TabState(All) : null));
        var next = owner.Forward.Pop();
        next.Owner.Restore(owner);
        next.All?.Restore(All);
        Scan(owner);
        Switch(next.All == null ? owner : All, restore: true);
    }

    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        try
        {
            int caption = ColorTranslator.ToWin32(UI.Ink);
            int text = ColorTranslator.ToWin32(Color.White);
            DwmSetWindowAttribute(Handle, 35, ref caption, sizeof(int));
            DwmSetWindowAttribute(Handle, 36, ref text, sizeof(int));
        }
        catch (Exception) { }
    }

    void EditAddress()
    {
        addressEdit.Text=Active.Current??"";
        addressEdit.Visible=true;
        addressBar.Invalidate();
        addressEdit.Focus();
        addressEdit.SelectAll();
    }

    void EndEditAddress()
    {
        if (!addressEdit.Visible) return;
        addressEdit.Visible=false;
        addressBar.Invalidate();
    }

    void GoAddress()
    {
        string path=Paths.Normalize(addressEdit.Text);
        EndEditAddress();
        if(path==null || !Directory.Exists(path)) return;
        if (allVisible)
        {
            var tab=Tabs.FirstOrDefault(t=>Paths.Compare.Equals(t.Current,path));
            if(tab==null)
            {
                tab=new Tab(path){Temporary=true};
                Tabs.Add(tab);
                Scan(tab);
            }
            Switch(tab);
        }
        else if(!Paths.Compare.Equals(path,Active.Current)) Visit(Active,path);
        Grid.Focus();
    }
    void UpdateCrumbs() => addressBar.SetPath(allVisible?null:Active.Current,L10n.S("All"));

    void Up()
    {
        if (allVisible || Paths.Compare.Equals(Active.Current, Active.Origin)) return;
        string parent = Path.GetDirectoryName(Active.Current);
        if (parent != null) Visit(Active, parent);
    }
    internal void Reload()
    {
        searchTimer.Stop();
        Active.Position = Grid.CapturePosition();
        if (allVisible) foreach (var tab in Tabs) Scan(tab);
        else Scan(Active);
        Render(0, true, Active.Position);
    }

    void Stop(Tab tab)
    {
        var previous = tab.Job;
        tab.Job = null;
        previous?.Cancel();
        previous?.Dispose();
        tab.Scanning = tab.Calculating = false;
        tab.Items.Clear();
        Grid.Forget(tab);
    }

    void Scan(Tab tab)
    {
        Stop(tab);
        tab.Error = null; tab.Partial = false; tab.Scanning = true;
        tab.Job = new CancellationTokenSource();
        _ = LoadAsync(tab, tab.Current, tab.Job, tab.Job.Token);
    }

    void RequestRender() { if (!stopped && !renderTimer.Enabled) renderTimer.Start(); }

    async Task LoadAsync(Tab tab, string path, CancellationTokenSource job, CancellationToken token)
    {
        bool Current() => !stopped && tab.Job == job && tab.Current == path && Tabs.Contains(tab);
        void Post(Action update)
        {
            if (token.IsCancellationRequested) return;
            try { BeginInvoke(new Action(() => { if (Current()) { update(); RequestRender(); } })); }
            catch (InvalidOperationException) when (token.IsCancellationRequested || IsDisposed) { }
        }
        try
        {
            var entries = new List<Entry>();
            await readers.WaitAsync(token);
            try
            {
                bool partial = await Task.Run(() => Scanner.Read(tab, path, token, batch =>
                {
                    entries.AddRange(batch);
                    Post(() => { if (tab.Scanning) tab.Items.AddRange(batch); });
                }), token);
                if (!Current()) return;
                tab.Partial = partial;
            }
            finally { readers.Release(); }
            tab.Scanning = false;
            tab.Items.Clear();
            tab.Items.AddRange(entries);
            tab.Calculating = entries.Any(e => e.Folder);
            RequestRender();
            if (!tab.Calculating) return;

            await counters.WaitAsync(token);
            try
            {
                await Task.Run(() =>
                {
                    var updates = new List<(Entry Item, Stats Info)>();
                    var watch = Stopwatch.StartNew();
                    void Flush()
                    {
                        if (updates.Count == 0) return;
                        var batch = updates;
                        updates = new List<(Entry, Stats)>();
                        Post(() =>
                        {
                            foreach (var pair in batch)
                            {
                                pair.Item.Info = pair.Info;
                                if (pair.Info.Partial) tab.Partial = true;
                            }
                        });
                        watch.Restart();
                    }
                    foreach (var item in entries)
                    {
                        token.ThrowIfCancellationRequested();
                        if (!item.Folder) continue;
                        updates.Add((item, Scanner.Measure(item.Path, token)));
                        if (updates.Count >= 64 || watch.ElapsedMilliseconds >= 140) Flush();
                    }
                    Flush();
                }, token);
            }
            finally { counters.Release(); }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception ex)
        {
            if (Current())
            {
                if (tab.Scanning) { tab.Items.Clear(); tab.Error = ex.Message; }
                else tab.Partial = true;
            }
        }
        finally
        {
            if (Current()) { tab.Scanning = tab.Calculating = false; RequestRender(); }
        }
    }

    sealed class NaturalComparer : IComparer<string>
    {
        internal static readonly NaturalComparer Instance = new();
        [DllImport("shlwapi.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        static extern int StrCmpLogicalW(string a, string b);
        public int Compare(string a, string b) => StrCmpLogicalW(a ?? "", b ?? "");
    }

    internal static List<Entry> Ordered(IEnumerable<Entry> source, int mode)
    {
        var names = NaturalComparer.Instance;
        bool Unknown(Entry item) => item.Info == null || item.Info.Partial;
        IOrderedEnumerable<Entry> result = mode switch
        {
            1 => source.OrderByDescending(x => x.Folder).ThenByDescending(x => x.Name, names),
            2 => source.OrderBy(Unknown).ThenByDescending(x => x.Info?.Bytes ?? 0),
            3 => source.OrderBy(Unknown).ThenBy(x => x.Info?.Bytes ?? 0),
            4 => source.OrderByDescending(x => x.Changed),
            5 => source.OrderBy(x => x.Changed),
            6 => source.OrderBy(x => x.DisplayType, names),
            8 => source.OrderByDescending(x => x.DisplayType, names),
            7 => source.OrderByDescending(x => x.Folder).ThenBy(Unknown).ThenByDescending(x => x.Info?.Count ?? 0),
            _ => source.OrderByDescending(x => x.Folder).ThenBy(x => x.Name, names)
        };
        return result.ThenBy(x => x.Name, names).ToList();
    }

    internal void Render(int offset, bool reveal = false, ViewPosition position = null, bool sameView = false)
    {
        if (stopped) return;
        // Direct children can overlap only when two tabs have the same current path.
        int total = 0;
        var combined = allVisible ? new List<Entry>() : null;
        foreach (var group in Tabs.GroupBy(t => t.Current, Paths.Compare))
        {
            if (group.Count() == 1)
            {
                var list = group.First().Items;
                total += list.Count;
                combined?.AddRange(list);
                continue;
            }
            var unique = new HashSet<string>(Paths.Compare);
            foreach (var t in group)
                foreach (var e in t.Items)
                    if (unique.Add(e.Path)) combined?.Add(e);
            total += unique.Count;
        }
        Strip.Bind(Tabs, allVisible ? null : Active, total, reveal);
        var raw = combined ?? Active.Items;
        string q = Active.Query.Trim();
        var display = Ordered(q.Length == 0 ? raw : raw.Where(e => e.Name.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0), Active.Sort);
        var scope = allVisible ? Tabs : new List<Tab>{ Active };
        int failures = scope.Count(t => t.Error != null);
        bool loading = scope.Any(t => t.Scanning);
        bool counting = scope.Any(t => t.Calculating);
        string empty = Tabs.Count == 0 ? L10n.S("PromptPick") :
            loading ? L10n.S("Scanning") : failures > 0 && raw.Count == 0 ? L10n.S("Offline") :
            q.Length > 0 ? L10n.S("NoMatch") : L10n.S("Empty");
        Grid.Bind(display, allVisible, offset, empty, position,
            loading || (counting && (Active.Sort == 2 || Active.Sort == 3 || Active.Sort == 7)), sameView);
        back.Enabled = !string.IsNullOrEmpty(Search.Text) || Active.History.Count != 0 || (allVisible && Tabs.Any(x => x.History.Count != 0));
        forward.Enabled = Active.Forward.Count != 0 || (allVisible && Tabs.Any(x => x.Forward.Count != 0));
        up.Enabled = !allVisible && !Paths.Compare.Equals(Active.Origin, Active.Current);
        refresh.Enabled = Tabs.Count > 0;
        LocationLabel.Text = allVisible ? L10n.S("All") + "   " + string.Join("   |   ", Tabs.Select(t => t.Current)) : Active.Current;
        UpdateCrumbs();
        RefreshLibrary();
        string counts = q.Length == 0 ? string.Format(L10n.S("Status"), raw.Count)+"   ·   "+W.Get(prefs.Quick?"quick":"classic") :
            string.Format(L10n.S("Matches"), display.Count, raw.Count);
        var status = new List<string>();
        if (warnings.Count > 0) status.Add(L10n.S("WriteError"));
        if (failures > 0) status.Add(L10n.S("Offline") + (allVisible ? " (" + failures + ")" : ""));
        if (scope.Any(t => t.Partial)) status.Add(L10n.S("Partial"));
        if (loading) status.Add(L10n.S("Scanning"));
        else if (counting) status.Add(L10n.S("Calculating"));
        if (Tabs.Count > 0 && (failures < scope.Count || raw.Count > 0)) status.Add(counts);
        normal = status.Count == 0 ? empty : string.Join("    ·    ", status);
        UpdateStatus();
        tip.SetToolTip(Status, failures == 0 ? Status.Text : string.Join(Environment.NewLine, scope.Where(t => t.Error != null).Select(t => t.Current + "  " + t.Error)));
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys key)
    {
        if(ManageKey(key,((long)msg.LParam&0x40000000)!=0))return true;
        switch (key)
        {
            case Keys.Escape when addressEdit.Visible: EndEditAddress(); Grid.Focus(); return true;
            case Keys.Enter when addressEdit.Visible: GoAddress(); return true;
            case Keys.Control | Keys.D:
                if(((long)msg.LParam&0x40000000)==0)ToggleBookmark();
                return true;
            case Keys.Control | Keys.D1: SetDetails(false);return true;
            case Keys.Control | Keys.D2: SetDetails(true);return true;
            case Keys.F5: Reload(); return true;
            case Keys.Control | Keys.F: Search.Focus(); Search.SelectAll(); return true;
            case Keys.Alt | Keys.Left: Back(); return true;
            case Keys.Alt | Keys.Right: Forward(); return true;
            case Keys.Control | Keys.L: EditAddress(); return true;
            case Keys.Alt | Keys.Up: Up(); return true;
            case Keys.Escape when !Sort.DroppedDown && !Language.DroppedDown && !ViewSize.DroppedDown: Search.Clear(); return true;
            case Keys.Control | Keys.Tab:
                int next = Tabs.IndexOf(Active) + 1;
                Switch(next < Tabs.Count ? Tabs[next] : All);
                return true;
        }
        return base.ProcessCmdKey(ref msg, key);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && !stopped)
        {
            stopped = true;
            foreach (var t in Tabs) Stop(t);
            pulse.Dispose();
            renderTimer.Dispose(); searchTimer.Dispose();
            bookmarkMenu.Dispose(); menu.Dispose(); tip.Dispose(); headerFont.Dispose(); LocationLabel.Dispose();
        }
        base.Dispose(disposing);
    }
}
