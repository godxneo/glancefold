using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace GlanceFold;

internal static class BarArt
{
    public static readonly Color Line = Color.FromArgb(213,221,230);
    public static readonly Color Background = Color.FromArgb(236,241,246);
    public static readonly Color Hover = Color.FromArgb(247,250,253);
    public static readonly Color Hint = Color.FromArgb(97,117,141);
    public static int Edge => Math.Max(1,UI.Px(1));
    // Paint the whole client rectangle first. A native button or combo may
    // otherwise leave its square corners visible under the rounded surface.
    public static void Round(Graphics g,Rectangle bounds,Color fill,int radius)
    {
        int diameter=Math.Min(Math.Min(bounds.Width,bounds.Height),radius*2);
        if(diameter<2)return;
        using var p=new GraphicsPath();
        int x=bounds.X,y=bounds.Y,right=bounds.Right-diameter,bottom=bounds.Bottom-diameter;
        p.AddArc(x,y,diameter,diameter,180,90);
        p.AddArc(right,y,diameter,diameter,270,90);
        p.AddArc(right,bottom,diameter,diameter,0,90);
        p.AddArc(x,bottom,diameter,diameter,90,90);
        p.CloseFigure();
        using var brush=new SolidBrush(fill);
        g.FillPath(brush,p);
    }
    public static void Face(Graphics g,Rectangle bounds,Color fill,bool focus,Color outside)
    {
        if(bounds.Width<4||bounds.Height<4)return;
        using var bg=new SolidBrush(outside);
        g.FillRectangle(bg,bounds);
        var state=g.Save();
        g.SmoothingMode=SmoothingMode.AntiAlias;
        g.PixelOffsetMode=PixelOffsetMode.Half;
        int radius=UI.Px(6);
        Round(g,bounds,focus?UI.Accent:Line,radius);
        Round(g,Rectangle.Inflate(bounds,-Edge,-Edge),fill,radius-Edge);
        g.Restore(state);
    }
    public static void Text(Graphics g, string text, Font font, Rectangle area, Color color, bool centered=false)
    {
        if (area.Width<=0 || area.Height<=0) return;
        TextRenderer.DrawText(g,text,font,area,color,UI.Text | (centered ? TextFormatFlags.HorizontalCenter : TextFormatFlags.Left));
    }
    public static int Width(string text,Font font) => TextRenderer.MeasureText(text,font,new Size(32767,2048), TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine).Width;
    public static void Glyph(Graphics g,string name,Rectangle box,Color color)
    {
        var state=g.Save();
        g.SmoothingMode=SmoothingMode.AntiAlias;
        g.TranslateTransform(box.X+box.Width/2f,box.Y+box.Height/2f);
        g.ScaleTransform(UI.Scale,UI.Scale);
        using var pen=new Pen(color,1.8f){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round};
        using var brush=new SolidBrush(color);
        switch (name)
        {
            case "star": case "pinned":
                var points=new PointF[10];
                for(int i=0;i<10;i++)
                {
                    double a=i*Math.PI/5-Math.PI/2;
                    float r=i%2==0?10f:3.82f;
                    points[i]=new PointF(r*(float)Math.Cos(a),r*(float)Math.Sin(a));
                }
                g.FillPolygon(brush,points);
                break;
            case "settings":
                for(int i=0;i<8;i++){g.DrawLine(pen,0,-7,0,-9);g.RotateTransform(45);}
                g.DrawEllipse(pen,-7,-7,14,14);g.DrawEllipse(pen,-2.5f,-2.5f,5,5);break;
            case "search":
                g.DrawEllipse(pen,-8,-8,12,12); g.DrawLine(pen,2.5f,2.5f,8,8); break;
            case "next": case "down":
                if(name=="down")g.RotateTransform(90);
                g.DrawLines(pen,new[]{new Point(-2,-4),new Point(2,0),new Point(-2,4)});break;
            case "refresh":
                g.DrawArc(pen,-6,-6,12,12,-12,315);
                g.DrawLines(pen,new[]{new Point(5,-8),new Point(5,-4),new Point(1,-4)});break;
            case "back":case "forward":case "up":
                if(name=="forward")g.RotateTransform(180);
                if(name=="up")g.RotateTransform(90);
                g.DrawLine(pen,-6,0,7,0);
                g.DrawLines(pen,new[]{new Point(-1,-5),new Point(-6,0),new Point(-1,5)});break;
        }
        g.Restore(state);
    }
}

internal sealed class BarButton : Button
{
    internal readonly string Symbol;
    bool hover;
    internal BarButton(string symbol="")
    {
        Symbol=symbol;
        FlatStyle=FlatStyle.Flat;
        FlatAppearance.BorderSize=0;
        Margin=Padding.Empty; UseMnemonic=false;
        BackColor=Color.White; ForeColor=UI.Ink;
        Cursor=Cursors.Hand; DoubleBuffered=true;
    }
    protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);if(!hover){hover=true;Invalidate();}}
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);if(hover){hover=false;Invalidate();}}
    protected override void OnPaint(PaintEventArgs e)
    {
        var g=e.Graphics;
        var ink=Enabled ? UI.Ink : BarArt.Hint;
        var bg=hover&&Enabled ? BarArt.Hover : Color.White;
        BarArt.Face(g,ClientRectangle,bg,Focused&&ShowFocusCues,Parent?.BackColor??Color.White);
        var area=Rectangle.Inflate(ClientRectangle,-UI.Px(3),0);
        if(Symbol.Length==0 && (Text=="★"||Text=="☆"))
        {
            BarArt.Glyph(g,Text=="★"?"pinned":"star",ClientRectangle,Text=="★"?Color.FromArgb(232,160,32):Color.FromArgb(182,192,204));
        }
        else if(Symbol.Length!=0)
        {
            int icon=UI.Px(21);
            int x=Math.Max(area.Left, (Width-icon-BarArt.Width(Text,Font))/2);
            BarArt.Glyph(g,Symbol,new Rectangle(x,0,icon,Height),ink);
            area.X=x+icon;
            area.Width=Width-area.X-UI.Px(2);
            BarArt.Text(g,Text,Font,area,ink);
        }
        else BarArt.Text(g,Text,Font,area,ink,true);
    }
}

// Keep the Windows list, keyboard navigation and accessibility, but render its
// collapsed face with the same metrics as the other controls.
internal class BarCombo : ComboBox
{
    internal BarCombo()
    {
        DropDownStyle=ComboBoxStyle.DropDownList;
        DrawMode=DrawMode.OwnerDrawFixed;
        FlatStyle=FlatStyle.Flat;
        Margin=Padding.Empty;
        MaxDropDownItems=12;
        ForeColor=UI.Ink;
        BackColor=Color.White;
        DoubleBuffered=true;
    }
    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        e.DrawBackground();
        if(e.Index<0 || e.Index>=Items.Count) return;
        var box=Rectangle.Inflate(e.Bounds,-UI.Px(5),0);
        BarArt.Text(e.Graphics,GetItemText(Items[e.Index]),Font,box,e.ForeColor);
    }

    protected virtual void Face(Graphics g)
    {
        BarArt.Face(g,ClientRectangle,Color.White,Focused&&ShowFocusCues,Parent?.BackColor??Color.White);
        int arrow=UI.Px(26), pad=UI.Px(8);
        BarArt.Text(g,Text,Font,new Rectangle(pad,0,Width-pad-arrow,Height),UI.Ink);
        BarArt.Glyph(g,"down",new Rectangle(Width-arrow,0,arrow,Height),UI.Muted);
    }
    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if(m.Msg!=0x000F && m.Msg!=0x0317 && m.Msg!=0x0318) return;
        if (!IsHandleCreated || IsDisposed || Width<=1) return;
        if(m.Msg==0x000F)
        {
            using var g=Graphics.FromHwnd(Handle);
            Face(g);
        }
        else if ((m.Msg==0x0317 || m.Msg==0x0318) && m.WParam!=IntPtr.Zero)
        {
            using var g=Graphics.FromHdc(m.WParam);
            Face(g);
        }
    }
    protected override void OnSelectedIndexChanged(EventArgs e){base.OnSelectedIndexChanged(e); Invalidate();}
    protected override void OnDropDownClosed(EventArgs e){base.OnDropDownClosed(e); Invalidate();}
    protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e); Invalidate();}
    protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e); Invalidate();}
}

internal sealed class HintBox : TextBox
{
    internal string Hint;
    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if(m.Msg!=0x000F && m.Msg!=0x0317 && m.Msg!=0x0318) return;
        if (!IsHandleCreated || IsDisposed || TextLength!=0 || Focused || string.IsNullOrEmpty(Hint)) return;
        if(m.Msg==0x000F)
        {
            using var g=Graphics.FromHwnd(Handle);
            BarArt.Text(g,Hint,Font,ClientRectangle,BarArt.Hint);
        }
        else if ((m.Msg==0x0317 || m.Msg==0x0318) && m.WParam!=IntPtr.Zero)
        {
            using var g=Graphics.FromHdc(m.WParam);
            BarArt.Text(g,Hint,Font,ClientRectangle,BarArt.Hint);
        }
    }
    protected override void OnTextChanged(EventArgs e){base.OnTextChanged(e);Invalidate();}
    protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
    protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
}

internal sealed class SearchField : Panel
{
    internal readonly HintBox Input=new HintBox { BorderStyle=BorderStyle.None,ForeColor=UI.Ink };
    internal readonly Button ClearButton=new Button {
        FlatStyle=FlatStyle.Flat, ForeColor=UI.Muted, Text="×", Visible=false,
        Margin=Padding.Empty, Cursor=Cursors.Hand, TabStop=false
    };
    internal SearchField()
    {
        BackColor=Color.White;DoubleBuffered=true;
        ClearButton.FlatAppearance.BorderSize=0;
        ClearButton.FlatAppearance.MouseOverBackColor=BarArt.Hover;
        Controls.AddRange(new Control[]{Input,ClearButton});
        ClearButton.Click+=(_,_)=>{ Input.Clear(); Input.Focus(); };
        Input.TextChanged+=(_,_)=>{
            ClearButton.Visible=Input.TextLength!=0;
            PositionInput();
        };
        Input.GotFocus+=(_,_)=>Invalidate();
        Input.LostFocus+=(_,_)=>Invalidate();
        Click+=(_,_)=>Input.Focus();
    }
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        PositionInput();
    }
    void PositionInput()
    {
        if(Input==null || ClearButton==null) return;
        int left=UI.Px(35), r=BarArt.Edge;
        ClearButton.SetBounds(Width-Height+r,r,Math.Max(1,Height-2*r),Math.Max(1,Height-2*r));
        int end=Input.TextLength==0 ? Width-UI.Px(8) : ClearButton.Left-UI.Px(3);
        Input.SetBounds(left,(Height-Input.PreferredHeight)/2,Math.Max(1,end-left),Input.PreferredHeight);
        Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        BarArt.Face(e.Graphics,ClientRectangle,Color.White,Input.Focused,Parent?.BackColor??Color.White);
        BarArt.Glyph(e.Graphics,"search",new Rectangle(0,0,UI.Px(35),Height),UI.Accent);
    }
}

internal sealed class BreadcrumbField : Panel
{
    internal readonly TextBox Input=new TextBox {BorderStyle=BorderStyle.None,Visible=false,ForeColor=UI.Ink};
    readonly List<(string text,string path)> parts = new();
    readonly List<(Rectangle area,string path)> links=new();
    string path, all;
    internal event Action<string> Navigate;
    internal event Action Edit;
    internal BreadcrumbField()
    {
        DoubleBuffered=true;BackColor=Color.White;
        Controls.Add(Input);
        SetStyle(ControlStyles.ResizeRedraw,true);
    }
    internal void SetPath(string value,string allLabel)
    {
        if (path==value && all==allLabel) return;
        path=value;all=allLabel;parts.Clear();links.Clear();
        AccessibleName=value??allLabel;
        if (value!=null)
        {
            string root=Path.GetPathRoot(value)??"";
            parts.Add((root.TrimEnd('\\'),root));
            string built=root;
            foreach (string part in value.Substring(root.Length).Split(new[]{'\\','/'},StringSplitOptions.RemoveEmptyEntries))
            {
                built=Path.Combine(built,part);
                parts.Add((part,built));
            }
        }
        Invalidate();
    }
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if(Input==null) return;
        int pad=UI.Px(10);
        Input.SetBounds(pad,(Height-Input.PreferredHeight)/2,Math.Max(1,Width-pad*2),Input.PreferredHeight);
        links.Clear();
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g=e.Graphics;
        BarArt.Face(g,ClientRectangle,Color.White,Input.Visible,Parent?.BackColor??Color.White);
        links.Clear();
        if(Input.Visible) return;
        int x=UI.Px(10), end=Width-x, arrow=UI.Px(19);
        if(parts.Count==0)
        {
            BarArt.Text(g,all??"",Font,new Rectangle(x,0,end-x,Height),UI.Ink);
            return;
        }
        int last=parts.Count-1, start=last, free=end-x-BarArt.Width(parts[last].text,Font);
        while(start>0)
        {
            int w=BarArt.Width(parts[start-1].text,Font)+arrow;
            if(free<w+(start>1?UI.Px(38):0)) break;
            free-=w; start--;
        }
        if(start>0 && end-x>UI.Px(125))
        {
            var box=new Rectangle(x,0,UI.Px(18),Height);
            BarArt.Text(g,"…",Font,box,UI.Muted);
            links.Add((box,parts[start-1].path));
            x+=box.Width;
            BarArt.Glyph(g,"next",new Rectangle(x,0,arrow,Height),UI.Muted);
            x+=arrow;
        }
        for(int i=start;i<=last;i++)
        {
            var part=parts[i];
            int w=Math.Min(BarArt.Width(part.text,Font),end-x);
            var box=new Rectangle(x,0,w,Height);
            BarArt.Text(g,part.text,Font,box,i==last?UI.Ink:UI.Muted);
            if(i==last) break;
            links.Add((box,part.path));
            x+=w;
            BarArt.Glyph(g,"next",new Rectangle(x,0,arrow,Height),UI.Muted);
            x+=arrow;
        }
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Cursor=links.Any(p=>p.area.Contains(e.Location))?Cursors.Hand:Cursors.IBeam;
    }
    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if(e.Button!=MouseButtons.Left) return;
        foreach(var link in links)
            if(link.area.Contains(e.Location)){Navigate?.Invoke(link.path);return;}
        Edit?.Invoke();
    }
}
