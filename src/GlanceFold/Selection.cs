using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace GlanceFold;

internal sealed partial class GalleryGrid
{
    readonly HashSet<Entry> selection=new();
    Entry rangeStart, previousClick;
    Point origin, previousPoint, blockPoint;
    int clickTick, blockTick;
    bool draggingBox, potential, modified, blockNext, toggle;
    Rectangle marquee;
    HashSet<Entry> beforeBox;
    internal event Action SelectionChanged, DragSelection;
    internal bool Quick;
    internal HashSet<string> Cut=new(Paths.Compare);
    internal Func<Entry,string> Opening;
    internal bool IsMarked(Entry item)=>selection.Contains(item);
    internal int SelectedCount=>selection.Count;
    internal Entry[] Chosen=>items.Where(selection.Contains).ToArray();
    internal Entry Current=>selected;
    internal Entry DropFolder;
    internal int Budget=96;
    readonly Timer settle=new Timer {Interval=115};
    bool fastScrolling;

    [StructLayout(LayoutKind.Sequential)]
    struct Memory { public uint Length,Load; public ulong Total,Free,Page,FreePage,Virtual,FreeVirtual,Extended; }
    [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref Memory m);
    internal void SetBudget(int requested)
    {
        var m=new Memory{Length=(uint)Marshal.SizeOf(typeof(Memory))};
        Budget=requested>0 ? requested : GlobalMemoryStatusEx(ref m) ?
            (int)Math.Min(256UL,Math.Max(32UL,m.Free>>26)) : 96;
        TrimCache(0);
    }
    void PausePrefetch()
    {
        fastScrolling=true;
        settle.Stop();settle.Start();
    }

    internal void ClearSelection()
    {
        selection.Clear();selected=rangeStart=null;
        Changed();
    }
    internal void MarkAll()
    {
        selection.UnionWith(items);
        selected??=items.FirstOrDefault();rangeStart=selected;
        Changed();
    }
    void Changed()
    {
        Invalidate();
        SelectionChanged?.Invoke();
    }
    void SyncSelection()
    {
        if (selection.Count==0) return;
        int n=selection.Count;
        if(n>8) selection.IntersectWith(items); else selection.RemoveWhere(x=>!items.Contains(x));
        if (rangeStart!=null && !items.Contains(rangeStart)) rangeStart=null;
        if (selected!=null && !selection.Contains(selected)) selected=selection.FirstOrDefault();
        if (n!=selection.Count) Changed();
    }
    internal void Choose(Entry entry, Keys modifiers)
    {
        bool control=(modifiers&Keys.Control)!=0;
        int start=rangeStart==null ? -1 : items.IndexOf(rangeStart);
        if(!control)selection.Clear();
        if(entry!=null)
        {
            if((modifiers&Keys.Shift)!=0 && start>=0)
            {
                int end=items.IndexOf(entry);
                for(int i=Math.Min(start,end);i<=Math.Max(start,end);i++)selection.Add(items[i]);
            }
            else
            {
                if(!selection.Add(entry) && control) selection.Remove(entry);
                rangeStart=entry;
            }
        }
        else if(!control)rangeStart=null;
        selected=entry!=null && selection.Contains(entry) ? entry : selection.FirstOrDefault();
        Changed();
    }
    void StopGesture()
    {
        pressed=previousClick=null;
        draggingBox=potential=false;
        beforeBox=null;marquee=Rectangle.Empty;
    }
    Rectangle Mark(Rectangle r)=>Details ? new Rectangle(UI.Px(8),r.Top+r.Height/2-UI.Px(12),UI.Px(24),UI.Px(24)) : new Rectangle(r.Right-UI.Px(32),r.Top+UI.Px(8),UI.Px(24),UI.Px(24));
    static bool Near(Point a, Point b,Size size) =>
        Math.Abs(a.X-b.X)<=size.Width/2 && Math.Abs(a.Y-b.Y)<=size.Height/2;

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();zoomItem=null;
        var item=Hit(e.Location);
        origin=e.Location;
        pressed=item;
        if(e.Button==MouseButtons.Right)
        {
            previousClick=null;
            if(item==null || !selection.Contains(item)) Choose(item,Keys.None);
            return;
        }
        if(e.Button!=MouseButtons.Left) return;
        potential=true;
        var mods=ModifierKeys;
        toggle=item!=null && Mark(Cell(items.IndexOf(item))).Contains(origin) && (hover==item || selection.Contains(item));
        if(toggle)mods=Keys.Control;
        modified=(mods&(Keys.Control|Keys.Shift))!=0;
        if(item==null)
        {
            beforeBox=(mods&Keys.Control)!=0 ? new HashSet<Entry>(selection):new HashSet<Entry>();
            if(beforeBox.Count==0)ClearSelection();
            previousClick=null;
        }
        else if(modified || !selection.Contains(item)) Choose(item,mods);
    }

    bool MoveGesture(MouseEventArgs e)
    {
        if(!potential || e.Button!=MouseButtons.Left)return false;
        if(!draggingBox && Near(origin,e.Location,SystemInformation.DragSize)) return false;
        if(pressed!=null)
        {
            bool go=selection.Contains(pressed) && !toggle;
            StopGesture();
            if(go) DragSelection?.Invoke();
            return true;
        }
        draggingBox=true;
        marquee=Rectangle.FromLTRB(Math.Min(origin.X,e.X),Math.Min(origin.Y,e.Y),
            Math.Max(origin.X,e.X)+1,Math.Max(origin.Y,e.Y)+1);
        selection.Clear();
        if(beforeBox!=null)selection.UnionWith(beforeBox);
        for(int i=FirstVisibleIndex;i<items.Count && Cell(i).Top<Height;i++)
            if(Cell(i).IntersectsWith(marquee))selection.Add(items[i]);
        selected=rangeStart=selection.FirstOrDefault();
        Changed();
        return true;
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        Entry item=Hit(e.Location), down=pressed;
        pressed=null;
        bool valid=item==down && Near(origin,e.Location,SystemInformation.DragSize);
        if(e.Button==MouseButtons.Right)
        {
            if(valid)Menu?.Invoke(item,e.Location);
            return;
        }
        if (e.Button!=MouseButtons.Left) return;
        if(!potential || draggingBox || !valid || item==null || modified || !selection.Contains(item))
        {
            StopGesture(); Invalidate();return;
        }
        potential=false;
        if(selection.Count>1)Choose(item,Keys.None);
        int now=Environment.TickCount;
        if(blockNext && (uint)(now-blockTick)<SystemInformation.DoubleClickTime &&
            Near(blockPoint,e.Location,SystemInformation.DoubleClickSize))return;
        blockNext=false;
        bool twice=previousClick==item && (uint)(now-clickTick)<=SystemInformation.DoubleClickTime &&
            Near(previousPoint,e.Location,SystemInformation.DoubleClickSize);
        previousClick=item;clickTick=now;previousPoint=e.Location;
        if(!Quick && !twice) return;
        previousClick=null;
        blockNext=true;blockPoint=e.Location;blockTick=now;
        Open?.Invoke(item);
    }

    void PaintState(Graphics g,Rectangle r,Rectangle pic,Entry item)
    {
        bool on=selection.Contains(item);
        if(Cut.Contains(item.Path))
        {
            using var dim=new SolidBrush(Color.FromArgb(115,Color.White));
            g.FillRectangle(dim,r);
        }
        if(on || item==hover)
        {
            var mark=Mark(r);
            using var fill=new SolidBrush(on?UI.Accent:Color.FromArgb(210,Color.White));
            g.FillEllipse(fill,mark);
            using var check=new Pen(on?Color.White:UI.Muted,Math.Max(1,UI.Px(2)));
            int x=mark.Left,y=mark.Top;
            var old=g.SmoothingMode;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.DrawLines(check,new[]{new Point(x+UI.Px(5),y+UI.Px(12)),new Point(x+UI.Px(10),y+UI.Px(17)),new Point(x+UI.Px(19),y+UI.Px(7))});
            g.SmoothingMode=old;
        }
        string label=Opening?.Invoke(item);
        if(label==null)return;
        if(Details)pic=new Rectangle(NameStart,r.Top,Math.Max(1,r.Width-NameStart),r.Height);
        using var shade=new SolidBrush(Color.FromArgb(170,UI.Ink));
        g.FillRectangle(shade,pic);
        if(Details){BarArt.Text(g,label,listText.Detail,pic,Color.White,true);return;}
        using var ring=new Pen(Color.White,UI.Px(3));
        int d=UI.Px(21);
        g.DrawArc(ring,pic.Left+(pic.Width-d)/2,pic.Top+pic.Height/2-d-UI.Px(5),d,d,Environment.TickCount/3%360,260);
        TextRenderer.DrawText(g,label,captions.Detail,new Rectangle(pic.X,pic.Y+pic.Height/2,pic.Width,UI.Px(30)),Color.White,UI.Text|TextFormatFlags.HorizontalCenter);
    }
}
