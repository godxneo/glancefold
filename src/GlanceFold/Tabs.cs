using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace GlanceFold;

internal sealed class TabStrip : Control
{
    sealed class Cell
    {
        public Tab Tab;
        public Rectangle Bounds;
        public string Text;
        public Rectangle Close => new Rectangle(Bounds.Right - UI.Px(27), Bounds.Y, UI.Px(26), Bounds.Height);
    }
    readonly ToolTip tip = new ToolTip();
    readonly List<Cell> cells = new();
    Tab active;
    string lastTip;
    int offset, extent;
    bool overflow;
    public event Action<Tab> SelectTab, CloseTab;
    public event Action Add;
    public event Action<Tab,Point> ColorRequested;
    internal Func<string,Color?> ColorOf;
    internal Func<string,string> AliasOf;
    int Arrow => UI.Px(33);
    int Pad => UI.Px(10);
    int Start => Pad + (overflow ? Arrow : 0);
    int Span => Math.Max(1, Width - Start - Pad - Arrow - (overflow ? Arrow : 0));
    internal int Offset => offset;
    internal int MaxOffset => Math.Max(0, extent - Span);

    public TabStrip()
    {
        Height = UI.Px(44);
        DoubleBuffered = true;
        BackColor = Color.White;
        Cursor = Cursors.Hand;
        SetStyle(ControlStyles.ResizeRedraw, true);
    }

    public void Bind(List<Tab> tabs, Tab current, int total, bool reveal)
    {
        cells.Clear();
        active = current;
        extent = 0;
        AddCell(null, L10n.S("All") + " (" + total + ")");
        var duplicates = new HashSet<string>(tabs.GroupBy(t => Paths.Leaf(t.Origin), Paths.Compare)
            .Where(g => g.Count() > 1).Select(g => g.Key), Paths.Compare);
        foreach (var t in tabs)
        {
            string alias = AliasOf?.Invoke(t.Origin);
            string text = alias ?? Paths.Leaf(t.Origin);
            if (alias == null && duplicates.Contains(text))
            {
                string parent = System.IO.Path.GetDirectoryName(t.Origin);
                if (!string.IsNullOrEmpty(parent)) text = Paths.Leaf(parent) + "\\" + text;
            }
            if (!Paths.Compare.Equals(t.Origin, t.Current)) text += " › " + Paths.Leaf(t.Current);
            if (t.Temporary) text = L10n.S("Temp") + " · " + text;
            text += t.Error != null ? "  !" : t.Scanning ? "  …" : " (" + t.Items.Count + ")";
            AddCell(t, text);
        }
        Fit(reveal);
    }

    void AddCell(Tab tab, string text)
    {
        int width = Math.Min(UI.Px(260), TextRenderer.MeasureText(text, Font).Width + UI.Px(tab == null ? 22 : 66));
        cells.Add(new Cell { Text = text, Tab = tab, Bounds = new Rectangle(extent, UI.Px(5), width, Height - UI.Px(10)) });
        extent += width + UI.Px(5);
    }

    void Fit(bool reveal)
    {
        overflow = extent > Width - 2 * Pad - Arrow;
        var current = cells?.FirstOrDefault(c => c.Tab == active);
        if (reveal && current != null)
        {
            var rect = current.Bounds;
            if (rect.Right > offset + Span) offset = rect.Right - Span;
            if (rect.Left < offset) offset = rect.Left;
        }
        ScrollBy(0);
    }
    internal void ScrollBy(int amount)
    {
        offset = Math.Max(0, Math.Min(MaxOffset, offset + amount));
        Invalidate();
    }
    protected override void OnResize(EventArgs e) { base.OnResize(e); Fit(true); }
    protected override void OnMouseWheel(MouseEventArgs e) { base.OnMouseWheel(e); ScrollBy(-Math.Sign(e.Delta) * UI.Px(80)); }
    internal Tab Target(int x,int y)=>Hit(PointToClient(new Point(x,y)))?.Tab;
    Cell Hit(Point p) => p.X < Start || p.X >= Start + Span ? null :
        cells.FirstOrDefault(c => c.Bounds.Contains(p.X - Start + offset, p.Y));
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var tab = Hit(e.Location)?.Tab;
        var text = tab == null ? null : tab.Current + (tab.Error == null ? "" : Environment.NewLine + tab.Error);
        if (text != lastTip) { tip.SetToolTip(this, text); lastTip = text; }
    }
    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (e.Button == MouseButtons.Right)
        {
            var hit = Hit(e.Location);
            if (hit?.Tab != null) ColorRequested?.Invoke(hit.Tab, PointToScreen(e.Location));
            return;
        }
        if (e.Button != MouseButtons.Left) return;
        if (e.X >= Width - Pad - Arrow) { Add?.Invoke(); return; }
        if (overflow && e.X < Start) { ScrollBy(-Span / 2); return; }
        if (overflow && e.X >= Start + Span) { ScrollBy(Span / 2); return; }
        var cell = Hit(e.Location);
        if (cell == null) return;
        if (cell.Tab != null && cell.Close.Contains(e.X - Start + offset, e.Y)) CloseTab?.Invoke(cell.Tab);
        else SelectTab?.Invoke(cell.Tab);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var saved = g.Save();
        g.SetClip(new Rectangle(Start, 0, Span, Height));
        using var orange = new SolidBrush(UI.Accent);
        using var normal = new SolidBrush(UI.Background);
        foreach (var cell in cells)
        {
            var r = cell.Bounds;
            r.Offset(Start - offset, 0);
            if (r.Right <= Start || r.Left >= Start + Span) continue;
            bool selected = cell.Tab == active;
            var accent = cell.Tab == null ? null : ColorOf?.Invoke(cell.Tab.Origin);
            var color = selected && accent == null ? Color.White : UI.Ink;
            using var tint = accent == null ? null
                : new SolidBrush(TabColors.Tint(accent.Value, selected ? 0.30 : 0.14));
            g.FillRectangle(tint ?? (selected ? orange : normal), r);
            using var borderPen = new Pen(accent ?? UI.Background);
            g.DrawRectangle(borderPen, r.X, r.Y, r.Width - 1, r.Height - 1);
            if (selected && accent != null)
                g.FillRectangle(orange, r.X, r.Bottom - UI.Px(3), r.Width, UI.Px(3));
            if (accent != null)
            {
                using var dot = new SolidBrush(accent.Value);
                int d = UI.Px(10);
                g.FillRectangle(dot, r.X + UI.Px(8), r.Y + (r.Height - d) / 2, d, d);
                r.X += UI.Px(16); r.Width -= UI.Px(16);
            }
            if (cell.Tab != null)
            {
                var close = cell.Close;
                close.Offset(Start - offset, 0);
                TextRenderer.DrawText(g, "×", Font, close, color, UI.Text | TextFormatFlags.HorizontalCenter);
                r.Width -= UI.Px(21);
            }
            TextRenderer.DrawText(g, cell.Text, Font, Rectangle.Inflate(r, -UI.Px(7), 0), color, UI.Text | TextFormatFlags.HorizontalCenter);
        }
        g.Restore(saved);
        void Symbol(string s, int x, bool enabled) => TextRenderer.DrawText(g, s, Font,
            new Rectangle(x, 0, Arrow, Height), enabled ? UI.Ink : Color.LightGray, UI.Text | TextFormatFlags.HorizontalCenter);
        if (overflow) { Symbol("◀", Pad, offset > 0); Symbol("▶", Start + Span, offset < MaxOffset); }
        Symbol("＋", Width - Pad - Arrow, true);
    }
    protected override void Dispose(bool disposing) { if (disposing) tip.Dispose(); base.Dispose(disposing); }
}

internal sealed class ManageFoldersDialog : Form
{
    readonly ListBox paths = new ListBox { Dock = DockStyle.Fill, SelectionMode = SelectionMode.MultiExtended, HorizontalScrollbar = true, IntegralHeight = false };
    internal List<string> Result => paths.Items.Cast<string>().ToList();
    internal readonly Button Ok = UI.Button(L10n.S("OK"), 90);
    public ManageFoldersDialog(IEnumerable<string> folders)
    {
        Text = L10n.S("PickFolders");
        Font = new Font("Microsoft YaHei UI", 10);
        AutoScaleMode = AutoScaleMode.None;
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(UI.Px(480), UI.Px(320));
        ClientSize = new Size(UI.Px(640), UI.Px(390));
        paths.Items.AddRange(folders.ToArray());
        var table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(UI.Px(10)) };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        foreach (int i in new[] {0, 1, 2, 3}) table.RowStyles.Add(i == 2 ? new RowStyle(SizeType.Percent, 100) : new RowStyle(SizeType.AutoSize));
        var hint = new Label { Text = L10n.S("ManageHint"), UseMnemonic = false, Dock = DockStyle.Fill, AutoEllipsis = true, Height = UI.Px(42) };
        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Margin = Padding.Empty };
        var add = UI.Button(L10n.S("ManageAdd"));
        var remove = UI.Button(L10n.S("ManageRemove"));
        var clear = UI.Button(L10n.S("ManageClear"));
        actions.Controls.AddRange(new Control[]{ add, remove, clear });
        add.Click += (_, _) =>
        {
            using var dialog = new FolderBrowserDialog { Description = L10n.S("ManageAddDesc"), ShowNewFolderButton = false };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            var path = Paths.Normalize(dialog.SelectedPath);
            if (path != null && !Result.Contains(path, Paths.Compare)) paths.Items.Add(path);
        };
        remove.Click += (_, _) => { foreach (var path in paths.SelectedItems.Cast<string>().ToArray()) paths.Items.Remove(path); };
        clear.Click += (_, _) => paths.Items.Clear();
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Margin = Padding.Empty };
        var cancel = UI.Button(L10n.S("Cancel"), 90);
        cancel.DialogResult = DialogResult.Cancel;
        Ok.Click += (_, _) =>
        {
            if (paths.Items.Count == 0) { MessageBox.Show(this, L10n.S("AtLeastOne"), Text); return; }
            DialogResult = DialogResult.OK;
        };
        AcceptButton = Ok; CancelButton = cancel;
        buttons.Controls.AddRange(new Control[] { Ok, cancel });
        table.Controls.Add(hint, 0, 0);
        table.Controls.Add(actions, 0, 1);
        table.Controls.Add(paths, 0, 2);
        table.Controls.Add(buttons, 0, 3);
        Controls.Add(table);
    }
}
