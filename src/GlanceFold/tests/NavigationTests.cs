using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using GlanceFold;
using Tab = GlanceFold.Tab;

internal static partial class GalleryTests
{
    static void NavigationRegression()
    {
        var settings = new Settings(Folder("navigation-settings"));
        var root = Folder("Navigation");
        var single = Folder("Other");
        ImageFile(Path.Combine(single,"photo.png"), Color.Teal);
        for (int i=1; i<=165; i++)
            Directory.CreateDirectory(Path.Combine(root,"Trip "+i.ToString("000")));
        settings.SaveFolders(new[] {new Tab(root), new Tab(single)});
        settings.SaveLanguage("zh");
        settings.SaveCardSize(4);
        using var host = new Panel { Size = new Size(3600,2200) };
        using var f = new MainForm(settings,null);
        f.TopLevel = false;
        host.Controls.Add(f);
        f.Size = new Size(UI.Px(1280),UI.Px(510));
        f.Visible = true;
        Pump(400);
        WaitFor(f);
        var g = f.Grid;
        var scroll = g.Controls.OfType<VScrollBar>().Single();
        Rectangle Card(int index) => (Rectangle)typeof(GalleryGrid)
            .GetMethod("Cell", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(g,new object[]{ index });
        int Item() => g.Items.ToList().FindIndex(e=>e.Name=="Trip 101");
        int Top() => Card(Item()).Top;
        int topMargin = 2 * UI.Px(9);
        var owner = f.Tabs[0];
        scroll.Value = UI.Px(65);
        f.EnterFolder(g.Items[0]); WaitFor(f);
        f.Back(); WaitFor(f);
        Check(scroll.Value==UI.Px(65),"first row offset survives back");

        foreach (int extra in new[]{0,1,20,60,110})
        {
            scroll.Value = scroll.Value + Top() - topMargin - extra;
            int before = scroll.Value;
            f.Width=UI.Px(870); Pump(70);
            f.Width=UI.Px(1280); Pump(70);
            Check(scroll.Value==before, "resize with previous row visible "+extra);
            f.EnterFolder(g.Items[Item()]); WaitFor(f);
            f.Back(); WaitFor(f);
            Check(scroll.Value==before, "back with previous row visible "+extra);
        }
        int saved = Top();
        f.Reload(); WaitFor(f);
        Check(Top()==saved, "F5 preserves visible row and offset");
        for (int i=0;i<8;i++) Directory.CreateDirectory(Path.Combine(root,"Added "+i));
        f.Reload(); WaitFor(f);
        Check(Item()==108 && Top()==saved, "F5 tracks file name when earlier entries appear");
        f.Switch(f.Tabs[1]); Pump();
        f.Switch(owner); Pump();
        Check(Top()==saved, "switch via single image");

        f.Search.Text="Trip 0"; Pump(300);
        scroll.Value=UI.Px(78);
        f.Switch(f.All);
        f.Search.Text="Trip"; Pump(300);
        scroll.Value = scroll.Value + Top() - topMargin - 20;
        int allScroll = scroll.Value;
        Directory.CreateDirectory(Path.Combine(root,"Trip 101","Inside"));
        f.EnterFolder(g.Items[Item()]); WaitFor(f);
        f.EnterFolder(g.Items.Single()); WaitFor(f);
        f.Back(); WaitFor(f);
        Check(f.Active==owner && Path.GetFileName(owner.Current)=="Trip 101","nested back first");
        f.Back(); WaitFor(f);
        Check(f.Active==f.All && f.Search.Text=="Trip" && scroll.Value==allScroll && g.Items.Count==165,
            "nested back restores All, query, count and position");
        f.Switch(owner); Pump();
        Check(f.Search.Text=="Trip 0" && scroll.Value==UI.Px(78) && owner.History.Count==0,
            "All navigation preserves owner's independent search and position");
        f.Search.Clear(); Pump(300);
        scroll.Value = scroll.Value + Top() - topMargin;
        f.Reload();
        f.Switch(f.Tabs[1]); WaitFor(f);
        f.Switch(owner); WaitFor(f);
        Check(Top()==topMargin,"switch away during async refresh");
        scroll.Value=0;
        f.ViewSize.SelectedIndex=2;
        scroll.Value = scroll.Value + Top() - topMargin;
        var pt = Card(Item()).Location;
        pt.Offset(20,20);
        g.SetCardSize(3,true,pt);
        g.SetCardSize(4,true,pt);
        Check(Top()==topMargin,"two fast zoom steps preserve initial target");
        int anchor = g.AnchorIndex;
        scroll.Value += 4 * (Card(anchor).Height + topMargin);
        int next = g.AnchorIndex;
        pt = Card(next).Location;
        pt.Offset(20,20);
        g.SetCardSize(3,true,pt);
        Check(next!=anchor && Card(next).Top==topMargin,"manual scroll ends a zoom sequence");
    }
}

