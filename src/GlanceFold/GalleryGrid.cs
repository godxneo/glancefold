using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace GlanceFold;

internal static class UI
{
    public static float Scale = 1;
    public static int Px(int n) => (int)Math.Round(n * Scale);
    public static readonly Color Ink = Color.FromArgb(28, 43, 60);
    public static readonly Color Muted = Color.FromArgb(80, 98, 117);
    public static readonly Color Accent = Color.FromArgb(195, 66, 39);
    public static readonly Color Background = Color.FromArgb(241, 244, 247);
    public const TextFormatFlags Text = TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis |
        TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.PreserveGraphicsClipping;
    public static Button Button(string text, int min = 70)
    {
        return new Button {
            Text = text, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            MinimumSize = new Size(Px(min), Px(32)), Padding = new Padding(Px(5), 0, Px(5), 0),
            Margin = new Padding(Px(3)), UseVisualStyleBackColor = true, UseMnemonic = false
        };
    }
    public static Label Label(string text) => new Label {
        Text = text, AutoSize = true, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false,
        Margin = new Padding(Px(9), Px(3), Px(3), Px(3)), MinimumSize = new Size(0, Px(32))
    };
}

// Paint visible cells only. The list holds file metadata, never a subtree of WinForms controls.
internal sealed class GalleryGrid : Control
{
    readonly VScrollBar scroll = new VScrollBar { Dock = DockStyle.Right, TabStop = false };
    readonly ToolTip tip = new ToolTip { ShowAlways = true };
    readonly Font title = new Font("Microsoft YaHei UI", 10.5f, FontStyle.Bold);
    readonly Font detail = new Font("Microsoft YaHei UI", 9f);
    readonly Font fallback = new Font("Microsoft YaHei UI", 29f, FontStyle.Bold);
    static readonly Color[] Palette = { Color.SlateBlue, Color.IndianRed, Color.Teal, Color.SteelBlue,
        Color.DarkCyan, Color.DarkSlateBlue, Color.CadetBlue, Color.DarkGoldenrod };

    internal const int CacheLimit = 128;
    readonly Dictionary<Entry, Bitmap> cache = new();
    readonly LinkedList<Entry> recent = new();
    readonly HashSet<Entry> running = new();
    List<Entry> items = new();
    List<Entry> wanted = new();
    string message = "";
    bool showSource, adjusting, stopped;
    Entry hover, pressed, selected;
    readonly int pitch = UI.Px(280), row = UI.Px(258), gap = UI.Px(9);
    int cols = 1, left;
    public event Action<Entry, Point> Menu;
    public event Action<Entry> Open;
    public int Offset => scroll.Value;
    internal int Cached => cache.Count;
    internal int Running => running.Count;
    internal IReadOnlyList<Entry> Items => items;
    internal Bitmap Picture(Entry item) => cache.TryGetValue(item, out var b) ? b : null;

    public GalleryGrid()
    {
        DoubleBuffered = true;
        BackColor = UI.Background;
        SetStyle(ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        TabStop = true;
        Controls.Add(scroll);
        scroll.ValueChanged += (_, _) => { if (!adjusting) { ClearHover(); UpdateWindow(); } };
    }

    public void Bind(List<Entry> entries, bool all, int offset, string empty)
    {
        items = entries;
        message = empty;
        showSource = all;
        if (selected != null && !items.Contains(selected)) selected = null;
        ClearHover();
        LayoutRows(offset);
    }

    public void Forget(Tab tab)
    {
        foreach (var item in cache.Keys.Where(e => e.Owner == tab).ToArray()) Drop(item);
        wanted.RemoveAll(e => e.Owner == tab);
        if (pressed?.Owner == tab) pressed = null;
        if (selected?.Owner == tab) selected = null;
        if (hover?.Owner == tab) ClearHover();
    }

    void Drop(Entry item)
    {
        if (cache.TryGetValue(item, out var image)) image?.Dispose();
        cache.Remove(item);
        recent.Remove(item);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (scroll != null && !stopped) LayoutRows(Offset);
    }

    void LayoutRows(int value)
    {
        if (adjusting || stopped) return;
        adjusting = true;
        int w = Math.Max(1, ClientSize.Width);
        int h = Math.Max(1, ClientSize.Height);
        int RowsHeight() => ((items.Count + cols - 1) / cols) * row + gap * 2;
        cols = Math.Max(1, (w - gap * 2) / pitch);
        bool need = RowsHeight() > h;
        if (need)
        {
            w -= scroll.Width;
            cols = Math.Max(1, (w - gap * 2) / pitch);
        }
        left = Math.Max(0, (w - cols * pitch) / 2);
        int content = RowsHeight();
        scroll.Visible = need;
        scroll.Maximum = Math.Max(0, content - 1);
        scroll.LargeChange = h;
        scroll.SmallChange = row / 3;
        scroll.Value = Math.Min(Math.Max(0, content - h), Math.Max(0, value));
        adjusting = false;
        UpdateWindow();
    }

    void UpdateWindow()
    {
        if (stopped || adjusting) return;
        int first = Math.Max(0, (Offset - gap) / row * cols);
        int last = Math.Min(items.Count, ((Offset + Height) / row + 2) * cols);
        int count = Math.Min(CacheLimit, Math.Max(0, last - first));
        wanted = items.GetRange(Math.Min(first, items.Count), count);
        foreach (var e in wanted)
            if (cache.ContainsKey(e)) { recent.Remove(e); recent.AddLast(e); }
        Invalidate();
        if (IsHandleCreated) Pump();
    }

    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); UpdateWindow(); }

    void Pump()
    {
        if (stopped) return;
        foreach (var item in wanted)
        {
            if (running.Count >= 2) return;
            if (item.Lifetime.IsCancellationRequested || cache.ContainsKey(item) || !running.Add(item)) continue;
            Fetch(item);
        }
    }

    async void Fetch(Entry item)
    {
        // All cache operations and disposal happen on the UI thread.
        Bitmap image = null;
        try { image = await Task.Run(() => Scanner.Thumbnail(item), item.Lifetime); }
        catch (Exception) { /* The fallback is drawn directly, with no allocated placeholder. */ }
        running.Remove(item);
        if (stopped || item.Lifetime.IsCancellationRequested || !wanted.Contains(item))
            image?.Dispose();
        else
        {
            while (cache.Count >= CacheLimit) Drop(recent.First.Value);
            cache.Add(item, image);
            recent.AddLast(item);
            Invalidate();
        }
        if (!stopped && IsHandleCreated) BeginInvoke(new Action(Pump));
    }

    Rectangle Cell(int i) => new Rectangle(left + (i % cols) * pitch + gap, (i / cols) * row + gap * 2 - Offset,
        pitch - 2 * gap, row - 2 * gap);

    Entry Hit(Point p)
    {
        if (p.X < left || p.X >= left + cols * pitch || p.Y + Offset < gap) return null;
        int i = ((p.Y + Offset - gap) / row) * cols + (p.X - left) / pitch;
        return i >= 0 && i < items.Count && Cell(i).Contains(p) ? items[i] : null;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (items.Count == 0)
        {
            TextRenderer.DrawText(e.Graphics, message, Font, Rectangle.Inflate(ClientRectangle, -gap, -gap),
                UI.Muted, TextFormatFlags.NoPrefix | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
            return;
        }
        for (int i = Math.Max(0, (Offset - gap) / row * cols); i < items.Count; i++)
        {
            var rect = Cell(i);
            if (rect.Top >= Height) break;
            if (rect.IntersectsWith(e.ClipRectangle)) PaintCard(e.Graphics, rect, items[i]);
        }
    }

    void PaintCard(Graphics g, Rectangle r, Entry item)
    {
        g.FillRectangle(Brushes.White, r);
        var pic = new Rectangle(r.Left, r.Top, r.Width, UI.Px(148));
        var bmp = Picture(item);
        if (bmp == null)
        {
            var color = Palette[(int)((uint)item.Name.GetHashCode() % (uint)Palette.Length)];
            using var bg = new SolidBrush(color);
            g.FillRectangle(bg, pic);
            var name = new StringInfo(item.Name);
            string label = item.Kind == "视频" ? "▶" : name.SubstringByTextElements(0, Math.Min(2, name.LengthInTextElements)).ToUpperInvariant();
            TextRenderer.DrawText(g, label, fallback, pic, Color.White, UI.Text | TextFormatFlags.HorizontalCenter);
        }
        else
        {
            double scale = Math.Min((double)pic.Width / bmp.Width, (double)pic.Height / bmp.Height);
            int w = Math.Max(1, (int)Math.Round(bmp.Width * scale)), h = Math.Max(1, (int)Math.Round(bmp.Height * scale));
            g.DrawImage(bmp, pic.Left + (pic.Width - w) / 2, pic.Top + (pic.Height - h) / 2, w, h);
        }

        int x = r.X + UI.Px(11), width = r.Width - 2 * UI.Px(11);
        var titleArea = new Rectangle(x, pic.Bottom + UI.Px(7), width, UI.Px(45));
        TextRenderer.DrawText(g, item.Name, title, titleArea, UI.Ink,
            TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis);
        string size = item.Info == null ? "…" : item.Info.Partial ? "—" : Stats.Format(item.Info.Bytes);
        int sizeWidth = TextRenderer.MeasureText(size, detail).Width + UI.Px(2);
        var area = new Rectangle(x, r.Bottom - UI.Px(34), width, UI.Px(24));
        TextRenderer.DrawText(g, size, detail, area, UI.Accent, UI.Text | TextFormatFlags.Right);
        area.Width = Math.Max(1, area.Width - sizeWidth);
        TextRenderer.DrawText(g, item.Tag(showSource), detail, area, UI.Muted, UI.Text);
        if (item == hover || (Focused && item == selected))
        {
            using var pen = new Pen(UI.Accent, UI.Px(2));
            g.DrawRectangle(pen, Rectangle.Inflate(r, -1, -1));
        }
    }

    void ClearHover()
    {
        hover = null;
        tip.SetToolTip(this, null);
        Cursor = Cursors.Default;
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var item = Hit(e.Location);
        if (hover == item) return;
        hover = item;
        Cursor = item == null ? Cursors.Default : Cursors.Hand;
        tip.SetToolTip(this, item == null ? null : item.Path + Environment.NewLine + item.Tag(showSource));
        Invalidate();
    }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); ClearHover(); Invalidate(); }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        selected = pressed = Hit(e.Location);
        Invalidate();
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        var item = Hit(e.Location);
        bool valid = item != null && item == pressed;
        pressed = null;
        if (!valid) return;
        if (e.Button == MouseButtons.Right) Menu?.Invoke(item, e.Location);
        if (e.Button == MouseButtons.Left) Open?.Invoke(item);
    }
    void ScrollTo(int y) => scroll.Value = Math.Max(0, Math.Min(y, scroll.Maximum - scroll.LargeChange + 1));
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        ScrollTo(Offset - e.Delta * row / 240);
    }
    protected override bool IsInputKey(Keys key) => key == Keys.Left || key == Keys.Right || key == Keys.Up || key == Keys.Down || base.IsInputKey(key);
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (items.Count == 0) return;
        int i = selected == null ? -1 : items.IndexOf(selected);
        switch (e.KeyCode)
        {
            case Keys.Enter: if (selected != null) Open?.Invoke(selected); e.Handled = true; return;
            case Keys.Left: i--; break;
            case Keys.Right: i++; break;
            case Keys.Up: i -= cols; break;
            case Keys.Down: i += cols; break;
            case Keys.PageDown: i += cols * Math.Max(1, Height / row); break;
            case Keys.PageUp: i -= cols * Math.Max(1, Height / row); break;
            case Keys.Home: i = 0; break;
            case Keys.End: i = items.Count - 1; break;
            default: return;
        }
        i = Math.Max(0, Math.Min(items.Count - 1, i));
        selected = items[i];
        var cell = Cell(i);
        if (cell.Top < 0) ScrollTo(Offset + cell.Top - gap);
        else if (cell.Bottom > Height) ScrollTo(Offset + cell.Bottom - Height + gap);
        e.Handled = true;
        Invalidate();
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing && !stopped)
        {
            stopped = true;
            foreach (var bmp in cache.Values) bmp?.Dispose();
            cache.Clear();
            wanted.Clear();
            recent.Clear();
            tip.Dispose();
            title.Dispose(); detail.Dispose(); fallback.Dispose();
        }
        base.Dispose(disposing);
    }
}
