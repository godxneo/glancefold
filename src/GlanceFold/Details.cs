using System;
using System.Drawing;
using System.Windows.Forms;

namespace GlanceFold;

internal sealed class DetailHeader:Panel
{
    static readonly string[] labels={"colName","colSize","colTime","colType"};
    // Keep the existing sort indices, including the file-count option at 7.
    static readonly int[] ascending={0,3,5,6},descending={1,2,4,8};
    internal readonly Button[] Buttons=new Button[4];
    internal event Action<int> SortRequested;
    int current=-1;

    internal DetailHeader()
    {
        Margin=Padding.Empty;Dock=DockStyle.Fill;BackColor=BarArt.Background;
        for(int i=0;i<4;i++)
        {
            int index=i;
            var b=Buttons[i]=new Button{FlatStyle=FlatStyle.Flat,BackColor=BarArt.Background,
                UseMnemonic=false,Cursor=Cursors.Hand,AutoEllipsis=true,
                TextAlign=i==1?ContentAlignment.MiddleRight:ContentAlignment.MiddleLeft};
            b.FlatAppearance.BorderSize=0;
            b.Click+=(_,_)=>SortRequested?.Invoke(current==ascending[index]?descending[index]:
                current==descending[index]?ascending[index]:index==1||index==2?descending[index]:ascending[index]);
            Controls.Add(b);
        }
    }
    internal static int Edge(int column,int width)
    {
        // Both header and body reserve the scrollbar lane, even for short folders.
        int type=Math.Min(UI.Px(185),Math.Max(UI.Px(106),width/6));
        int time=UI.Px(155),size=UI.Px(109);
        return Math.Max(0,column switch{0=>0,1=>width-type-time-size,2=>width-type-time,3=>width-type,_=>width});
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
            string arrow=value==ascending[i]?" ↑":value==descending[i]?" ↓":"";
            b.Padding=new Padding(UI.Px(i==0?15:6),0,UI.Px(6),0);
            b.Text=W.Get(labels[i])+arrow;
            b.ForeColor=arrow.Length>0?UI.Accent:UI.Muted;
        }
    }
}

internal sealed partial class GalleryGrid
{
    internal bool Details {get;private set;}
    int ListWidth=>Math.Max(1,ClientSize.Width-scroll.Width);
    int NameStart=>UI.Px(117);
    int ListHeight=>UI.Px(52);
    CardCaptions listText;
    int listTextWidth;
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

    void ArrangeList()
    {
        // Quantize the available name space to avoid re-measuring the whole
        // folder for each single pixel while dragging the window edge.
        int available=DetailHeader.Edge(1,ListWidth)-NameStart-UI.Px(6);
        int unit=UI.Px(16);
        int width=Math.Max(UI.Px(72),available/unit*unit);
        if(listText==null||width!=listTextWidth)
        {
            listText?.Dispose();
            listTextWidth=width;
            listText=new CardCaptions(2,width+UI.Px(20));
            rowsDirty=true;
        }
        if(!rowsDirty)return;
        cols=1;
        if(rowStarts.Length!=items.Count+1)rowStarts=new int[items.Count+1];
        int y=0;
        for(int i=0;i<items.Count;i++)
        {
            int h=Math.Max(ListHeight,listText.For(items[i]).Height+UI.Px(12));
            rowStarts[i+1]=y=(int)Math.Min(int.MaxValue-1L,(long)y+h);
        }
        rowsDirty=false;
    }

    void PaintDetail(Graphics g, Rectangle row,Entry item)
    {
        bool chosen=IsMarked(item);
        Color ink=item.Hidden?UI.Muted:UI.Ink;
        using var fill=new SolidBrush(chosen?Color.FromArgb(255,239,231):hover==item?BarArt.Background:Color.White);
        g.FillRectangle(fill,row);
        using var border=new SolidBrush(UI.Background);
        g.FillRectangle(border,row.Left,row.Bottom-BarArt.Edge,row.Width,BarArt.Edge);
        int mid=row.Top+row.Height/2;
        var pic=new Rectangle(UI.Px(39),mid-UI.Px(19),UI.Px(68),UI.Px(38));
        var bmp=Picture(item);
        if(bmp==null)CardIcon.Draw(g,pic,item);
        else
        {
            double factor=Math.Min((double)pic.Width/bmp.Width,(double)pic.Height/bmp.Height);
            int w=Math.Max(1,(int)Math.Round(bmp.Width*factor)),h=Math.Max(1,(int)Math.Round(bmp.Height*factor));
            g.DrawImage(bmp,pic.Left+(pic.Width-w)/2,pic.Top+(pic.Height-h)/2,w,h);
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
        Text(1,item.Info==null?"…":item.Info.Partial?"—":Stats.Format(item.Info.Bytes),ink);
        Text(2,item.Changed.ToLocalTime().ToString("yyyy-MM-dd HH:mm",System.Globalization.CultureInfo.InvariantCulture),UI.Muted);
        Text(3,item.DisplayType,UI.Muted);
        PaintState(g,row,pic,item);
        if(chosen||DropFolder==item)
        {
            using var accent=new SolidBrush(DropFolder==item?Color.Teal:UI.Accent);
            g.FillRectangle(accent,0,row.Top,UI.Px(3),row.Height);
        }
    }
}
