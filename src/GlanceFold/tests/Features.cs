using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using GlanceFold;
using Tab = GlanceFold.Tab;

internal static partial class GalleryTests
{
    static void FeatureTests()
    {
        CaptionTests();
        var root=Folder("工作资料");
        var settings=new Settings(Folder("feature-settings"));
        var path=Folder(@"工作资料\旅行照片");
        var other=Folder("其他");
        var secondFolder=Folder(@"其他\工作计划");
        Folder(@"工作资料\.cache");
        Folder(@"工作资料\$Recycle.Bin");
        Folder(@"工作资料\动画 2026");
        Folder(@"工作资料\旅行视频");
        ImageFile(Path.Combine(root,"项目_101.png"), Color.RoyalBlue);
        ImageFile(Path.Combine(root,"项目_102.png"), Color.Teal);
        settings.SaveLanguage("zh");
        settings.SaveFolders(new[]{new Tab(root)});
        using var host=new Panel { Size=new Size(5800,2000) };
        foreach(float scale in new[]{1f,1.25f,1.5f})
        {
            using var window=new MainForm(settings,null,scale);
            window.TopLevel=false;
            host.Controls.Add(window);
            window.Visible=true;
            Pump(); WaitFor(window);
            window.Switch(window.All);
            int runs=0;
            foreach(int width in new[]{650,800,1000,1280,2560,3440})
            {
                window.Size=new Size(UI.Px(width),UI.Px(760));
                for(int i=0;i<=10;i++)
                {
                    window.Language.SelectedIndex=i;
                    Pump(12);
                    var controls=window.header.Controls.Cast<Control>().Where(c=>c.Visible).ToArray();
                    foreach(var c in controls)
                    {
                        if(!window.header.ClientRectangle.Contains(c.Bounds))
                            throw new Exception("outside "+width+" "+i+" "+c.Text+" "+c.Bounds+" "+window.header.Size);
                        foreach(var d in controls.Where(d=>d!=c))
                            if(c.Bounds.IntersectsWith(d.Bounds))
                                throw new Exception("overlap "+width+" "+i+" "+c.Text+"/"+d.Text+" "+c.Bounds+" "+d.Bounds);
                    }
                    var gear=window.header.Controls.OfType<BarButton>().Single(b=>b.Symbol=="settings");
                    if(gear.Left<window.searchBar.Right || window.Language.Right!=gear.Right || window.languageLabel.Right>window.Language.Left)
                        throw new Exception("right column mismatch");
                    if (controls.Where(c=>c is BarButton || c is BarCombo || c is SearchField || c is BreadcrumbField)
                        .Any(c=>c.Height!=window.Sort.Height))
                        throw new Exception("height mismatch "+width+" "+scale);
                    if(window.FilterChips.Any(chip=>!window.FilterBar.ClientRectangle.Contains(chip.Bounds)))
                        throw new Exception("filter clipped "+width+" "+i+" "+scale);
                    if(window.Search.Width<=20 || window.Grid.Height<=0) throw new Exception("bad size");
                    if (i==0 && width==1280) Snapshot(window.header,"system-"+(int)(scale*100));
                    if(i==1 && (width==650 || width==1280 || width==3440) || (i==7 && width==650))
                        Snapshot(window.header,"header-"+(int)(scale*100)+"-"+width+"-"+i);
                    if(i==1 && width==1280 && window.header.Height>UI.Px(110)) throw new Exception("unexpected extra row");
                    ++runs;
                }
            }
            Check(runs==66,"header fits 6 widths x 11 language choices at "+scale);
            window.Language.SelectedIndex=1;
            window.Switch(window.Tabs[0]);
            window.Size=new Size(UI.Px(1280),UI.Px(770));
            Pump(90);Snapshot(window.header,"path-"+(int)(scale*100));
        }
        using var f=new MainForm(settings,null);
        f.TopLevel=false;host.Controls.Add(f);f.Visible=true;Pump();WaitFor(f);
        f.Switch(f.Tabs[0]);
        Check(f.Grid.Items.Count==5,"hidden items off");
        f.showHidden.Checked=true;WaitFor(f);
        Check(settings.ShowHidden && f.Grid.Items.Any(x=>x.Hidden && x.Name==".cache") && f.Grid.Items.All(x=>!x.Name.StartsWith("$")),"hidden toggle and exclusions");
        f.showHidden.Checked=false;WaitFor(f);
        Check(!settings.ShowHidden && new Settings(Folder("feature-settings")).ReadFolders().Single()==root,"settings reread");
        f.AddPaths(new[]{other});WaitFor(f);
        Check(new Settings(Folder("feature-settings")).ReadFolders().SequenceEqual(new[]{root,other}),"add and save folders");
        f.Switch(f.Tabs[0]);Shortcut(f,Keys.Control|Keys.L);Check(f.addressBar.Input.Visible,"Ctrl+L");
        f.addressBar.Input.Text=path;Shortcut(f,Keys.Escape);Check(!f.addressBar.Input.Visible && f.Active.Current==root,"Esc address");
        Shortcut(f,Keys.Control|Keys.L);f.addressBar.Input.Text=path;Shortcut(f,Keys.Enter);WaitFor(f);
        Check(f.Active.Current==path,"jump to address");
        f.Back();WaitFor(f);Check(f.Active.Current==root,"back to root");
        f.Forward();WaitFor(f);Check(f.Active.Current==path,"forward to address");f.Back();WaitFor(f);
        f.Search.Text="旅行";Pump(300);
        Check(f.Grid.Items.Count==2 && f.searchBar.ClearButton.Visible,"filter shows a clear button");
        f.EnterFolder(f.Grid.Items.First(x=>x.Path==path));WaitFor(f);
        f.Back();WaitFor(f);Check(f.Search.Text=="旅行" && f.Grid.Items.Count==2,"query after returning");
        f.Back();Pump(270);Check(f.Search.Text=="" && f.Grid.Items.Count==5,"Back clears search");
        f.Forward();WaitFor(f);Check(f.Active.Current==path,"forward to previous result");f.Back();WaitFor(f);
        f.Search.Clear();Pump(220);

        f.Switch(f.All);
        f.EnterFolder(f.Grid.Items.Single(x=>x.Path==secondFolder));WaitFor(f);
        f.Back();WaitFor(f);f.Forward();WaitFor(f);
        Check(f.Active==f.Tabs[1] && f.Active.Current==secondFolder,"All reopens latest result across tabs");
        f.Back();WaitFor(f);f.Switch(f.Tabs[0]);Pump();

        f.Search.Text="项目_102"; Pump(280);
        Check(f.Grid.Items.Single().Name=="项目_102.png","search includes numbered names");
        f.searchBar.ClearButton.PerformClick(); Pump(280);
        Check(f.Search.Text=="" && !f.searchBar.ClearButton.Visible && f.Grid.Items.Count==5,"one-click clear restores the full list");
        f.Language.SelectedIndex=0;
        Check(L10n.FollowSystem && f.Language.Items.Count==11 && settings.Language=="","follow system language");
        var sample=new Settings(Folder("drive-format"));
        sample.SaveFolders(new[]{new Tab(@"F:\"),new Tab(@"G:\")});
        Check(new Settings(Folder("drive-format")).ReadFolders().SequenceEqual(new[]{@"F:\",@"G:\"}),"drive roots round trip without scanning");
    }
}
