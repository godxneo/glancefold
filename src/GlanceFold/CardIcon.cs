using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace GlanceFold;

// Vector placeholders scale with the card and never depend on a font or shell extension.
internal static class CardIcon
{
    static readonly Color[] Colors={
        Color.FromArgb(42,121,196), Color.FromArgb(18,148,137),
        Color.FromArgb(112,90,193), Color.FromArgb(220,133,32),
        Color.FromArgb(205,87,68), Color.FromArgb(48,131,160)
    };

    static GraphicsPath Rounded(float x,float y,float width,float height,float d)
    {
        var path=new GraphicsPath();
        path.AddArc(x,y,d,d,180,90);path.AddArc(x+width-d,y,d,d,270,90);
        path.AddArc(x+width-d,y+height-d,d,d,0,90);path.AddArc(x,y+height-d,d,d,90,90);
        path.CloseFigure();
        return path;
    }

    internal static void Draw(Graphics g,Rectangle r,Entry item,bool clean=false)
    {
        var saved=g.Save();
        try
        {
            int hash=0;
            foreach(char c in item.Name)hash=unchecked(hash*31+c);
            var color=Colors[(uint)hash%(uint)Colors.Length];
            using var background=new SolidBrush(Color.FromArgb(32,color));
            using var face=new SolidBrush(color);
            using var back=new SolidBrush(ControlPaintDark(color));
            if(!clean)g.FillRectangle(background,r);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            float s=Math.Min(r.Width/128f,r.Height/100f);
            g.TranslateTransform(r.Left+r.Width/2f,r.Top+r.Height/2f);
            g.ScaleTransform(s,s);
            if(item.Folder)
            {
                using var tab=Rounded(-34,-26,30,24,8);
                using var body=Rounded(-34,-20,68,45,8);
                using var paper=Rounded(-29,-15,58,32,5);
                using var flap=Rounded(-35,-11,70,37,8);
                using(var sh=new SolidBrush(Color.FromArgb(40,20,35,55)))g.FillEllipse(sh,-30,24,60,8);
                g.FillPath(back,tab);g.FillPath(back,body);
                using(var paperBrush=new SolidBrush(Color.FromArgb(245,248,252)))g.FillPath(paperBrush,paper);
                g.FillPath(face,flap);
                using(var hi=new SolidBrush(Color.FromArgb(70,255,255,255)))g.FillPath(hi,Rounded(-35,-11,70,12,8));
            }
            else if(item.Kind=="视频")
            {
                using var panel=Rounded(-34,-23,68,46,10);
                g.FillPath(face,panel);
                g.FillPolygon(Brushes.White,new[]{new Point(-7,-11),new Point(12,0),new Point(-7,11)});
            }
            else
            {
                g.FillPolygon(face,new[]{new Point(-21,-27),new Point(7,-27),new Point(21,-13),new Point(21,27),new Point(-21,27)});
                g.FillPolygon(back,new[]{new Point(7,-27),new Point(7,-13),new Point(21,-13)});
                g.FillRectangle(Brushes.White,-13,-3,26,3);
                g.FillRectangle(Brushes.White,-13,6,19,3);
            }
        }
        finally {g.Restore(saved);}
    }
    static Color ControlPaintDark(Color c)=>Color.FromArgb(c.R*3/4,c.G*3/4,c.B*3/4);
}
