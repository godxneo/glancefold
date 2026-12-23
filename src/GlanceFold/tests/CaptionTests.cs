using System;
using System.IO;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using GlanceFold;
using Tab = GlanceFold.Tab;

internal static partial class GalleryTests
{
    static void GridKey(GalleryGrid grid,Keys key) =>
        typeof(GalleryGrid).GetMethod("OnKeyDown",BindingFlags.Instance|BindingFlags.NonPublic)
            .Invoke(grid,new object[]{new KeyEventArgs(key)});

    static void CaptionTests()
    {
        float original=UI.Scale;
        L10n.Load("zh");
        var dir=Folder("caption-data");
        var tab=new Tab(dir);
        var labels=new[]{
            "旅行照片与视频整理（杭州西湖和灵隐寺）2026 年春季",
            "项目_102_第一季度销售数据分析与总结_最终确认版.xlsx",
            "SummerTrip2026_WestLakePhotos_Backup_Final_001.jpg",
            "音乐收藏",
            "工作记录 & 项目进度安排（第二次修订）.docx",
            "2026年家庭纪念相册_春节聚会_高清原图.zip",
            "屏幕截图_2026-01-18_09-32-26.png",
            "动画素材（第 12 集）分镜草稿与光影参考",
            "abc_def_0123456789.verylongextension",
            "A&B  Fire 🔥 旅行 🏞️👨‍👩‍👧‍👦 📷 e\u0301 日本語 한국어.jpg",
            "2026_Project_Release_001___TheQuickBrownFoxJumpsOverTheLazyDog-00.zip",
            "اَلْعَرَبِيَّةُ — Français, Español, Українська 2026.pdf",
            new string('W',251)+".tif",
            new string('影',250)+".webp"
        };
        var data=new List<Entry>();
        foreach (string label in labels)
        {
            bool folder=Path.GetExtension(label).Length==0;
            string path=Path.Combine(dir,label);
            FileSystemInfo info;
            if (folder) info=Directory.CreateDirectory(path);
            else { File.WriteAllText(path,"sample");info=new FileInfo(path); }
            data.Add(new Entry(tab,info,folder,new CancellationToken(true)){
                Info=new Stats{Count=128, Bytes=folder ? 2580000000L : 6300000L}
            });
        }

        foreach (float scale in new[]{1f,1.25f,1.5f,2f})
        {
            UI.Scale=scale;
            using var g=new GalleryGrid();
            g.Size=new Size(UI.Px(1200),UI.Px(670));
            g.Bind(data,false,0,"");
            g.CreateControl();
            for (int size=0;size<5;size++)
            {
                g.SetCardSize(size);
                int longest=0;
                for(int i=0;i<data.Count;i++)
                {
                    var card=g.Cell(i);
                    var caption=g.CaptionAt(i);
                    var area=g.CaptionArea(card,caption);
                    var info=g.InfoArea(card);
                    if (string.Concat(caption.Lines)!=labels[i] || !card.Contains(area) || !card.Contains(info)
                        || area.Bottom+UI.Px(4)>info.Top) throw new Exception("overlap or incomplete name "+size+" "+i);
                    if (caption.LineHeight>UI.Px(42) || caption.LineHeight<UI.Px(11) || info.Height>UI.Px(36))
                        throw new Exception("out of range metrics "+caption.LineHeight+" / "+info.Height);
                    longest=Math.Max(longest,caption.Lines.Length);
                    foreach (var line in caption.Lines)
                    {
                        Size used=TextRenderer.MeasureText(line,caption.Font,new Size(32767,32767),CardCaption.Flags);
                        if (used.Width>area.Width || used.Height>caption.LineHeight || line.Length==0 ||
                            char.IsLowSurrogate(line[0]) || char.IsHighSurrogate(line[line.Length-1]) ||
                            line.StartsWith("\u0301",StringComparison.Ordinal) || line.StartsWith("\u200d",StringComparison.Ordinal) || line.EndsWith("\u200d",StringComparison.Ordinal))
                            throw new Exception("lost glyph "+scale+" "+size+" "+i+" "+line+" "+used+" / "+area.Width+" x "+caption.LineHeight);
                    }
                }
                Check(longest>2,"full names at scale "+scale+" size "+size+" (max "+longest+" lines)");
                if (scale==1 || (scale==1.5f && size==2))
                {
                    g.Bind(data.Take(8).ToList(),false,0,"");
                    int end=0;
                    for(int i=0;i<8;i++)
                        if (g.Cell(i).Top<=g.Cell(0).Bottom+UI.Px(40)) end=g.Cell(i).Bottom;
                    g.Height=end+UI.Px(18);
                    Snapshot(g,"names-"+(int)(scale*100)+"-"+size);
                    g.Height=UI.Px(670);
                    g.Bind(data,false,0,"");
                }
            }
        }
        UI.Scale=1f;
        using (var grid=new GalleryGrid())
        {
            var mixed=new List<Entry>();
            for(int i=0;i<176;i++) mixed.Add(data[i%17==0?13:i%8]);
            grid.Size=new Size(1200,495);
            grid.Bind(mixed,false,0,"");
            var scroll=grid.Controls.OfType<VScrollBar>().Single();
            grid.CreateControl();
            for(int s=0;s<5;s++)
            {
                grid.SetCardSize(s);
                for(int i=0;i<mixed.Count;i++)
                {
                    int top=grid.Cell(i).Top+grid.Offset;
                    scroll.Value=Math.Min(Math.Max(0,top-16),scroll.Maximum-scroll.LargeChange+1);
                    var r=grid.Cell(i);
                    var point=new Point(r.Left+4,r.Top+5);
                    if (grid.Hit(point)!=mixed[i] || grid.Hit(new Point(point.X,r.Top-2))!=null)
                        throw new Exception("bad hit on mixed heights at "+s+" "+i);
                }
                scroll.Value=scroll.Maximum-scroll.LargeChange+1;
                Check(grid.Cell(mixed.Count-1).Bottom<=grid.Height,"last row and hit testing size "+s);
            }
            grid.SetCardSize(0);
            grid.Height=180;
            scroll.Value=0;
            typeof(GalleryGrid).GetMethod("OnMouseWheel",BindingFlags.Instance|BindingFlags.NonPublic)
                .Invoke(grid,new object[]{new MouseEventArgs(MouseButtons.None,0,16,16,-120)});
            Check(grid.Offset>0 && grid.Offset<=grid.Height/2,"wheel never skips the visible text in a short window");
            scroll.Value=0;
            Entry opened=null;
            grid.Open+=x=>opened=x;
            GridKey(grid,Keys.Home);
            scroll.Value=grid.Cell(0).Height-10;
            GridKey(grid,Keys.Enter);
            Check(opened==null && grid.Cell(0).Top>=0,"Enter first aligns a clipped tall card");
            GridKey(grid,Keys.Enter);
            Check(opened==mixed[0],"Enter can open a card taller than the viewport");
        }

        MixedGalleryTests();
        UI.Scale=original;
    }

    static void MixedGalleryTests()
    {
        var folder=Folder("mixed-photos");
        var source=Path.Combine(folder,"0.png");
        ImageFile(source,Color.Teal);
        var tab=new Tab(folder);
        var items=new List<Entry>();
        for(int i=0;i<171;i++)
        {
            string name=(i+1).ToString("000")+"_"+(i%13==0 ? new string('影',85) : "拍摄原图")+".png";
            var file=Path.Combine(folder,name);
            File.Copy(source,file);
            items.Add(new Entry(tab,new FileInfo(file),false,CancellationToken.None));
        }

        using var grid=new GalleryGrid{Size=new Size(1240,680)};
        grid.CreateControl();
        var scroll=grid.Controls.OfType<VScrollBar>().Single();
        void Place(int index) =>
            scroll.Value=Math.Min(scroll.Maximum-scroll.LargeChange+1,grid.Offset+grid.Cell(index).Top-18);
        grid.Bind(items,false,0,"");
        Place(100);
        var point=grid.Cell(100).Location;
        point.Offset(14,14);
        int y=grid.Cell(100).Top;
        grid.SetCardSize(3,true,point);
        grid.SetCardSize(4,true,point);
        Check(grid.Cell(100).Top==y,"mixed-height rows preserve card 101 through rapid zoom");
        grid.Width=860;grid.Width=1240;
        Check(grid.Cell(100).Top==y,"mixed-height rows restore position after resize");
        var position=grid.CapturePosition();
        grid.Bind(items.Take(1).ToList(),false,0,"");
        grid.Bind(items,false,0,"",position);
        Check(grid.Cell(100).Top==y,"mixed-height rows retain position via a single image");
        GridKey(grid,Keys.Home);
        Place(160);
        Entry opened=null;
        grid.Open+=entry=>opened=entry;
        GridKey(grid,Keys.Enter);
        Check(opened==null && grid.Cell(0).Top>=0,"offscreen selection scrolls before opening");
        GridKey(grid,Keys.Enter);
        Check(opened==items[0],"second Enter opens only the selected item");
        opened=null;
        scroll.Value=grid.Cell(0).Height*3/4;
        GridKey(grid,Keys.Enter);
        Check(opened==null && grid.Cell(0).Top>=0,"less than half-visible selection does not open");
        GridKey(grid,Keys.Enter);
        Check(opened==items[0],"second Enter after revealing clipped card");

        for (int size=3;size<=4;size++)
        {
            grid.SetCardSize(size);
            var visited=new HashSet<Entry>();
            for(int i=0;i<items.Count;i++)
            {
                if (visited.Contains(items[i])) continue;
                Place(i);
                var visible=Enumerable.Range(0,items.Count)
                    .Where(k=>grid.Cell(k).IntersectsWith(grid.ClientRectangle)).ToArray();
                Until(()=>visible.All(k=>grid.Picture(items[k])!=null),"mixed-height covers");
                foreach (var k in visible)
                {
                    if (grid.Picture(items[k]).Width<grid.Cell(k).Width) throw new Exception("stale thumbnail "+k);
                    visited.Add(items[k]);
                }
            }
            Check(visited.Count==171 && grid.Cached<=grid.CacheLimit,"171 photos at native target resolution, size "+size);
        }
        GridKey(grid,Keys.End);
        Check(grid.Cell(170).Bottom<=grid.Height && grid.Picture(items[170])!=null,"End reaches the final variable row");
    }
}
