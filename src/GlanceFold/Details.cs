using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace GlanceFold;

internal sealed class DetailHeader:Panel
{
    static readonly string[] labels={"colName","colSize","colTime","colType"};
    // Keep the existing sort indices, including the file-count option at 7.
    static readonly int[] ascending={0,3,5,6},descending={1,2,4,8};
    static readonly int[] defaults={440,106,168,150};
    internal readonly Button[] Buttons=new Button[4];
    internal event Action<int> SortRequested;
    internal event Action<int> AutoFitRequested;
    internal event Action WidthsCommitted;
    // Shared column model: manual logical widths (0 = automatic) plus the
    // measured automatic name width. Header, body and hit-testing all read
    // Edge(), so they can never drift apart.
    internal static readonly int[] Manual=new int[4];
    internal static int AutoName=440;
    int current=-1,dragColumn=-1,dragStartX,dragStartWidth,hoverEdge=-1;
    internal static int NamePad=117;
    readonly string[] labels2=new string[4];
    readonly string[] arrows=new string[4];
    bool dragged;

    internal DetailHeader()
    {
        Margin=Padding.Empty;Dock=DockStyle.Fill;BackColor=UI.Page;
        for(int i=0;i<4;i++)
        {
            int index=i;
            var b=Buttons[i]=new Button{FlatStyle=FlatStyle.Flat,BackColor=UI.Page,
                UseMnemonic=false,Cursor=Cursors.Hand,AutoEllipsis=true,
                TextAlign=i==1?ContentAlignment.MiddleRight:ContentAlignment.MiddleLeft};
            b.FlatAppearance.BorderSize=0;
            b.FlatAppearance.MouseOverBackColor=Color.FromArgb(238,243,248);
            b.FlatAppearance.MouseDownBackColor=Color.FromArgb(228,236,245);
            // Clean header: no vertical separators, no tinted sort column.
            // Label in ink, sort arrow small and gray, one bottom hairline.
            b.Paint+=(_,e)=>{
                var g=e.Graphics;
                using var bottom=new Pen(Color.FromArgb(226,232,240),BarArt.Edge);
                g.DrawLine(bottom,0,b.Height-BarArt.Edge,b.Width,b.Height-BarArt.Edge);
                string label=labels2[index];
                int pad=index==0?NamePad:UI.Px(9);
                int labelW=BarArt.Width(label,b.Font);
                int x=index==1?b.Width-UI.Px(9)-labelW-(arrows[index].Length>0?UI.Px(14):0):pad;
                BarArt.Text(g,label,b.Font,new Rectangle(x,0,labelW+UI.Px(2),b.Height),UI.PageMuted);
                if(arrows[index].Length>0)
                {
                    g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    int cx=x+labelW+UI.Px(9),cy=b.Height/2,w=UI.Px(4),h=UI.Px(3);
                    using var tri=new SolidBrush(Color.FromArgb(120,138,158));
                    g.FillPolygon(tri,arrows[index]=="\u2191"
                        ?new[]{new Point(cx,cy-h),new Point(cx-w,cy+h),new Point(cx+w,cy+h)}
                        :new[]{new Point(cx,cy+h),new Point(cx-w,cy-h),new Point(cx+w,cy-h)});
                }
                if(index<3 && (hoverEdge==index||dragColumn==index))
                {
                    g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    var grip=new Rectangle(b.Width-UI.Px(7),b.Height/2-UI.Px(9),UI.Px(4),UI.Px(18));
                    using var fill=new SolidBrush(dragColumn==index?UI.Accent:Color.FromArgb(170,186,202));
                    using var path=new System.Drawing.Drawing2D.GraphicsPath();
                    path.AddArc(grip.X,grip.Y,grip.Width,grip.Width,180,180);
                    path.AddArc(grip.X,grip.Bottom-grip.Width,grip.Width,grip.Width,0,180);
                    path.CloseFigure();g.FillPath(fill,path);
                }
            };
            b.Click+=(_,_)=>{if(!dragged)SortRequested?.Invoke(current==ascending[index]?descending[index]:
                current==descending[index]?ascending[index]:index==1||index==2?descending[index]:ascending[index]);};
            b.MouseMove+=(_,e)=>{
                if(dragColumn==index)
                {
                    int logical=WidthOf(index,Width-SystemInformation.VerticalScrollBarWidth);
                    int delta=(int)Math.Round((e.X-dragStartX)/Math.Max(0.5,UI.Scale));
                    int startLogical=(int)Math.Round(dragStartWidth/Math.Max(0.5,UI.Scale));
                    Manual[index]=Math.Max(UiPrefs.ColMin[index],Math.Min(UiPrefs.ColMax[index],startLogical+delta));
                    if(logical!=WidthOf(index,Width-SystemInformation.VerticalScrollBarWidth)){dragged=true;Relayout();}
                }
                else {bool edge=index<3 && e.X>=b.Width-UI.Px(10);b.Cursor=edge?Cursors.VSplit:Cursors.Hand;int h=edge?index:-1;if(h!=hoverEdge){hoverEdge=h;b.Invalidate();}}
            };
            b.MouseDown+=(_,e)=>{
                dragged=false;
                if(e.Button==MouseButtons.Left && index<3 && e.X>=b.Width-UI.Px(10))
                {
                    dragColumn=index;dragStartX=e.X;
                    dragStartWidth=WidthOf(index,Width-SystemInformation.VerticalScrollBarWidth);
                    b.Capture=true;
                }
                else if(e.Button==MouseButtons.Right)ShowMenu();
            };
            b.MouseUp+=(_,e)=>{
                if(dragColumn!=index)return;
                dragColumn=-1;b.Capture=false;
                if(dragged)WidthsCommitted?.Invoke();
            };
            b.DoubleClick+=(_,_)=>{
                if(index<3 && b.PointToClient(Cursor.Position).X>=b.Width-UI.Px(10))
                {dragged=true;AutoFitRequested?.Invoke(index);}
            };
            Controls.Add(b);
        }
    }
    void ShowMenu()
    {
        var menu=new ContextMenuStrip();
        menu.Items.Add(W.Get("colAuto"),null,(_,_)=>{
            Array.Clear(Manual,0,4);Relayout();WidthsCommitted?.Invoke();});
        menu.Closed+=(_,_)=>menu.Dispose();
        menu.Show(Cursor.Position);
    }
    internal void Relayout()=>OnResize(EventArgs.Empty);
    // At the large tiers the thumbnail pushes the name start to 224/264
    // logical px, past the generic 220 name minimum. The displayed name
    // column therefore floors at name-start + 78 (72 of wrap width + gap),
    // so long names keep wrapping instead of sliding under the size column.
    // Display-only: Manual/persisted widths and the drag clamp keep the old
    // minimums, so returning to a smaller tier restores the stored width.
    internal static int NameFloorLogical=>Math.Max(UiPrefs.ColMin[0],
        (int)Math.Ceiling(NamePad/Math.Max(0.5,UI.Scale))+78);
    static int FloorLogical(int column)=>column==0?NameFloorLogical:UiPrefs.ColMin[column];
    static int Logical(int column)=>Math.Max(FloorLogical(column),Manual[column]>0?Manual[column]:
        column==0?Math.Max(UiPrefs.ColMin[0],Math.Min(560,AutoName)):defaults[column]);
    static int WidthOf(int column,int width)
    {
        int[] w=new int[4];
        for(int i=0;i<4;i++)w[i]=UI.Px(Logical(i));
        int total=w[0]+w[1]+w[2]+w[3];
        if(total>width && total>0)
        {
            // Narrow window: compress proportionally, never below minimums
            // until the window itself is narrower than the minimums.
            int[] min=new int[4];int minTotal=0;
            for(int i=0;i<4;i++){min[i]=UI.Px(FloorLogical(i));minTotal+=min[i];}
            if(width>=minTotal)
                for(int i=0;i<4;i++)w[i]=min[i]+(int)((long)(w[i]-min[i])*(width-minTotal)/Math.Max(1,total-minTotal));
            else if(width>min[0])
            {
                // Narrower than all minimums together (reachable at the
                // extra-large tier near the minimum window width): keep the
                // name floor so wrapping survives, squeeze the other three
                // columns proportionally below their minimums instead.
                int rest=width-min[0],others=w[1]+w[2]+w[3];
                w[0]=min[0];
                for(int i=1;i<4;i++)w[i]=others>0?(int)((long)w[i]*rest/others):0;
                w[3]+=rest-(w[1]+w[2]+w[3]);
            }
            else
                for(int i=0;i<4;i++)w[i]=(int)((long)w[i]*width/total);
        }
        return Math.Max(0,w[column]);
    }
    internal static int Edge(int column,int width)
    {
        int x=0;
        for(int i=0;i<column && i<4;i++)x+=WidthOf(i,width);
        return Math.Max(0,Math.Min(width,x));
    }
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if(Buttons==null)return;
        int width=Width-SystemInformation.VerticalScrollBarWidth;
        for(int i=0;i<4;i++)
        {
            int x=Edge(i,width);
            Buttons[i]?.SetBounds(x,0,Math.Max(0,Edge(i+1,width)-x),Height);
        }
    }

    internal void UpdateSort(int value,bool force)
    {
        if(!force&&value==current)return;
        current=value;
        for(int i=0;i<4;i++)
        {
            var b=Buttons[i];
            labels2[i]=W.Get(labels[i]);
            arrows[i]=value==ascending[i]?"↑":value==descending[i]?"↓":"";
            b.Text="";b.AccessibleName=(labels2[i]+" "+arrows[i]).TrimEnd();
            b.ForeColor=UI.PageMuted;
            b.BackColor=UI.Page;
            b.Font=new Font(Font.FontFamily,Font.Size,FontStyle.Regular,GraphicsUnit.Pixel);
            b.Invalidate();
        }
    }
}

internal sealed partial class GalleryGrid
{
    internal bool Details {get;private set;}
    int ListWidth=>Math.Max(1,ClientSize.Width-scroll.Width);
    internal bool Compact;
    int NameStart=>UI.Px(30)+ThumbW+UI.Px(14);
    // Row heights track the thumbnail tiers (large 120, extra large 140)
    // plus padding; compact keeps 6px total padding at those tiers.
    internal int ListHeight=>UI.Px((Compact?new[]{32,40,50,126,146}:new[]{38,50,64,132,152})[cardSize]);
    string autoSignature;
    CardCaptions listText;
    int listTextWidth,listTextSize=-1;
    internal void ChangeView(bool value,ViewPosition anchor)
    {
        if(Details==value)return;
        StopGesture();ClearHover();zoomItem=null;
        thumbGeneration++;ClearCache();
        Details=value;rowsDirty=true;
        if(anchor!=null)anchor=new ViewPosition(anchor.Path,anchor.Index,Details?0:UI.Px(18));
        resizePosition=anchor;
        LayoutRows(0,anchor);
    }

    internal bool SelectionVisible
    {
        get
        {
            int index=selected==null?-1:items.IndexOf(selected);
            return index>=0 && Cell(index).IntersectsWith(ClientRectangle);
        }
    }
    internal void RevealSelected()
    {
        int i=selected==null?-1:items.IndexOf(selected);
        if(i<0)return;
        var r=Cell(i);
        if(r.Top<0||r.Height>Height)ScrollTo(rowStarts[i/cols]);
        else if(r.Bottom>Height)ScrollTo(Offset+r.Bottom-Height+gap);
    }

    void MeasureAutoName()
    {
        if(listText==null)return;
        string signature=cardSize+":"+NameStart+":"+items.Count+":"+(items.Count>0?items[0].Path:"")+":"+
            (items.Count>1?items[items.Count-1].Path:"");
        if(signature==autoSignature)return;
        autoSignature=signature;
        var widths=items.Take(100)
            .Select(it=>TextRenderer.MeasureText(it.Name,listText.Detail).Width)
            .OrderBy(w=>w).ToArray();
        if(widths.Length==0)return;
        int p85=widths[Math.Min(widths.Length-1,(int)Math.Ceiling(widths.Length*0.85)-1)];
        int logical=(int)Math.Round((NameStart+p85+UI.Px(24))/Math.Max(0.5,UI.Scale));
        DetailHeader.AutoName=Math.Max(320,Math.Min(560,logical));
    }
    internal int AutoFitLogical(int column)
    {
        if(listText==null)return 0;
        var values=items.Take(200).Select(it=>column switch{
            0=>it.Name,
            1=>it.Info==null?"…":Stats.Format(it.Info.Bytes),
            2=>"2026-12-23 23:59",
            _=>it.DisplayType}).ToArray();
        if(values.Length==0)return 0;
        int widest=values.Max(v=>TextRenderer.MeasureText(v,listText.Detail).Width);
        int logical=(int)Math.Round((widest+(column==0?NameStart+UI.Px(24):UI.Px(30)))/Math.Max(0.5,UI.Scale));
        return Math.Max(UiPrefs.ColMin[column],Math.Min(UiPrefs.ColMax[column],logical));
    }
    internal void RefreshColumns(){rowsDirty=true;Invalidate();}
    void ArrangeList()
    {
        DetailHeader.NamePad=NameStart;
        MeasureAutoName();
        // Quantize the available name space to avoid re-measuring the whole
        // folder for each single pixel while dragging the window edge.
        int available=DetailHeader.Edge(1,ListWidth)-NameStart-UI.Px(6);
        int unit=UI.Px(16);
        int width=Math.Max(UI.Px(72),available/unit*unit);
        if(listText==null||width!=listTextWidth||cardSize!=listTextSize)
        {
            listText?.Dispose();
            listTextWidth=width;
            listTextSize=cardSize;
            listText=new CardCaptions(cardSize,width+UI.Px(20),true);
            rowsDirty=true;
        }
        if(!rowsDirty)return;
        cols=1;
        if(rowStarts.Length!=items.Count+1)rowStarts=new int[items.Count+1];
        int y=0;
        for(int i=0;i<items.Count;i++)
        {
            int h=Math.Max(ListHeight,Math.Max(ThumbH+UI.Px(Compact?6:12),listText.For(items[i]).Height+UI.Px(12)));
            rowStarts[i+1]=y=(int)Math.Min(int.MaxValue-1L,(long)y+h);
        }
        rowsDirty=false;
    }

    void PaintDetail(Graphics g, Rectangle row,Entry item)
    {
        bool chosen=IsMarked(item);
        Color ink=item.Hidden?UI.PageMuted:UI.PageInk;
        int rowIndex=items.IndexOf(item);
        Color page=UI.Page;
        Color Blend(Color c,double k)=>Color.FromArgb(255,(int)(page.R+(c.R-page.R)*k),(int)(page.G+(c.G-page.G)*k),(int)(page.B+(c.B-page.B)*k));
        using var fill=new SolidBrush(chosen?Blend(Color.FromArgb(180,205,240),0.55):hover==item?Blend(Color.FromArgb(200,220,245),0.4):rowIndex%2==1?Blend(Color.FromArgb(210,218,228),0.25):page);
        g.FillRectangle(fill,row);
        using var border=new SolidBrush(Color.FromArgb(241,245,249));
        g.FillRectangle(border,row.Left,row.Bottom-BarArt.Edge,row.Width,BarArt.Edge);
        int mid=row.Top+row.Height/2;
        int picW=ThumbW,picH=ThumbH;
        var pic=new Rectangle(NameStart-picW-UI.Px(10),mid-picH/2,picW,picH);
        var bmp=Picture(item);
        // No white plate: icon blends into the row, soft shadow gives depth.
        g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        var inner=pic;
        if(bmp==null)CardIcon.Draw(g,inner,item,true);
        else
        {
            double factor=Math.Min((double)inner.Width/bmp.Width,(double)inner.Height/bmp.Height);
            int w=Math.Max(1,(int)Math.Round(bmp.Width*factor)),h=Math.Max(1,(int)Math.Round(bmp.Height*factor));
            int x=inner.Left+(inner.Width-w)/2,y=inner.Top+(inner.Height-h)/2;
            using(var shadow=new SolidBrush(Color.FromArgb(36,30,45,65)))
                g.FillEllipse(shadow,x+w/8,y+h-UI.Px(5),Math.Max(4,w*3/4),UI.Px(6));
            g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            g.DrawImage(bmp,x,y,w,h);
        }
        var cap=listText.For(item);
        cap.Draw(g,new Rectangle(NameStart,mid-cap.Height/2,listText.Width,cap.Height),ink);
        void Text(int col,string value,Color color)
        {
            int x=DetailHeader.Edge(col,row.Width),to=DetailHeader.Edge(col+1,row.Width);
            var area=new Rectangle(x+UI.Px(9),row.Top,Math.Max(1,to-x-UI.Px(18)),row.Height);
            if(col==3 && !item.Folder && BarArt.Width(value,listText.Detail)>area.Width)
            {
                string ext=System.IO.Path.GetExtension(item.Name).TrimStart('.');
                if(ext.Length>0)value=ext.ToUpperInvariant();
            }
            TextRenderer.DrawText(g,value,listText.Detail,area,color,UI.Text|(col==1?TextFormatFlags.Right:0));
        }
        Text(1,item.Info==null?"…":item.Info.Partial?"~"+Stats.Format(item.Info.Bytes):Stats.Format(item.Info.Bytes),UI.PageMuted);
        Text(2,item.Changed.ToLocalTime().ToString("yyyy-MM-dd HH:mm",System.Globalization.CultureInfo.InvariantCulture),UI.PageMuted);
        Text(3,item.DisplayType,UI.PageMuted);
        PaintState(g,row,pic,item);
        if(chosen||DropFolder==item)
        {
            using var accent=new SolidBrush(DropFolder==item?Color.Teal:UI.Accent);
            g.FillRectangle(accent,0,row.Top,UI.Px(3),row.Height);
        }
    }
}
