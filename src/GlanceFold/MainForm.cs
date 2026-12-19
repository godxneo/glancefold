using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Timer = System.Windows.Forms.Timer;

namespace GlanceFold;

// WinForms can under-measure the last wrapped row after a language change.
internal sealed class ToolbarPanel : FlowLayoutPanel
{
    protected override void OnLayout(LayoutEventArgs args)
    {
        base.OnLayout(args);
        if (Parent is not TableLayoutPanel table || Controls.Count == 0) return;
        int needed = Controls.Cast<Control>().Max(c => c.Bottom + c.Margin.Bottom) + Padding.Bottom;
        if (table.RowStyles[0].Height == needed) return;
        table.RowStyles[0].Height = needed;
        if (table.IsHandleCreated && !table.Disposing)
            table.BeginInvoke(new Action(() => { if (!table.IsDisposed) table.PerformLayout(); }));
    }
}

internal sealed class MainForm : Form
{
    readonly Settings store;
    readonly string start;
    internal readonly List<Tab> Tabs = new();
    internal readonly Tab All = new Tab(null);
    internal Tab Active { get; private set; }
    internal readonly GalleryGrid Grid;
    internal readonly TabStrip Strip;
    internal readonly TextBox Search = new TextBox();
    internal readonly ComboBox Sort = new ComboBox(), Language = new ComboBox();
    internal readonly Label Status = new Label(), LocationLabel = new Label();
    readonly Button manage, add, back, up, refresh;
    readonly Label searchLabel, sortLabel;
    readonly FlowLayoutPanel toolbar;
    readonly ToolTip tip = new ToolTip();
    readonly ContextMenuStrip menu = new ContextMenuStrip();
    readonly Timer searchTimer = new Timer { Interval = 180 };
    readonly Timer renderTimer = new Timer { Interval = 120 };
    // Independent limits keep recursive statistics from blocking directory listings.
    readonly SemaphoreSlim readers = new SemaphoreSlim(3), counters = new SemaphoreSlim(2);
    bool syncing, stopped, started, saveBlocked;
    readonly HashSet<string> warnings = new HashSet<string>();
    bool allVisible => Active == All;

    public MainForm(Settings settings, string startFolder)
    {
        store = settings;
        start = startFolder;
        Active = All;
        L10n.Load(store.Language);
        AutoScaleMode = AutoScaleMode.None;
        using (var g = Graphics.FromHwnd(IntPtr.Zero)) UI.Scale = g.DpiX / 96f;
        Font = new Font("Microsoft YaHei UI", 10f);
        ForeColor = UI.Ink;
        BackColor = Color.White;
        StartPosition = FormStartPosition.CenterScreen;
        var screen = Screen.FromPoint(Cursor.Position).WorkingArea;
        MinimumSize = new Size(Math.Min(screen.Width, UI.Px(650)), Math.Min(screen.Height, UI.Px(455)));
        Size = new Size(Math.Min(screen.Width, UI.Px(1280)), Math.Min(screen.Height, UI.Px(820)));
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, Margin = Padding.Empty };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, UI.Px(50)));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, UI.Px(29)));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, UI.Px(44)));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, UI.Px(32)));
        toolbar = new ToolbarPanel {
            Dock = DockStyle.Fill, AutoSize = false,
            Padding = new Padding(UI.Px(10), UI.Px(6), UI.Px(8), UI.Px(2)), Margin = Padding.Empty
        };
        manage = UI.Button("", 110); add = UI.Button("", 94);
        back = UI.Button(""); up = UI.Button(""); refresh = UI.Button("");
        searchLabel = UI.Label(""); sortLabel = UI.Label("");
        foreach (var field in new Control[] { Search, Sort, Language })
        {
            field.Width = UI.Px(field == Language ? 122 : 174);
            field.Margin = new Padding(UI.Px(4), UI.Px(6), UI.Px(4), 0);
        }
        Sort.DropDownStyle = Language.DropDownStyle = ComboBoxStyle.DropDownList;
        Language.Items.AddRange(L10n.Names);
        FlowLayoutPanel Group(params Control[] controls)
        {
            var row = new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false, Margin = Padding.Empty };
            row.Controls.AddRange(controls);
            return row;
        }
        toolbar.Controls.AddRange(new Control[]{ manage, add, back, up, refresh, Group(searchLabel, Search), Group(sortLabel, Sort), Language });
        foreach (var label in new[] { LocationLabel, Status })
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
        layout.Controls.Add(toolbar, 0, 0);
        layout.Controls.Add(LocationLabel, 0, 1);
        layout.Controls.Add(Strip, 0, 2);
        layout.Controls.Add(Grid, 0, 3);
        layout.Controls.Add(Status, 0, 4);
        Controls.Add(layout);
        ApplyLanguage();

        manage.Click += (_, _) => Manage();
        add.Click += (_, _) => AddOne();
        back.Click += (_, _) => Back();
        up.Click += (_, _) => Up();
        refresh.Click += (_, _) => Reload();
        Strip.Add += AddOne;
        Strip.SelectTab += t => Switch(t ?? All);
        Strip.CloseTab += CloseTab;
        Grid.Open += item => { if (item.Folder) EnterFolder(item); else OpenFile(item); };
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
        Language.SelectedIndexChanged += (_, _) =>
        {
            if (syncing || Language.SelectedIndex < 0) return;
            L10n.Lang = L10n.Codes[Language.SelectedIndex];
            ApplyLanguage();
            Save("language.txt", () => store.SaveLanguage(L10n.Lang));
            Render(Grid.Offset, true);
        };
        searchTimer.Tick += (_, _) => { searchTimer.Stop(); Render(0); };
        renderTimer.Tick += (_, _) => { renderTimer.Stop(); Render(Grid.Offset); };
        AllowDrop = true;
        DragEnter += (_, e) => { if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy; };
        DragDrop += (_, e) =>
        {
            if (e.Data.GetData(DataFormats.FileDrop) is string[] files)
                AddPaths(files.Select(p => File.Exists(p) ? Path.GetDirectoryName(p) : p).Where(Directory.Exists));
        };
        Shown += (_, _) => StartSession();
    }

    void ApplyLanguage()
    {
        syncing = true;
        Text = L10n.S("Title") + "   ·   1.7";
        manage.Text = L10n.S("PickFolders"); add.Text = L10n.S("AddFolder");
        back.Text = L10n.S("Back"); up.Text = L10n.S("Up"); refresh.Text = L10n.S("Refresh");
        searchLabel.Text = Search.AccessibleName = L10n.S("Search");
        sortLabel.Text = Sort.AccessibleName = L10n.S("Sort");
        Language.AccessibleName = L10n.Names[L10n.Index];
        tip.SetToolTip(refresh, refresh.Text + "  (F5)");
        tip.SetToolTip(back, back.Text + "  (Alt + ←)");
        tip.SetToolTip(Search, "Ctrl + F   /   Esc");
        Sort.Items.Clear(); Sort.Items.AddRange(L10n.SortOptions);
        Sort.SelectedIndex = Active.Sort;
        Sort.DropDownWidth = Math.Max(Sort.Width, L10n.SortOptions.Max(x => TextRenderer.MeasureText(x.ToString(), Font).Width) + UI.Px(32));
        Language.SelectedIndex = L10n.Index;
        syncing = false;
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
        if (Tabs.Count == 0 && !saveBlocked) Manage();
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
        Render(Grid.Offset, true);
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

    internal void Switch(Tab tab)
    {
        if (tab != All && !Tabs.Contains(tab)) return;
        searchTimer.Stop();
        if (tab != Active) Active.Scroll = Grid.Offset;
        else if (tab.Items.Count > 0 || tab == All) tab.Scroll = Grid.Offset;
        Active = tab;
        syncing = true;
        Search.Text = tab.Query;
        Sort.SelectedIndex = tab.Sort;
        syncing = false;
        Render(tab.Scroll, true);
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
        Visit(item.Owner, item.Path, true);
    }

    void Visit(Tab tab, string path, bool keepHistory)
    {
        if (keepHistory) tab.History.Push(tab.Current);
        tab.Current = path;
        tab.Query = "";
        tab.Scroll = 0;
        Scan(tab);
        Switch(tab);
    }
    internal void Back()
    {
        if (!allVisible && Active.History.Count > 0) Visit(Active, Active.History.Pop(), false);
    }
    void Up()
    {
        if (allVisible || Paths.Compare.Equals(Active.Current, Active.Origin)) return;
        string parent = Path.GetDirectoryName(Active.Current);
        if (parent != null) Visit(Active, parent, true);
    }
    internal void Reload()
    {
        if (allVisible) foreach (var tab in Tabs) Scan(tab);
        else Scan(Active);
        Render(0, true);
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

    internal static List<Entry> Ordered(IEnumerable<Entry> source, int mode)
    {
        var names = StringComparer.CurrentCultureIgnoreCase;
        bool Unknown(Entry item) => item.Info == null || item.Info.Partial;
        IOrderedEnumerable<Entry> result = mode switch
        {
            1 => source.OrderByDescending(x => x.Folder).ThenByDescending(x => x.Name, names),
            2 => source.OrderBy(Unknown).ThenByDescending(x => x.Info?.Bytes ?? 0),
            3 => source.OrderBy(Unknown).ThenBy(x => x.Info?.Bytes ?? 0),
            4 => source.OrderByDescending(x => x.Changed),
            5 => source.OrderBy(x => x.Changed),
            6 => source.OrderBy(x => L10n.Kind(x.Kind), names),
            7 => source.OrderByDescending(x => x.Folder).ThenBy(Unknown).ThenByDescending(x => x.Info?.Count ?? 0),
            _ => source.OrderByDescending(x => x.Folder).ThenBy(x => x.Name, names)
        };
        return result.ThenBy(x => x.Name, names).ToList();
    }

    internal void Render(int offset, bool reveal = false)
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
        Grid.Bind(display, allVisible, offset, empty);
        back.Enabled = Active.History.Count != 0;
        up.Enabled = !allVisible && !Paths.Compare.Equals(Active.Origin, Active.Current);
        refresh.Enabled = Tabs.Count > 0;
        LocationLabel.Text = allVisible ? L10n.S("All") + "   " + string.Join("   |   ", Tabs.Select(t => t.Current)) : Active.Current;
        tip.SetToolTip(LocationLabel, LocationLabel.Text);
        string counts = q.Length == 0 ? string.Format(L10n.S("Status"), raw.Count) :
            string.Format(L10n.S("Matches"), display.Count, raw.Count);
        var status = new List<string>();
        if (warnings.Count > 0) status.Add(L10n.S("WriteError"));
        if (failures > 0) status.Add(L10n.S("Offline") + (allVisible ? " (" + failures + ")" : ""));
        if (scope.Any(t => t.Partial)) status.Add(L10n.S("Partial"));
        if (loading) status.Add(L10n.S("Scanning"));
        else if (counting) status.Add(L10n.S("Calculating"));
        if (Tabs.Count > 0 && (failures < scope.Count || raw.Count > 0)) status.Add(counts);
        Status.Text = status.Count == 0 ? empty : string.Join("    ·    ", status);
        tip.SetToolTip(Status, failures == 0 ? Status.Text : string.Join(Environment.NewLine, scope.Where(t => t.Error != null).Select(t => t.Current + "  " + t.Error)));
    }

    void ShowMenu(Entry item, Point point)
    {
        foreach (var old in menu.Items.Cast<ToolStripItem>().ToArray()) old.Dispose();
        void ActionItem(string key, Action action) =>
            menu.Items.Add(L10n.S(key), null, (_, _) => { if (!item.Lifetime.IsCancellationRequested) action(); });
        if (item.Folder) ActionItem("OpenInTab", () => EnterFolder(item));
        ActionItem(item.Folder ? "OpenExplorer" : "Open", () => OpenFile(item));
        ActionItem("OpenLocation", () => TryOpen(() =>
            Process.Start(new ProcessStartInfo("explorer.exe", "/select,\"" + item.Path + "\"") { UseShellExecute = true })));
        ActionItem("CopyPath", () => TryOpen(() => Clipboard.SetText(item.Path)));
        menu.Show(Grid, point);
    }

    void TryOpen(Action run)
    {
        try { run(); }
        catch (Exception ex) { MessageBox.Show(this, L10n.S("OpenFailed") + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }

    void OpenFile(Entry item)
    {
        if (item.Lifetime.IsCancellationRequested) return;
        if (item.Kind == "程序" && MessageBox.Show(this, L10n.S("ConfirmOpen") + Environment.NewLine + item.Path,
            Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
        TryOpen(() => Process.Start(new ProcessStartInfo(item.Path) { UseShellExecute = true }));
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys key)
    {
        switch (key)
        {
            case Keys.F5: Reload(); return true;
            case Keys.Control | Keys.F: Search.Focus(); Search.SelectAll(); return true;
            case Keys.Alt | Keys.Left: Back(); return true;
            case Keys.Alt | Keys.Up: Up(); return true;
            case Keys.Escape when !Sort.DroppedDown && !Language.DroppedDown: Search.Clear(); return true;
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
            renderTimer.Dispose(); searchTimer.Dispose();
            menu.Dispose(); tip.Dispose();
        }
        base.Dispose(disposing);
    }
}
