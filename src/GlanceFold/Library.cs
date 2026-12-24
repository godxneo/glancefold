using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace GlanceFold;

internal sealed partial class MainForm
{
    internal readonly BarButton Star=new();
    internal readonly ToolStrip Library=new(){GripStyle=ToolStripGripStyle.Hidden,
        AutoSize=false,Dock=DockStyle.Fill,Margin=Padding.Empty,BackColor=Color.FromArgb(242,245,248),
        RenderMode=ToolStripRenderMode.System,CanOverflow=true};
    internal readonly ToolStripButton Cards=new(),Details=new();
    readonly ToolStripLabel bookmarkLabel=new();
    readonly ToolStripButton pinAction=new(){Alignment=ToolStripItemAlignment.Right};
    readonly ContextMenuStrip bookmarkMenu=new();
    internal readonly DetailHeader Columns=new();
    internal List<string> Bookmarks {get;private set;}=new();
    internal List<string> Recent {get;private set;}=new();
    internal AliasMap Aliases {get;private set;}=new();
    readonly ToolStripDropDownButton recentButton=new(){Alignment=ToolStripItemAlignment.Right};
    readonly ContextMenuStrip recentMenu=new();
    internal UiPrefs Ui {get;private set;}=new();
    internal TabColors Colors {get;private set;}=new();
    internal readonly BarButton HeaderCards=new(),HeaderDetails=new();
    bool bookmarksLocked;
    string activePin;
    // Bookmark drag-reorder state (main bar only; overflow items keep
    // click-to-switch). suppressBookmarkPath swallows the Click that
    // follows a drag drop/cancel so reordering never switches folders.
    string bookmarkDragPath, suppressBookmarkPath;
    Point bookmarkDragStart;
    bool bookmarkDragging, bookmarkDragCancelled;
    int bookmarkInsert=-1, bookmarkInsertX=-1, suppressBookmarkTick;
    void InitLibrary()
    {
        Ui=store.ReadUi();Colors=store.ReadColors();
        Aliases=store.ReadAliases();Recent=store.ReadRecent();
        Strip.AliasOf=path=>Aliases.For(path);
        recentButton.DropDownOpening+=(_,_)=>FillRecentMenu(recentButton);
        recentMenu.Opening+=(_,_)=>FillRecentMenu(recentMenu);
        Array.Copy(Ui.Cols,DetailHeader.Manual,4);
        Grid.Compact=Ui.Compact;
        ApplyBackground();
        Columns.WidthsCommitted+=()=>{
            Array.Copy(DetailHeader.Manual,Ui.Cols,4);
            Save("ui-prefs.txt",()=>store.SaveUi(Ui));
            Grid.RefreshColumns();
        };
        Columns.AutoFitRequested+=column=>{
            int width=Grid.AutoFitLogical(column);
            if(width<=0)return;
            DetailHeader.Manual[column]=width;
            Columns.Relayout();Grid.RefreshColumns();
            Array.Copy(DetailHeader.Manual,Ui.Cols,4);
            Save("ui-prefs.txt",()=>store.SaveUi(Ui));
        };
        Strip.ColorRequested+=(tab,point)=>ShowColorMenu(tab.Origin,point,null);
        foreach(var b in new[]{HeaderCards,HeaderDetails})
        {
            b.Visible=false;
            header.Controls.Add(b);
        }
        HeaderCards.Click+=(_,_)=>SetDetails(false);
        HeaderDetails.Click+=(_,_)=>SetDetails(true);
        try{Bookmarks=store.ReadBookmarks();}
        catch(Exception ex) when(Scanner.IsFileError(ex))
        {
            bookmarksLocked=true;warnings.Add("bookmarks.txt");
        }
        // Minimal insertion indicator: the same 3px accent bar the details
        // list uses for the selected row. No other drawing changes.
        Library.Paint+=(_,e)=>{
            if(!bookmarkDragging||bookmarkDragCancelled||bookmarkInsertX<0)return;
            using var bar=new SolidBrush(UI.Accent);
            e.Graphics.FillRectangle(bar,bookmarkInsertX,UI.Px(4),
                Math.Max(2,UI.Px(3)),Math.Max(1,Library.Height-UI.Px(8)));
        };
        pinAction.Click+=(_,_)=>ToggleBookmark();
        Star.Click+=(_,_)=>ToggleBookmark();
        Library.Font=headerFont;
        Library.Padding=new Padding(UI.Px(10),UI.Px(3),UI.Px(10),UI.Px(3));
        bookmarkLabel.ForeColor=UI.Muted;
        foreach(var button in new[]{Details,Cards})
        {
            button.Alignment=ToolStripItemAlignment.Right;
            button.Overflow=ToolStripItemOverflow.Never;
            button.Padding=new Padding(UI.Px(10),0,UI.Px(10),0);
            button.Click+=(_,_)=>SetDetails(button==Details);
        }
        Columns.Font=headerFont;
        Columns.SortRequested+=i=>Sort.SelectedIndex=i;
        SetDetails(store.Details,false);
    }

    internal void ApplyBackground()=>ApplyBackground(Ui.BgArgb);
    // Candidate-colour overload for the settings live preview: same repaint
    // path as the persisted colour, without mutating Ui.
    internal void ApplyBackground(int bgArgb)
    {
        UI.SetPage(bgArgb==0?Color.White:UiPrefs.Opaque(Color.FromArgb(bgArgb)));
        BackColor=UI.Page;layout.BackColor=UI.Page;header.BackColor=UI.Page;
        Grid.BackColor=UI.Page;Columns.BackColor=UI.Page;
        // Every band follows the page colour; leaving the filter/bookmark/
        // status/tab rows light made a black background read as grey.
        FilterBar.BackColor=UI.Page;Library.BackColor=UI.Page;Strip.BackColor=UI.Page;
        if(Status.Parent!=null)Status.Parent.BackColor=UI.Page;
        Status.ForeColor=UI.PageMuted;bookmarkLabel.ForeColor=UI.PageMuted;
        bookmarkLabel.BackColor=UI.Page;
        header.ForeColor=UI.PageInk;showHidden.ForeColor=UI.PageInk;
        sortLabel.ForeColor=viewSizeLabel.ForeColor=languageLabel.ForeColor=UI.PageMuted;
        foreach(var b in Columns.Buttons){b.BackColor=UI.Page;b.ForeColor=UI.PageMuted;}
        Grid.Invalidate();Columns.Invalidate(true);header.Invalidate(true);
        FilterBar.Invalidate(true);Library.Invalidate(true);Strip.Invalidate();
    }
    void BindLibrary()
    {
        ResetBookmarkDrag(false);
        Cards.Text=W.Get("cards"); Details.Text=W.Get("details");
        Cards.ToolTipText=Cards.Text+"  Ctrl+1";
        Details.ToolTipText=Details.Text+"  Ctrl+2";
        bookmarkLabel.Text=W.Get("bookmarks");
        recentButton.Text=W.Get("recent");
        recentButton.ToolTipText=W.Get("recent")+"  Ctrl+Shift+R";
        Library.SuspendLayout();
        try
        {
            foreach(var b in Library.Items.OfType<ToolStripButton>().Where(b=>b.Tag is string).ToArray())b.Dispose();
            Library.Items.Clear();
            Library.Items.AddRange(new ToolStripItem[]{Details,Cards,pinAction,recentButton,bookmarkLabel});
            var duplicates=new HashSet<string>(Bookmarks.GroupBy(Paths.Leaf,Paths.Compare)
                .Where(g=>g.Count()>1).Select(g=>g.Key),Paths.Compare);
            foreach(string path in Bookmarks)
            {
                var name=Paths.Leaf(path);
                string parent=Path.GetDirectoryName(path);
                if(duplicates.Contains(name)&&!string.IsNullOrEmpty(parent))name=Paths.Leaf(parent)+"\\"+name;
                if(name.Length>20)
                {
                    int start=name.Length-17;
                    if(char.IsLowSurrogate(name[start]))start++;
                    name="…"+name.Substring(start);
                }
                var b=new ToolStripButton(name.Replace("&","&&")+"   \u00d7")
                {
                    Tag=path,AccessibleName=path,
                    ToolTipText=path+"\n\u2605 "+W.Get("bookmarks")+"  \u00d7 "+W.Get("bookmarkRemove"),
                    Padding=new Padding(UI.Px(8),0,UI.Px(6),0),
                    DisplayStyle=ToolStripItemDisplayStyle.ImageAndText,
                    TextImageRelation=TextImageRelation.ImageBeforeText,
                    Image=BookmarkIcon(false)
                };
                // Direct \u00d7 close zone at the right edge: removes the bookmark
                // without switching to it (right-click menu still works too).
                bool closeHit=false;
                b.MouseDown+=(_,e)=>closeHit=e.Button==MouseButtons.Left&&b.Placement==ToolStripItemPlacement.Main&&e.X>=b.Width-UI.Px(24);
                b.MouseMove+=(_,e)=>{
                    if(b.Owner!=null)b.Owner.Cursor=e.X>=b.Width-UI.Px(24)?Cursors.Hand:Cursors.Default;
                };
                b.Click+=(_,_)=>{
                    if(Paths.Compare.Equals(suppressBookmarkPath,path)
                        && unchecked((uint)(Environment.TickCount-suppressBookmarkTick))<2000)
                    {suppressBookmarkPath=null;closeHit=false;return;}
                    if(closeHit){closeHit=false;RemoveBookmark(path);}else OpenBookmark(path);
                };
                b.MouseUp+=(_,e)=>{
                    if(e.Button!=MouseButtons.Right)return;
                    ShowColorMenu(path,Cursor.Position,()=>RemoveBookmark(path));
                };
                // Drag to reorder: starts only from the main bar and never
                // from the close zone, so click-switch, close-remove,
                // right-click colour and the overflow menu are unchanged.
                b.MouseDown+=(_,e)=>{
                    if(e.Button==MouseButtons.Right){if(bookmarkDragging)CancelBookmarkDrag();return;}
                    if(e.Button!=MouseButtons.Left||bookmarksLocked
                        ||b.Placement!=ToolStripItemPlacement.Main
                        ||e.X>=b.Width-UI.Px(24))return;
                    bookmarkDragPath=path;bookmarkDragging=false;bookmarkDragCancelled=false;
                    bookmarkInsert=-1;bookmarkInsertX=-1;
                    bookmarkDragStart=new Point(b.Bounds.Left+e.X,b.Bounds.Top+e.Y);
                };
                b.MouseMove+=(_,e)=>BookmarkDragMove(b,e);
                b.MouseUp+=(_,e)=>{if(e.Button==MouseButtons.Left)FinishBookmarkDrag(b,e);};
                Library.Items.Add(b);
            }
        }
        finally{Library.ResumeLayout(true);}
        activePin=null;
        ApplyUi();
        RefreshLibrary(true);
    }
    static Bitmap Swatch(Color? color)
    {
        var bmp=new Bitmap(Math.Max(8,UI.Px(12)),Math.Max(8,UI.Px(12)));
        using var g=Graphics.FromImage(bmp);
        using var fill=new SolidBrush(color==null?Color.White:TabColors.Tint(color.Value,0.55));
        g.FillRectangle(fill,0,0,bmp.Width,bmp.Height);
        using var pen=new Pen(color??UI.Background);
        g.DrawRectangle(pen,0,0,bmp.Width-1,bmp.Height-1);
        return bmp;
    }
    // Proper five-point star: gold for the current bookmark, gray otherwise.
    // Colour choice still shows as the button background tint (Highlight).
    static Bitmap BookmarkIcon(bool active)
    {
        int h=Math.Max(14,UI.Px(16));
        var bmp=new Bitmap(h,h);
        using var g=Graphics.FromImage(bmp);
        g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        var points=new PointF[10];
        float cx=h/2f,cy=h/2f,r=h/2f-0.5f;
        for(int i=0;i<10;i++)
        {
            double a=i*Math.PI/5-Math.PI/2;
            float rad=i%2==0?r:r*0.382f;
            points[i]=new PointF(cx+rad*(float)Math.Cos(a),cy+rad*(float)Math.Sin(a));
        }
        using var star=new SolidBrush(active?Color.FromArgb(232,160,32):Color.FromArgb(182,192,204));
        g.FillPolygon(star,points);
        return bmp;
    }
    void ShowColorMenu(string path,Point at,Action remove)
    {
        foreach(var old in bookmarkMenu.Items.Cast<ToolStripItem>().ToArray())old.Dispose();
        var parent=new ToolStripMenuItem(W.Get("color"));
        foreach(int argb in TabColors.Presets)
        {
            var color=Color.FromArgb(argb);
            parent.DropDownItems.Add(new ToolStripMenuItem("●",Swatch(color),
                (_,_)=>SetColor(path,color)));
        }
        parent.DropDownItems.Add(new ToolStripSeparator());
        parent.DropDownItems.Add(W.Get("colorCustom"),null,(_,_)=>{
            using var dialog=new ColorDialog{FullOpen=true,Color=Colors.For(path)??UI.Accent};
            if(dialog.ShowDialog(this)==DialogResult.OK)SetColor(path,dialog.Color);
        });
        parent.DropDownItems.Add(W.Get("colorReset"),null,(_,_)=>SetColor(path,null));
        bookmarkMenu.Items.Add(parent);
        if(remove==null)
        {
            bookmarkMenu.Items.Add(W.Get("aliasSet"),null,(_,_)=>{
                string name=Dialogs.Name(this,Aliases.For(path)??Paths.Leaf(path),false);
                if(name==null)return;
                Aliases.Set(path,name);
                Save("aliases.txt",()=>store.SaveAliases(Aliases));
                Render(Grid.Offset,false,Grid.CapturePosition(),true);
            });
            if(Aliases.For(path)!=null)
                bookmarkMenu.Items.Add(W.Get("aliasClear"),null,(_,_)=>{
                    Aliases.Set(path,null);
                    Save("aliases.txt",()=>store.SaveAliases(Aliases));
                    Render(Grid.Offset,false,Grid.CapturePosition(),true);
                });
        }
        if(remove!=null)bookmarkMenu.Items.Add(W.Get("bookmarkRemove"),null,(_,_)=>remove());
        bookmarkMenu.Show(at);
    }
    void SetColor(string path,Color? color)
    {
        Colors.Set(path,color);
        Save("tab-colors.txt",()=>store.SaveColors(Colors));
        BindLibrary();Render(Grid.Offset,false,Grid.CapturePosition(),true);
    }
    void Highlight(ToolStripButton b,bool active)
    {
        var color=b.Tag is string path?Colors.For(path):null;
        b.BackColor=color!=null?TabColors.Tint(color.Value,active?0.30:0.14)
            :active?Color.White:Color.FromArgb(242,245,248);
        b.ForeColor=UI.Ink;
        b.Font=headerFont;
        if(b.Tag is string){var old=b.Image;b.Image=BookmarkIcon(active);old?.Dispose();}
    }
    internal void ApplyUi()
    {
        bookmarkLabel.Visible=Ui.BookmarkBar==1;
        bookmarkLabel.BackColor=UI.Page;
        bookmarkLabel.ForeColor=UI.PageMuted;
        bookmarkLabel.Padding=new Padding(UI.Px(8),UI.Px(2),UI.Px(8),UI.Px(2));
        bool hidden=Ui.BookmarkBar==2;
        layout.RowStyles[1].Height=hidden?0:UI.Px(38);
        Library.Visible=!hidden;
        HeaderCards.Visible=HeaderDetails.Visible=hidden;
        HeaderCards.Text=W.Get("cards");HeaderDetails.Text=W.Get("details");
        Grid.Compact=Ui.Compact;
        Grid.RefreshColumns();
        LayoutBars();
    }
    internal void ToggleBookmarkBar()
    {
        Ui.BookmarkBar=Ui.BookmarkBar==2?Ui.LastVisible:2;
        if(Ui.BookmarkBar!=2)Ui.LastVisible=Ui.BookmarkBar;
        Save("ui-prefs.txt",()=>store.SaveUi(Ui));
        ApplyUi();
    }

    void RefreshLibrary(bool force=false)
    {
        Columns.UpdateSort(Active.Sort,force);
        if(!force && activePin==Active.Current)return;
        activePin=Active.Current;
        pinAction.Enabled=Star.Enabled=!allVisible&&!bookmarksLocked;
        bool pinned=Bookmarks.Contains(activePin,Paths.Compare);
        Star.Text=pinned?"★":"☆";
        Star.AccessibleName=W.Get(pinned?"bookmarkRemove":"bookmarkAdd");
        tip.SetToolTip(Star,Star.AccessibleName+"  Ctrl+D");
        pinAction.Text=(pinned?"− ":"+ ")+Star.AccessibleName;
        pinAction.ToolTipText=Star.AccessibleName+"  Ctrl+D";
        bookmarkLabel.ToolTipText=W.Get("bookmarkAdd")+"  Ctrl+D";
        foreach(var b in Library.Items.OfType<ToolStripButton>())
            Highlight(b,b!=pinAction && (b==Cards?!Grid.Details:b==Details?Grid.Details:Paths.Compare.Equals(activePin,b.Tag as string)));
    }

    internal void SetDetails(bool value,bool save=true)
    {
        if(value==Grid.Details && save)return;
        var anchor=Grid.CapturePosition();
        bool visible=Grid.SelectionVisible;
        layout.SuspendLayout();
        try
        {
            Grid.ChangeView(value,anchor);
            layout.RowStyles[3].Height=value?UI.Px(32):0;
            Columns.Visible=value;
            Columns.Relayout();Columns.Invalidate(true);
            ViewSize.Enabled=true;
            viewSizeLabel.Enabled=true;
        }
        finally{layout.ResumeLayout(true);}
        if(visible)Grid.RevealSelected();
        RefreshLibrary(true);
        if(save)
        {
            Save("view-mode.txt",()=>store.SaveDetails(value));
            SaveSession();
            Grid.Focus();
        }
    }

    internal void ToggleBookmark()
    {
        if(allVisible||bookmarksLocked||Active.Current==null)return;
        if(Bookmarks.Contains(Active.Current,Paths.Compare))RemoveBookmark(Active.Current);
        else CommitBookmarks(Bookmarks.Concat(new[]{Active.Current}));
    }
    internal void RemoveBookmark(string path)=>CommitBookmarks(Bookmarks.Where(p=>!Paths.Compare.Equals(p,path)));

    // Pure reorder: insertIndex is a position in the current list
    // (0..Count, before removal). Returns null for a no-op/unknown path.
    internal static List<string> ReorderedBookmarks(IReadOnlyList<string> list,string path,int insertIndex)
    {
        int from=-1;
        for(int i=0;i<list.Count;i++)if(Paths.Compare.Equals(list[i],path)){from=i;break;}
        if(from<0)return null;
        int to=Math.Max(0,Math.Min(list.Count,insertIndex));
        if(to>from)to--;
        if(to==from)return null;
        var next=list.ToList();
        next.RemoveAt(from);next.Insert(to,path);
        return next;
    }
    internal bool MoveBookmark(string path,int insertIndex)
    {
        if(bookmarksLocked)return false;
        var next=ReorderedBookmarks(Bookmarks,path,insertIndex);
        if(next==null)return false;
        CommitBookmarks(next); // persists order to bookmarks.txt and rebinds
        return Bookmarks.SequenceEqual(next);
    }
    int BookmarkInsertAt(int x,out int indicatorX)
    {
        var visible=Library.Items.OfType<ToolStripButton>()
            .Where(b=>b.Tag is string&&b.Placement==ToolStripItemPlacement.Main&&b.Visible)
            .OrderBy(b=>b.Bounds.Left).ToList();
        foreach(var b in visible)
            if(x<b.Bounds.Left+b.Bounds.Width/2)
            {indicatorX=b.Bounds.Left;return Bookmarks.FindIndex(p=>Paths.Compare.Equals(p,(string)b.Tag));}
        if(visible.Count==0){indicatorX=Library.Padding.Left;return Bookmarks.Count;}
        var last=visible[visible.Count-1];
        indicatorX=last.Bounds.Right;
        return Bookmarks.FindIndex(p=>Paths.Compare.Equals(p,(string)last.Tag))+1;
    }
    void BookmarkDragMove(ToolStripButton b,MouseEventArgs e)
    {
        if(bookmarkDragPath==null||bookmarkDragCancelled
            ||!Paths.Compare.Equals(bookmarkDragPath,b.Tag as string))return;
        if((e.Button&MouseButtons.Left)==0){ResetBookmarkDrag(true);return;}
        var point=new Point(b.Bounds.Left+e.X,b.Bounds.Top+e.Y);
        if(!bookmarkDragging)
        {
            // Same drag threshold as grid selection (SystemInformation.DragSize).
            if(Math.Abs(point.X-bookmarkDragStart.X)<=SystemInformation.DragSize.Width
                &&Math.Abs(point.Y-bookmarkDragStart.Y)<=SystemInformation.DragSize.Height)return;
            bookmarkDragging=true;
            suppressBookmarkPath=bookmarkDragPath;suppressBookmarkTick=Environment.TickCount;
            Library.ShowItemToolTips=false;
        }
        int insert=BookmarkInsertAt(point.X,out int indicatorX);
        if(insert!=bookmarkInsert||indicatorX!=bookmarkInsertX)
        {bookmarkInsert=insert;bookmarkInsertX=indicatorX;Library.Invalidate();}
        Library.Cursor=Cursors.Hand;
    }
    void FinishBookmarkDrag(ToolStripButton b,MouseEventArgs e)
    {
        if(bookmarkDragPath==null||!Paths.Compare.Equals(bookmarkDragPath,b.Tag as string))return;
        string path=bookmarkDragPath;
        bool drop=bookmarkDragging&&!bookmarkDragCancelled;
        int insert=bookmarkInsert;
        var point=new Point(b.Bounds.Left+e.X,b.Bounds.Top+e.Y);
        ResetBookmarkDrag(false);
        if(!drop)return;
        suppressBookmarkTick=Environment.TickCount;
        // Release outside the bar cancels; inside, persist the new order.
        if(insert>=0&&Library.ClientRectangle.Contains(point))MoveBookmark(path,insert);
        // Clear suppression after any Click raised by this same release.
        if(Library.IsHandleCreated)
            Library.BeginInvoke(new Action(()=>suppressBookmarkPath=null));
        else suppressBookmarkPath=null;
    }
    internal bool CancelBookmarkDrag()
    {
        if(bookmarkDragPath==null||!bookmarkDragging||bookmarkDragCancelled)return false;
        bookmarkDragCancelled=true;bookmarkInsert=-1;bookmarkInsertX=-1;
        suppressBookmarkTick=Environment.TickCount;
        Library.Cursor=Cursors.Default;Library.ShowItemToolTips=true;Library.Invalidate();
        return true;
    }
    void ResetBookmarkDrag(bool clearSuppress)
    {
        bookmarkDragPath=null;bookmarkDragging=false;bookmarkDragCancelled=false;
        bookmarkInsert=-1;bookmarkInsertX=-1;
        if(clearSuppress)suppressBookmarkPath=null;
        if(Library.IsHandleCreated){Library.Cursor=Cursors.Default;Library.ShowItemToolTips=true;Library.Invalidate();}
    }
    void RemapBookmarks(Func<string,string> map)
    {
        var updated=Bookmarks.Select(map).ToList();
        if(!updated.SequenceEqual(Bookmarks))CommitBookmarks(updated);
    }
    void CommitBookmarks(IEnumerable<string> paths)
    {
        if(bookmarksLocked)return;
        var next=paths.Distinct(Paths.Compare).ToList();
        Save("bookmarks.txt",()=>{
            store.SaveBookmarks(next);
            Bookmarks=next;
        });
        BindLibrary();
    }
    internal void OpenBookmark(string path)
    {
        if(!Bookmarks.Contains(path,Paths.Compare))return;
        OpenFolderPath(path);
    }
    internal void RecordRecent(string path)
    {
        if(path==null)return;
        var next=RecentList.Touch(Recent,path);
        if(next.SequenceEqual(Recent,Paths.Compare))return;
        Recent=next;
        Save("recent.txt",()=>store.SaveRecent(Recent));
    }
    internal void FillRecentMenu(object host)
    {
        var items=host is ToolStripDropDownButton b?b.DropDownItems
            :host is ToolStripMenuItem m?m.DropDownItems
            :((ContextMenuStrip)host).Items;
        foreach(var old in items.Cast<ToolStripItem>().ToArray())old.Dispose();
        foreach(string path in Recent)
        {
            string target=path;
            var item=new ToolStripMenuItem(Paths.Leaf(path)){ToolTipText=path};
            item.Click+=(_,_)=>{RestoreFromTray();OpenFolderPath(target);};
            items.Add(item);
        }
        if(Recent.Count>0)
        {
            items.Add(new ToolStripSeparator());
            items.Add(W.Get("recentClear"),null,(_,_)=>{
                Recent=new List<string>();
                Save("recent.txt",()=>store.SaveRecent(Recent));
            });
        }
        else items.Add(new ToolStripMenuItem(W.Get("recent")){Enabled=false});
    }
    internal void ShowRecentMenu(Point at)
    {
        recentMenu.Show(at); // Opening fills the items
    }
    internal void OpenFolderPath(string path)
    {
        var here=Paths.Compare.Equals(Active.Current,path)?Active:Tabs.FirstOrDefault(t=>Paths.Compare.Equals(t.Current,path));
        if(here!=null)
        {
            if(here.Error!=null)Scan(here);
            Switch(here);
        }
        else
        {
            var origin=Tabs.FirstOrDefault(t=>Paths.Compare.Equals(t.Origin,path));
            if(origin!=null)Visit(origin,path);
            else AddPaths(new[]{path});
        }
        Grid.Focus();
    }
}
