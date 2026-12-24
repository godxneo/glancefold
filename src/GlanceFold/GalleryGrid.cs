using System;
using System.Collections.Generic;
using System.Drawing;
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
    public static Color Page = Color.White; // exact user background colour
    // Text drawn on Page; flips light on dark backgrounds (pure black
    // included) while controls on white surfaces keep Ink/Muted.
    public static Color PageInk = Ink;
    public static Color PageMuted = Muted;
    public static void SetPage(Color page)
    {
        Page = page;
        bool dark = UiPrefs.IsDark(page);
        PageInk = dark ? Color.FromArgb(238,243,248) : Ink;
        PageMuted = dark ? Color.FromArgb(170,184,198) : Muted;
    }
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
internal sealed partial class GalleryGrid : Control
{
    readonly VScrollBar scroll = new VScrollBar { Dock = DockStyle.Right, TabStop = false };
    readonly ToolTip tip = new ToolTip { ShowAlways = true };
    CardCaptions captions;
    int[] rowStarts = new int[]{0};
    bool rowsDirty = true;
    int rowCount => rowStarts.Length-1;


    internal static readonly double[] CardFactors = { .70, .85, 1.0, 1.30, 1.65 };
    internal const int DefaultCardSize = 2;
    int cardSize = DefaultCardSize, thumbGeneration;
    int cols = 1, left;
    int gap => Details ? 0 : UI.Px(9);
    double Factor => CardFactors[cardSize];
    int pitch => Details ? ListWidth : UI.Px((int)Math.Round(280 * Factor));
    int picHeight => UI.Px((int)Math.Round(148 * Factor));
    int defaultRow => Details ? ListHeight : picHeight + 2*gap + captions.Minimum;
    // Details thumbnails by view-size tier; the two largest tiers are
    // 180x120 (large) and 220x140 (extra large), smaller tiers unchanged.
    internal static readonly int[] DetailThumbW={40,58,80,180,220};
    internal static readonly int[] DetailThumbH={24,36,50,120,140};
    internal int ThumbW => Details ? UI.Px(DetailThumbW[cardSize]) : Math.Max(262, pitch - 2 * gap);
    internal int ThumbH => Details ? UI.Px(DetailThumbH[cardSize]) : Math.Max(148, picHeight);
    internal int CardSizeIndex => cardSize;
    internal int CacheLimit => Math.Max(1, Math.Min(1024, (int)(((long)Budget << 20) / Math.Max(1L, 4L * ThumbW * ThumbH))));

    readonly Dictionary<Entry, Bitmap> cache = new();
    readonly LinkedList<Entry> recent = new();
    readonly Dictionary<Entry, LinkedListNode<Entry>> nodes = new();
    readonly HashSet<Entry> running = new();
    readonly List<Entry> wanted = new();
    readonly HashSet<Entry> visible = new();
    readonly HashSet<Entry> wantedSet = new();
    List<Entry> items = new();
    string message = "";
    bool showSource, adjusting, stopped, scheduled, backgroundPaused;
    internal bool BackgroundPaused => backgroundPaused;
    // Tray-hidden: start no new thumbnail work; resume pumps the wanted set.
    internal void SetBackgroundPaused(bool paused)
    {
        if(backgroundPaused==paused)return;
        backgroundPaused=paused;
        if(!paused && !stopped && IsHandleCreated)Pump();
    }
    Entry hover, pressed, selected;
    ViewPosition pending, resizePosition;
    Entry zoomItem;
    Point zoomPoint;
    int zoomTick;

    public event Action<Entry, Point> Menu;
    public event Action<Entry> Open;
    public event Action<int> CardSizeChanged;
    public int Offset => scroll.Value;
    internal int Cached => cache.Count;
    internal int Running => running.Count;
    internal IReadOnlyList<Entry> Items => items;
    internal Bitmap Picture(Entry item) => cache.TryGetValue(item, out var b) ? b : null;
    internal int FirstVisibleIndex => RowAt(Offset)*cols;
    internal CardCaption CaptionAt(int index) => captions.For(items[index]);

    public GalleryGrid()
    {
        ResetFonts();
        settle.Tick+=(_,_)=>{settle.Stop();fastScrolling=false;Pump();};
        DoubleBuffered = true;
        BackColor = UI.Background;
        SetStyle(ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        TabStop = true;
        Controls.Add(scroll);
        scroll.ValueChanged += (_, _) =>
        {
            if (adjusting || stopped) return;
            StopGesture();
            PausePrefetch();
            pending = null;
            zoomItem = null;
            resizePosition = CapturePosition();
            ClearHover();
            UpdateWindow();
        };
    }

    // Save the most visible row, including its signed offset within the viewport.
    // A clipped first row (index zero) is a valid position, not a request for Home.
    internal int AnchorIndex
    {
        get
        {
            int best = FirstVisibleIndex, bestHeight = 0;
            for (int i = best; i < items.Count; i += cols)
            {
                Rectangle rect = Cell(i);
                if (rect.Top >= Height) break;
                int visible = Math.Min(Height, rect.Bottom) - Math.Max(0, rect.Top);
                if (visible > bestHeight) { bestHeight = visible; best = i; }
                if (visible == rect.Height) break;
            }
            return best;
        }
    }
    ViewPosition PositionAt(int index) => new ViewPosition(items[index].Path, index, Cell(index).Top);
    internal ViewPosition CapturePosition()
    {
        if (pending != null) return pending;
        return items.Count == 0 || Offset == 0 ? null : PositionAt(AnchorIndex);
    }

    // Prefer the actual file when a rescan inserts entries ahead of it.
    int Resolve(ViewPosition pos)
    {
        if (pos == null || items.Count == 0) return -1;
        if (pos.Index < items.Count && Paths.Compare.Equals(items[pos.Index].Path, pos.Path)) return pos.Index;
        int found = items.FindIndex(it => Paths.Compare.Equals(it.Path, pos.Path));
        return found >= 0 ? found : Math.Min(pos.Index, items.Count - 1);
    }

    public void Bind(List<Entry> entries, bool all, int offset, string empty,
        ViewPosition restore = null, bool loading = false, bool sameView = false)
    {
        // Folder statistics update frequently during a scan. Reuse the row
        // boundaries until membership, order, columns or card size changes.
        if (!rowsDirty && (items.Count!=entries.Count || !items.SequenceEqual(entries))) rowsDirty=true;
        items = entries;
        message = empty;
        showSource = all;
        SyncSelection();
        if (rowsDirty) StopGesture();
        if (!sameView || (zoomItem != null && !items.Contains(zoomItem))) zoomItem = null;
        ClearHover();
        pending = loading ? restore : null;
        resizePosition = restore;
        LayoutRows(offset, restore);
        if (restore == null && Offset != 0) resizePosition = CapturePosition();
    }

    public void SetCardSize(int index, bool notify = false, Point? anchorPoint = null)
    {
        index = Math.Max(0, Math.Min(CardFactors.Length - 1, index));
        if (!anchorPoint.HasValue) zoomItem = null;
        if (index == cardSize) return;
        StopGesture();
        ViewPosition anchor = CapturePosition();
        if (!Details && items.Count > 0 && anchorPoint.HasValue)
        {
            Point p = anchorPoint.Value;
            int now = Environment.TickCount;
            bool repeat = zoomItem != null && unchecked((uint)(now - zoomTick)) < 1000u
                && Math.Abs(p.X - zoomPoint.X) <= SystemInformation.DragSize.Width
                && Math.Abs(p.Y - zoomPoint.Y) <= SystemInformation.DragSize.Height;
            var target = repeat ? zoomItem : Hit(p);
            int i = target == null ? -1 : items.IndexOf(target);
            if (i < 0) i = AnchorIndex;
            zoomItem = items[i];
            zoomPoint = p;
            zoomTick = now;
            anchor = PositionAt(i);
        }
        int oldWidth = ThumbW, oldHeight = ThumbH;
        cardSize = index;
        ResetFonts();
        if (oldWidth != ThumbW || oldHeight != ThumbH)
        {
            thumbGeneration++;
            ClearCache();
        }
        ClearHover();
        resizePosition = anchor;
        LayoutRows(0, anchor);
        if (notify) CardSizeChanged?.Invoke(cardSize);
    }

    void ResetFonts()
    {
        captions?.Dispose();
        captions = new CardCaptions(cardSize,pitch - 2*gap);
        rowsDirty = true;
    }

    public void Forget(Tab tab)
    {
        foreach (var item in cache.Keys.Where(e => e.Owner == tab).ToArray()) Drop(item);
        wanted.RemoveAll(e => e.Owner == tab);
        wantedSet.RemoveWhere(e => e.Owner == tab);
        if (pressed?.Owner == tab) StopGesture();
        if (rangeStart?.Owner==tab)rangeStart=null;
        if (selection.RemoveWhere(x=>x.Owner==tab)>0)Changed();
        if (selected?.Owner == tab) selected = null;
        if (hover?.Owner == tab) ClearHover();
        if (zoomItem?.Owner == tab) zoomItem = null;
    }

    void ClearCache()
    {
        foreach (var bmp in cache.Values) bmp?.Dispose();
        cache.Clear();
        recent.Clear();
        nodes.Clear();
    }

    void Drop(Entry item)
    {
        if (cache.TryGetValue(item, out var image)) image?.Dispose();
        cache.Remove(item);
        if (nodes.TryGetValue(item, out var node)) recent.Remove(node);
        nodes.Remove(item);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (scroll == null || stopped) return;
        zoomItem = null;
        StopGesture();
        LayoutRows(Offset, resizePosition);
    }

    // Each row reserves space for its longest name. Binary search keeps
    // hit testing and scrolling independent of the number of previous cards.
    int RowAt(long y)
    {
        if (rowCount==0 || y<=0) return 0;
        if (y>=rowStarts[rowCount]) return rowCount-1;
        int index=Array.BinarySearch(rowStarts,(int)y);
        return index>=0 ? index : ~index-1;
    }

    void ArrangeRows(int columns)
    {
        if(Details){ArrangeList();return;}
        if (columns==cols && !rowsDirty) return;
        cols=columns;
        int count=(items.Count+cols-1)/cols;
        if (rowStarts.Length!=count+1) rowStarts=new int[count+1];
        int offset=0;
        int fixedPart=picHeight+2*gap;
        for (int r=0,i=0;r<count;r++)
        {
            int body=captions.Minimum, after=Math.Min(items.Count,i+cols);
            for (;i<after;i++) body=Math.Max(body,captions.BodyHeight(CaptionAt(i)));
            offset=(int)Math.Min(int.MaxValue-2L*gap-1, (long)offset+fixedPart+body);
            rowStarts[r+1]=offset;
        }
        rowsDirty=false;
    }

    // Compute the final viewport first. Do not start decoding row zero on the
    // way to a distant restored position during a resize or a zoom.
    void LayoutRows(int value, ViewPosition anchor = null)
    {
        if (adjusting || stopped) return;
        adjusting = true;
        try
        {
            int w = Math.Max(1, ClientSize.Width), h = Math.Max(1, ClientSize.Height);
            int columns = Details?1:Math.Max(1, (w-gap*2)/pitch);
            // Large lists always need a scrollbar. Skip the wider trial layout.
            bool need = ((items.Count+(long)columns-1)/columns)*defaultRow+gap*2 > h;
            if (!need)
            {
                ArrangeRows(columns);
                need = rowStarts[rowCount]+gap*2 > h;
            }
            if (need)
            {
                w-=scroll.Width;
                ArrangeRows(Math.Max(1,(w-gap*2)/pitch));
            }
            left=Details?0:Math.Max(0,(w-cols*pitch)/2);
            int content=rowStarts[rowCount]+gap*2;
            int i = Resolve(anchor);
            long target = value;
            if (i >= 0)
            {
                int top = anchor.Top;
                int r=i/cols;
                if (top >= h || (long)top+rowStarts[r+1]-rowStarts[r]-2*gap<=0) top=gap;
                target=(long)rowStarts[r]+gap*2-top;
            }
            scroll.Visible = need;
            scroll.Maximum = Math.Max(0, content - 1);
            scroll.LargeChange = h;
            scroll.SmallChange = defaultRow / 3;
            scroll.Value = (int)Math.Min(Math.Max(0, content - h), Math.Max(0L, target));
        }
        finally { adjusting = false; }
        UpdateWindow();
    }

    // The visible set is protected. O(1) recency updates keep scrolling cheap.
    void TrimCache(int reserve)
    {
        int limit = Math.Max(CacheLimit, wanted.Count);
        var node = recent.First;
        while (node != null && cache.Count + reserve > limit)
        {
            var next = node.Next;
            if (!wantedSet.Contains(node.Value)) Drop(node.Value);
            node = next;
        }
    }

    void UpdateWindow()
    {
        if (stopped || adjusting) return;
        wanted.Clear();
        wantedSet.Clear();
        int first=FirstVisibleIndex;
        int after=Math.Min(items.Count,(RowAt((long)Offset+Height-1)+1)*cols);
        void AddRange(int from, int to)
        {
            for (int i = from; i < to; i++)
            {
                var entry = items[i];
                if (!wantedSet.Add(entry)) continue;
                wanted.Add(entry);
                if (nodes.TryGetValue(entry, out var node))
                {
                    recent.Remove(node);
                    recent.AddLast(node);
                }
            }
        }
        AddRange(first, after);
        visible.Clear();visible.UnionWith(wanted);
        AddRange(after, Math.Min(items.Count, after + cols));
        AddRange(Math.Max(0, first - cols), first);
        TrimCache(0);
        Invalidate();
        if (IsHandleCreated) Pump();
    }

    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); UpdateWindow(); }

    void Pump()
    {
        if (stopped || backgroundPaused) return;
        foreach (var item in wanted)
        {
            if (running.Count >= (fastScrolling ? 2 : 4)) return;
            if (fastScrolling && !visible.Contains(item)) continue;
            if (item.Lifetime.IsCancellationRequested || cache.ContainsKey(item) || !running.Add(item)) continue;
            Fetch(item);
        }
    }

    async void Fetch(Entry item)
    {
        Bitmap image = null;
        int generation = thumbGeneration, width = ThumbW, height = ThumbH;
        bool details=Details;
        try { image = await Task.Run(() => Scanner.Thumbnail(item, width, height,details), item.Lifetime); }
        catch (Exception) { /* Unsupported files use the painted placeholder. */ }
        running.Remove(item);
        if (stopped || generation != thumbGeneration || item.Lifetime.IsCancellationRequested || !wantedSet.Contains(item))
            image?.Dispose();
        else
        {
            TrimCache(1);
            cache.Add(item, image);
            nodes.Add(item, recent.AddLast(item));
            Invalidate();
        }
        if (!scheduled && !stopped && IsHandleCreated)
        {
            scheduled = true;
            BeginInvoke(new Action(() => { scheduled = false; Pump(); }));
        }
    }

    internal Rectangle Cell(int i)
    {
        int r=i/cols;
        return new Rectangle(left+(i%cols)*pitch+gap, rowStarts[r]+2*gap-Offset,
            pitch-2*gap, rowStarts[r+1]-rowStarts[r]-2*gap);
    }

    internal Entry Hit(Point p)
    {
        if (p.X<left || p.X>=left+cols*pitch || p.Y<0 || p.Y>=Height || items.Count==0) return null;
        int index=RowAt((long)p.Y+Offset)*cols+(p.X-left)/pitch;
        return index<items.Count && Cell(index).Contains(p) ? items[index] : null;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (items.Count == 0)
        {
            TextRenderer.DrawText(e.Graphics, message, Font, Rectangle.Inflate(ClientRectangle, -gap, -gap),
                UI.PageMuted, TextFormatFlags.NoPrefix | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
            return;
        }
        for (int i = FirstVisibleIndex; i < items.Count; i++)
        {
            var rect = Cell(i);
            if (rect.Top >= Height) break;
            if (rect.IntersectsWith(e.ClipRectangle)) PaintCard(e.Graphics, rect, items[i]);
        }
        if (draggingBox)
        {
            using var fill=new SolidBrush(Color.FromArgb(38,UI.Accent));
            using var border=new Pen(UI.Accent);
            e.Graphics.FillRectangle(fill,marquee);e.Graphics.DrawRectangle(border,marquee);
        }
    }

    internal Rectangle CaptionArea(Rectangle r,CardCaption caption) =>
        new Rectangle(r.Left+captions.Side,r.Top+picHeight+captions.Top,captions.Width,caption.Height);

    internal Rectangle InfoArea(Rectangle r) =>
        new Rectangle(r.Left+captions.Side,r.Bottom-captions.Bottom-captions.DetailHeight,captions.Width,captions.DetailHeight);

    void PaintCard(Graphics g, Rectangle r, Entry item)
    {
        if(Details){PaintDetail(g,r,item);return;}
        using(var cardBg=new SolidBrush(UI.Page))g.FillRectangle(cardBg, r);
        var pic = new Rectangle(r.Left, r.Top, r.Width, picHeight);
        var bmp = Picture(item);
        if (bmp == null) CardIcon.Draw(g,pic,item);
        else
        {
            double scale = Math.Min((double)pic.Width / bmp.Width, (double)pic.Height / bmp.Height);
            int w = Math.Max(1, (int)Math.Round(bmp.Width * scale)), h = Math.Max(1, (int)Math.Round(bmp.Height * scale));
            g.DrawImage(bmp, pic.Left + (pic.Width - w) / 2, pic.Top + (pic.Height - h) / 2, w, h);
        }

        if (item.Hidden)
        {
            using var fade = new SolidBrush(Color.FromArgb(110, Color.White));
            g.FillRectangle(fade, pic);
        }
        var caption=captions.For(item);
        caption.Draw(g,CaptionArea(r,caption),item.Hidden ? UI.PageMuted : UI.PageInk);
        string size = item.Info == null ? "…" : item.Info.Partial ? "—" : Stats.Format(item.Info.Bytes);
        var area=InfoArea(r);
        var detail=captions.Detail;
        int sizeWidth = TextRenderer.MeasureText(size, detail).Width + UI.Px(2);
        TextRenderer.DrawText(g, size, detail, area, UI.Accent, UI.Text | TextFormatFlags.Right);
        area.Width = Math.Max(1, area.Width - sizeWidth);
        TextRenderer.DrawText(g, item.Tag(showSource), detail, area, UI.PageMuted, UI.Text);
        PaintState(g,r,pic,item);
        if (item==hover || selection.Contains(item) || item==DropFolder)
        {
            using var pen = new Pen(item==DropFolder ? Color.Teal : UI.Accent, UI.Px(item==DropFolder?5:2));
            g.DrawRectangle(pen, Rectangle.Inflate(r, -1, -1));
        }
    }

    // Hover changes repaint only the two affected cells. A full-window
    // Invalidate on every card crossing redrew every thumbnail and read
    // as jitter/flicker while moving the mouse across the grid.
    void InvalidateCell(Entry item)
    {
        if(item==null)return;
        int i=items.IndexOf(item);
        if(i<0)return;
        var r=Cell(i); r.Inflate(UI.Px(3),UI.Px(3));
        Invalidate(r);
    }
    void ClearHover()
    {
        var old=hover; hover = null;
        tip.SetToolTip(this, null);
        Cursor = Cursors.Default;
        InvalidateCell(old);
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if(MoveGesture(e))return;
        var item = Hit(e.Location);
        if (hover == item) return;
        var old=hover; hover = item;
        Cursor = item == null ? Cursors.Default : Cursors.Hand;
        tip.SetToolTip(this, item == null ? null : item.Path + Environment.NewLine + item.Tag(showSource));
        InvalidateCell(old); InvalidateCell(item);
    }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); ClearHover(); }
    void ScrollTo(int y) => scroll.Value = Math.Max(0, Math.Min(y, scroll.Maximum - scroll.LargeChange + 1));
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        StopGesture();
        if ((ModifierKeys & Keys.Control) != 0)
        {
            if (e.Delta != 0) SetCardSize(cardSize + Math.Sign(e.Delta), true, e.Location);
            return;
        }
        zoomItem = null;
        // In a short window, one notch must not skip past a whole screen of text.
        int step=Math.Min(Details?defaultRow*4:defaultRow,Math.Max(1,Height));
        ScrollTo(Offset - e.Delta * step / 240);
    }
    protected override bool IsInputKey(Keys key) => key == Keys.Left || key == Keys.Right || key == Keys.Up || key == Keys.Down || base.IsInputKey(key);
    internal void ActivateSelection()=>OnKeyDown(new KeyEventArgs(Keys.Enter));
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (items.Count == 0) return;
        int i = selected == null ? -1 : items.IndexOf(selected);
        switch (e.KeyCode)
        {
            case Keys.Enter:
                if (i >= 0)
                {
                    var target = Cell(i);
                    int visible = Math.Min(target.Bottom, Height) - Math.Max(target.Top, 0);
                    // A very long name can make a card taller than the viewport.
                    // A second Enter at the aligned top must still be able to open it.
                    bool aligned=target.Height>Height && target.Top>=0 && target.Top<=gap*2;
                    if (!aligned && 2*visible<=target.Height)
                        ScrollTo(rowStarts[i/cols]+gap);
                    else
                        Open?.Invoke(selected);
                }
                e.Handled = true;
                return;
            case Keys.Left: i--; break;
            case Keys.Right: i++; break;
            case Keys.Up: i -= cols; break;
            case Keys.Down: i += cols; break;
            case Keys.PageDown:
            case Keys.PageUp:
                int current=Math.Max(0,i)/cols;
                int page=e.KeyCode==Keys.PageDown ? Math.Max(current+1,RowAt((long)rowStarts[current]+Height))
                    : Math.Min(current-1,RowAt(rowStarts[current]-Height));
                i=page*cols+Math.Max(0,i)%cols;
                break;
            case Keys.Home: i = 0; break;
            case Keys.End: i = items.Count - 1; break;
            default: return;
        }
        i = Math.Max(0, Math.Min(items.Count - 1, i));
        Choose(items[i],e.Modifiers & Keys.Shift);
        var cell = Cell(i);
        if (cell.Top < 0 || cell.Height>=Height) ScrollTo(Offset + cell.Top - gap);
        else if (cell.Bottom > Height) ScrollTo(Offset + cell.Bottom - Height + gap);
        e.Handled = true;
        Invalidate();
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing && !stopped)
        {
            stopped = true;
            ClearCache();
            wanted.Clear();
            wantedSet.Clear();
            settle.Dispose();
            tip.Dispose();
            listText?.Dispose();
            captions.Dispose();
        }
        base.Dispose(disposing);
    }
}
