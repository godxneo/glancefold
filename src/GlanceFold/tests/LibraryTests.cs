using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using GlanceFold;
using Tab=GlanceFold.Tab;

internal static partial class GalleryTests
{
    static void LibraryTests()
    {
        AppearanceTests();
        SessionTests();
        string folder=Folder("Library");
        string sub=Folder(@"Library\Projects & More");
        string second=Folder(@"Elsewhere\Projects & More");
        var pref=new Settings(Folder("LibraryPrefs"));
        pref.SaveLanguage("zh");
        pref.SaveCardSize(2);
        pref.SaveFolders(new[]{new Tab(folder),new Tab(second)});
        for(int i=1;i<=171;i++)ImageFile(Path.Combine(folder,"Trip "+i+".png"),i==100?Color.Red:Color.Teal);
        string longer=string.Concat(Enumerable.Repeat("年度旅行摄影资料Backup2026",10))+".txt";
        File.WriteAllText(Path.Combine(folder,longer),"abc");
        File.WriteAllText(Path.Combine(folder,"foo.md"),"abcde");
        ImageFile(Path.Combine(sub,"Project.png"),Color.Red);
        var originalScale=UI.Scale;
        using var panel=new Panel{Size=new Size(4000,2400)};
        MainForm Create(float scale=1f)
        {
            var form=new MainForm(pref,null,scale){TopLevel=false};
            panel.Controls.Add(form);
            form.ClientSize=new Size(UI.Px(1240),UI.Px(780));
            form.Visible=true;Pump(320);WaitFor(form);
            return form;
        }
        using(var f=Create())
        {
            var g=f.Grid;
            Check(!g.Details && !pref.Details && !f.Bookmarks.Any() && f.ViewSize.Enabled,"existing user starts with cards and no bookmarks");
            var primary=f.Active;
            f.Star.PerformClick();
            Check(f.Star.Text=="★"&&pref.ReadBookmarks().SequenceEqual(new[]{folder}),"star persists current folder");
            f.Switch(f.All);Shortcut(f,Keys.Control|Keys.D);
            Check(!f.Star.Enabled&&f.Bookmarks.Count==1,"aggregate view cannot be bookmarked");
            f.Switch(primary);
            f.EnterFolder(g.Items.First(x=>x.Folder));WaitFor(f);
            Shortcut(f,Keys.Control|Keys.D);
            Check(f.Bookmarks.Count==2&&pref.ReadBookmarks()[1]==sub,"bookmark nested folder via keyboard");
            f.Switch(f.Tabs[1]);f.ToggleBookmark();
            var labels=f.Library.Items.OfType<ToolStripButton>().Where(b=>b.Tag is string).Select(b=>b.Text).ToArray();
            Check(labels.Length==3&&labels.Distinct().Count()==3,"duplicate leaf names distinguished");
            Check(f.MoveBookmark(folder,3)&&pref.ReadBookmarks().SequenceEqual(new[]{sub,second,folder})
                &&f.Library.Items.OfType<ToolStripButton>().Where(b=>b.Tag is string)
                    .Select(b=>(string)b.Tag).SequenceEqual(new[]{sub,second,folder}),
                "bookmark drag reorder persists to bookmarks.txt");
            Check(!f.MoveBookmark(folder,3)&&f.MoveBookmark(folder,0)
                &&pref.ReadBookmarks().SequenceEqual(new[]{folder,sub,second}),
                "bookmark reorder no-op and restore order");
            f.OpenBookmark(sub);f.OpenBookmark(sub);
            Check(f.Active==primary&&f.Tabs.Count==2&&f.Active.Current==sub,"reuse already open subfolder");
            f.OpenBookmark(folder);WaitFor(f);
            Check(f.Active==primary&&primary.Current==folder&&f.Tabs.Count==2,"bookmark returns to original root without duplicate tabs");
            f.Back();WaitFor(f);
            Check(f.Active.Current==sub,"bookmark root navigation can go back");
            f.CloseTab(primary);
            Check(f.Bookmarks.Count==3 && pref.ReadFolders().Count==1,"closing a tab preserves its bookmarks");
            var shortcut=f.Library.Items.OfType<ToolStripButton>().Single(b=>(string)b.Tag==folder);
            shortcut.PerformClick();WaitFor(f);
            Check(f.Active.Current==folder&&f.Tabs.Count==2,"reopen closed folder from visible bookmark");
            f.RemoveBookmark(second);
            Check(f.Tabs.Count==2&&Directory.Exists(second)&&!pref.ReadBookmarks().Contains(second),"unpin leaves tab and disk intact");
            f.Search.Text="Trip";Pump(290);
            var bar=g.Controls.OfType<VScrollBar>().Single();
            bar.Value=g.Offset+g.Cell(100).Top-18;
            Check(g.Items[100].Name=="Trip 101.png","natural sort at 101");
            g.Choose(g.Items[100],Keys.None);g.Choose(g.Items[103],Keys.Control);
            f.Details.PerformClick();Pump(80);
            Check(g.Details&&pref.Details&&f.Columns.Visible&&f.ViewSize.Enabled&&g.SelectedCount==2
                &&g.Cell(100).IntersectsWith(g.ClientRectangle)&&f.Search.Text=="Trip","cards to details preserves anchor, selection and search");
            Check(g.Cell(101).Top==g.Cell(100).Bottom && g.Hit(new Point(58,g.Cell(100).Top+5))==g.Items[100],"one item per row and full row hit testing");
            Until(()=>g.Picture(g.Items[100])!=null,"load compact thumbnail");
            Check(g.Picture(g.Items[100]).Width<=UI.Px(80)&&g.Cached<g.Items.Count,"list uses only small visible previews and neighbors");
            Shortcut(f,Keys.Control|Keys.D1);
            Until(()=>g.Picture(g.Items[100])!=null,"card thumbnail replacement");
            Check(!g.Details&&g.SelectedCount==2&&g.Picture(g.Items[100]).Width>=g.Cell(100).Width
                &&g.Cell(100).IntersectsWith(g.ClientRectangle),"return to sharp cards at item 101");
            for(int j=0;j<8;j++)f.SetDetails(j%2==0);
            Shortcut(f,Keys.Control|Keys.D2);Pump(120);
            Check(g.SelectionVisible&&g.Details&&g.CardSizeIndex==2&&pref.CardSize==2,"rapid swaps keep selection visible and original card size");
            int rowH=g.Cell(100).Height;
            f.ViewSize.SelectedIndex=4;Pump(80);
            Check(g.Details&&g.CardSizeIndex==4&&g.Cell(100).Height>rowH,"view size works in details: row height grows");
            Check(g.Cell(100).Height>=UI.Px(152)&&DetailHeader.NamePad==UI.Px(264)
                &&f.Columns.Buttons[0].Width>=DetailHeader.NamePad,
                "extra-large details thumbnail and header name offset sync");
            f.ViewSize.SelectedIndex=0;Pump(80);
            Check(g.Cell(100).Height<rowH,"view size works in details: row height shrinks");
            f.ViewSize.SelectedIndex=2;Pump(80);
            g.ClearSelection();
            g.Choose(g.Items[0],Keys.None);
            int opens=0;g.Opening=_=>null;
            f.Launch=e=>System.Threading.Interlocked.Increment(ref opens);
            GridKey(g,Keys.Enter);Pump(40);
            Check(opens==0&&g.Cell(0).Top==0,"Enter first reveals offscreen list selection");
            GridKey(g,Keys.Enter);Until(()=>opens==1,"Enter opens once in details");
            GridKey(g,Keys.End);Pump(100);
            Check(g.Cell(170).Bottom<=g.Height&&g.Current==g.Items[170],"last list item accessible");
            f.Search.Clear();Pump(300);
            int[] first={1,2,4,6},again={0,3,5,8};
            for(int i=0;i<4;i++)
            {
                f.Columns.Buttons[i].PerformClick();
                Check(f.Active.Sort==first[i] && f.Sort.SelectedIndex==first[i] && f.Columns.Buttons[i].AccessibleName.Contains(i==3?"↑":"↓"),"column first direction "+i);
                f.Columns.Buttons[i].PerformClick();
                Check(f.Active.Sort==again[i] && f.Sort.SelectedIndex==again[i] && f.Columns.Buttons[i].AccessibleName.Contains(i==3?"↓":"↑"),"column reverse "+i);
            }
            Check(g.Items.Select(x=>x.DisplayType).Distinct().Count()>=4,"extension in type column");
            f.Sort.SelectedIndex=0;
            int k=g.Items.ToList().FindIndex(x=>x.Name==longer);
            f.ClientSize=new Size(680,590);Pump(45);
            Check(k>0&&g.Cell(k).Height>g.Cell(0).Height&&g.Cell(k-1).Bottom==g.Cell(k).Top
                &&(k==g.Items.Count-1||g.Cell(k+1).Top==g.Cell(k).Bottom),"long list filename expands its own row");
            f.ViewSize.SelectedIndex=4;Pump(80);
            Check(g.Cell(k).Height>g.Cell(0).Height
                &&f.Columns.Buttons[0].Width>=DetailHeader.NamePad+UI.Px(72),
                "narrow extra-large details keeps long-name wrap width");
            f.ViewSize.SelectedIndex=2;Pump(80);
            g.ClearSelection();
            f.Switch(f.Tabs[0]);f.Sort.SelectedIndex=8;f.Switch(f.Tabs[1]);
            Check(f.Sort.SelectedIndex==0&&f.Columns.Buttons[0].AccessibleName.Contains("↑"),"restore per-tab order and arrow");
            f.CloseTab(f.Tabs[1]);f.CloseTab(f.Tabs[0]);
            Check(f.Tabs.Count==0&&pref.ReadBookmarks().Count==2&&pref.ReadFolders().Count==0,"close all without losing pins");
        }
        using(var f=Create(1.5f))
        {
            Check(f.Tabs.Count==0&&f.Bookmarks.Count==2&&f.Grid.Details,"restart with only bookmarks and remember details");
            f.OpenBookmark(folder);WaitFor(f);
            Check(f.Grid.Items.Count==174&&f.Active.Current==folder,"restore bookmarked directory after restart");
            var moved=Path.Combine(folder,"Renamed");
            Directory.Move(sub,moved);
            typeof(MainForm).GetMethod("Redirect",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(f,new object[]{sub,moved});
            Check(pref.ReadBookmarks().Contains(moved)&&!pref.ReadBookmarks().Contains(sub),"rename updates saved bookmark");
            for(int j=0;j<16;j++)f.OpenBookmark(folder);
            Check(f.Tabs.Count==1,"repeated bookmark clicks never duplicate tabs");
            f.ClientSize=new Size(UI.Px(660),UI.Px(610));
            for(int i=0;i<10;i++)
            {
                f.Language.SelectedIndex=i+1;Pump(25);
                Check(f.Columns.Buttons.All(b=>b.Visible&&Inside(f,b)&&b.Width>0)
                    && f.Cards.Placement==ToolStripItemPlacement.Main && f.Details.Placement==ToolStripItemPlacement.Main
                    && f.Grid.Height>0 && f.Star.Visible,"narrow details in "+L10n.Codes[i]);
            }
            Snapshot(f,"list-narrow");
        }
        pref.SaveBookmarks(Enumerable.Range(0,40).Select(n=>Path.Combine(folder,"Offline bookmark "+n)).Concat(new[]{folder,folder.ToUpperInvariant()}));
        using(var f=Create())
        {
            f.ClientSize=new Size(670,560);Pump(75);
            Check(f.Bookmarks.Count==41&&f.Library.Items.Cast<ToolStripItem>().Any(b=>b.Placement==ToolStripItemPlacement.Overflow)
                && f.Cards.Placement==ToolStripItemPlacement.Main&&f.Details.Placement==ToolStripItemPlacement.Main,"overflow bookmarks and case-insensitive deduplication");
            f.OpenBookmark(f.Bookmarks[0]);WaitFor(f);
            Check(f.Active.Error!=null&&f.Bookmarks.Count==41,"offline bookmark preserved");
            Directory.CreateDirectory(f.Bookmarks[0]);f.OpenBookmark(f.Bookmarks[0]);WaitFor(f);
            Check(f.Active.Error==null&&f.Tabs.Count==2,"offline bookmark can reconnect");
        }
        using(var f=Create())
        {
            f.OpenBookmark(folder);WaitFor(f);
            int total=f.Grid.Items.Count;
            f.FilterChips[2].PerformClick();Pump(60);
            Check(f.Active.TypeFilter==2&&f.Grid.Items.All(e=>e.Kind=="图片")
                &&f.FilterChips[0].Text.EndsWith(" "+total),"image chip filters current directory with counts");
            f.Search.Text="Trip 17";Pump(290);
            Check(f.Grid.Items.Count==3&&f.Grid.Items.All(e=>e.Kind=="图片"),"search text and type filter combine");
            Shortcut(f,Keys.Alt|Keys.D6);Pump(60);
            Check(f.Active.TypeFilter==5&&f.Grid.Items.Count==0,"Alt+6 documents chip, no match under search");
            f.Search.Clear();Pump(290);
            Check(f.Grid.Items.Count==2&&f.Grid.Items.All(e=>e.Kind=="文档"),"documents remain after clearing search");
            f.Switch(f.All);Pump(60);
            Check(f.All.TypeFilter==0,"type filter is per tab");
            f.Switch(f.Tabs[0]);Pump(60);
            Check(f.Active.TypeFilter==5,"returning restores tab filter");
            Shortcut(f,Keys.Escape);Pump(60);
            Check(f.Active.TypeFilter==0&&f.Grid.Items.Count==total,"Escape clears type filter");
        }
        UI.Scale=originalScale;L10n.Load("zh");
    }
}
