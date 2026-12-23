using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using GlanceFold;
using Tab = GlanceFold.Tab;

[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")] internal static partial class GalleryTests
{
    static int passed;
    static string temp, testOutputs;
    static void Check(bool ok, string msg)
    {
        if (!ok) throw new Exception("FAIL " + msg);
        Console.WriteLine("PASS " + msg);
        passed++;
    }
    static void Pump(int ms = 240)
    {
        var watch = Stopwatch.StartNew();
        do { Application.DoEvents(); Thread.Sleep(4); } while (watch.ElapsedMilliseconds < ms);
    }
    static void Until(Func<bool> check, string message, int timeout = 8000)
    {
        var clock = Stopwatch.StartNew();
        while (!check() && clock.ElapsedMilliseconds < timeout) Pump(12);
        if (!check()) throw new Exception("TIMEOUT " + message);
    }
    static string Folder(string leaf) => Directory.CreateDirectory(Path.Combine(temp, leaf)).FullName;
    static void ImageFile(string path, Color color, ImageFormat format = null)
    {
        using var image = new Bitmap(320, 180);
        using (var g = Graphics.FromImage(image)) g.Clear(color);
        image.Save(path, format ?? ImageFormat.Png);
    }
    static void Snapshot(Control c, string file)
    {
        using var image = new Bitmap(c.Width, c.Height);
        c.DrawToBitmap(image, new Rectangle(Point.Empty, c.Size));
        image.Save(Path.Combine(testOutputs, file + ".png"), ImageFormat.Png);
    }
    static void WaitFor(MainForm f)
    {
        Until(() => f.Tabs.All(t => !t.Scanning && !t.Calculating), "scan");
        Pump();
    }
    static bool Blue(MainForm f)
    {
        var item = f.Grid.Items.FirstOrDefault(t => t.Name == "blue.png");
        var image = item == null ? null : f.Grid.Picture(item);
        return image != null && image.GetPixel(12, 15).ToArgb() == Color.Blue.ToArgb();
    }
    static IEnumerable<Control> Desc(Control c)
    {
        foreach (Control child in c.Controls)
        {
            yield return child;
            foreach (var sub in Desc(child)) yield return sub;
        }
    }
    static bool Inside(Control root, Control c)
    {
        var p = c;
        var rect = new Rectangle(Point.Empty, c.Size);
        while (p != root)
        {
            rect.Offset(p.Left, p.Top);
            p = p.Parent;
            if (!p.ClientRectangle.Contains(rect)) return false;
        }
        return true;
    }

    static void Pointer(Control c, string method, int x, int y)
    {
        c.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(c,new object[]{new MouseEventArgs(MouseButtons.Left, 1, x, y, 0)});
    }
    static void Shortcut(MainForm f, Keys keys)
    {
        var m = new object[]{new Message(), keys};
        typeof(MainForm).GetMethod("ProcessCmdKey", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(f,m);
    }
    static void UIRegression()
    {
        var a = Folder("摄影 & 归档");
        var b = Folder("设计参考");
        var offline = Path.Combine(temp, "offline");
        var settings = new Settings(Folder("prefs"));
        settings.SaveLanguage("zh");
        ImageFile(Path.Combine(a, "red.png"), Color.Red);
        ImageFile(Path.Combine(b, "blue.png"), Color.Blue);
        var child = Folder(@"摄影 & 归档\城市建筑");
        ImageFile(Path.Combine(child, "cover.png"), Color.SeaGreen);
        settings.SaveFolders(new[]{ new Tab(a), new Tab(b), new Tab(offline), new Tab(child) });
        using var parent = new Panel { Size = new Size(2300, 1500) };
        using var f = new MainForm(settings, null);
        f.TopLevel = false;
        parent.Controls.Add(f);
        f.Visible = true;
        Pump();
        WaitFor(f);
        var ta = f.Tabs[0]; var tb = f.Tabs[1]; var missing = f.Tabs[2]; var tc = f.Tabs[3];
        Check(f.Active == ta && f.Grid.Items.Count == 2 && f.Grid.Items[0].Folder, "startup and folders-first listing");
        Check(settings.ReadFolders().SequenceEqual(new[]{ a,b,offline,child }) && missing.Error != null, "offline entry kept at startup");
        Check(f.LocationLabel.Text.Contains("&") && !f.LocationLabel.UseMnemonic, "literal ampersand");
        Snapshot(f, "home");
        f.Switch(missing);
        Check(f.Status.Text.Contains("F5"), "offline is distinct from empty");
        Directory.CreateDirectory(offline);
        Shortcut(f,Keys.F5); WaitFor(f);
        Check(missing.Error == null && !f.Status.Text.Contains("F5"), "retry after path restored");
        f.Switch(tb);
        Until(() => Blue(f), "B image");
        Check(Blue(f), "second tab displays real blue thumbnail");
        f.Language.SelectedIndex = Array.IndexOf(L10n.Codes,"en") + 1; Pump();
        Check(Blue(f) && settings.Language == "en", "language switch preserves thumbnail");
        f.Language.SelectedIndex = 1;
        for (int i = 0; i < 20; ++i) { f.Switch(ta); f.Switch(tb); }
        Check(Blue(f), "20 repeated switches");
        f.Switch(ta);
        f.Search.Text = "RED"; f.Sort.SelectedIndex = 2; Pump();
        Check(f.Grid.Items.Count == 1 && f.Status.Text.Contains("1") && f.Status.Text.Contains("2"), "search and count");
        f.Switch(tb); f.Sort.SelectedIndex = 4; f.Search.Text = "Blue"; Pump();
        f.Switch(ta);
        Check(f.Search.Text == "RED" && f.Sort.SelectedIndex == 2, "independent query/sort");
        Shortcut(f,Keys.Escape); Pump();
        Check(f.Search.Text == "" && f.Grid.Items.Count == 2,"escape clears filter");
        f.Switch(f.All);
        Check(f.Grid.Items.Count == 4 && f.Grid.Items.All(i => i.Tag(true).Contains(Paths.Leaf(i.Owner.Origin))), "All shows origin and deduplicates paths");
        f.Switch(ta); f.Sort.SelectedIndex = 0;
        var rect=(Rectangle)typeof(GalleryGrid).GetMethod("Cell",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(f.Grid,new object[]{0});
        Pointer(f.Grid, "OnMouseDown", rect.X+12, rect.Y+12);
        Pointer(f.Grid, "OnMouseUp", rect.X+12, rect.Y+12);
        Check(f.Active==ta && ta.Current==a && f.Grid.SelectedCount==1,"classic click selects without opening");
        Pointer(f.Grid, "OnMouseDown", rect.X+12, rect.Y+12);
        Pointer(f.Grid, "OnMouseUp", rect.X+12, rect.Y+12);
        WaitFor(f);
        Check(f.Active==ta && ta.Current==child,"card pointer enters folder");
        Check(ta.Current == tc.Current && f.Active == ta && ta.History.Count == 1 && tc.History.Count == 0, "two tabs at same path");
        f.Switch(tc); f.Search.Text = "cover"; f.Sort.SelectedIndex = 3; Pump();
        Check(f.Active == tc && ta.Query == "" && tc.Query == "cover" && ta.Sort != tc.Sort, "duplicate paths have independent controls");
        // Resolve the right tab's painted close area rather than calling CloseTab directly.
        var flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        var cells = (System.Collections.IList)typeof(TabStrip).GetField("cells",flags).GetValue(f.Strip);
        object last = cells[cells.Count-1];
        var close = (Rectangle)last.GetType().GetProperty("Close",flags).GetValue(last);
        int startX = (int)typeof(TabStrip).GetProperty("Start",flags).GetValue(f.Strip);
        Pointer(f.Strip,"OnMouseClick",startX+close.X+4-f.Strip.Offset,close.Y+5);
        Check(f.Tabs.Contains(ta) && !f.Tabs.Contains(tc) && ta.Items.Count == 1, "close correct tab; other list remains");
        f.Switch(ta); Shortcut(f,Keys.Alt | Keys.Left); WaitFor(f);
        Check(f.Active == ta && ta.Current == a && ta.Items.Count == 2, "parent history");
        f.Switch(tb); f.Reload(); f.CloseTab(tb); f.Switch(f.All); Pump(500);
        Check(f.Grid.Items.All(e => e.Owner != tb) && !settings.ReadFolders().Contains(b), "no stale refresh after close");
        ImageFile(Path.Combine(b, "new.png"), Color.Yellow);
        f.AddPaths(new[]{ b }); WaitFor(f);
        Check(f.Active.Current == b && f.Active.Items.Count == 2, "reopen shows added file");
        f.Switch(f.All); f.Reload(); f.Reload(); WaitFor(f);
        Check(f.Grid.Items.Count == 4 && f.Tabs.All(t => t.Error == null), "rapid reload in All");
        f.Strip.ScrollBy(100000);
        Check(f.Strip.Offset >= 0 && f.Strip.Offset <= f.Strip.MaxOffset, "tab scroll upper bound");
        f.Strip.ScrollBy(-100000);
        Check(f.Strip.Offset == 0, "tab scroll lower bound");

        f.Size = f.MinimumSize; Pump();
        Snapshot(f, "small");
        for (int i = 0; i < 10; ++i)
        {
            f.Language.SelectedIndex = i+1; Pump(40);
            var clips = Desc(f).Where(c => c is Button || c is ComboBox || c is TextBox).Where(c=>c.Visible && !Inside(f,c)).Select(c=> c.Name + c.Text + c.Bounds).ToArray();
            Check(clips.Length == 0 && f.Grid.Height > 0, "main layout " + L10n.Codes[i] + " " + string.Join(" ",clips));
            using var dlg = new ManageFoldersDialog(new[]{ a,b });
            dlg.TopLevel = false;
            parent.Controls.Add(dlg); dlg.Size = dlg.MinimumSize; dlg.Visible = true; Pump(25);
            if (i == 0) Snapshot(dlg, "manage");
            var buttons = Desc(dlg).OfType<Button>().ToArray();
            Check(buttons.Length == 5 && buttons.All(c => Inside(dlg,c)), "dialog buttons " + L10n.Codes[i]);
        }
        f.Language.SelectedIndex = 1;
        var many = Enumerable.Range(0,30).Select(n=>new Tab(Path.Combine(temp, "page"+n))).ToList();
        f.Strip.Bind(many, many.Last(),0,true);
        Check(f.Strip.Offset > 0 && f.Strip.MaxOffset >= f.Strip.Offset,"many tabs reveal latest");
        f.Strip.Bind(many.Take(1).ToList(),many[0],0,false);
        Check(f.Strip.Offset==0,"shrinking tab list resets offset");
        f.Render(0);
        f.Size = new Size(1150, 740);
        var bulk = Folder("图库");
        byte[] img = File.ReadAllBytes(Path.Combine(b, "blue.png"));
        for (int i = 0; i < 250; ++i) File.WriteAllBytes(Path.Combine(bulk, i.ToString("000") + ".png"), img);
        foreach (var tab in f.Tabs.ToArray()) f.CloseTab(tab);
        Check(f.Grid.Cached == 0 && f.Grid.Items.Count == 0, "last close clears grid and cache");
        for (int i = 0; i < 10; ++i)
        {
            f.AddPaths(new[]{ bulk }); WaitFor(f);
            Until(()=>f.Grid.Cached > 0 && f.Grid.Running == 0, "visible thumbnails");
            Check(f.Grid.Items.Count == 250 && f.Grid.Controls.Count == 1 && f.Grid.Cached < f.Grid.CacheLimit, "250 photos, visible only " + (i+1));
            if (i == 0)
            {
                for (int n = 0; n < 66; ++n) { f.Render(n * UI.Px(258) * 2); Pump(34); }
                f.Render(int.MaxValue); Pump(180);
                Until(()=>f.Grid.Running == 0,"end of scroll");
                Check(f.Grid.Cached <= f.Grid.CacheLimit && f.Grid.Picture(f.Grid.Items.Last()) != null,"bounded cache and final item");
            }
            f.CloseTab(f.Active);
            Check(f.Grid.Cached == 0 && f.Grid.Items.Count == 0, "releases all thumbnails " + (i+1));
        }
        settings.SaveFolders(new[]{new Tab(a),new Tab(b)});
        using var tempForm = new MainForm(settings, bulk);
        tempForm.TopLevel = false; parent.Controls.Add(tempForm); tempForm.Visible = true; Pump(); WaitFor(tempForm);
        Check(tempForm.Active.Temporary && settings.ReadFolders().SequenceEqual(new[]{a,b}), "argument does not replace saved folders");
        tempForm.CloseTab(tempForm.Active);
        Check(settings.ReadFolders().SequenceEqual(new[]{a,b}), "closing temporary tab preserves settings");
    }

    static void ScanRegression()
    {
        var token = CancellationToken.None;
        string dir = Folder("covers");
        var cover = Path.Combine(dir,"cover.jpg");
        ImageFile(cover, Color.OrangeRed, ImageFormat.Jpeg);
        var bytes = File.ReadAllBytes(cover);
        for (int i=0; i<510; i++) File.WriteAllBytes(Path.Combine(dir,i.ToString("000")+".jpg"),bytes);
        Check(Paths.Compare.Equals(Scanner.FindCover(dir,token),cover), "named cover with 511 pictures");
        File.SetAttributes(cover, FileAttributes.Hidden);
        Check(Paths.Leaf(Scanner.FindCover(dir,token)) == "000.jpg" && Scanner.Measure(dir,token).Count == 510,"hidden cover ignored, count agrees");
        var more = Folder("wide");
        var moreFiles = Folder(@"wide\A");
        var fewerFiles = Folder(@"wide\B");
        for (int i=0; i<10002; i++) using(File.Create(Path.Combine(moreFiles,i.ToString("00000")+".txt"))) {}
        File.WriteAllBytes(Directory.GetFiles(moreFiles).Last(),new byte[1048576]);
        File.WriteAllBytes(Path.Combine(fewerFiles,"tiny.bin"),new byte[1024]);
        var tab = new Tab(more);
        Scanner.Read(tab,more,token,tab.Items.AddRange);
        foreach (var item in tab.Items) item.Info = Scanner.Measure(item.Path,token);
        var a = tab.Items.Single(i=>i.Name=="A");
        Check(a.Info.Count == 10002 && a.Info.Bytes == 1048576 && !a.Info.Partial, "10,002 files counted fully (1 MiB)");
        Check(MainForm.Ordered(tab.Items,2).First()==a && MainForm.Ordered(tab.Items,3).Last()==a && MainForm.Ordered(tab.Items,7).First()==a, "size and count order");
        a.Info.Partial = true;
        Check(MainForm.Ordered(tab.Items,2).Last()==a && MainForm.Ordered(tab.Items,3).Last()==a, "partial values last in either direction");
        Check(Scanner.Measure(Path.Combine(temp,"absent"),token).Partial, "unavailable is incomplete");
        var cts = new CancellationTokenSource();
        cts.Cancel();
        bool canceled = false;
        try { Scanner.Measure(moreFiles,cts.Token); } catch(OperationCanceledException) { canceled = true; }
        Check(canceled, "statistics honor cancellation");
        Check(Scanner.Classify(".EXE") == "程序" && Scanner.Classify(".lnk") == "程序" && Scanner.Classify(".cmd") == "程序", "launch confirmation categories");
    }

    [STAThread]
    static int Main(string[] args)
    {
        try
        {
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Console.WriteLine("Testing " + typeof(MainForm).Assembly.GetName());
            temp = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "fg17-" + Guid.NewGuid().ToString("N").Substring(0,8))).FullName;
            testOutputs = AppDomain.CurrentDomain.BaseDirectory;
            if (!args.Contains("--scan"))
            {
                // Use a real WinForms message loop so continuations resume on the UI thread.
                Control.CheckForIllegalCrossThreadCalls = true;
                using var dispatcher = new Control();
                _ = dispatcher.Handle;
                Exception error = null;
                dispatcher.BeginInvoke(new Action(() =>
                {
                    try { if(args.Contains("--library")) LibraryTests(); else if (args.Contains("--manager")) ManagerTests(); else if (args.Contains("--features")) FeatureTests(); else if (args.Contains("--navigation")) NavigationRegression(); else UIRegression(); }
                    catch (Exception e) { error = e; }
                    finally { Application.ExitThread(); }
                }));
                Application.Run();
                if (error != null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error).Throw();
            }
            if (!args.Contains("--library") && !args.Contains("--ui") && !args.Contains("--navigation") && !args.Contains("--features") && !args.Contains("--manager")) ScanRegression();
            Console.WriteLine("TOTAL PASS " + passed);
            return 0;
        }
        catch(Exception ex)
        {
            Console.WriteLine(ex.GetType().Name + " " + ex.Message);
            Console.WriteLine(ex.StackTrace);
            return 1;
        }
    }
}
