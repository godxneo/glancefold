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
        AutoSize=false,Dock=DockStyle.Fill,Margin=Padding.Empty,BackColor=Color.White,
        RenderMode=ToolStripRenderMode.System,CanOverflow=true};
    internal readonly ToolStripButton Cards=new(),Details=new();
    readonly ToolStripLabel bookmarkLabel=new();
    readonly ToolStripButton pinAction=new(){Alignment=ToolStripItemAlignment.Right};
    readonly ContextMenuStrip bookmarkMenu=new();
    internal readonly DetailHeader Columns=new();
    internal List<string> Bookmarks {get;private set;}=new();
    bool bookmarksLocked;
    string activePin;
    void InitLibrary()
    {
        try{Bookmarks=store.ReadBookmarks();}
        catch(Exception ex) when(Scanner.IsFileError(ex))
        {
            bookmarksLocked=true;warnings.Add("bookmarks.txt");
        }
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

    void BindLibrary()
    {
        Cards.Text=W.Get("cards"); Details.Text=W.Get("details");
        Cards.ToolTipText=Cards.Text+"  Ctrl+1";
        Details.ToolTipText=Details.Text+"  Ctrl+2";
        bookmarkLabel.Text=W.Get("bookmarks");
        Library.SuspendLayout();
        try
        {
            foreach(var b in Library.Items.OfType<ToolStripButton>().Where(b=>b.Tag is string).ToArray())b.Dispose();
            Library.Items.Clear();
            Library.Items.AddRange(new ToolStripItem[]{Details,Cards,pinAction,bookmarkLabel});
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
                var b=new ToolStripButton(name.Replace("&","&&"))
                {
                    Tag=path,AccessibleName=path,ToolTipText=path,Padding=new Padding(UI.Px(8),0,UI.Px(8),0)
                };
                b.Click+=(_,_)=>OpenBookmark(path);
                b.MouseUp+=(_,e)=>{
                    if(e.Button!=MouseButtons.Right)return;
                    foreach(var old in bookmarkMenu.Items.Cast<ToolStripItem>().ToArray())old.Dispose();
                    bookmarkMenu.Items.Add(W.Get("bookmarkRemove"),null,(_,_)=>RemoveBookmark(path));
                    bookmarkMenu.Show(Cursor.Position);
                };
                Library.Items.Add(b);
            }
        }
        finally{Library.ResumeLayout(true);}
        activePin=null;
        RefreshLibrary(true);
    }
    static void Highlight(ToolStripButton b,bool active)
    {
        b.BackColor=active?Color.FromArgb(255,235,225):Color.White;
        b.ForeColor=active?UI.Accent:UI.Ink;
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
            layout.RowStyles[2].Height=value?UI.Px(35):0;
            Columns.Visible=value;
            ViewSize.Enabled=!value;
            viewSizeLabel.Enabled=!value;
        }
        finally{layout.ResumeLayout(true);}
        if(visible)Grid.RevealSelected();
        RefreshLibrary(true);
        if(save)
        {
            Save("view-mode.txt",()=>store.SaveDetails(value));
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
