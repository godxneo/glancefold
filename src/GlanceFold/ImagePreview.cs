using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace GlanceFold;

internal sealed class ImagePreview : Form
{
    readonly Entry[] files;
    int index,generation;
    bool loading,closed,failed;
    Bitmap picture;
    float zoom=1;
    Point shift,drag;
    internal ImagePreview(Entry[] files,Entry item)
    {
        this.files=files;
        index=Math.Max(0,Array.IndexOf(files,item));
        StartPosition=FormStartPosition.CenterParent;
        ShowInTaskbar=false;
        BackColor=Color.FromArgb(19,27,37);
        ForeColor=Color.White;
        DoubleBuffered=true;
        ResizeRedraw=true;
        var area=Screen.FromPoint(Cursor.Position).WorkingArea;
        Size=new Size(area.Width*4/5,area.Height*4/5);
        MinimumSize=new Size(320,240);
        Shown+=(_,_)=>Step(0);
    }
    internal static Bitmap LoadPicture(string path)
    {
        try
        {
            using var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);
            using var image=Image.FromStream(stream,false,false);
            if((long)image.Width*image.Height>100000000)return ShellThumb.Get(path,1800,1200);
            if(image.PropertyIdList.Contains(274))
            {
                var flags=new[]{0,0,4,2,6,5,1,7,3};
                int orientation=image.GetPropertyItem(274).Value[0];
                if(orientation<flags.Length)image.RotateFlip((RotateFlipType)flags[orientation]);
            }
            double factor=Math.Min(1,4096d/Math.Max(image.Width,image.Height));
            var copy=new Bitmap(Math.Max(1,(int)(image.Width*factor)),Math.Max(1,(int)(image.Height*factor)));
            try { using var g=Graphics.FromImage(copy);g.DrawImage(image,0,0,copy.Width,copy.Height);return copy; }
            catch { copy.Dispose(); throw; }
        }
        catch { return ShellThumb.Get(path,1800,1200); }
    }
    async void Step(int delta)
    {
        index=(index+delta+files.Length)%files.Length;
        generation++;
        picture?.Dispose();picture=null;
        failed=false;zoom=1;shift=Point.Empty;
        Text=files[index].Name+"    "+(index+1)+" / "+files.Length+"     ←   →    ·   Esc";
        Invalidate();
        if(loading)return;
        loading=true;
        try
        {
            while(!closed)
            {
                int id=generation;
                string path=files[index].Path;
                Bitmap image=null;
                try { image=await Task.Run(()=>LoadPicture(path)); } catch(Exception) { }
                if(closed || id!=generation){image?.Dispose();continue;}
                picture=image;failed=image==null;
                Invalidate();break;
            }
        }
        finally {loading=false;}
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if(picture==null)
        {
            TextRenderer.DrawText(e.Graphics,W.Get(failed?"image":"busy"),Font,ClientRectangle,ForeColor,UI.Text|TextFormatFlags.HorizontalCenter);
            return;
        }
        float fit=Math.Min((float)ClientSize.Width/picture.Width,(float)ClientSize.Height/picture.Height);
        int w=Math.Max(1,(int)(picture.Width*fit*zoom)),h=Math.Max(1,(int)(picture.Height*fit*zoom));
        e.Graphics.InterpolationMode=InterpolationMode.HighQualityBicubic;
        e.Graphics.DrawImage(picture,(ClientSize.Width-w)/2+shift.X,(ClientSize.Height-h)/2+shift.Y,w,h);
    }
    protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);drag=e.Location;}
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if(e.Button==MouseButtons.Left && zoom>1)
        {shift.Offset(e.X-drag.X,e.Y-drag.Y);drag=e.Location;Invalidate();}
    }
    protected override void OnMouseDoubleClick(MouseEventArgs e){zoom=1;shift=Point.Empty;Invalidate();}
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        float old=zoom;
        zoom=Math.Max(1,Math.Min(10,zoom*(e.Delta>0 ? 1.2f : 1/1.2f)));
        int x=e.X-ClientSize.Width/2,y=e.Y-ClientSize.Height/2;
        shift=zoom==1 ? Point.Empty : new Point(x-(int)((x-shift.X)*zoom/old),y-(int)((y-shift.Y)*zoom/old));
        Invalidate();
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys key)
    {
        if(key==Keys.Left || key==Keys.Right){Step(key==Keys.Left?-1:1);return true;}
        if(key==Keys.Escape || key==Keys.Space)
        {if(((long)msg.LParam&0x40000000)==0)Close();return true;}
        return base.ProcessCmdKey(ref msg,key);
    }
    protected override void Dispose(bool disposing)
    {
        if(disposing){closed=true;picture?.Dispose();picture=null;}
        base.Dispose(disposing);
    }
}
